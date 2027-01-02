using System;

namespace OpenHOI3.Interface.Ledger;

/// <summary>
/// One cell of a ledger table: its words and what it sorts by - a whole number, a figure or text, tried in that order as the original's cell does. A cell may
/// carry a tooltip, and the localisation key its words are of, where a declared window has something to say of them. See <c>docs/mechanics/statistics.md</c>, section 3.
/// </summary>
public sealed record CLedgerCell(string Text, long? SortInt = null, float? SortFloat = null, string? Tooltip = null, string Key = "")
{
	public static CLedgerCell Of(string text) => text.Length == 0 ? Blank : new(text);

	/// <summary>Nothing, nought and 0.0, which a page of a hundred columns holds ten thousands of: one cell each.</summary>
	private static readonly CLedgerCell Blank = new(""), Nought = new("0", SortInt: 0), NoFigure = new("0.0", SortFloat: 0f);

	public static CLedgerCell Int(long value) => value == 0 ? Nought : new(value.ToString(System.Globalization.CultureInfo.InvariantCulture), SortInt: value);

	/// <summary>A figure written to one place.</summary>
	public static CLedgerCell Float(float value) => value == 0f ? NoFigure : new(value.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), SortFloat: value);

	/// <summary>A share written as a whole percent.</summary>
	public static CLedgerCell Percent(float value) =>
		new(((int)(value * 100f)).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%", SortFloat: value);

	/// <summary>Below, equal to or above another, as the column's cells compare.</summary>
	public int CompareTo(CLedgerCell other)
	{
		if (SortInt is { } whole && other.SortInt is { } otherWhole)
		{
			return whole.CompareTo(otherWhole);
		}
		if (SortFloat is { } figure && other.SortFloat is { } otherFigure)
		{
			return figure.CompareTo(otherFigure);
		}
		return string.CompareOrdinal(Text, other.Text);
	}
}
