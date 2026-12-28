using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Remote;

/// <summary>
/// Makes any of the game's commands from its name and its constructor's parameters given by name, for the control link
/// (<c>docs/controllink.md</c>, section 4): <c>ChangeLaw</c> with <c>country</c>, <c>law</c> and <c>group</c>. The game is
/// changed by nothing else, so what a screen can order can be ordered so. A command that takes a live part of the game
/// is listed as one that cannot be made.
/// </summary>
public static class CCommandMaker
{
	private static readonly Type[] Kinds = typeof(CCommand).Assembly.GetTypes()
		.Where(type => typeof(CCommand).IsAssignableFrom(type) && !type.IsAbstract && type.IsPublic)
		.OrderBy(type => type.Name, StringComparer.Ordinal).ToArray();

	/// <summary>
	/// A line for each command whose name holds the text: its name and parameters, those with a default marked so.
	/// </summary>
	public static IEnumerable<string> List(string holding = "")
	{
		foreach (Type kind in Kinds.Where(kind => Name(kind).Contains(holding, StringComparison.OrdinalIgnoreCase)))
		{
			foreach (ConstructorInfo made in kind.GetConstructors())
			{
				ParameterInfo[] takes = made.GetParameters();
				string line = $"{Name(kind)}({string.Join(", ", takes.Select(Written))})";
				yield return takes.All(parameter => CanRead(parameter.ParameterType)) ? line : line + " - cannot be made from text";
			}
		}
	}

	/// <summary>The command of that name, with or without its <c>C</c> and <c>Command</c>, made of the parameters given.</summary>
	public static CCommand Make(string name, JsonElement given, CGameState state)
	{
		Type kind = Kinds.FirstOrDefault(known => string.Equals(Name(known), name, StringComparison.OrdinalIgnoreCase)
				|| string.Equals(known.Name, name, StringComparison.OrdinalIgnoreCase))
			?? throw new ArgumentException($"no command is called '{name}'");
		var values = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
		if (given.ValueKind == JsonValueKind.Object)
		{
			foreach (JsonProperty property in given.EnumerateObject())
			{
				values[property.Name] = property.Value;
			}
		}
		ConstructorInfo? fits = kind.GetConstructors().FirstOrDefault(made =>
		{
			ParameterInfo[] takes = made.GetParameters();
			return values.Keys.All(key => takes.Any(parameter => Same(parameter, key)))
				&& takes.All(parameter => parameter.HasDefaultValue || values.Keys.Any(key => Same(parameter, key)));
		});
		if (fits is null)
		{
			throw new ArgumentException($"{Name(kind)} takes: "
				+ string.Join(" or ", kind.GetConstructors().Select(made => $"({string.Join(", ", made.GetParameters().Select(Written))})")));
		}
		object?[] arguments = fits.GetParameters().Select(parameter =>
		{
			if (!values.TryGetValue(parameter.Name!, out JsonElement value))
			{
				return DefaultOf(parameter);
			}
			try
			{
				return Read(value, parameter.ParameterType, state);
			}
			catch (Exception failed) when (failed is FormatException or InvalidOperationException or ArgumentException or OverflowException)
			{
				throw new ArgumentException($"{parameter.Name}: {failed.Message}", failed);
			}
		}).ToArray();
		return Build(fits)(arguments);
	}

	public static string Name(Type kind)
	{
		string name = kind.Name;
		name = name.StartsWith('C') ? name[1..] : name;
		return name.EndsWith("Command", StringComparison.Ordinal) ? name[..^"Command".Length] : name;
	}

	private static bool Same(ParameterInfo parameter, string key) =>
		string.Equals(parameter.Name, key, StringComparison.OrdinalIgnoreCase);

	/// <summary>
	/// The constructor as a function of its arguments: compiled, and not called by reflection, since the sliders' commands
	/// take their shares as a span, which cannot be handed over as an object.
	/// </summary>
	private static Func<object?[], CCommand> Build(ConstructorInfo made)
	{
		ParameterExpression all = Expression.Parameter(typeof(object?[]));
		IEnumerable<Expression> handed = made.GetParameters().Select((parameter, index) =>
		{
			Expression one = Expression.ArrayIndex(all, Expression.Constant(index));
			if (SpanOf(parameter.ParameterType) is { } item)
			{
				return Expression.Convert(Expression.Convert(one, item.MakeArrayType()), parameter.ParameterType,
					parameter.ParameterType.GetMethod("op_Implicit", new[] { item.MakeArrayType() }));
			}
			return Expression.Convert(one, parameter.ParameterType);
		});
		return Expression.Lambda<Func<object?[], CCommand>>(Expression.New(made, handed), all).Compile();
	}

	private static object? DefaultOf(ParameterInfo parameter)
	{
		if (parameter.DefaultValue is not null)
		{
			// The default of an enum's parameter is kept as its number.
			Type plain = Nullable.GetUnderlyingType(parameter.ParameterType) ?? parameter.ParameterType;
			return plain.IsEnum ? Enum.ToObject(plain, parameter.DefaultValue) : parameter.DefaultValue;
		}
		return parameter.ParameterType.IsValueType && Nullable.GetUnderlyingType(parameter.ParameterType) is null
			? Activator.CreateInstance(parameter.ParameterType) : null;
	}

	private static object? Read(JsonElement value, Type declared, CGameState state)
	{
		if (value.ValueKind == JsonValueKind.Null)
		{
			return null;
		}
		Type type = Nullable.GetUnderlyingType(declared) ?? declared;
		if (type == typeof(string))
		{
			return value.GetString();
		}
		if (type == typeof(bool))
		{
			return value.GetBoolean();
		}
		if (type.IsEnum)
		{
			string named = value.GetString() ?? "";
			return Enum.TryParse(type, named, ignoreCase: true, out object? found) ? found
				: throw new ArgumentException($"'{named}' is none of {string.Join(", ", Enum.GetNames(type))}");
		}
		if (type == typeof(CFixedPoint))
		{
			return new CFixedPoint((long)decimal.Round(value.GetDecimal() * CFixedPoint.Scale));
		}
		if (type == typeof(CFixed15))
		{
			return new CFixed15((long)decimal.Round(value.GetDecimal() * (1 << 15)));
		}
		if (type == typeof(CCountryTag))
		{
			return CCountryTag.TryParse((value.GetString() ?? "").ToUpperInvariant(), out CCountryTag tag) && state.Country(tag) is not null
				? tag : throw new ArgumentException($"'{value.GetString()}' is no country of this game");
		}
		if (type == typeof(CEvent))
		{
			int id = value.GetInt32();
			return state.Events.FirstOrDefault(known => known.Id == id)
				?? throw new ArgumentException($"this game has no event {id}");
		}
		if (IsWhole(type))
		{
			return Convert.ChangeType(value.GetInt64(), type, CultureInfo.InvariantCulture);
		}
		if (ItemOf(type) is { } item)
		{
			object?[] items = value.EnumerateArray().Select(one => Read(one, item, state)).ToArray();
			Array array = Array.CreateInstance(item, items.Length);
			for (int i = 0; i < items.Length; i++)
			{
				array.SetValue(items[i], i);
			}
			return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>) ? Activator.CreateInstance(type, array) : array;
		}
		throw new ArgumentException($"a {type.Name} cannot be made from text");
	}

	private static bool CanRead(Type declared)
	{
		Type type = Nullable.GetUnderlyingType(declared) ?? declared;
		return type == typeof(string) || type == typeof(bool) || type.IsEnum || type == typeof(CFixedPoint) || type == typeof(CFixed15)
			|| type == typeof(CCountryTag) || type == typeof(CEvent) || IsWhole(type) || (ItemOf(type) is { } item && CanRead(item));
	}

	private static bool IsWhole(Type type) =>
		type == typeof(int) || type == typeof(long) || type == typeof(uint) || type == typeof(short) || type == typeof(byte);

	/// <summary>What a list, an array or a span of the type holds; null for what is none.</summary>
	private static Type? ItemOf(Type type)
	{
		if (type.IsArray)
		{
			return type.GetElementType();
		}
		if (SpanOf(type) is { } item)
		{
			return item;
		}
		return type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(List<>)
			|| type.GetGenericTypeDefinition() == typeof(IEnumerable<>) || type.GetGenericTypeDefinition() == typeof(IReadOnlyList<>)
			|| type.GetGenericTypeDefinition() == typeof(IReadOnlyCollection<>)) ? type.GetGenericArguments()[0] : null;
	}

	private static Type? SpanOf(Type type) =>
		type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ReadOnlySpan<>) ? type.GetGenericArguments()[0] : null;

	private static string Written(ParameterInfo parameter)
	{
		string written = $"{parameter.Name}: {Named(parameter.ParameterType)}";
		return parameter.HasDefaultValue ? written + "?" : written;
	}

	private static string Named(Type declared)
	{
		Type type = Nullable.GetUnderlyingType(declared) ?? declared;
		if (ItemOf(type) is { } item)
		{
			return "[" + Named(item) + "]";
		}
		return type == typeof(CCountryTag) ? "tag"
			: type == typeof(CFixedPoint) || type == typeof(CFixed15) ? "number"
			: type == typeof(CEvent) ? "event id"
			: IsWhole(type) ? "whole number"
			: type == typeof(string) ? "text"
			: type == typeof(bool) ? "true/false"
			: type.IsEnum ? string.Join("|", Enum.GetNames(type))
			: type.Name;
	}
}
