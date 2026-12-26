using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Ui.Tables;

/// <summary>
/// Where a table's columns stand across a width, worked out from what they hold (<c>docs/mechanics/uilanguage.md</c>, section
/// 10.2). Figures are as wide as they need; the columns of words share the rest by what they need, none under its least - the
/// first, the names, wider than the others. Where that does not fit at the table's size of type it is set in its smaller one,
/// and where not even that does, the figures give way towards their heads - or, in a table that is moved across, nothing gives way
/// and the columns run past the width. What is spare goes to the words evenly, or to every column where there are none, as far as
/// each may be widened, and then to the figures; what still runs over is narrowed in measure, so that nothing spills past the edge.
/// </summary>
public static class CUiTableColumns
{
	public static CUiTableLaid Lay(IReadOnlyList<CUiTableWants> columns, CUiTableRoom room)
	{
		int count = columns.Count;
		CUiTableWants[] wants = columns.Select((want, i) => room.After > 0 && FollowedByWords(columns, i)
			? want with { Wide = want.Wide + room.After, Dense = want.Dense + room.After, Head = want.Head + room.After } : want).ToArray();
		int names = Array.FindIndex(wants, want => !want.Figures);
		var least = new double[count];
		for (int i = 0; i < count; i++)
		{
			if (!wants[i].Figures)
			{
				least[i] = Math.Min(Math.Max(wants[i].Wide, wants[i].Head), i == names ? room.LeastNames : room.LeastWords);
			}
		}
		double words = least.Sum();
		double Figures(Func<CUiTableWants, double> of) => wants.Where(want => want.Figures).Sum(want => Math.Max(of(want), want.Head));
		bool dense = Figures(want => want.Wide) + words > room.Width;
		double Need(int i) => Math.Max(dense ? wants[i].Dense : wants[i].Wide, wants[i].Head);
		double figures = Figures(want => dense ? want.Dense : want.Wide);
		double share = !room.Across && figures + words > room.Width && figures > 0 ? Math.Max(0, room.Width - words) / figures : 1;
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
		// The words by what they need; one that would come under its least has that, and the others share what is left of the room.
		double left = Math.Max(words, room.Width - widths.Sum());
		List<int> sharing = Enumerable.Range(0, count).Where(i => !wants[i].Figures).ToList();
		while (wordsNeed > left && sharing.Find(i => left * Need(i) / Math.Max(wordsNeed, 1) < least[i] - 1e-9, -1) is var held and >= 0)
		{
			widths[held] = least[held];
			left -= least[held];
			wordsNeed -= Need(held);
			sharing.Remove(held);
		}
		foreach (int i in sharing)
		{
			widths[i] = wordsNeed > left ? left * Need(i) / Math.Max(wordsNeed, 1) : Need(i);
		}
		// What is spare: to the words, or to every column where there are none; then to the figures.
		bool any = names >= 0;
		Widen(widths, room.Width, i => !any || !wants[i].Figures, i => i == names ? room.MostNames : room.MostWords);
		if (any)
		{
			Widen(widths, room.Width, i => wants[i].Figures, _ => room.MostFigures);
		}
		double used = widths.Sum(), fit = room.Across || used <= room.Width || used <= 0 ? 1 : room.Width / used;
		var spans = new (double, double)[count];
		double x = 0, between = room.Between && count > 1 ? Math.Max(0, room.Width - used) / (count - 1) : 0;
		for (int i = 0; i < count; i++)
		{
			double to = x + widths[i] * fit;
			spans[i] = (x, to);
			x = to + between;
		}
		return new CUiTableLaid(spans, dense);
	}

	/// <summary>Whether a column holds figures and the next words.</summary>
	public static bool FollowedByWords(IReadOnlyList<CUiTableWants> columns, int column) =>
		columns[column].Figures && column + 1 < columns.Count && !columns[column + 1].Figures;

	private static int Find(this List<int> among, Func<int, bool> which, int none)
	{
		foreach (int i in among)
		{
			if (which(i))
			{
				return i;
			}
		}
		return none;
	}

	/// <summary>The room to spare shared evenly among some of the columns, none past its most.</summary>
	private static void Widen(double[] widths, double room, Func<int, bool> which, Func<int, double> most)
	{
		List<int> open = Enumerable.Range(0, widths.Length).Where(i => which(i) && widths[i] < most(i)).ToList();
		double spare = room - widths.Sum();
		while (spare > 1e-6 && open.Count > 0)
		{
			double each = spare / open.Count, given = 0;
			foreach (int i in open)
			{
				double more = Math.Min(each, most(i) - widths[i]);
				widths[i] += more;
				given += more;
			}
			spare -= given;
			if (open.RemoveAll(i => widths[i] >= most(i) - 1e-9) == 0)
			{
				return;
			}
		}
	}
}
