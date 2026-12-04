using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's losses by cause as Florence Nightingale drew the army's deaths in the Crimea (<c>wiki.md</c>, section 4,
/// *Country*): a rose a year, a wedge a month, each cause a band of it - in battle red, to attrition blue as her deaths from
/// disease, the rest their own quiet colours. The men are its divisions', as the table above it counts them: the record's
/// rows of a month (each written as the month closes) summed by cause, a point of strength a hundred men, each month's
/// figure rounded down once.
/// </summary>
public static class CWikiLossRose
{
	/// <summary>Each cause's colour, after Nightingale's: wounds red, disease blue, the rest greys and earths.</summary>
	private static readonly Dictionary<ELossCause, int> Colours = new()
	{
		[ELossCause.Combat] = 0xC8665A, [ELossCause.Attrition] = 0x7FA7CF, [ELossCause.Bombing] = 0xB59A5B, [ELossCause.Transport] = 0x5E8C7E,
		[ELossCause.Shattered] = 0x8E7CA8, [ELossCause.Rotation] = 0x9A9A9A, [ELossCause.Nuke] = 0x4A4A4A,
	};

	/// <summary>The rose under the table of losses by cause, where the country lost men in two months or more.</summary>
	public static void Add(CWikiRecord r, CWikiSection section, string tag)
	{
		CWikiWords w = r.Words;
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return;
		}
		CPlaythroughTable losses = r.T("losses");
		var byMonth = new SortedDictionary<int, Dictionary<ELossCause, long>>();
		foreach (int row in losses.Where(CWikiRecord.C(losses, "owner"), code))
		{
			if (!r.IsDivision(losses[row, CWikiRecord.C(losses, "unit")]))
			{
				continue;
			}
			CDate month = CWikiRecord.DateOf(losses.Hours[row] - 1);
			int day = new CDate(month.Year, month.Month, 1).DayNumber;
			var causes = byMonth.TryGetValue(day, out var c) ? c : byMonth[day] = new Dictionary<ELossCause, long>();
			var cause = (ELossCause)losses[row, CWikiRecord.C(losses, "cause")];
			causes[cause] = causes.GetValueOrDefault(cause) + losses[row, CWikiRecord.C(losses, "strength")];
		}
		var shown = byMonth.Where(p => p.Value.Values.Sum(CWikiRecord.Men) > 0).ToList();
		if (shown.Count < 2)
		{
			return;
		}
		// The causes in the order of their totals, the largest nearest the middle.
		var order = shown.SelectMany(p => p.Value).GroupBy(p => p.Key).Select(g => (Cause: g.Key, Men: g.Sum(p => CWikiRecord.Men(p.Value))))
			.Where(x => x.Men > 0).OrderByDescending(x => x.Men).ThenBy(x => x.Cause).Select(x => x.Cause).ToList();
		var chart = new CWikiChart { Style = EWikiChartStyle.Rose, Unit = w.Text("WIKI_CHART_MEN_WORD", "men") };
		for (int i = 0; i < order.Count; i++)
		{
			chart.Lines.Add((CWikiWords.Capital(r.CausePhrase(order[i])), i));
			chart.LineRgb[i] = Colours.GetValueOrDefault(order[i], 0x777777);
		}
		foreach ((int day, var causes) in shown)
		{
			chart.Points.Add((day, order.Select(cause => CWikiRecord.Men(causes.GetValueOrDefault(cause))).ToArray()));
		}
		section.Blocks.Add(new CWikiBlock { Chart = chart, Note = w.Text("WIKI_NOTE_ROSE",
			"After Nightingale: a rose a year, a wedge a month from January at the top, clockwise. A wedge's area is the men its divisions lost that month, each cause a band of it; the radius is the square root, so a month twice as costly is not twice as long. A month's men are its strength lost, a point a hundred men, rounded down once.") });
	}
}
