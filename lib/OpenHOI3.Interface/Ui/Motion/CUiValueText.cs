using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A changing text read as a change reads it (<c>docs/mechanics/uilanguage.md</c>, section 14.1), shared by every kind of
/// change: **split into characters, each with the colour its escapes give it**, a flag (<c>@</c> and its tag), a counter
/// (<c>£</c> and its name) or a strength bar (<c>{</c> and two digits) one character; **its number** - the first in the
/// text, the escapes passed over: a sign, digits, a separator between thousands (a comma, an apostrophe or a space with
/// three digits after it), a decimal point, then <c>k</c>, <c>K</c> or <c>M</c> - or the one <c>number</c> names; and
/// **the direction**, up where the new number is larger, down where smaller, the same where equal or where either text
/// has none. The text's format is never touched: a figure between is written in the new text's own form.
/// </summary>
public static class CUiValueText
{
	public static List<CUiTextUnit> Split(string text)
	{
		var units = new List<CUiTextUnit>(text.Length);
		char colour = CColouredText.NoColour;
		for (int i = 0; i < text.Length; i++)
		{
			char c = text[i];
			if (c == CColouredText.Escape)
			{
				if (i + 1 < text.Length)
				{
					colour = text[++i];
				}
				continue;
			}
			int length = 1;
			if (c == CFlagIcons.Mark)
			{
				while (length <= CFlagIcons.TagLength && i + length < text.Length && char.IsLetterOrDigit(text[i + length]))
				{
					length++;
				}
			}
			else if (c == CCounterIcons.Mark)
			{
				while (i + length < text.Length && (char.IsLetter(text[i + length]) || text[i + length] == '_'))
				{
					length++;
				}
			}
			else if (c == CStrengthIcons.Mark && CStrengthIcons.FrameAt(text, i) is not null)
			{
				length = 3;
			}
			units.Add(new CUiTextUnit(text.Substring(i, Math.Min(length, text.Length - i)), colour));
			i += length - 1;
		}
		return units;
	}

	/// <summary>The units written back as a text, an escape wherever the colour changes.</summary>
	public static string Join(IReadOnlyList<CUiTextUnit> units)
	{
		var text = new StringBuilder();
		char colour = CColouredText.NoColour;
		foreach (CUiTextUnit unit in units)
		{
			if (unit.Colour != colour)
			{
				text.Append(CColouredText.Escape).Append(unit.Colour == CColouredText.NoColour ? CTextColours.Reset : unit.Colour);
				colour = unit.Colour;
			}
			text.Append(unit.Text);
		}
		return text.ToString();
	}

	/// <summary>One character with the escape that colours it: drawn by itself, it keeps the colour it has in its text.</summary>
	public static string Coloured(CUiTextUnit unit) =>
		unit.Colour == CColouredText.NoColour ? unit.Text : $"{CColouredText.Escape}{unit.Colour}{unit.Text}";

	private static bool Digit(IReadOnlyList<CUiTextUnit> units, int i) => i < units.Count && units[i].Text.Length == 1 && char.IsAsciiDigit(units[i].Text[0]);

	private static char Char(IReadOnlyList<CUiTextUnit> units, int i) => i < units.Count && units[i].Text.Length == 1 ? units[i].Text[0] : '\0';

	/// <summary>The text's number - the first, or the one counted from one - or null where it has none.</summary>
	public static CUiFigure? Figure(IReadOnlyList<CUiTextUnit> units, int which = 1)
	{
		int found = 0;
		for (int i = 0; i < units.Count; i++)
		{
			bool signed = Char(units, i) is '+' or '-' && Digit(units, i + 1);
			bool point = Char(units, i) == '.' && Digit(units, i + 1);
			if (!Digit(units, i) && !signed && !point)
			{
				continue;
			}
			CUiFigure figure = Read(units, i);
			if (++found == which)
			{
				return figure;
			}
			i = figure.End - 1;
		}
		return null;
	}

	public static CUiFigure? Figure(string text, int which = 1) => Figure(Split(text), which);

	private static CUiFigure Read(IReadOnlyList<CUiTextUnit> units, int start)
	{
		int i = start;
		bool plus = false, minus = false;
		if (Char(units, i) is '+' or '-')
		{
			plus = Char(units, i) == '+';
			minus = Char(units, i) == '-';
			i++;
		}
		var digits = new StringBuilder();
		char group = '\0';
		while (true)
		{
			if (Digit(units, i))
			{
				digits.Append(Char(units, i++));
				continue;
			}
			char c = Char(units, i);
			if (c is ',' or '\'' or ' ' && digits.Length > 0 && Digit(units, i + 1) && Digit(units, i + 2) && Digit(units, i + 3)
				&& !Digit(units, i + 4))
			{
				group = c;
				i++;
				continue;
			}
			break;
		}
		int decimals = 0;
		if (Char(units, i) == '.' && Digit(units, i + 1))
		{
			digits.Append('.');
			i++;
			while (Digit(units, i))
			{
				digits.Append(Char(units, i++));
				decimals++;
			}
		}
		string suffix = "";
		if (Char(units, i) is 'k' or 'K' or 'M' && !char.IsLetter(Char(units, i + 1)))
		{
			suffix = Char(units, i).ToString();
			i++;
		}
		double value = double.Parse(digits.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture);
		var figure = new CUiFigure(start, i, minus ? -value : value) { Decimals = decimals, Group = group, Plus = plus, Suffix = suffix };
		return figure with { Value = figure.Value * figure.Multiplier };
	}

	/// <summary>Up, down or the same, from the old text's number to the new's.</summary>
	public static EUiDirection Direction(string old, string @new, int which = 1)
	{
		CUiFigure? before = Figure(old, which), after = Figure(@new, which);
		if (before is null || after is null || before.Value == after.Value)
		{
			return EUiDirection.Same;
		}
		return after.Value > before.Value ? EUiDirection.Up : EUiDirection.Down;
	}

	/// <summary>A value written in the form a figure of a text has - its decimals, separator, sign and suffix - in that text's place for it.</summary>
	public static string WriteLike(double value, IReadOnlyList<CUiTextUnit> units, CUiFigure form)
	{
		double shown = value / form.Multiplier;
		string number = Math.Abs(shown).ToString("F" + form.Decimals, CultureInfo.InvariantCulture);
		if (form.Group != '\0')
		{
			int point = number.IndexOf('.');
			string whole = point < 0 ? number : number[..point];
			var grouped = new StringBuilder();
			for (int i = 0; i < whole.Length; i++)
			{
				if (i > 0 && (whole.Length - i) % 3 == 0)
				{
					grouped.Append(form.Group);
				}
				grouped.Append(whole[i]);
			}
			number = grouped + (point < 0 ? "" : number[point..]);
		}
		bool negative = shown < 0 && number.Trim('0', '.', ',', '\'', ' ').Length > 0;
		string sign = negative ? "-" : form.Plus && shown > 0 ? "+" : "";
		char colour = form.Start < units.Count ? units[form.Start].Colour : CColouredText.NoColour;
		var written = new List<CUiTextUnit>();
		for (int i = 0; i < form.Start; i++)
		{
			written.Add(units[i]);
		}
		foreach (char c in sign + number + form.Suffix)
		{
			written.Add(new CUiTextUnit(c.ToString(), colour));
		}
		for (int i = form.End; i < units.Count; i++)
		{
			written.Add(units[i]);
		}
		return Join(written);
	}
}
