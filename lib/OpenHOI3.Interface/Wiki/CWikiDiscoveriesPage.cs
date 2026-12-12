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
/// where the fortnight released nothing. The countries whose pages the reader now knows to a later day, each with the
/// span released and a comparison of its page's two revisions; the pages it may open for the first time, their subject
/// now held by the day it sees them at; and the records opened whole - a war ended, a country annexed or surrendered to
/// its side. Each entry names its source - espionage, time, the records opened - and the day it was collected (the first
/// the reader's day reached it, <see cref="CWikiAccess.Collected(string, int)"/>), and is windowed and ordered by that day,
/// the latest first; what diplomacy released - an alliance, a faction, a puppet, an overlord - is not intelligence and is
/// not listed. Every figure is a count of the record's rows; nothing is estimated.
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

	/// <summary>A record opened whole: a war ended, or a country annexed or surrendered - collected on its day.</summary>
	private sealed record COpened(long Hour, List<CWikiRun> Subject, string Reason)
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
		page.Lead.AddRange(Plain(moved.Count + fresh.Count + opened.Count == 0
			? w.Text("WIKI_DISCOVERIES_LEAD_NONE", "Nothing new has been released to your intelligence in the last $DAYS$ days.",
				("DAYS", days.ToString(CultureInfo.InvariantCulture)))
			: w.Text("WIKI_DISCOVERIES_LEAD", "Released to your intelligence in the last $DAYS$ days: $M$, $N$ and $O$.",
				("DAYS", days.ToString(CultureInfo.InvariantCulture)),
				("M", w.Counted(moved.Count, "WIKI_N_NEWER_REVISIONS", "country known to a later day", "countries known to a later day", none: true)),
				("N", w.Counted(fresh.Count, "WIKI_N_NEW_PAGES", "page to read for the first time", "pages to read for the first time", none: true)),
				("O", w.Counted(opened.Count, "WIKI_N_OPENED", "record opened whole", "records opened whole", none: true)))));

		if (moved.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_REVISIONS", "Newer revisions"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_COUNTRY", "Country"), false),
				(w.Text("WIKI_COL_KNOWN_TO", "Known to"), false),
				(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
				(w.Text("WIKI_COL_SOURCE", "Source"), false),
				(w.Text("WIKI_COL_RELEASED", "Released"), false),
				(w.Text("WIKI_COL_COMPARE", "Changes"), false),
			});
			foreach (CRevisionMoved m in moved)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Country(r, m.Tag),
					Plain(w.Date(CDate.FromDayNumber(m.NewDay))),
					Plain(w.Date(CDate.FromDayNumber(m.Collected))),
					Plain(CWiki.IntelSourceWord(w, m.Source)),
					Plain(m.Summary),
					m.Compare is { } link ? new List<CWikiRun> { new(w.Text("WIKI_COMPARE_LINK", "Compare"), link) } : Plain("–"),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			section.Explain(w.Text("WIKI_DISCOVERIES_REVISIONS_NOTE", "Each country's pages - its own, and those of its units, commanders and battles - are shown as of the day your intelligence knows it to. \"Compare\" sets its page as it was known at the span's start beside its page now."));
			page.Sections.Add(section);
		}

		if (fresh.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_NEW_PAGES", "Pages to read for the first time"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_PAGE", "Page"), false),
				(w.Text("WIKI_COL_KIND", "Kind"), false),
				(w.Text("WIKI_COL_BEGAN", "Began"), false),
				(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
				(w.Text("WIKI_COL_SOURCE", "Source"), false),
			});
			foreach (CNewPage n in fresh)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					n.Link, Plain(n.Kind), Plain(w.ShortDate(n.Hour)), Plain(w.Date(CDate.FromDayNumber(n.Collected))),
					Plain(CWiki.IntelSourceWord(w, n.Source)),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}

		if (opened.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_DISCOVERIES_OPENED", "Records opened whole"));
			var table = new CWikiTable { Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_COLLECTED", "Collected"), false),
				(w.Text("WIKI_COL_SUBJECT", "Subject"), false),
				(w.Text("WIKI_COL_SOURCE", "Source"), false),
				(w.Text("WIKI_COL_REASON", "Why"), false),
			});
			foreach (COpened o in opened)
			{
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Plain(w.Date(CDate.FromDayNumber(o.Collected))), o.Subject, Plain(CWiki.IntelSourceWord(w, EWikiIntelSource.RecordsOpened)),
					Plain(o.Reason),
				}, false));
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>The main page's box of the briefing, under a rule that restricts the reader: its first items and a link to the whole.</summary>
	public static CWikiSection? MainPageBox(CWikiRecord r, CWikiAccess access)
	{
		if (access.FullAccess)
		{
			return null;
		}
		CWikiWords w = r.Words;
		(_, List<CRevisionMoved> moved, List<CNewPage> fresh, List<COpened> opened) = Gather(r, access);
		var section = new CWikiSection(w.Text("WIKI_MAIN_INTELLIGENCE", "Recent intelligence"));
		string Source(EWikiIntelSource source, int collected) => w.Text("WIKI_DISCOVERIES_SOURCE", " – $SOURCE$ [collected: $DATE$]",
			("SOURCE", CWiki.IntelSourceWord(w, source)), ("DATE", w.Date(CDate.FromDayNumber(collected))));
		// Every entry by the day it was collected, the latest first - the briefing's order; on one day a record opened, then
		// what espionage released, a page new, and what time did.
		var entries = new List<(int Collected, int Rank, int Order, List<CWikiRun> Runs)>();
		for (int i = 0; i < opened.Count; i++)
		{
			entries.Add((opened[i].Collected, 0, i, Join(opened[i].Subject, Plain(Source(EWikiIntelSource.RecordsOpened, opened[i].Collected)))));
		}
		for (int i = 0; i < moved.Count; i++)
		{
			CRevisionMoved m = moved[i];
			var runs = Join(Country(r, m.Tag), Plain(w.Text("WIKI_DISCOVERIES_KNOWN_TO", " known to $DATE$", ("DATE", w.Date(CDate.FromDayNumber(m.NewDay))))
				+ Source(m.Source, m.Collected)));
			if (m.Compare is { } link)
			{
				runs.Add(CWikiRun.Plain(" ("));
				runs.Add(new CWikiRun(w.Text("WIKI_COMPARE_LINK", "Compare"), link));
				runs.Add(CWikiRun.Plain(")"));
			}
			entries.Add((m.Collected, m.Source == EWikiIntelSource.Time ? 3 : 1, i, runs));
		}
		for (int i = 0; i < fresh.Count; i++)
		{
			entries.Add((fresh[i].Collected, 2, i, Join(fresh[i].Link, Plain(" (" + fresh[i].Kind + ")" + Source(fresh[i].Source, fresh[i].Collected)))));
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
			section.Text(Plain(w.Text("WIKI_DISCOVERIES_QUIET", "Nothing new has been released to your intelligence in the last 30 days.")));
		}
		section.Text(new List<CWikiRun> { new(w.Text("WIKI_MAIN_FULL_BRIEFING", "Full intelligence briefing…"), Address) });
		return section;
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
				|| (CCountryLists.OwnedCount(r.State, country.Tag) <= 0 && !country.InExile))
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
	/// its beginning, by what reached it, diplomacy's left out. The latest collected first, at most <see cref="NewPagesMost"/>.
	/// </summary>
	private static List<CNewPage> Fresh(CWikiRecord r, CWikiAccess access, int days)
	{
		CWikiWords w = r.Words;
		int since = access.Today - days;
		var then = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		int Then(string tag) => then.TryGetValue(tag, out int day) ? day : then[tag] = access.KnownDayAt(tag, since);
		// The day a page about these countries was seen at at the span's start: the earliest of theirs.
		int SeenThen(IEnumerable<string> countries) => countries.Where(c => c.Length > 0).Select(Then).DefaultIfEmpty(since).Min();
		// The earliest hour a subject newly opened may have begun: a year before the span, the longest lag.
		long earliest = Math.Max(r.Began, CWikiAsOf.Hour(since - CWikiAccess.PublicLagDays));
		var fresh = new List<CNewPage>();
		void Consider(CWikiAddress address, long began, IEnumerable<string> countries, List<CWikiRun> link, string kind)
		{
			int seen = access.SeenDay(address);
			if (seen > 0 && began <= CWikiAsOf.Hour(seen) && began > CWikiAsOf.Hour(SeenThen(countries))
				&& access.Collected(address, (int)(began / CGameState.HoursPerDay)) is { } collected
				&& collected.Day > since && collected.Source != EWikiIntelSource.Diplomacy)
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

	/// <summary>The records opened whole in the span: a war ended, a country annexed, or one surrendered to the reader's side.</summary>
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
			if (CWikiRecord.EndSeen(ended, row) && war >= 1 && war <= r.State.Wars.Count && !access.WarCountries(war).Any(access.IsAllied))
			{
				opened.Add(new COpened(ended.Hours[row], War(r, war), w.Text("WIKI_DISCOVERIES_WAR_ENDED", "the war ended: its records are open")));
			}
		}
		var countries = new Dictionary<string, COpened>(StringComparer.OrdinalIgnoreCase);
		foreach ((string table, string key, string reason) in new[]
		{
			("annexed", "WIKI_DISCOVERIES_ANNEXED", "annexed: its records are open"),
			("surrender", "WIKI_DISCOVERIES_SURRENDERED", "surrendered to your side: its records are open"),
		})
		{
			CPlaythroughTable t = r.Full(table);
			int countryCol = CWikiRecord.C(t, "country");
			for (int row = t.FirstAtOrAfter(since + 1); row < t.Count; row++)
			{
				string tag = r.Text(t[row, countryCol]);
				if (tag.Length > 0 && !access.IsAllied(tag) && access.IsDeclassifiedCountry(tag))
				{
					countries[tag] = new COpened(t.Hours[row], Country(r, tag), w.Text(key, reason));
				}
			}
		}
		opened.AddRange(countries.Values);
		return opened.OrderByDescending(o => o.Hour).ToList();
	}
}
