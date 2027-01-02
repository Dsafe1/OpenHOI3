using System;
using System.Text;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// The pictures that stand in a text's line - a country's flag, a unit's counter, a strength bar (<see cref="CTextIcons"/>) -
/// in words the interface language draws (<c>docs/mechanics/uilanguage.md</c>, section 9.4): each as large beside its words
/// as the original has it beside a text of <see cref="Beside"/>, and in the middle of its capitals. What is measured by
/// this is what is drawn.
/// </summary>
public static class CUiTextPictures
{
	/// <summary>The size of a text the original's own measures of the pictures are true for.</summary>
	public const double Beside = 16;

	/// <summary>How far above its baseline the middle of a text's capitals stands, in shares of its size.</summary>
	public const double Middle = 0.35;

	private static readonly char[] Marks = { CFlagIcons.Mark, CCounterIcons.Mark, CStrengthIcons.Mark };

	/// <summary>Whether a text may hold one.</summary>
	public static bool Any(string text) => text.IndexOfAny(Marks) >= 0;

	/// <summary>Whether a piece is one, not words.</summary>
	public static bool Is(CTextPiece piece) => piece.Tag is not null || piece.Counter is not null || piece.Strength is not null;

	/// <summary>How large one is drawn, and how far the pen moves on, at a text's size.</summary>
	public static (double Width, double Height, double Advance) Of(CTextPiece piece, double size)
	{
		(double width, double height, double advance) = piece.Tag is not null ? (CFlagIcons.Width, CFlagIcons.Height, CFlagIcons.Advance)
			: piece.Counter is not null ? (CCounterIcons.Width, CCounterIcons.Height, CCounterIcons.Advance)
			: ((double)CStrengthIcons.Width, (double)CStrengthIcons.Height, (double)CStrengthIcons.Advance);
		double scale = size / Beside;
		return (width * scale, height * scale, advance * scale);
	}

	/// <summary>
	/// How wide a run without escapes is: its words as <paramref name="words"/> has them, their own spacing between their
	/// letters in it, its pictures beside them, and the spacing between one and the next.
	/// </summary>
	public static double Width(string plain, double size, double spacing, Func<string, double> words)
	{
		if (!Any(plain))
		{
			return words(plain);
		}
		double width = 0;
		int pieces = 0;
		foreach (CTextPiece piece in CTextIcons.Split(plain))
		{
			width += (pieces++ > 0 ? spacing : 0) + (Is(piece) ? Of(piece, size).Advance : words(piece.Text));
		}
		return width;
	}

	/// <summary>A text in capitals, the names of its pictures as written: they are looked up by them.</summary>
	public static string Upper(string text)
	{
		if (!Any(text))
		{
			return text.ToUpperInvariant();
		}
		var upper = new StringBuilder(text.Length);
		int at = 0;
		foreach (CTextPiece piece in CTextIcons.Split(text))
		{
			int length = Length(piece);
			string written = text.Substring(at, length);
			upper.Append(Is(piece) ? written : written.ToUpperInvariant());
			at += length;
		}
		return upper.ToString();
	}

	/// <summary>
	/// Where a text cut to so many characters is cut instead, so that none of its pictures loses a part of its name and no
	/// colour escape its letter, which would take the ellipsis after it for one.
	/// </summary>
	public static int Cut(string text, int keep)
	{
		if (keep > 0 && keep < text.Length && text[keep - 1] == CColouredText.Escape)
		{
			keep--;
		}
		if (!Any(text))
		{
			return keep;
		}
		int at = 0;
		foreach (CTextPiece piece in CTextIcons.Split(text))
		{
			int end = at + Length(piece);
			if (keep < end)
			{
				return Is(piece) ? at : keep;
			}
			at = end;
		}
		return keep;
	}

	/// <summary>How many characters of its text a piece is written in.</summary>
	private static int Length(CTextPiece piece) => piece.Tag is { } tag ? 1 + tag.Length
		: piece.Counter is { } counter ? 1 + counter.Length
		: piece.Strength is not null ? 3 : piece.Text.Length;
}
