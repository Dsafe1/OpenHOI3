using System;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Styles;

/// <summary>
/// How a node's words are written, computed (<c>docs/mechanics/uilanguage.md</c>, section 9.4): a <c>text</c> token's
/// keys under the style's and the node's own. <see cref="Size"/> is the capital's cell in canvas units; <see cref="Least"/>
/// the size a <c>shrink</c> may go down to, by whole <see cref="Step"/>s. <see cref="Tabular"/> gives every digit the
/// widest digit's advance - the default wherever a <c>roll</c> or a <c>count</c> stands (14.1).
/// </summary>
public sealed record CUiTextStyle
{
	public static readonly CUiTextStyle Default = new();

	public CUiFontToken Font { get; init; } = CUiFontToken.Shipped;

	public double Size { get; init; } = CUiLook.MissingLength;

	public CUiRgba Colour { get; init; } = CUiRgba.White;

	public EUiTextAlign Align { get; init; } = EUiTextAlign.Left;

	public EUiTextValign Valign { get; init; } = EUiTextValign.Centre;

	/// <summary>The theme's ground it stands on (section 8.6), whose colours its escapes have; empty for the theme's own.</summary>
	public string Ground { get; init; } = "";

	/// <summary>Units added between letters.</summary>
	public double Spacing { get; init; }

	/// <summary>Units from line to line at <see cref="Size"/>, less as a shrink draws it smaller; the typeface's own where nought.</summary>
	public double Leading { get; init; }

	/// <summary>How far apart its lines stand at a size, the typeface's own height given.</summary>
	public double LineHeight(double size, double own) => Leading > 0 && Size > 0 ? Leading * size / Size : own;

	/// <summary>The size of a text beside which the pictures in its lines are as large as these are; its own where nought.</summary>
	public double Pictures { get; init; }

	/// <summary>That size as the text is drawn at another than its own: a shrink takes its pictures along.</summary>
	public double PicturesAt(double size) => Pictures > 0 && Size > 0 ? Pictures * size / Size : size;

	/// <summary><c>case = upper</c>: written in capitals.</summary>
	public bool Upper { get; init; }

	/// <summary>The most lines; null for as many as it takes.</summary>
	public int? Lines { get; init; }

	/// <summary>How many columns its lines are set in, <see cref="ColumnGap"/> apart: each <see cref="Lines"/> deep before the next is begun, all alike where no most is given.</summary>
	public int Columns { get; init; } = 1;

	public double ColumnGap { get; init; } = 12;

	/// <summary>The sign each line is parted at, what follows it set at the line's right; empty for lines written as they are.</summary>
	public string Pairs { get; init; } = "";

	/// <summary>A line's two parts by <see cref="Pairs"/>; the second null where the line has no such sign.</summary>
	public (string What, string? Which) Parted(string line)
	{
		int at = Pairs.Length == 0 ? -1 : line.IndexOf(Pairs, System.StringComparison.Ordinal);
		return at < 0 ? (line, null) : (line[..at], line[(at + Pairs.Length)..]);
	}

	/// <summary>How wide a column is in so much room.</summary>
	public double ColumnWidth(double room) => Columns <= 1 ? room : Math.Max(0, (room - ColumnGap * (Columns - 1)) / Columns);

	/// <summary>How many of so many lines stand in the first column, which is as deep as any.</summary>
	public int Deep(int lines) => Columns <= 1 ? lines : Math.Min(lines, Math.Max(Lines ?? 0, (lines + Columns - 1) / Columns));

	/// <summary>The most lines it takes in all its columns; null for as many as there are.</summary>
	public int? Most => Lines * Columns;

	public EUiTextFit Fit { get; init; } = EUiTextFit.Wrap;

	/// <summary>The least size a <c>shrink</c> draws at; nought where not given, which shrinks to the floor of <c>least_text</c>.</summary>
	public double Least { get; init; }

	public double Step { get; init; } = 1;

	/// <summary>What a colour escape does: <c>keep</c>, <c>strip</c>, or <c>theme</c>.</summary>
	public string Codes { get; init; } = "keep";

	public bool Tabular { get; init; }

	/// <summary>Which figure of the text directs a change, from one.</summary>
	public int Number { get; init; } = 1;
}
