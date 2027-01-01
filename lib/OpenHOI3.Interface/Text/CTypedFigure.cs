using System;
using System.Globalization;

namespace OpenHOI3.Interface.Text;

/// <summary>
/// What a whole figure typed into a declared window's <c>field</c> comes to as it is taken over
/// (<c>docs/mechanics/uilanguage.md</c>, section 10.2).
/// </summary>
public static class CTypedFigure
{
	/// <summary>
	/// The figure taken over: what was typed, brought to the nearest the field may hold, with no noughts before it. Null where
	/// nothing is: the box left empty, or what stood in it typed again or never touched - a page that holds 37.6 and shows 38
	/// keeps its 37.6.
	/// </summary>
	public static string? Taken(string typed, string stood, double? least, double? most)
	{
		if (typed == stood || !decimal.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out decimal figure))
		{
			return null;
		}
		if (most is { } top)
		{
			figure = Math.Min(figure, (decimal)Math.Floor(top));
		}
		if (least is { } foot)
		{
			figure = Math.Max(figure, (decimal)Math.Ceiling(foot));
		}
		string taken = figure.ToString("0", CultureInfo.InvariantCulture);
		return taken == stood ? null : taken;
	}
}
