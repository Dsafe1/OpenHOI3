using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Bindings;

/// <summary>
/// A text's bindings written out (<c>docs/mechanics/uilanguage.md</c>, section 13.3): each <c>[source:path|format]</c>
/// replaced by what its source answers, the bindings nested in a path first (<c>[loc:OPENHOI_FOCUS_[item.key]]</c>), the
/// formats applied in the order written - <c>signed</c> (a sign before a figure above nought), <c>percent</c> (a share
/// as a whole percentage, a half going up), <c>whole</c> (rounded, a half going up), <c>upper</c>, <c>sentence</c>, <c>letters</c>, <c>range</c> (a
/// figure's share of the way between two), <c>mix</c> (a colour with a theme's mixed into it), <c>lift</c> (one too dark to be seen, lightened) - and a <c>ramp</c> made a
/// colour by a theme's stops, mixed premultiplied between two. **A path that leads nowhere shows as nothing and is
/// reported once.** A figure is read from the text with its colour escapes taken out.
/// </summary>
public static class CUiBindingEval
{
	/// <summary>A quoted text with its bindings written out.</summary>
	public static string Text(string text, IUiSources sources, CUiLook look)
	{
		var result = new StringBuilder();
		int at = 0;
		while (at < text.Length)
		{
			int open = text.IndexOf('[', at);
			if (open < 0)
			{
				result.Append(text, at, text.Length - at);
				break;
			}
			int close = Close(text, open);
			if (close < 0)
			{
				result.Append(text, at, text.Length - at);
				break;
			}
			result.Append(text, at, open - at);
			result.Append(One(text[(open + 1)..close], sources, look, out _) ?? "");
			at = close + 1;
		}
		return result.ToString();
	}

	/// <summary>A value that is one binding and nothing more, as a colour: its ramp's, or the text read as <c>#RRGGBBAA</c>; null where neither.</summary>
	public static CUiRgba? Colour(CUiValue binding, IUiSources sources, CUiLook look)
	{
		string text = binding.Text;
		if (text.Length < 2 || text[0] != '[')
		{
			return null;
		}
		string? value = One(text[1..^1], sources, look, out CUiRgba? colour);
		if (colour is not null)
		{
			return colour;
		}
		return value is not null && CUiColour.TryParseHex(value.Trim(), out CUiColour hex) ? CUiRgba.From(hex) : null;
	}

	/// <summary>A value that is one binding and nothing more, as a figure; null where it is not one.</summary>
	public static double? Number(CUiValue binding, IUiSources sources, CUiLook look)
	{
		string text = binding.Text;
		string? value = text.Length >= 2 && text[0] == '[' ? One(text[1..^1], sources, look, out _) : null;
		return value is not null && TryFigure(value, out double figure) ? figure : null;
	}

	/// <summary>How far a node is turned, in degrees clockwise: its <c>turn</c>, a figure or a binding; nought where it has none.</summary>
	public static double Turn(Tree.CUiTreeNode node, CUiProps props, IUiSources? sources, CUiLook look)
	{
		if (props.Get("turn") is not { } turn)
		{
			return 0;
		}
		if (turn.Form != EUiValueForm.Binding)
		{
			return turn.Number;
		}
		return sources is null ? 0 : Number(turn, node.Window.Length > 0 ? sources.Within(node.Window) : sources, look) ?? 0;
	}

	private static string? One(string inner, IUiSources sources, CUiLook look, out CUiRgba? colour)
	{
		colour = null;
		int bar = TopLevel(inner, '|');
		string head = Text(bar < 0 ? inner : inner[..bar], sources, look);
		int colon = head.IndexOf(':');
		int dot = head.IndexOf('.');
		int split = colon >= 0 && (dot < 0 || colon < dot) ? colon : dot;
		string source = split < 0 ? head : head[..split];
		string path = split < 0 ? "" : head[(split + 1)..];
		string? value = sources.Value(source.ToLowerInvariant(), path);
		if (value is null)
		{
			look.Report($"binding:[{inner}]", $"the binding [{inner}] leads nowhere; it shows as nothing");
			return null;
		}
		if (bar < 0)
		{
			return value;
		}
		foreach (string format in inner[(bar + 1)..].Split('|'))
		{
			int formatColon = format.IndexOf(':');
			string name = (formatColon < 0 ? format : format[..formatColon]).ToLowerInvariant();
			string argument = formatColon < 0 ? "" : format[(formatColon + 1)..];
			switch (name)
			{
				case "upper":
					value = value.ToUpperInvariant();
					break;
				case "tidy":
					value = Tidy(value);
					break;
				case "letters":
					value = Letters(value);
					break;
				case "sentence":
					value = Sentence(value);
					break;
				case "before" when argument.Length > 0:
					value = value.IndexOf(argument, StringComparison.Ordinal) is var end and >= 0 ? value[..end].TrimEnd() : value;
					break;
				case "from" when argument.Length > 0:
					value = value.IndexOf(argument, StringComparison.Ordinal) is var start and >= 0 ? value[start..] : "";
					break;
				case "after" when argument.Length > 0:
					value = value.IndexOf(argument, StringComparison.Ordinal) is var past and >= 0 ? value[(past + argument.Length)..].TrimStart() : "";
					break;
				case "change":
					value = Change(CColouredText.Strip(value));
					break;
				case "trim" when argument.Length > 0:
					value = value.TrimEnd((argument + " ").ToCharArray());
					break;
				case "first" when int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out int letters):
					value = new StringInfo(CColouredText.Strip(value)) is var written && written.LengthInTextElements > letters ? written.SubstringByTextElements(0, letters) : value;
					break;
				case "places" when int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out int places) && places < 10 && TryFigure(value, out double rounded):
					value = rounded.ToString("F" + argument, CultureInfo.InvariantCulture);
					break;
				case "word" when int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out int nth):
					value = CColouredText.Strip(value).Split(' ', StringSplitOptions.RemoveEmptyEntries).ElementAtOrDefault(nth - 1) ?? "";
					break;
				case "whole" when TryFigure(value, out double whole):
					value = Math.Floor(whole + 0.5).ToString(CultureInfo.InvariantCulture);
					break;
				case "percent" when TryFigure(value, out double share):
					value = Math.Floor(share * 100 + 0.5).ToString(CultureInfo.InvariantCulture) + "%";
					break;
				case "signed" when TryFigure(value, out double signed):
					value = signed > 0 && !value.TrimStart().StartsWith('+') ? "+" + value : value;
					break;
				case "range" when TryFigure(value, out double figure):
					value = Range(argument, figure)?.ToString(CultureInfo.InvariantCulture) ?? value;
					break;
				case "mix" when (colour ?? Hex(value)) is { } mixed:            // what a format before it made of the colour, where one did
					string[] into = argument.Split(':');
					colour = CUiRgba.Mix(mixed, look.Colour(into[0]), into.Length > 1 && TryFigure(into[1], out double much) ? Math.Clamp(much, 0, 1) : 0.5);
					break;
				case "lift" when (colour ?? Hex(value)) is { } dark:
					string[] towards = argument.Split(':');
					colour = dark.Lifted(look.Colour(towards[0]), towards.Length > 1 && TryFigure(towards[1], out double least) ? least : CUiRgba.SeenFrom);
					break;
				case "ramp" when TryFigure(value, out double at):
					colour = Ramp(look.Ramp(argument), at, look);
					break;
			}
		}
		return value;
	}

	private static CUiRgba? Hex(string value) => CUiColour.TryParseHex(value.Trim(), out CUiColour colour) ? CUiRgba.From(colour) : null;

	/// <summary>A figure's share of the way between the two of <c>least:most</c>, held to nought and one; null where they are not two figures apart.</summary>
	private static double? Range(string between, double figure)
	{
		string[] ends = between.Split(':');
		return ends.Length == 2 && TryFigure(ends[0], out double least) && TryFigure(ends[1], out double most) && most != least
			? Math.Clamp((figure - least) / (most - least), 0, 1) : null;
	}

	/// <summary>
	/// A text with each run of spaces made one and none before a full stop or a comma, whatever colour escapes stand between
	/// them: a sentence the game puts together of parts that each bring a space of their own.
	/// </summary>
	private static string Tidy(string text)
	{
		var tidy = new StringBuilder(text.Length);
		bool spaced = false;                                // a space written since the last letter, escapes passed over
		int space = -1;
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == CColouredText.Escape && i + 1 < text.Length)
			{
				tidy.Append(text[i]).Append(text[++i]);
				continue;
			}
			if (text[i] == ' ')
			{
				if (!spaced)
				{
					space = tidy.Length;
					tidy.Append(' ');
				}
				spaced = true;
				continue;
			}
			if (spaced && (text[i] is '.' or ',') && (i + 1 == text.Length || text[i + 1] == ' '))
			{
				tidy.Remove(space, 1);
			}
			spaced = false;
			tidy.Append(text[i]);
		}
		return tidy.ToString();
	}

	/// <summary>
	/// A caption whose every word has a capital as a sentence has them: the first letter of each line a capital, of any other word the
	/// small one - a word that has more capitals than its first, as an abbreviation has, left as it is, and colour escapes passed over.
	/// </summary>
	private static string Sentence(string text)
	{
		var sentence = new StringBuilder(text.Length);
		bool begins = true;                                 // no letter on the line yet
		for (int i = 0; i < text.Length; i++)
		{
			if (text[i] == CColouredText.Escape && i + 1 < text.Length)
			{
				sentence.Append(text[i]).Append(text[++i]);
				continue;
			}
			if (!char.IsLetter(text[i]))
			{
				begins |= text[i] == '\n';
				sentence.Append(text[i]);
				continue;
			}
			int end = i;
			while (end < text.Length && (char.IsLetter(text[end]) || text[end] == '\''))
			{
				end++;
			}
			string word = text[i..end];
			bool named = word.Length > 1 && word[1..].Any(char.IsUpper);
			sentence.Append(named ? word : (begins ? char.ToUpperInvariant(word[0]) : char.ToLowerInvariant(word[0])) + word[1..]);
			begins = false;
			i = end - 1;
		}
		return sentence.ToString();
	}

	/// <summary>The figure in a text's brackets, a minus before one above nought that has no sign; nothing where it has no brackets.</summary>
	private static string Change(string text)
	{
		int open = text.IndexOf('('), shut = text.IndexOf(')', open + 1);
		if (open < 0 || shut < 0)
		{
			return "";
		}
		string figure = text[(open + 1)..shut].Trim();
		return figure.Length > 0 && char.IsAsciiDigit(figure[0]) && TryFigure(figure, out double much) && much > 0 ? "-" + figure : figure;
	}

	/// <summary>A text with each of its letters on a line of its own, its colour escapes taken out.</summary>
	private static string Letters(string text)
	{
		var letters = new List<string>();
		TextElementEnumerator each = StringInfo.GetTextElementEnumerator(CColouredText.Strip(text));
		while (each.MoveNext())
		{
			letters.Add(each.GetTextElement());
		}
		return string.Join("\n", letters);
	}

	/// <summary>A ramp's colour at a figure: its first stop's below the first, its last's above the last, mixed between.</summary>
	public static CUiRgba Ramp(CUiRamp? ramp, double at, CUiLook look)
	{
		if (ramp is null || ramp.Stops.Count == 0)
		{
			return CUiRgba.Magenta;
		}
		double Figure(int i) => look.NumberOf(ramp.Stops[i].At);
		CUiRgba ColourAt(int i) => look.ColourOf(ramp.Stops[i].Colour);
		if (at <= Figure(0))
		{
			return ColourAt(0);
		}
		for (int i = 1; i < ramp.Stops.Count; i++)
		{
			if (at <= Figure(i))
			{
				double share = (at - Figure(i - 1)) / (Figure(i) - Figure(i - 1));
				return CUiRgba.Mix(ColourAt(i - 1), ColourAt(i), share);
			}
		}
		return ColourAt(ramp.Stops.Count - 1);
	}

	/// <summary>A figure read from a text, its escapes taken out: <c>"§G+12.5"</c> is 12.5.</summary>
	public static bool TryFigure(string text, out double figure) =>
		double.TryParse(CColouredText.Strip(text).Trim().TrimEnd('%'), NumberStyles.Float, CultureInfo.InvariantCulture, out figure);

	private static int Close(string text, int open)
	{
		int depth = 0;
		for (int i = open; i < text.Length; i++)
		{
			depth += text[i] == '[' ? 1 : text[i] == ']' ? -1 : 0;
			if (depth == 0)
			{
				return i;
			}
		}
		return -1;
	}

	private static int TopLevel(string text, char wanted)
	{
		int depth = 0;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			depth += c == '[' ? 1 : c == ']' ? -1 : 0;
			if (c == wanted && depth == 0)
			{
				return i;
			}
		}
		return -1;
	}
}
