using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>
/// Where a table's columns stand across a width, worked out from what they hold (<c>docs/mechanics/uilanguage.md</c>, section
/// 10.2). Figures are as wide as they need; the columns of words share the rest by what they need, none under its least - the
/// first, the names, wider than the others. Where that does not fit at the table's size of type it is set in its smaller one,
/// and where not even that does, the figures give way towards their heads. What is spare goes to the words evenly, or to every
/// column where there are none; what still runs over is narrowed in measure, so that nothing spills past the edge.
/// </summary>
public static class CUiTableColumns
{
	/// <param name="leastNames">The least the first column of words is kept to, where it wants as much.</param>
	/// <param name="leastWords">The least any other is.</param>
	/// <returns>Each column's left and right, and whether the smaller type is used.</returns>
	public static (IReadOnlyList<(double Left, double Right)> Spans, bool Dense) Lay(IReadOnlyList<CUiTableWants> wants, double room,
		double leastNames, double leastWords)
	{
		int count = wants.Count;
		var least = new double[count];
		bool first = true;
		for (int i = 0; i < count; i++)
		{
			if (!wants[i].Figures)
			{
				least[i] = Math.Min(Math.Max(wants[i].Wide, wants[i].Head), first ? leastNames : leastWords);
				first = false;
			}
		}
		double words = least.Sum();
		double Figures(Func<CUiTableWants, double> of) => wants.Where(want => want.Figures).Sum(want => Math.Max(of(want), want.Head));
		bool dense = Figures(want => want.Wide) + words > room;
		double Need(int i) => Math.Max(dense ? wants[i].Dense : wants[i].Wide, wants[i].Head);
		double figures = Figures(want => dense ? want.Dense : want.Wide);
		double share = figures + words > room && figures > 0 ? Math.Max(0, room - words) / figures : 1;
		var widths = new double[count];
		double wordsNeed = 0;
		for (int i = 0; i < count; i++)
		{
			if (wants[i].Figures)
			{
				widths[i] = share < 1 ? Math.Max(wants[i].Head, Need(i) * share) : Need(i);
			}
			else
			{
				wordsNeed += Need(i);
			}
		}
		double left = Math.Max(words, room - widths.Sum());
		for (int i = 0; i < count; i++)
		{
			if (!wants[i].Figures)
			{
				widths[i] = wordsNeed > left ? Math.Max(least[i], left * Need(i) / Math.Max(wordsNeed, 1)) : Need(i);
			}
		}
		int sharing = wants.Count(want => !want.Figures);
		double used = widths.Sum(), spare = Math.Max(0, room - used), fit = used <= room || used <= 0 ? 1 : room / used;
		var spans = new (double, double)[count];
		double x = 0;
		for (int i = 0; i < count; i++)
		{
			double extra = sharing == 0 ? spare / count : wants[i].Figures ? 0 : spare / sharing;
			double to = x + (widths[i] + extra) * fit;
			spans[i] = (x, to);
			x = to;
		}
		return (spans, dense);
	}
}
