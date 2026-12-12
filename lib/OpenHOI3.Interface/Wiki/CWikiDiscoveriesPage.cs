using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Revolts;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The intelligence briefing (<c>wiki://discoveries</c>) and its box on the main page, under a rule on the Wiki's
/// intelligence that restricts the reader (<c>wiki.md</c>, section 10): what the last fortnight released to it - a month's
/// where the fortnight released nothing - grouped by how it was obtained. <i>Pages fetched through espionage</i>: the
/// countries whose pages the reader's spies now give to a later day, each with the span released and a comparison of its
/// page's two revisions, and the pages it may open for the first time. <i>Fetched via other means</i>: the records opened
/// whole - a war ended, a country annexed or surrendered to its side - each naming its cause. <i>Time passed by</i>: the
/// countries known to a later day by time alone. Each entry has the day it was collected (the first the reader's day
/// reached it, <see cref="CWikiAccess.Collected(string, int)"/>), and is windowed and ordered by that day, the latest
/// first; what diplomacy released - an alliance, a faction, a puppet, an overlord - is not intelligence and is not listed.
/// The main page's box names no source and leaves time's out. A country with no government (<see cref="CWikiRanking.Ranked"/>)
/// and the pages of it alone are in neither. Every figure is a count of the record's rows; nothing is estimated.
/// </summary>
public static class CWikiDiscoveriesPage
{
	/// <summary>The span looked back over, in days, and the longer one taken where it released nothing.</summary>
	public const int WindowDays = 14;

	public const int QuietWindowDays = 30;

	/// <summary>The most items the main page's box lists.</summary>
	private const int MainBoxMost = 6;

	/// <summary>The most pages the briefing lists as opened for the first time.</summary>
	private const int NewPagesMost = 200;

	/// <summary>A country whose pages the reader knows to a later day than the span's first: the two days, and what the record told of it between.</summary>
	private sealed record CRevisionMoved(string Tag, int OldDay, int NewDay, int Collected, EWikiIntelSource Source, int Rows, string Summary, CWikiAddress? Compare);

	/// <summary>A page the reader may open for the first time: its link, its kind's word, the hour its subject began, and when and how it was collected.</summary>
	private sealed record CNewPage(List<CWikiRun> Link, string Kind, long Hour, int Collected, EWikiIntelSource Source);

	/// <summary>A record opened whole: a war ended, or a country annexed or surrendered - its kind's word and cause, collected on its day.</summary>
	private sealed record COpened(long Hour, List<CWikiRun> Subject, string Kind, EWikiIntelSource Source)
	{
		public int Collected => (int)(Hour / CGameState.HoursPerDay);
	}

	public static CWikiAddress Address => CWikiAddress.Discoveries;

	public static string Title(CWikiWords w) => w.Text("WIKI_DISCOVERIES_TITLE", "Recent intelligence");

	public static CWikiPage Build(CWikiRecord r, CWikiAccess access)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(Address, Title(w)) { Kind = w.Text("WIKI_KIND_DISCOVERIES", "Intelligence") };
		if (access.FullAccess)
		{
			page.Lead.AddRange(Plain(w.Text("WIKI_DISCOVERIES_OPEN", "Every page of the Wiki is shown as it stands: nothing is held back by the rule on intelligence.")));
			return page;
		}
		(int days, List<CRevisionMoved> moved, List<CNewPage> fresh, List<COpened> opened) = Gather(r, access);
		// Grouped by how each was obtained: the spies' - a newer revision or a page new - the other means', and time's.
		List<CRevisionMoved> spied = moved.Where(m => m.Source != EWikiIntelSource.Time).ToList();
		List<CRevisionMoved> timed = moved.Where(m => m.Source == EWikiIntelSource.Time).ToList();
		page.Lead.AddRange(Plain(moved.Count + fresh.Count + opened.Count == 0
			? w.Text("WIKI_DISCOVERIES_LEAD_NONE", "Nothing new has been released to your intelligence in the last $DAYS$ days.",
				("DAYS", days.ToString(CultureInfo.InvariantCulture)))
			: w.Text("WIKI_DISCOVERIES_LEAD", "Released to your intelligence in the last $DAYS$ days: $E$ through espionage, $O$ by other means and $T$ by the time passed by.",
				("DAYS", days.ToString(CultureInfo.InvariantCulture)),
				("E", w.Counted(spied.Count + fresh.Count, "WIKI_N_ENTRIES", "entry", "entries", none: true)),
				("O", w.Counted(opened.Count, "WIKI_N_ENTRIES", "entry", "entries", none: true)),
				("T", w.Counted(timed.Count, "WIKI_N_ENTRIES", "entry", "entries", none: true)))));

		if (spied.Count + fresh.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_ESPIONAGE", "Pages fetched through espionage"));
			if (spied.Count > 0)
			{
				var table = new CWikiTable { Cap = 25 };
				table.Columns.AddRange(new[]
				{
					(w.Text("WIKI_COL_COUNTRY", "Country"), false),
					(w.Text("WIKI_COL_KNOWN_TO", "Known to"), false),
					(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
					(w.Text("WIKI_COL_RELEASED", "Released"), false),
					(w.Text("WIKI_COL_COMPARE", "Changes"), false),
				});
				foreach (CRevisionMoved m in spied)
				{
					table.Rows.Add((new List<List<CWikiRun>>
					{
						Country(r, m.Tag),
						Plain(w.Date(CDate.FromDayNumber(m.NewDay))),
						Plain(w.Date(CDate.FromDayNumber(m.Collected))),
						Plain(m.Summary),
						m.Compare is { } link ? new List<CWikiRun> { new(w.Text("WIKI_COMPARE_LINK", "Compare"), link) } : Plain("–"),
					}, false));
				}
				section.Blocks.Add(new CWikiBlock
				{
					Subheading = w.Text("WIKI_DISCOVERIES_REVISIONS", "Newer revisions"),
					Hint = w.Text("WIKI_DISCOVERIES_REVISIONS_NOTE", "Each country's pages - its own, and those of its units, commanders and battles - are shown as of the day your intelligence knows it to. \"Compare\" sets its page as it was known at the span's start beside its page now."),
					Table = table,
				});
			}
			if (fresh.Count > 0)
			{
				var table = new CWikiTable { Cap = 25 };
				table.Columns.AddRange(new[]
				{
					(w.Text("WIKI_COL_PAGE", "Page"), false),
					(w.Text("WIKI_COL_KIND", "Kind"), false),
					(w.Text("WIKI_COL_BEGAN", "Began"), false),
					(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
				});
				foreach (CNewPage n in fresh)
				{
					table.Rows.Add((new List<List<CWikiRun>>
					{
						n.Link, Plain(n.Kind), Plain(w.ShortDate(n.Hour)), Plain(w.Date(CDate.FromDayNumber(n.Collected))),
					}, false));
				}
				section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_DISCOVERIES_NEW_PAGES", "Pages to read for the first time"), Table = table });
			}
			page.Sections.Add(section);
		}

		if (opened.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_OTHER", "Fetched via other means"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_PAGE", "Page"), false),
				(w.Text("WIKI_COL_KIND", "Kind"), false),
				(w.Text("WIKI_COL_MEANS", "Means"), false),
				(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
			});
			foreach (COpened o in opened)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					o.Subject, Plain(o.Kind), Plain(CWiki.IntelSourceWord(w, o.Source)), Plain(w.Date(CDate.FromDayNumber(o.Collected))),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			section.Explain(w.Text("WIKI_DISCOVERIES_OTHER_NOTE", "Records opened whole: a war's when it ended, a country's when it was annexed or surrendered to your side. Their pages are shown as they stand."));
			page.Sections.Add(section);
		}

		if (timed.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_TIME", "Time passed by"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_KNOWN_TO", "Known to"), false),
				(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
			});
			foreach (CRevisionMoved m in timed)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Country(r, m.Tag), Plain(w.Date(CDate.FromDayNumber(m.NewDay))), Plain(w.Date(CDate.FromDayNumber(m.Collected))),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			section.Explain(w.Text("WIKI_DISCOVERIES_TIME_NOTE", "Countries known by time alone: what is a year old is known to every reader."));
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// The main page's box of the briefing, under a rule that restricts the reader: its first items, each the page's title as
	/// a link and the day it was collected - "Soviet Union – Collected: 22 April 1941", no source - and a link to the whole.
	/// </summary>
	public static CWikiSection? MainPageBox(CWikiRecord r, CWikiAccess access)
	{
		if (access.FullAccess)
		{
			return null;
		}
		CWikiWords w = r.Words;
		(int days, List<CRevisionMoved> moved, List<CNewPage> fresh, List<COpened> opened) = Gather(r, access);
		var section = new CWikiSection(w.Text("WIKI_MAIN_INTELLIGENCE", "Recent intelligence"));
		List<CWikiRun> Item(List<CWikiRun> title, int collected) =>
			Join(title, Plain(w.Text("WIKI_MAIN_INTEL_COLLECTED", " – Collected: $DATE$", ("DATE", w.Date(CDate.FromDayNumber(collected))))));
		// Every entry by the day it was collected, the latest first - the briefing's order; on one day what espionage
		// released - a newer revision, then a page new - then a record opened. What time alone released is not in the box.
		var entries = new List<(int Collected, int Rank, int Order, List<CWikiRun> Runs)>();
		for (int i = 0; i < moved.Count; i++)
		{
			CRevisionMoved m = moved[i];
			if (m.Source != EWikiIntelSource.Time)
			{
				entries.Add((m.Collected, 0, i, Item(Country(r, m.Tag), m.Collected)));
			}
		}
		for (int i = 0; i < fresh.Count; i++)
		{
			entries.Add((fresh[i].Collected, 1, i, Item(fresh[i].Link, fresh[i].Collected)));
		}
		for (int i = 0; i < opened.Count; i++)
		{
			entries.Add((opened[i].Collected, 2, i, Item(opened[i].Subject, opened[i].Collected)));
		}
		List<List<CWikiRun>> items = entries.OrderByDescending(e => e.Collected).ThenBy(e => e.Rank).ThenBy(e => e.Order)
			.Take(MainBoxMost).Select(e => e.Runs).ToList();
		if (items.Count > 0)
		{
			var list = new CWikiList();
			list.Items.AddRange(items);
			section.Blocks.Add(new CWikiBlock { List = list });
		}
		else
		{
			section.Text(Plain(w.Text("WIKI_DISCOVERIES_QUIET", "Nothing new through espionage or other means in the last $DAYS$ days.",
				("DAYS", days.ToString(CultureInfo.InvariantCulture)))));
		}
		section.Text(new List<CWikiRun> { new(w.Text("WIKI_MAIN_FULL_BRIEFING", "Full intelligence briefing…"), Address) });
		return section;
	}

	/// <summary>
	/// Whether a page about <paramref name="countries"/> is about a nation: one of them has a government
	/// (<see cref="CWikiRanking.Ranked"/>). A page of a country with none - its units, a war of its alone - is not listed.
	/// </summary>
	private static bool Governed(CWikiRecord r, IEnumerable<string> countries)
	{
		bool any = false;
		foreach (string tag in countries)
		{
			if (tag.Length > 0)
			{
				if (CWikiRanking.Ranked(r, tag))
				{
					return true;
				}
				any = true;
			}
		}
		return !any;
	}

	/// <summary>What the last fortnight released, else the last month's where the fortnight released nothing.</summary>
	private static (int Days, List<CRevisionMoved> Moved, List<CNewPage> Fresh, List<COpened> Opened) Gather(CWikiRecord r, CWikiAccess access)
	{
		foreach (int days in new[] { WindowDays, QuietWindowDays })
		{
			var moved = Moved(r, access, days);
			var fresh = Fresh(r, access, days);
			var opened = Opened(r, access, days);
			if (moved.Count + fresh.Count + opened.Count > 0 || days == QuietWindowDays)
			{
				return (days, moved, fresh, opened);
			}
		}
		throw new InvalidOperationException("unreachable");
	}

	/// <summary>The countries not live whose day the reader knows them to moved on in the span: the later first.</summary>
	private static List<CRevisionMoved> Moved(CWikiRecord r, CWikiAccess access, int days)
	{
		CWikiWords w = r.Words;
		int since = access.Today - days;
		var tables = new[] { "technology", "law", "minister", "event", "decision", "war_side" }
			.Select(name => (Table: r.Full(name), Name: name)).ToList();
		var moved = new List<CRevisionMoved>();
		foreach (CCountry country in r.State.Countries)
		{
			string tag = country.Tag.Value;
			if (CRebelFactions.IsRebels(country.Tag) || access.IsLive(tag)
				|| (CCountryLists.OwnedCount(r.State, country.Tag) <= 0 && !country.InExile)
				|| !CWikiRanking.Ranked(r, tag))
			{
				continue;
			}
			// Collected in the span, and not by diplomacy: an alliance ended keeps its day, but is no intelligence.
			int now = access.KnownDay(tag);
			(int collected, EWikiIntelSource source) = access.Collected(tag, now);
			if (collected <= since || source == EWikiIntelSource.Diplomacy)
			{
				continue;
			}
			int then = access.KnownDayAt(tag, since);
			int code = r.Record.Texts.Find(tag);
			long from = CWikiAsOf.Hour(then) + 1, to = CWikiAsOf.Hour(now) + 1;
			var parts = new List<string>();
			int rows = 0;
			foreach ((CPlaythroughTable table, string name) in tables)
			{
				int n = code == 0 ? 0 : table.Where(CWikiRecord.C(table, "country"), code, from, to).Count;
				rows += n;
				if (n > 0)
				{
					parts.Add(name switch
					{
						"technology" => w.Counted(n, "WIKI_N_TECHS", "technology", "technologies"),
						"law" => w.Counted(n, "WIKI_N_LAWS", "law", "laws"),
						"minister" => w.Counted(n, "WIKI_N_MINISTERS", "change of minister", "changes of minister"),
						"event" => w.Counted(n, "WIKI_N_EVENTS", "event", "events"),
						"decision" => w.Counted(n, "WIKI_N_DECISIONS", "decision", "decisions"),
						_ => w.Counted(n, "WIKI_N_WAR_ENTRIES", "war joined or left", "wars joined or left"),
					});
				}
			}
			string summary = w.Text("WIKI_DISCOVERIES_SPAN", "$FROM$ to $TO$", ("FROM", w.Date(CDate.FromDayNumber(then))), ("TO", w.Date(CDate.FromDayNumber(now))))
				+ (parts.Count > 0 ? ": " + string.Join(", ", parts) : "");
			CWikiAddress? compare = CWikiAsOf.Hour(then) >= r.Began
				? CWikiComparePage.Address(then, now, new CWikiAddress(EWikiKind.Country, tag)) : null;
			moved.Add(new CRevisionMoved(tag, then, now, collected, source, rows, summary, compare));
		}
		return moved.OrderByDescending(m => m.Collected).ThenBy(m => m.Source == EWikiIntelSource.Time)
			.ThenByDescending(m => m.NewDay).ThenByDescending(m => m.Rows).ThenBy(m => r.Country(m.Tag), StringComparer.InvariantCulture).ToList();
	}

	/// <summary>
	/// The pages not live the reader may open now and could not at the span's start: a war, a battle or a unit begun after
	/// the day the reader saw it at then and by the day it sees it at now - collected on the first day the page's day reached
	/// its beginning, by espionage alone. Time's are left out - time's country is in its own table, and every page of it begun
	/// by the day it is known to may be read - and so are diplomacy's; what opened a record whole made its pages live, so a
	/// page new is never the other means'. The latest collected first, at most <see cref="NewPagesMost"/>.
	/// </summary>
	private static List<CNewPage> Fresh(CWikiRecord r, CWikiAccess access, int days)
	{
		CWikiWords w = r.Words;
		int since = access.Today - days;
		var then = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		int Then(string tag) => then.TryGetValue(tag, out int day) ? day : then[tag] = access.KnownDayAt(tag, since);
		// The day a page about these countries was seen at at the span's start: the best-known's, the latest of theirs.
		int SeenThen(IEnumerable<string> countries) => countries.Where(c => c.Length > 0).Select(Then).DefaultIfEmpty(since).Max();
		// The earliest hour a subject newly opened may have begun: a year before the span, the longest lag.
		long earliest = Math.Max(r.Began, CWikiAsOf.Hour(since - CWikiAccess.PublicLagDays));
		var fresh = new List<CNewPage>();
		void Consider(CWikiAddress address, long began, IEnumerable<string> countries, List<CWikiRun> link, string kind)
		{
			int seen = access.SeenDay(address);
			if (seen > 0 && Governed(r, countries) && began <= CWikiAsOf.Hour(seen) && began > CWikiAsOf.Hour(SeenThen(countries))
				&& access.Collected(address, (int)(began / CGameState.HoursPerDay)) is { } collected
				&& collected.Day > since && collected.Source == EWikiIntelSource.Espionage)
			{
				fresh.Add(new CNewPage(link, kind, began, collected.Day, collected.Source));
			}
		}

		CPlaythroughTable wars = r.Full("war_started");
		int warCol = CWikiRecord.C(wars, "war");
		for (int row = wars.FirstAtOrAfter(earliest); row < wars.Count; row++)
		{
			int war = wars[row, warCol];
			Consider(new CWikiAddress(EWikiKind.War, war.ToString(CultureInfo.InvariantCulture)), wars.Hours[row], access.WarCountries(war),
				War(r, war), w.Text("WIKI_SEARCH_WAR", "War"));
		}
		foreach (int battle in r.AllBattles())
		{
			long began = r.EngagementsOf(battle).Min(n => r.Eng(n).Start);
			if (began >= earliest)
			{
				Consider(new CWikiAddress(EWikiKind.Battle, battle.ToString(CultureInfo.InvariantCulture)), began,
					r.CampCountries(battle, 1).Concat(r.CampCountries(battle, 2)), Battle(r, battle), w.Text("WIKI_SEARCH_BATTLE", "Battle"));
			}
		}
		CPlaythroughTable units = r.Full("unit_created");
		int unitCol = CWikiRecord.C(units, "unit"), ownerCol = CWikiRecord.C(units, "owner");
		for (int row = units.FirstAtOrAfter(earliest); row < units.Count; row++)
		{
			int unit = units[row, unitCol];
			Consider(new CWikiAddress(EWikiKind.Unit, unit.ToString(CultureInfo.InvariantCulture)), units.Hours[row], new[] { r.Text(units[row, ownerCol]) },
				Unit(r, unit), w.Text("WIKI_SEARCH_UNIT", "Unit"));
		}
		return fresh.OrderByDescending(n => n.Collected).ThenByDescending(n => n.Hour).Take(NewPagesMost).ToList();
	}

	/// <summary>
	/// The records opened whole in the span: a war ended, a country annexed, or one surrendered to the reader's side - each
	/// by what opened it (<see cref="CWikiAccess.OpenedBy"/>): an annexation's row where the annexation did, a surrender's to
	/// the reader's side where that did.
	/// </summary>
	private static List<COpened> Opened(CWikiRecord r, CWikiAccess access, int days)
	{
		CWikiWords w = r.Words;
		long since = Math.Max(0L, r.Now - (long)days * CGameState.HoursPerDay);
		var opened = new List<COpened>();
		CPlaythroughTable ended = r.Full("war_ended");
		int warCol = CWikiRecord.C(ended, "war");
		for (int row = ended.FirstAtOrAfter(since + 1); row < ended.Count; row++)
		{
			int war = ended[row, warCol];
			// A war of the reader's side, or an ally's, was open to it already: no intelligence.
			if (CWikiRecord.EndSeen(ended, row) && war >= 1 && war <= r.State.Wars.Count && !access.WarCountries(war).Any(access.IsAllied)
				&& Governed(r, access.WarCountries(war)))
			{
				opened.Add(new COpened(ended.Hours[row], War(r, war), w.Text("WIKI_SEARCH_WAR", "War"), EWikiIntelSource.WarEnded));
			}
		}
		var countries = new Dictionary<string, COpened>(StringComparer.OrdinalIgnoreCase);
		string country = w.Text("WIKI_SEARCH_COUNTRY", "Country");
		foreach ((string table, EWikiIntelSource cause) in new[]
		{
			("annexed", EWikiIntelSource.Annexation),
			("surrender", EWikiIntelSource.Surrender),
		})
		{
			CPlaythroughTable t = r.Full(table);
			int countryCol = CWikiRecord.C(t, "country");
			int toCol = cause == EWikiIntelSource.Surrender ? CWikiRecord.C(t, "to") : -1;
			for (int row = t.FirstAtOrAfter(since + 1); row < t.Count; row++)
			{
				string tag = r.Text(t[row, countryCol]);
				if (tag.Length > 0 && CWikiRanking.Ranked(r, tag) && !access.IsAllied(tag) && access.OpenedBy(tag) == cause
					&& (toCol < 0 || access.IsAllied(r.Text(t[row, toCol]))))
				{
					countries[tag] = new COpened(t.Hours[row], Country(r, tag), country, cause);
				}
			}
		}
		opened.AddRange(countries.Values);
		return opened.OrderByDescending(o => o.Hour).ToList();
	}
}
