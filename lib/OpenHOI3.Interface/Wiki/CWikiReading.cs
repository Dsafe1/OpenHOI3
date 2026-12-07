using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page finished, its texts read as they are drawn (<c>docs/mechanics/interface.md</c>, section 6, <i>Text of another
/// character set</i>; <c>wiki.md</c>, section 6.7). A page is built from the game's texts as the game holds them, a
/// character a byte, beside the Wiki's words; in a Chinese game a window has to read two bytes that are a GBK pair as the
/// one character before it lays the page out, looks through it or writes it to a file - a line broken or a find's place
/// counted among bytes would part a character's two. So the page is read once, whole, as <see cref="CWiki.Finish"/>
/// hands it out, and the window holds characters from then on.
///
/// Every text of the page is read, wherever its model keeps it: each field of a type of the Wiki's own namespaces that
/// holds a text, a list of texts, a tuple or another of the Wiki's types, followed down - by reflection, so that a field a
/// page gains later is read without anyone remembering to list it. What a text names rather than says is left as it is
/// held, since it is looked up by it: an address (<see cref="CWikiAddress"/>), a flag's tag, a picture's key, a web
/// address, a table's sort keys and anything in a dictionary. The reading is safe on a text read already, and on one that
/// is part read - a word of the localisation read with a name of the game's that is not - since a character above 0xFF is
/// passed over.
/// </summary>
public static class CWikiReading
{
	/// <summary>The fields that hold what a text names, not what it says: left as they are held.</summary>
	private static readonly HashSet<string> Keys = new(StringComparer.Ordinal) { "Flag", "InfoboxFlag", "Picture", "PictureOr", "Url" };

	private const string Namespace = "OpenHOI3.Interface.Wiki";

	/// <summary>Reads every text of a page, and of every page it holds - a card - in place.</summary>
	public static void Read(CWikiPage page, Func<string, string> read)
	{
		var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
		Walk(page, read, seen);
	}

	/// <summary>The fields of a type worth following, found once a type.</summary>
	private static readonly ConcurrentDictionary<Type, FieldInfo[]> Plans = new();

	/// <summary>
	/// What a type of the Wiki's that holds one of these is: the Wiki's workings - its record, its words, the game - and not
	/// a page's text. Never followed, so that nothing the Wiki keeps between pages is read in place.
	/// </summary>
	private static readonly Type[] Workings = { typeof(CWikiRecord), typeof(CWikiWords), typeof(CWiki), typeof(OpenHOI3.Sim.CGameState) };

	private static FieldInfo[] Plan(Type type) => Plans.GetOrAdd(type, t =>
	{
		var fields = new List<FieldInfo>();
		for (Type? at = t; at is not null && at != typeof(object); at = at.BaseType)
		{
			foreach (FieldInfo field in at.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
			{
				if (Array.IndexOf(Workings, field.FieldType) >= 0)
				{
					return Array.Empty<FieldInfo>();
				}
				if (!Keys.Contains(Named(field)) && MayHoldText(field.FieldType))
				{
					fields.Add(field);
				}
			}
		}
		return fields.ToArray();
	});

	/// <summary>A field's name, an auto-property's backing field by its property's.</summary>
	private static string Named(FieldInfo field)
	{
		string name = field.Name;
		return name.StartsWith('<') && name.IndexOf('>') is > 1 and int end ? name[1..end] : name;
	}

	/// <summary>Whether a value of a type may hold a text to read: a text, a list, a tuple or one of the Wiki's types but an address.</summary>
	private static bool MayHoldText(Type type)
	{
		if (type == typeof(string))
		{
			return true;
		}
		if (type.IsPrimitive || type.IsEnum || type == typeof(CWikiAddress) || typeof(IDictionary).IsAssignableFrom(type) || IsDictionary(type))
		{
			return false;
		}
		if (type.IsArray)
		{
			return MayHoldText(type.GetElementType()!);
		}
		if (IsTuple(type))
		{
			return type.GetGenericArguments().Any(MayHoldText);
		}
		if (type.IsGenericType && typeof(IEnumerable).IsAssignableFrom(type))
		{
			return type.GetGenericArguments().Any(MayHoldText);
		}
		if (Nullable.GetUnderlyingType(type) is { } underlying)
		{
			return MayHoldText(underlying);
		}
		return Wiki(type);
	}

	private static bool Wiki(Type type) => type.Namespace is { } name && (name == Namespace || name.StartsWith(Namespace + ".", StringComparison.Ordinal));

	private static bool IsTuple(Type type) => type.IsValueType && type.IsGenericType && type.FullName?.StartsWith("System.ValueTuple`", StringComparison.Ordinal) == true;

	private static bool IsDictionary(Type type) => type.IsGenericType && type.GetInterfaces().Concat(new[] { type })
		.Any(i => i.IsGenericType && i.GetGenericTypeDefinition() is var d && (d == typeof(IDictionary<,>) || d == typeof(IReadOnlyDictionary<,>)));

	/// <summary>A value read: a text read, anything else followed down in place - a struct's copy returned for its holder to keep.</summary>
	private static object? Value(object? value, Func<string, string> read, HashSet<object> seen)
	{
		switch (value)
		{
			case null:
				return null;
			case string text:
				return read(text);
			case CWikiAddress:
				return value;
			case IDictionary:
				return value;
			case IList list:
				if (!list.IsReadOnly || list is Array)
				{
					Elements(list, read, seen);
				}
				return value;
		}
		Type type = value.GetType();
		if (IsTuple(type) || (type.IsValueType && Wiki(type)))
		{
			// A boxed copy, read field by field and handed back for its holder to set.
			Walk(value, read, seen);
			return value;
		}
		if (Wiki(type))
		{
			Walk(value, read, seen);
		}
		return value;
	}

	private static void Elements(IList list, Func<string, string> read, HashSet<object> seen)
	{
		if (!seen.Add(list))
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			object? element = list[i];
			if (element is null)
			{
				continue;
			}
			object? made = Value(element, read, seen);
			// A text read to another, or a struct's copy read: set back. A class read in place needs nothing.
			if (element is string ? !ReferenceEquals(made, element) : element.GetType().IsValueType)
			{
				list[i] = made;
			}
		}
	}

	private static void Walk(object holder, Func<string, string> read, HashSet<object> seen)
	{
		Type type = holder.GetType();
		if (!type.IsValueType && !seen.Add(holder))
		{
			return;
		}
		if (IsTuple(type))
		{
			foreach (FieldInfo item in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
			{
				Field(holder, item, read, seen);
			}
			return;
		}
		foreach (FieldInfo field in Plan(type))
		{
			Field(holder, field, read, seen);
		}
	}

	private static void Field(object holder, FieldInfo field, Func<string, string> read, HashSet<object> seen)
	{
		object? value = field.GetValue(holder);
		if (value is null)
		{
			return;
		}
		object? made = Value(value, read, seen);
		if (value is string ? !ReferenceEquals(made, value) : value.GetType().IsValueType)
		{
			field.SetValue(holder, made);
		}
	}
}
