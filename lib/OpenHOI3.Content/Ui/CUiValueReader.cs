using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// Reads one value by its key's types, tried in order (<c>docs/mechanics/uilanguage.md</c>, section 7): the first that
/// takes its form - a scalar or a block - and reads it wins; where none does, the fault is said and the key passed
/// over. A figure out of its range is reported and held to it. A token must be of a group its type takes; an expression
/// is parsed and checked; a text's bindings are checked.
/// </summary>
internal static class CUiValueReader
{
	/// <summary>The value, or null with the fault in words; a figure held to its range is reported here.</summary>
	public static CUiValue? Read(ClausewitzNode entry, CUiKey key, CUiRead read, out string fault)
	{
		fault = "";
		if (!entry.IsBlock && read.InTemplate && HasParam(entry.Value!))
		{
			NoteParams(entry.Value!, entry.Line, read);
			return new CUiValue { Form = EUiValueForm.Param, Text = entry.Value!, Line = entry.Line };
		}
		if (!entry.IsBlock && entry.IsQuoted && CUiBindingParser.IsWhole(entry.Value!) && !key.Types.Any(t => t.Type is EUiType.Text))
		{
			if (!key.Bindable)
			{
				fault = $"`{key.Name}` may not be bound: it wants {Article(key.TypeNames)}";
				return null;
			}
			return Binding(entry.Value!, entry.Line, read);
		}
		string first = "";
		foreach (CUiValueType type in key.Types)
		{
			if (entry.IsBlock ? !type.TakesBlock : !type.TakesScalar)
			{
				continue;
			}
			CUiValue? value = ReadAs(entry, type, key, read, out string why);
			if (value is not null)
			{
				return Held(value, key, read);
			}
			if (first.Length == 0)
			{
				first = why;
			}
		}
		fault = first.Length > 0
			? first
			: $"`{key.Name}` wants {Article(key.TypeNames)}, not {(entry.IsBlock ? "a block" : $"`{entry.Value}`")}";
		return null;
	}

	private static CUiValue? ReadAs(ClausewitzNode entry, CUiValueType type, CUiKey key, CUiRead read, out string why)
	{
		why = "";
		string text = entry.Value ?? "";
		int line = entry.Line;
		switch (type.Type)
		{
			case EUiType.Number:
			case EUiType.Integer:
			case EUiType.Time:
				return Figure(text, entry.IsQuoted, type, key, line, read, out why);
			case EUiType.Length:
				return Length(text, entry.IsQuoted, type, key, line, read, out why);
			case EUiType.Colour:
				return entry.IsBlock ? ColourBlock(entry, key, read, out why) : Colour(text, type, key, line, read, out why);
			case EUiType.Bool:
				if (text.Equals("yes", StringComparison.OrdinalIgnoreCase) || text.Equals("no", StringComparison.OrdinalIgnoreCase))
				{
					return new CUiValue { Form = EUiValueForm.Bool, Number = text.Equals("yes", StringComparison.OrdinalIgnoreCase) ? 1 : 0, Line = line };
				}
				why = $"`{key.Name}` is yes or no, not `{text}`";
				return null;
			case EUiType.Word:
				return Word(text, key, line, read, out why);
			case EUiType.Name:
				return new CUiValue { Form = EUiValueForm.Text, Text = text, Line = line };
			case EUiType.Text:
				return TextValue(text, line, read);
			case EUiType.Sound:
				return text.StartsWith('@') ? Token(text, type, key, line, read, out why) : new CUiValue { Form = EUiValueForm.Text, Text = text, Line = line };
			case EUiType.TextStyle:
				if (text.StartsWith('@'))
				{
					return Token(text, type, key, line, read, out why);
				}
				why = $"`{key.Name}` is a way of writing, a text token as `@text.body`, not `{text}`";
				return null;
			case EUiType.Motion:
				return entry.IsBlock
					? Block(entry, CUiTokenGroups.Motion, read)
					: text.StartsWith('@') ? Token(text, type, key, line, read, out why) : NotA(key, text, "a motion token or a block", out why);
			case EUiType.Ease:
				if (entry.IsBlock)
				{
					return Block(entry, CUiEases.Block, read);
				}
				if (read.Registry.Eases.Contains(text))
				{
					return new CUiValue { Form = EUiValueForm.Word, Text = text.ToLowerInvariant(), Line = line };
				}
				why = $"no ease is called `{text}`" + CUiNearest.Suggest(text, read.Registry.Eases);
				return null;
			case EUiType.Edges:
				return Edges(entry, key, read, out why);
			case EUiType.Pair:
				return Items(entry, key.Item ?? CUiValueTypes.Number, key, read, 2, 2, out why);
			case EUiType.List:
				return Items(entry, key.Item ?? CUiValueTypes.Any, key, read, 0, int.MaxValue, out why);
			case EUiType.Block:
				return Block(entry, key.Block!(read.Registry), read);
			case EUiType.Nodes:
				return new CUiValue { Form = EUiValueForm.Nodes, Nodes = CUiBlockReader.ReadNodes(entry, read), Line = line };
			case EUiType.Any:
				return Any(entry, read);
			default:
				why = $"`{key.Name}`'s type is not read";
				return null;
		}
	}

	private static CUiValue? NotA(CUiKey key, string text, string wanted, out string why)
	{
		why = $"`{key.Name}` wants {wanted}, not `{text}`";
		return null;
	}

	private static CUiValue? Figure(string text, bool quoted, CUiValueType type, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		if (!quoted && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
		{
			if (type.Type == EUiType.Integer && number != Math.Floor(number))
			{
				why = $"`{key.Name}` is a whole number, not `{text}`";
				return null;
			}
			if (type.Type == EUiType.Time && number < 0)
			{
				why = $"`{key.Name}` is a time, nought or more, not `{text}`";
				return null;
			}
			return new CUiValue { Form = EUiValueForm.Number, Number = number, Line = line };
		}
		if (text.StartsWith('@'))
		{
			return Token(text, type, key, line, read, out why);
		}
		if (quoted)
		{
			return Expression(text, EUiExprType.Number, allowPercent: false, key, line, read, out why);
		}
		why = $"`{key.Name}` wants {Article(type.Name)}, not `{text}`";
		return null;
	}

	private static CUiValue? Length(string text, bool quoted, CUiValueType type, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		if (!quoted)
		{
			if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double units))
			{
				return new CUiValue { Form = EUiValueForm.Number, Number = units, Line = line };
			}
			if (text.Equals("fill", StringComparison.OrdinalIgnoreCase))
			{
				return new CUiValue { Form = EUiValueForm.Fill, Text = "fill", Line = line };
			}
			if (text.Equals("fit", StringComparison.OrdinalIgnoreCase))
			{
				return new CUiValue { Form = EUiValueForm.Fit, Text = "fit", Line = line };
			}
			if (text.EndsWith('%') && double.TryParse(text.AsSpan(0, text.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture, out double share))
			{
				return new CUiValue { Form = EUiValueForm.Percent, Number = share, Line = line };
			}
			if (text.StartsWith('@'))
			{
				return Token(text, type, key, line, read, out why);
			}
			if (!text.Contains('.'))
			{
				why = $"`{key.Name}` wants a length, not `{text}`" + CUiNearest.Suggest(text, new[] { "fill", "fit" });
				return null;
			}
		}
		// A quoted expression, or a bare anchor: `top = host.top`.
		return Expression(text, EUiExprType.Number, allowPercent: true, key, line, read, out why);
	}

	private static CUiValue? Colour(string text, CUiValueType type, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		if (text.StartsWith('#'))
		{
			if (CUiColour.TryParseHex(text, out CUiColour colour))
			{
				return new CUiValue { Form = EUiValueForm.Colour, Colour = colour, Line = line };
			}
			why = $"`{text}` is not a colour: \"#RRGGBB\" or \"#RRGGBBAA\"";
			return null;
		}
		if (text.StartsWith('@'))
		{
			return Token(text, type, key, line, read, out why);
		}
		return Expression(text, EUiExprType.Colour, allowPercent: false, key, line, read, out why);
	}

	/// <summary><c>{ r g b }</c> or <c>{ r g b a }</c>, whole numbers 0 to 255; one out of range reported and held to it.</summary>
	private static CUiValue? ColourBlock(ClausewitzNode entry, CUiKey key, CUiRead read, out string why)
	{
		why = "";
		var parts = new List<double>();
		foreach (ClausewitzNode child in entry.Children)
		{
			if (child.Key is not null || child.IsBlock
				|| !double.TryParse(child.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double part))
			{
				why = $"`{key.Name}` in braces is three or four whole numbers, 0 to 255";
				return null;
			}
			parts.Add(part);
		}
		if (parts.Count is not (3 or 4))
		{
			why = $"`{key.Name}` in braces is three or four whole numbers, 0 to 255, not {parts.Count}";
			return null;
		}
		var bytes = new byte[4] { 0, 0, 0, 255 };
		for (int i = 0; i < parts.Count; i++)
		{
			double held = Math.Clamp(Math.Round(parts[i]), 0, 255);
			if (held != parts[i])
			{
				read.Report(entry.Line, $"`{key.Name}`'s {Component(i)} `{parts[i].ToString(CultureInfo.InvariantCulture)}` is not a " +
					$"whole number 0 to 255; held to {held}");
			}
			bytes[i] = (byte)held;
		}
		return new CUiValue { Form = EUiValueForm.Colour, Colour = new CUiColour(bytes[0], bytes[1], bytes[2], bytes[3]), Line = entry.Line };
	}

	private static string Component(int i) => i switch { 0 => "red", 1 => "green", 2 => "blue", _ => "alpha" };

	private static CUiValue? Word(string text, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		IEnumerable<string> words = key.Words;
		if (key.WordsFrom is not null)
		{
			words = words.Concat(key.WordsFrom(read.Registry));
		}
		List<string> all = words.ToList();
		foreach (string word in all)
		{
			if (word.Equals(text, StringComparison.OrdinalIgnoreCase))
			{
				if (key.WordSince.TryGetValue(word, out CUiVersion since) && since > read.Registry.Version)
				{
					why = $"`{key.Name} = {word}` came in OpenHOI3 {since}; this engine is {read.Registry.Version}";
					return null;
				}
				return new CUiValue { Form = EUiValueForm.Word, Text = word, Line = line };
			}
		}
		why = $"`{text}` is not a word of `{key.Name}`; the words are {string.Join(", ", all)}" + CUiNearest.Suggest(text, all);
		return null;
	}

	private static CUiValue TextValue(string text, int line, CUiRead read)
	{
		if (!text.Contains('[') && !text.Contains(']'))
		{
			return new CUiValue { Form = EUiValueForm.Text, Text = text, Line = line };
		}
		var faults = new List<string>();
		List<CUiBinding> bindings = CUiBindingParser.Parse(text, read.Registry, faults);
		foreach (string fault in faults)
		{
			read.Report(line, fault);
		}
		return new CUiValue { Form = EUiValueForm.Text, Text = text, Bindings = bindings, Line = line };
	}

	private static CUiValue Binding(string text, int line, CUiRead read)
	{
		var faults = new List<string>();
		List<CUiBinding> bindings = CUiBindingParser.Parse(text, read.Registry, faults);
		foreach (string fault in faults)
		{
			read.Report(line, fault);
		}
		return new CUiValue { Form = EUiValueForm.Binding, Text = text, Bindings = bindings, Line = line };
	}

	private static CUiValue? Token(string text, CUiValueType type, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		if (!CUiTokenRef.TryParse(text, out CUiTokenRef? token))
		{
			why = $"`{text}` is not a token: @group.name";
			return null;
		}
		if (!read.Registry.TokenGroups.ContainsKey(token!.Group))
		{
			why = $"`{text}`: no token group is called `{token.Group}`" + CUiNearest.Suggest(token.Group, read.Registry.TokenGroups.Keys);
			return null;
		}
		if (!type.TokenGroups.Contains(token.Group))
		{
			why = $"`{text}` is a {token.Group} token, where `{key.Name}` wants {Article(type.Name)}";
			return null;
		}
		return new CUiValue { Form = EUiValueForm.Token, Token = token, Text = text, Line = line };
	}

	/// <summary>A quoted text that names a token and parses as an expression, whatever it comes to; null for any other.</summary>
	public static CUiValue? Formula(ClausewitzNode entry, CUiRead read)
	{
		return !entry.IsBlock && entry.IsQuoted && entry.Value is { } text && text.Contains('@')
			&& CUiExpressionParser.Parse(text, read.Registry, out _, out _) is { } expr
			? new CUiValue { Form = EUiValueForm.Expression, Text = text, Expression = expr, Line = entry.Line }
			: null;
	}

	private static CUiValue? Expression(string text, EUiExprType wanted, bool allowPercent, CUiKey key, int line, CUiRead read, out string why)
	{
		why = "";
		CUiExpr? expr = CUiExpressionParser.Parse(text, read.Registry, out EUiExprType type, out string fault);
		if (expr is null)
		{
			why = $"`{key.Name}`: \"{text}\" does not parse: {fault}";
			return null;
		}
		if (type != EUiExprType.Unknown && type != wanted)
		{
			why = $"`{key.Name}`: \"{text}\" comes to a {(type == EUiExprType.Colour ? "colour" : "figure")}, where " +
				$"{(wanted == EUiExprType.Colour ? "a colour" : "a figure")} is wanted";
			return null;
		}
		if (!allowPercent && HasPercent(expr))
		{
			why = $"`{key.Name}`: \"{text}\" holds a percentage, which only a length may";
			return null;
		}
		return new CUiValue { Form = EUiValueForm.Expression, Text = text, Expression = expr, Line = line };
	}

	private static bool HasPercent(CUiExpr expr) =>
		expr.Kind == EUiExprKind.Percent || expr.Operands.Any(HasPercent);

	private static CUiValue? Edges(ClausewitzNode entry, CUiKey key, CUiRead read, out string why)
	{
		if (!entry.IsBlock)
		{
			CUiValue? one = Length(entry.Value!, entry.IsQuoted, CUiValueTypes.Length, key, entry.Line, read, out why);
			return one is null ? null : new CUiValue { Form = EUiValueForm.List, Items = new[] { one }, Line = entry.Line };
		}
		CUiValue? edges = Items(entry, CUiValueTypes.Length, key, read, 1, 4, out why);
		if (edges is not null && edges.Items.Count == 3)
		{
			why = $"`{key.Name}` is one, two or four lengths, not three";
			return null;
		}
		return edges;
	}

	/// <summary>Values in braces, each read as the item type, their count between two bounds.</summary>
	private static CUiValue? Items(ClausewitzNode entry, CUiValueType item, CUiKey key, CUiRead read, int least, int most, out string why)
	{
		why = "";
		var items = new List<CUiValue>();
		var itemKey = new CUiKey(key.Name) { Types = new[] { item }, Words = key.Words, WordsFrom = key.WordsFrom, Bindable = key.Bindable };
		foreach (ClausewitzNode child in entry.Children)
		{
			if (child.Key is not null)
			{
				why = $"`{key.Name}` holds values, not `{child.Key} = ...`";
				return null;
			}
			CUiValue? value = Read(child, itemKey, read, out string fault);
			if (value is null)
			{
				why = fault;
				return null;
			}
			items.Add(value);
		}
		if (items.Count < least || items.Count > most)
		{
			why = least == most
				? $"`{key.Name}` holds {least} values, not {items.Count}"
				: $"`{key.Name}` holds {least} to {most} values, not {items.Count}";
			return null;
		}
		return new CUiValue { Form = EUiValueForm.List, Items = items, Line = entry.Line };
	}

	private static CUiValue Block(ClausewitzNode entry, CUiSchema schema, CUiRead read)
	{
		List<CUiNode>? nodes = schema.TakesNodes ? new List<CUiNode>() : null;
		CUiProps props = CUiBlockReader.Read(entry, schema, read, nodes);
		return new CUiValue
		{
			Form = EUiValueForm.Block, Block = props, Nodes = nodes ?? (IReadOnlyList<CUiNode>)CUiNode.None, Line = entry.Line,
		};
	}

	/// <summary>Anything, kept as written: a figure, a token, a colour, a text; a block of such keys.</summary>
	private static CUiValue Any(ClausewitzNode entry, CUiRead read)
	{
		if (entry.IsBlock)
		{
			bool list = entry.Children.All(child => child.Key is null);
			if (list && entry.Children.Count > 0)
			{
				return new CUiValue { Form = EUiValueForm.List, Items = entry.Children.Select(child => Any(child, read)).ToList(), Line = entry.Line };
			}
			return Block(entry, new CUiSchema("a block", Array.Empty<CUiKey>()) { Open = true }, read);
		}
		string text = entry.Value!;
		if (!entry.IsQuoted && double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double number))
		{
			return new CUiValue { Form = EUiValueForm.Number, Number = number, Text = text, Line = entry.Line };
		}
		if (CUiTokenRef.TryParse(text, out CUiTokenRef? token))
		{
			return new CUiValue { Form = EUiValueForm.Token, Token = token, Text = text, Line = entry.Line };
		}
		if (CUiColour.TryParseHex(text, out CUiColour colour))
		{
			return new CUiValue { Form = EUiValueForm.Colour, Colour = colour, Text = text, Line = entry.Line };
		}
		return TextValue(text, entry.Line, read);
	}

	/// <summary>A figure out of its key's range, reported and held to it (section 20.1).</summary>
	private static CUiValue Held(CUiValue value, CUiKey key, CUiRead read)
	{
		if (value.Form != EUiValueForm.Number || (key.Least is null && key.Most is null))
		{
			return value;
		}
		double held = Math.Clamp(value.Number, key.Least ?? double.MinValue, key.Most ?? double.MaxValue);
		if (held == value.Number)
		{
			return value;
		}
		string range = key.Least is not null && key.Most is not null
			? $"{Figure(key.Least.Value)} to {Figure(key.Most.Value)}"
			: key.Least is not null ? $"{Figure(key.Least.Value)} or more" : $"{Figure(key.Most!.Value)} or less";
		read.Report(value.Line, $"`{key.Name} = {Figure(value.Number)}` is out of its range, {range}; held to {Figure(held)}");
		return new CUiValue { Form = value.Form, Number = held, Line = value.Line };
	}

	private static string Figure(double value) => value.ToString(CultureInfo.InvariantCulture);

	private static bool HasParam(string text)
	{
		int first = text.IndexOf('$');
		return first >= 0 && text.IndexOf('$', first + 1) > first + 1;
	}

	private static void NoteParams(string text, int line, CUiRead read)
	{
		int at = 0;
		while (true)
		{
			int open = text.IndexOf('$', at);
			int close = open < 0 ? -1 : text.IndexOf('$', open + 1);
			if (close < 0)
			{
				return;
			}
			read.ParamUses.Add((text[(open + 1)..close], line));
			at = close + 1;
		}
	}

	/// <summary><c>a length</c>, <c>an ease</c>.</summary>
	public static string Article(string noun) =>
		noun.Length > 0 && "aeiou".Contains(char.ToLowerInvariant(noun[0])) ? "an " + noun : "a " + noun;
}
