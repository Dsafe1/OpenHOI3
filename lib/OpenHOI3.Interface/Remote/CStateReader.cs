using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Remote;

/// <summary>
/// Reads a part of the game by a path of its public properties, as JSON, for the control link
/// (<c>docs/controllink.md</c>, section 3): <c>Countries[GER].ResearchQueue</c>, <c>Provinces[1861].Owner</c>,
/// <c>Countries[GER].Units[*].Name</c>. It only reads. The game must not be running beside the frame meanwhile.
///
/// In brackets stands a place in a list counted from nought, a dictionary's key, or - in a list whose things have one -
/// a tag, an id's text or a name; <c>[*]</c> is every one of them. What lies deeper than the depth asked for is given by
/// its tag, name or id alone, and a list longer than the most asked for is cut and says how long it is.
/// </summary>
public static class CStateReader
{
	/// <summary>What stands for a cut list: its length and what of it is given.</summary>
	public const string CountKey = "$count";

	private static readonly string[] Labels = { "Tag", "Name", "Key", "Id" };

	public static JsonNode? Read(object root, string path, int depth = 1, int most = 50)
	{
		object? found = Follow(root, Parts(path), 0, out bool many);
		return many ? Many((List<object?>)found!, depth, most) : Write(found, depth, most);
	}

	/// <summary>The path's names and bracketed keys, in order; a key is marked by its leading bracket.</summary>
	private static List<string> Parts(string path)
	{
		var parts = new List<string>();
		int at = 0;
		while (at < path.Length)
		{
			if (path[at] == '.')
			{
				at++;
				continue;
			}
			if (path[at] == '[')
			{
				int close = path.IndexOf(']', at);
				if (close < 0)
				{
					throw new ArgumentException($"'{path}' has a bracket that does not close");
				}
				parts.Add("[" + path[(at + 1)..close].Trim().Trim('"', '\''));
				at = close + 1;
				continue;
			}
			int end = path.IndexOfAny(new[] { '.', '[' }, at);
			end = end < 0 ? path.Length : end;
			parts.Add(path[at..end].Trim());
			at = end;
		}
		return parts;
	}

	private static object? Follow(object? value, List<string> parts, int from, out bool many)
	{
		many = false;
		for (int i = from; i < parts.Count; i++)
		{
			string part = parts[i];
			if (value is null)
			{
				throw new ArgumentException($"there is nothing before '{part.TrimStart('[')}'");
			}
			if (part == "[*")
			{
				if (value is not IEnumerable items || value is string)
				{
					throw new ArgumentException($"{value.GetType().Name} is no list");
				}
				var all = new List<object?>();
				foreach (object? item in Things(items))
				{
					object? one = Follow(item, parts, i + 1, out bool inner);
					if (inner)
					{
						all.AddRange((List<object?>)one!);
					}
					else
					{
						all.Add(one);
					}
				}
				many = true;
				return all;
			}
			value = part[0] == '[' ? Keyed(value, part[1..]) : Named(value, part);
		}
		return value;
	}

	/// <summary>A dictionary's values, or a list's things.</summary>
	private static IEnumerable<object?> Things(IEnumerable items) =>
		Pairs(items) is { } pairs ? pairs.Select(pair => pair.Value) : items.Cast<object?>();

	private static object? Named(object value, string name)
	{
		PropertyInfo? property = Properties(value.GetType())
			.FirstOrDefault(known => string.Equals(known.Name, name, StringComparison.OrdinalIgnoreCase));
		if (property is null)
		{
			throw new ArgumentException($"{value.GetType().Name} has no '{name}'; it has "
				+ string.Join(", ", Properties(value.GetType()).Select(known => known.Name)));
		}
		return property.GetValue(value);
	}

	private static object? Keyed(object value, string key)
	{
		if (value is CGoodsPool pool && Enum.TryParse(key, ignoreCase: true, out EGoods goods))
		{
			return pool[goods];
		}
		value = Held(value);
		if (value is not IEnumerable items || value is string)
		{
			throw new ArgumentException($"{value.GetType().Name} takes no [{key}]");
		}
		if (Pairs(items) is { } pairs)
		{
			foreach ((object? known, object? held) in pairs)
			{
				if (string.Equals(Text(known), key, StringComparison.OrdinalIgnoreCase))
				{
					return held;
				}
			}
			throw new ArgumentException($"nothing is held under [{key}]");
		}
		if (int.TryParse(key, NumberStyles.Integer, CultureInfo.InvariantCulture, out int place))
		{
			List<object?> list = items.Cast<object?>().ToList();
			return place >= 0 && place < list.Count ? list[place]
				: throw new ArgumentException($"[{key}] is not in a list of {list.Count}");
		}
		foreach (object? item in items)
		{
			if (item is not null && Labels.Any(label => Label(item, label) is { } text
				&& string.Equals(text, key, StringComparison.OrdinalIgnoreCase)))
			{
				return item;
			}
		}
		throw new ArgumentException($"nothing in the list is called '{key}'");
	}

	private static JsonNode Many(List<object?> values, int depth, int most)
	{
		var array = new JsonArray();
		foreach (object? value in values.Take(most))
		{
			array.Add(Write(value, depth, most));
		}
		return values.Count <= most ? array : new JsonObject { [CountKey] = values.Count, ["items"] = array };
	}

	private static JsonNode? Write(object? value, int depth, int most)
	{
		switch (value)
		{
			case null:
				return null;
			case string text:
				return text;
			case bool flag:
				return flag;
			case Enum named:
				return named.ToString();
			case int or long or short or byte or sbyte or ushort or uint:
				return Convert.ToInt64(value, CultureInfo.InvariantCulture);
			case ulong big:
				return big.ToString(CultureInfo.InvariantCulture);
			case CFixedPoint or CFixed15:
				return decimal.TryParse(value.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal figure)
					? figure : value.ToString();
			case CCountryTag or CDate:
				return value.ToString();
			case Delegate:
				return "(function)";
			case CGoodsPool pool:
				var goods = new JsonObject();
				foreach (EGoods good in Enum.GetValues<EGoods>())
				{
					goods[good.ToString()] = Write(pool[good], 0, most);
				}
				return goods;
		}
		if (value is ITuple tuple)
		{
			return Many(Enumerable.Range(0, tuple.Length).Select(place => tuple[place]).ToList(), depth - 1, most);
		}
		object held = Held(value);
		if (held is IEnumerable items)
		{
			if (Pairs(items) is { } pairs)
			{
				List<(object? Key, object? Value)> all = pairs.ToList();
				if (depth <= 0 && all.Count > most)
				{
					return new JsonObject { [CountKey] = all.Count };
				}
				var entries = new JsonObject();
				foreach ((object? key, object? entry) in all.Take(most))
				{
					entries[Text(key)] = Write(entry, depth - 1, most);
				}
				if (all.Count > most)
				{
					entries[CountKey] = all.Count;
				}
				return entries;
			}
			return Many(items.Cast<object?>().ToList(), depth - 1, most);
		}
		if (depth <= 0)
		{
			return Brief(value);
		}
		var fields = new JsonObject();
		foreach (PropertyInfo property in Properties(value.GetType()))
		{
			if (typeof(Delegate).IsAssignableFrom(property.PropertyType))
			{
				continue;
			}
			try
			{
				fields[property.Name] = Write(property.GetValue(value), depth - 1, most);
			}
			catch (TargetInvocationException failed)
			{
				fields[property.Name] = $"(not to be read: {failed.InnerException?.Message})";
			}
		}
		return fields;
	}

	/// <summary>A modifier's or a unit's figures are what it holds, whatever else its class offers.</summary>
	private static object Held(object value) => value switch
	{
		CModifier modifier => modifier.Values,
		CSubUnitStats stats => stats.Values.Values,
		_ => value,
	};

	/// <summary>A thing by its tag, name or id, with its class where it has none of them.</summary>
	private static JsonNode Brief(object value)
	{
		var brief = new JsonObject();
		foreach (string label in Labels)
		{
			if (Label(value, label) is { } text)
			{
				brief[label] = text;
			}
		}
		if (brief.Count == 0)
		{
			brief["$class"] = value.GetType().Name;
		}
		return brief;
	}

	private static string? Label(object value, string label)
	{
		PropertyInfo? property = Properties(value.GetType()).FirstOrDefault(known => known.Name == label);
		return property?.GetValue(value) is { } held and (string or int or long or CCountryTag) ? Text(held) : null;
	}

	private static string Text(object? value) => Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";

	/// <summary>The keys and values of a dictionary of any types, or null for what is none.</summary>
	private static IEnumerable<(object? Key, object? Value)>? Pairs(IEnumerable items)
	{
		Type? pair = items.GetType().GetInterfaces().Append(items.GetType())
			.Where(face => face.IsGenericType && face.GetGenericTypeDefinition() == typeof(IEnumerable<>))
			.Select(face => face.GetGenericArguments()[0])
			.FirstOrDefault(item => item.IsGenericType && item.GetGenericTypeDefinition() == typeof(KeyValuePair<,>));
		if (pair is null)
		{
			return null;
		}
		PropertyInfo key = pair.GetProperty("Key")!, value = pair.GetProperty("Value")!;
		return items.Cast<object>().Select(item => (key.GetValue(item), value.GetValue(item)));
	}

	private static IEnumerable<PropertyInfo> Properties(Type type) =>
		type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
			.Where(property => property.CanRead && property.GetIndexParameters().Length == 0);
}
