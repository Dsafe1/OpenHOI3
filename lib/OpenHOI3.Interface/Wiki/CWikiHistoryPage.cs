using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A page's history (<c>docs/mechanics/wiki.md</c>, section 9), <c>wiki://history/country/GER</c>: the months in which the
/// record told something of the page's subject - its rows that name it, the monthly counts aside, which every month has -
/// the latest first, each a link to the page as it read at the month's end, and to what changed in it since the month
/// listed before and up to today, as an encyclopedia's revision history lists "prev" and "cur".
/// </summary>
public static class CWikiHistoryPage
{
	public static CWikiAddress Address(CWikiAddress page) => new(EWikiKind.History, page.Present.ToString()[CWikiAddress.Scheme.Length..]);

	/// <summary>The page a history's address is of; null where it names none, or one the record keeps no past of.</summary>
	public static CWikiAddress? Subject(string id) => CWikiAddress.Parse(id) is { } page && CWikiAsOf.Kept(page.Kind) && page.Kind != EWikiKind.Redirect ? page.Present : null;

	/// <summary>Whether a page has a history to list: one of a kind kept for past days.</summary>
	public static bool Has(CWikiAddress page) => CWikiAsOf.Kept(page.Kind) && page.Kind != EWikiKind.Redirect;

	public static CWikiPage? Build(CWikiRecord r, string id, Func<CWikiAddress, string?> title, CWikiAccess? access = null)
	{
		if (Subject(id) is not { } subject || (access is { FullAccess: false } && !access.IsAddressVisible(subject)) || title(subject) is not { } name)
		{
			return null;
		}
		CWikiWords w = r.Words;
		var page = new CWikiPage(new CWikiAddress(EWikiKind.History, id), w.Text("WIKI_HISTORY_TITLE", "$NAME$: Revision history", ("NAME", name)))
		{
			Kind = w.Text("WIKI_KIND_HISTORY", "Page history"),		};
		int today = r.Today.DayNumber;
		int capDay = CapDay(r, subject, access, today);
		SortedDictionary<int, int> months = capDay <= 0 ? new SortedDictionary<int, int>() : Months(r, subject, access);
		var back = new List<CWikiRun> { new(name, subject) };
		if (months.Count == 0)
		{
			page.Lead.AddRange(w.Runs("WIKI_HISTORY_NONE", "The record has told nothing of $PAGE$ in any month: its page has read the same since the record began.", ("PAGE", back)));
			return page;
		}
		page.Lead.AddRange(w.Runs("WIKI_HISTORY_LEAD", "The months in which the record told something of $PAGE$, the latest first: $N$. Each opens the page as it read at the month's end; \"prev\" shows what changed in it since the month listed before, and \"cur\" what has changed since then.",
			("PAGE", back), ("N", Plain(w.Counted(months.Count, "WIKI_N_MONTHS", "month", "months")))));
		var table = new CWikiTable { Fit = true, Cap = 25 };
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_MONTH", "Month"), false), (w.Text("WIKI_COL_ENTRIES", "Entries"), true), (w.Text("WIKI_COL_COMPARE", "Compare"), false) });
		var list = months.Keys.ToList();
		for (int i = list.Count - 1; i >= 0; i--)
		{
			int end = Math.Min(EndOf(list[i]), capDay);
			var at = subject with { AsOfDay = end >= today ? 0 : end };
			var compare = new List<CWikiRun>();
			if (i > 0)
			{
				int prevEnd = Math.Min(EndOf(list[i - 1]), capDay);
				if (prevEnd < end)
				{
					compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_PREV", "prev"), CWikiComparePage.Address(prevEnd, end, subject)));
				}
			}
			if (end < capDay)
			{
				if (compare.Count > 0)
				{
					compare.Add(CWikiRun.Plain(" · "));
				}
				compare.Add(new CWikiRun(w.Text("WIKI_HISTORY_CUR", "cur"), CWikiComparePage.Address(end, capDay, subject)));
			}
			long first = CWikiRecord.MonthStart(list[i]);
			table.Rows.Add((new List<List<CWikiRun>>
			{
				new() { new CWikiRun(CWikiWords.MonthYear(w, first), at) },
				Plain(CWikiWords.Figure(months[list[i]])), compare,
			}, false));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_REVISIONS", "Revisions"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		section.Explain(w.Text("WIKI_HISTORY_NOTE", "Entries: the record's rows naming the page's subject that month, those written at every month's turn - the monthly counts and losses - left out. A month's page is as it read on its last day, the current month's as it stands."));
		page.Sections.Add(section);
		return page;
	}

	/// <summary>The country tag owning <paramref name="subject"/> when its history is subject to a country intelligence horizon, else empty.</summary>
	internal static string OwnerTag(CWikiRecord r, CWikiAddress subject, CWikiAccess access)
	{
		int.TryParse(subject.Id, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out int id);
		return subject.Kind switch
		{
			EWikiKind.Country or EWikiKind.Leaders or EWikiKind.Memorial => subject.Id.Trim().ToUpperInvariant(),
			EWikiKind.Oob => CWikiQuery.Split(subject.Id).Id.Trim().ToUpperInvariant(),
			EWikiKind.Paper => (subject.Id.IndexOf('/') is int slash and >= 0 ? subject.Id[..slash] : subject.Id).Trim().ToUpperInvariant(),
			EWikiKind.Unit when id > 0 => access.UnitOwner(id),
			EWikiKind.Ship when id > 0 => access.ShipOwner(id),
			EWikiKind.Leader when id > 0 => CWikiAsOf.LeaderCountry(r, id),
			_ => "",
		};
	}

	private static int CapDay(CWikiRecord r, CWikiAddress subject, CWikiAccess? access, int today)
	{
		if (access is null || access.FullAccess)
		{
			return today;
		}
		string owner = OwnerTag(r, subject, access);
		return owner.Length > 0 && !access.HasFullCountryAccess(owner) ? access.KnownUpToDay(owner) : today;
	}

	/// <summary>The months the record told something of a page's subject in, counted from year 0 (year × 12 + month - 1), and its rows in each.</summary>
	private static SortedDictionary<int, int> Months(CWikiRecord r, CWikiAddress subject, CWikiAccess? access = null)
	{
		var months = new SortedDictionary<int, int>();
		foreach (long hour in Hours(r, subject, access))
		{
			CDate date = CWikiRecord.DateOf(hour);
			int month = date.Year * 12 + date.Month - 1;
			months[month] = months.GetValueOrDefault(month) + 1;
		}
		return months;
	}

	/// <summary>
	/// The days of a page's revisions, the earliest first, as its history lists them: the last day of each month the record
	/// told something of its subject in, the current month's today. Read from the record as it stands.
	/// </summary>
	public static List<int> Revisions(CWikiRecord r, CWikiAddress subject, CWikiAccess? access = null)
	{
		int today = r.Today.DayNumber;
		int capDay = CapDay(r, subject.Present, access, today);
		if (capDay <= 0)
		{
			return new List<int>();
		}
		return Months(r, subject.Present, access).Keys.Select(month => Math.Min(EndOf(month), capDay)).Distinct().ToList();
	}

	/// <summary>
	/// A table written at every month's turn whatever happened: the monthly counts (<c>_month</c>), a month's losses and the
	/// fronts' provinces. Its rows tell nothing of a month a page changed in.
	/// </summary>
	public static bool Monthly(CPlaythroughTable table) =>
		table.Name.EndsWith("_month", StringComparison.Ordinal) || table.Name is "losses" or "front_province";

	/// <summary>The last day of a month counted from year 0 (year × 12 + month - 1).</summary>
	private static int EndOf(int month) => new CDate((month + 1) / 12, (month + 1) % 12 + 1, 1).DayNumber - 1;

	/// <summary>
	/// The hours of the rows naming a page's subject: a country's in every column of a country, a unit's, a commander's, a
	/// war's, a battle's engagements', a campaign's battles' or a list of battles' engagements', a province's, an
	/// encirclement's or a ship's; a memorial wall's losses; a year's or a day's every row in
	/// it; the main page's every row.
	/// The monthly counts are left out (<see cref="Monthly"/>).
	/// </summary>
	public static IEnumerable<long> Hours(CWikiRecord r, CWikiAddress subject, CWikiAccess? access = null) => Rows(r, subject, access).Select(x => x.Hour);

	/// <summary>
	/// The rows <see cref="Hours"/> counts, each once: its table (a wall's: none) and its place in it - a story's those of
	/// the pages it is about, a row naming two of them counted once.
	/// </summary>
	private static IEnumerable<(object? Table, int Row, long Hour)> Rows(CWikiRecord r, CWikiAddress subject, CWikiAccess? access = null)
	{
		bool restricted = access is { FullAccess: false };
		long capHour = long.MaxValue;
		if (restricted)
		{
			if (!access!.IsAddressVisible(subject))
			{
				yield break;
			}
			string owner = OwnerTag(r, subject, access);
			if (owner.Length > 0 && !access.HasFullCountryAccess(owner))
			{
				capHour = access.KnownUpToHour(owner);
				if (capHour < 0)
				{
					yield break;
				}
			}
		}
		int.TryParse(subject.Id, out int id);
		var values = new HashSet<int>();
		string[] columns;
		bool text = false;
		switch (subject.Kind)
		{
			case EWikiKind.Country:
				values.Add(r.Record.Texts.Find(subject.Id.ToUpperInvariant()));
				columns = Array.Empty<string>();
				text = true;
				break;
			case EWikiKind.Unit:
				values.Add(id);
				columns = new[] { "unit", "carrier" };
				break;
			case EWikiKind.Leader:
				values.Add(id);
				columns = new[] { "leader", "attacker_leader", "defender_leader", "unit_leader.from", "unit_leader.to" };
				break;
			case EWikiKind.War:
				values.Add(id);
				columns = new[] { "war" };
				break;
			case EWikiKind.Battle when r.IsEngagement(id):
				if (restricted && !access!.IsBattleVisible(id))
				{
					yield break;
				}
				values.UnionWith(r.EngagementsOf(r.BattleOf(id)));
				columns = new[] { "battle" };
				break;
			case EWikiKind.Campaign when r.CampaignAt(id) is { } campaign:
				values.UnionWith((restricted ? campaign.AllBattles.Where(access!.IsBattleVisible) : campaign.AllBattles).SelectMany(r.EngagementsOf));
				columns = new[] { "battle" };
				break;
			case EWikiKind.Province:
				values.Add(id);
				columns = new[] { "province" };
				break;
			case EWikiKind.Pocket:
				values.Add(id);
				columns = new[] { "pocket" };
				break;
			case EWikiKind.Ship:
				values.Add(id);
				columns = new[] { "brigade", "ship" };
				break;
			// A list of a war's battles: its battles' engagements, as a battle's page; a campaign's, as the campaign's.
			case EWikiKind.Battles when subject.Id.StartsWith("war-", StringComparison.Ordinal) && int.TryParse(subject.Id[4..], out int war):
			{
				var warBattles = r.EngagementsOfWar(war).Select(r.BattleOf).Distinct();
				values.UnionWith((restricted ? warBattles.Where(access!.IsBattleVisible) : warBattles).SelectMany(r.EngagementsOf));
				columns = new[] { "battle" };
				break;
			}
			case EWikiKind.Battles when subject.Id.StartsWith("campaign-", StringComparison.Ordinal) && int.TryParse(subject.Id[9..], out int c)
				&& r.CampaignAt(c) is { } listed:
				values.UnionWith((restricted ? listed.AllBattles.Where(access!.IsBattleVisible) : listed.AllBattles).SelectMany(r.EngagementsOf));
				columns = new[] { "battle" };
				break;
			// A story: the rows of the pages it is about.
			case EWikiKind.Story:
				if (r.Stories.Story(subject.Id) is { } story && (!restricted || access!.IsStoryVisible(story)))
				{
					foreach (var row in story.Subjects.Where(s => s.Kind != EWikiKind.Story).Distinct().SelectMany(s => Rows(r, s, access)).DistinctBy(x => (x.Table, x.Row)))
					{
						yield return row;
					}
				}
				yield break;
			// A war's memorial wall: the losses it lists, as they went.
			case EWikiKind.Wall:
			{
				var losses = r.Fallen.OfWar(id);
				bool warEnded = !restricted || access!.IsWarEnded(id);
				for (int i = 0; i < losses.Count; i++)
				{
					CWikiLoss loss = losses[i];
					if (warEnded || CWikiMemorialPage.IsLossVisible(access!, loss))
					{
						yield return (null, i, loss.Hour);
					}
				}
				yield break;
			}
			// The main page: every row. A year's and a day's: the rows of that year or day.
			case EWikiKind.Main or EWikiKind.Year or EWikiKind.Day:
			{
				(long from, long to) = subject.Kind switch
				{
					EWikiKind.Year when int.TryParse(subject.Id, out int year) && year is >= 1 and < 9999 => (CWikiCareer.YearStart(year), CWikiCareer.YearStart(year + 1)),
					EWikiKind.Day when CWikiDayPage.DayOf(subject.Id) is int day => ((long)day * CGameState.HoursPerDay, (long)(day + 1) * CGameState.HoursPerDay),
					EWikiKind.Main => (long.MinValue, long.MaxValue),
					_ => (0L, 0L),
				};
				foreach (CPlaythroughTable table in r.Record.Tables.Where(t => !Monthly(t)))
				{
					for (int row = table.FirstAtOrAfter(from); row < table.Count && table.Hours[row] < to; row++)
					{
						yield return (table, row, table.Hours[row]);
					}
				}
				yield break;
			}
			default:
				yield break;
		}
		values.Remove(0);
		if (values.Count == 0)
		{
			yield break;
		}
		foreach (CPlaythroughTable table in r.Record.Tables.Where(t => !Monthly(t)))
		{
			var rows = new HashSet<int>();
			for (int column = 0; column < table.Columns.Length; column++)
			{
				string name = table.Columns[column];
				bool takes = text ? table.IsText[column] && table.IsIndexed[column]
					: !table.IsText[column] && (columns.Contains(name) || columns.Contains(table.Name + "." + name));
				if (!takes || (!text && name is "from" or "to" && !columns.Contains(table.Name + "." + name)))
				{
					continue;
				}
				foreach (int value in values)
				{
					rows.UnionWith(table.Where(column, value));
				}
			}
			int battleCol = restricted && subject.Kind == EWikiKind.War ? Array.IndexOf(table.Columns, "battle") : -1;
			foreach (int row in rows)
			{
				if (table.Hours[row] > capHour)
				{
					continue;
				}
				if (battleCol >= 0 && table[row, battleCol] is int b and > 0 && !access!.IsBattleVisible(b))
				{
					continue;
				}
				yield return (table, row, table.Hours[row]);
			}
		}
	}
}
