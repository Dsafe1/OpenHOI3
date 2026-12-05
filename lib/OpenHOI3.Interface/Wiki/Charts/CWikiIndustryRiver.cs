using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// The world's industry as a river of nations (<c>wiki.md</c>, section 4, *Countries*): a streamgraph of every country's
/// industrial capacity on the first of each month, the largest in the middle, each in its colour on the political map, so
/// that a country annexed thins to nothing as its conqueror swells. The forty with the most at their peak are streams
/// of their own; the rest run together in grey. Every figure on hover is the record's month row (<c>country_month</c>).
/// </summary>
public static class CWikiIndustryRiver
{
	/// <summary>The countries drawn as streams of their own.</summary>
	public const int Streams = 40;

	/// <summary>The rest of the world's colour: the page's grey.</summary>
	private const int Others = 0xB8BCC2;

	public static void Add(CWikiRecord r, CWikiPage page)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable months = r.T("country_month");
		var byMonth = new SortedDictionary<long, Dictionary<string, long>>();
		for (int row = 0; row < months.Count; row++)
		{
			long ic = months[row, CWikiRecord.C(months, "ic")];
			if (ic <= 0)
			{
				continue;
			}
			var at = byMonth.TryGetValue(months.Hours[row], out var m) ? m : byMonth[months.Hours[row]] = new Dictionary<string, long>();
			string tag = r.Text(months[row, CWikiRecord.C(months, "country")]);
			at[tag] = at.GetValueOrDefault(tag) + ic;
		}
		var section = River(r, byMonth, "IC", w.Text("WIKI_STAT_RIVER", "Industry of the world"),
			w.Text("WIKI_NOTE_RIVER", "On the first of each month, each country's industrial capacity, stacked about a middle line and smoothed between the months. The forty with the most at their peak are streams of their own, in their map colours; the others run together in grey."),
			w.Text("WIKI_NOTE_RIVER_ALL", "On the first of each month, each country's industrial capacity, stacked about a middle line and smoothed between the months, in their map colours."));
		if (section is not null)
		{
			page.Statistics.Add(section);
		}
	}

	/// <summary>
	/// A river of nations of a figure each country has on the first of each month, by the hour of the month's rows and the
	/// country's tag: its section, the hint saying what is counted - <paramref name="some"/> where the rest of the world runs
	/// together in grey, <paramref name="all"/> where every country is a stream - or null for fewer than three months.
	/// </summary>
	internal static CWikiSection? River(CWikiRecord r, SortedDictionary<long, Dictionary<string, long>> byMonth, string unit, string title, string some, string all)
	{
		CWikiWords w = r.Words;
		if (byMonth.Count < 3)
		{
			return null;
		}
		var peaks = byMonth.Values.SelectMany(m => m).GroupBy(p => p.Key).Select(g => (Tag: g.Key, Most: g.Max(p => p.Value)))
			.OrderByDescending(x => x.Most).ThenBy(x => x.Tag, StringComparer.Ordinal).ToList();
		var streams = peaks.Take(Streams).Select(x => x.Tag).ToList();
		bool rest = peaks.Count > Streams;
		var chart = new CWikiChart { Style = EWikiChartStyle.Stream, Unit = unit };
		for (int i = 0; i < streams.Count; i++)
		{
			chart.Lines.Add((r.Country(streams[i]), i));
			if (r.State.Country(new CCountryTag(streams[i])) is { } country)
			{
				chart.LineRgb[i] = Byte(country.Color.R) << 16 | Byte(country.Color.G) << 8 | Byte(country.Color.B);
			}
		}
		if (rest)
		{
			chart.Lines.Add((w.Text("WIKI_RIVER_OTHERS", "Other countries"), streams.Count));
			chart.LineRgb[streams.Count] = Others;
		}
		foreach ((long hour, var figures) in byMonth)
		{
			var values = streams.Select(t => figures.GetValueOrDefault(t)).ToList();
			if (rest)
			{
				values.Add(figures.Where(p => !streams.Contains(p.Key)).Sum(p => p.Value));
			}
			chart.Points.Add(((int)(hour / CGameState.HoursPerDay), values.ToArray()));
		}
		var section = new CWikiSection(title);
		section.Blocks.Add(new CWikiBlock { Chart = chart, Hint = rest ? some : all });
		return section;
	}

	private static int Byte(float channel) => (int)Math.Round(Math.Clamp(channel, 0f, 1f) * 255);
}
