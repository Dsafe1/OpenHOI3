using System;
using System.Globalization;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// A slice of a ledger pie: the whole line its legend shows, how many hundredths of the round it is - a whole number,
/// cut off and not rounded, and below one where there is nothing to draw - and its colour
/// (<c>docs/mechanics/statistics.md</c>, section 4).
/// </summary>
public sealed record CLedgerSlice(string Label, int Percent, CColor Colour)
{
	/// <summary>*Ours*, for a declared window, which draws the round whole and writes each part of the line in a place of its own: what is counted, its figure and its true share.</summary>
	public string Name { get; init; } = "";

	public float Figure { get; init; }

	public double Share { get; init; }

	/// <summary>The figure as a declared window writes it: a count whole, a large one too, a small one to one place, and one that would read nought said to be under it.</summary>
	public string FigureText => Figure == Math.Floor(Figure) || Figure >= 100f ? Written(Figure, "0") : Figure < 0.05f ? "<0.1" : Written(Figure, "0.0");

	/// <summary>Its share, the same way.</summary>
	public string ShareText => (Share <= 0 ? "0" : Share < 0.0005 ? "<0.1" : Written(Share * 100, Share < 0.0995 ? "0.0" : "0")) + "%";

	private static string Written(double figure, string format) => figure.ToString(format, CultureInfo.InvariantCulture);
}
