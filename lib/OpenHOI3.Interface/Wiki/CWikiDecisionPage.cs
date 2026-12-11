using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Script;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Script;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A decision the record saw taken, <c>wiki://decision/anschluss</c> (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Decision</i>): laid out as an encyclopedia's article on an act or a treaty - the flag of the country that took it first
/// in the infobox, when, by whom and how often; a lead; its text; what it did, as its script writes it for the country that
/// took it on the day it did (<see cref="CScriptWords.AsWritten"/>); the events it fires; and every taking where there were
/// several. Only a decision with a title in words has a page (<see cref="HasPage"/>): one with none - a mod's bookkeeping -
/// is counted where decisions are listed, never named by its key as if it were a title.
/// </summary>
public static class CWikiDecisionPage
{
	public static CWikiAddress Address(string name) => new(EWikiKind.Decision, name);

	/// <summary>The list of every decision taken: <c>wiki://decisions</c>.</summary>
	public static readonly CWikiAddress ListAddress = new(EWikiKind.Decisions, "");

	/// <summary>The most countries a line names before "+N more".</summary>
	private const int Named = 6;

	/// <summary>The most countries a decision was taken by that it is in the categories of (<see cref="CWikiCategories"/>).</summary>
	public const int CountryCategoriesAtMost = 3;

	/// <summary>The category of the decisions of a year or of a country (<see cref="CWikiCategories"/>).</summary>
	public static string CategoryKey(string yearOrTag) => "decisions-" + yearOrTag;

	/// <summary>Whether a decision has a title in words: its <c>_title</c> localised to something other than the key.</summary>
	public static bool Titled(CWikiWords w, string name) => w.Has(name + "_title") && CWikiRecord.Clean(w.Game(name + "_title")).Length > 0;

	/// <summary>Whether a decision has a page: the record saw it taken, the game declares it, and it has a title in words.</summary>
	public static bool HasPage(CWikiRecord r, string name) =>
		r.DecisionTakings().ContainsKey(name) && r.DecisionOf(name) is not null && Titled(r.Words, name);

	/// <summary>Its title as a heading, without a closing full stop; its name as it is, never made into words, where nothing localises it.</summary>
	public static string Name(CWikiRecord r, string name) =>
		Titled(r.Words, name) ? CWikiRecord.Clean(r.Words.Game(name + "_title")).TrimEnd('.') : name;

	/// <summary>A decision named, a link where it has a page.</summary>
	public static List<CWikiRun> Link(CWikiRecord r, string name) => new() { new CWikiRun(Name(r, name), HasPage(r, name) ? Address(name) : null) };

	/// <summary>Who took it, as a cell or the infobox says it; empty for not known.</summary>
	public static string Taker(CWikiWords w, EDecisionTaker by) => by switch
	{
		EDecisionTaker.Ai => w.Text("WIKI_EVENT_BY_AI", "The AI"),
		EDecisionTaker.Person => w.Text("WIKI_EVENT_BY_PERSON", "A player"),
		_ => "",
	};

	/// <summary>The countries that took it, in the order they first did.</summary>
	public static List<string> Countries(IEnumerable<CWikiDecisionTaking> takings) => takings.Select(t => t.Country).Where(t => t.Length > 0).Distinct().ToList();

	/// <summary>The decisions with a page, by name, each with its takings, the first taken first.</summary>
	public static List<(string Name, List<CWikiDecisionTaking> Takings)> Paged(CWikiRecord r) => r.DecisionTakings()
		.Where(p => HasPage(r, p.Key)).Select(p => (p.Key, p.Value)).OrderBy(p => p.Value[0].Hour).ThenBy(p => p.Key, StringComparer.Ordinal).ToList();

	// ---- The page ---------------------------------------------------------------------------------------------------

	public static CWikiPage? Build(CWikiRecord r, string name, CWikiAccess? access = null)
	{
		if (!HasPage(r, name))
		{
			return null;
		}
		CDecision decision = r.DecisionOf(name)!;
		List<CWikiDecisionTaking> takings = access is null || access.FullAccess
			? r.DecisionTakings()[name]
			: r.DecisionTakings()[name].Where(access.IsDecisionTakingVisible).ToList();
		if (takings.Count == 0)
		{
			return null;
		}
		List<string> countries = Countries(takings);
		string title = Name(r, name);
		var page = new CWikiPage(Address(name), title)
		{
			InfoboxTitle = title,
			// No picture of its own: the flag of the country that took it, the first where several did.
			InfoboxFlag = countries.Count > 0 ? countries[0] : null,
		};
		AddInfobox(r, page, takings, countries);
		AddLead(r, page, decision, takings, countries);
		AddText(r, page, name);
		AddConsequences(r, page, decision, takings);
		AddTakings(r, page, takings);
		return page;
	}

	private static void AddInfobox(CWikiRecord r, CWikiPage page, List<CWikiDecisionTaking> takings, List<string> countries)
	{
		CWikiWords w = r.Words;
		if (takings.Count == 1)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TAKEN_ON", "Taken"), Value = Plain(w.Date(takings[0].Hour)) });
		}
		else
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TAKEN", "Taken"), Value = Plain(w.Times(takings.Count)) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FIRST", "First"), Value = Plain(w.Date(takings[0].Hour)) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LAST", "Last"), Value = Plain(w.Date(takings[^1].Hour)) });
		}
		if (countries.Count > 0)
		{
			List<CWikiRun> value = Lines(r, countries.Take(Named));
			if (countries.Count > Named)
			{
				value.Add(new CWikiRun("\n" + w.Text("WIKI_AND_N_MORE", "+$N$ more", ("N", CWikiWords.Figure(countries.Count - Named))), Muted: true));
			}
			page.Infobox.Add(new CWikiInfoRow
			{
				Label = countries.Count == 1 ? w.Text("WIKI_INFO_COUNTRY", "Country") : w.Text("WIKI_INFO_COUNTRIES", "Countries"),
				Value = value,
			});
		}
		if (takings.Count == 1 && Taker(w, takings[0].By) is { Length: > 0 } by)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TAKEN_BY", "Taken by"), Value = Plain(by) });
		}
	}

	/// <summary>
	/// "The Anschluss was a decision taken by Germany, run by the AI, on 12 March 1938." - or, taken again and again,
	/// "Dissolve the Comintern is a decision that has been taken 74 times since 1 January 1936, by 12 countries, first on 3
	/// May 1936 and last on 30 December 1939. The AI took it each time." Who took it is told only where the record kept it
	/// for every taking.
	/// </summary>
	private static void AddLead(CWikiRecord r, CWikiPage page, CDecision decision, List<CWikiDecisionTaking> takings, List<string> countries)
	{
		CWikiWords w = r.Words;
		List<CWikiRun> name = Bold(page.Title);
		if (takings.Count == 1)
		{
			CWikiDecisionTaking t = takings[0];
			List<CWikiRun> date = Plain(w.Date(t.Hour));
			page.Lead.AddRange(t.Country.Length == 0
				? w.Runs("WIKI_DECISION_LEAD", "$NAME$ was a decision taken on $DATE$.", ("NAME", name), ("DATE", date))
				: t.By switch
				{
					EDecisionTaker.Ai => w.Runs("WIKI_DECISION_LEAD_AI", "$NAME$ was a decision taken by $C$, run by the AI, on $DATE$.",
						("NAME", name), ("C", Prose(r, t.Country)), ("DATE", date)),
					EDecisionTaker.Person => w.Runs("WIKI_DECISION_LEAD_PERSON", "$NAME$ was a decision taken by the player of $C$ on $DATE$.",
						("NAME", name), ("C", Prose(r, t.Country)), ("DATE", date)),
					_ => w.Runs("WIKI_DECISION_LEAD_BY", "$NAME$ was a decision taken by $C$ on $DATE$.", ("NAME", name), ("C", Prose(r, t.Country)), ("DATE", date)),
				});
		}
		else
		{
			List<CWikiRun> whom = countries.Count switch
			{
				0 => new List<CWikiRun>(),
				<= 3 => Join(Plain(w.Text("WIKI_DECISION_BY", ", by ")), List(w, countries.Select(c => Prose(r, c)))),
				_ => Plain(w.Text("WIKI_DECISION_BY", ", by ") + w.Counted(countries.Count, "WIKI_N_COUNTRIES", "country", "countries")),
			};
			page.Lead.AddRange(w.Runs("WIKI_DECISION_LEAD_MANY", "$NAME$ is a decision that has been taken $TIMES$ since $START$",
				("NAME", name), ("TIMES", Plain(w.Times(takings.Count))), ("START", Plain(w.Date(r.Began)))));
			page.Lead.AddRange(whom);
			page.Lead.AddRange(w.Runs("WIKI_DECISION_FIRST_LAST", ", first on $FIRST$ and last on $LAST$.",
				("FIRST", Plain(w.Date(takings[0].Hour))), ("LAST", Plain(w.Date(takings[^1].Hour)))));
			if (takings.All(t => t.By != EDecisionTaker.Unknown))
			{
				int people = takings.Count(t => t.By == EDecisionTaker.Person);
				page.Lead.Add(CWikiRun.Plain(" "));
				page.Lead.AddRange(Plain(people == 0 ? w.Text("WIKI_DECISION_ALL_AI", "The AI took it each time.")
					: people == takings.Count ? w.Text("WIKI_DECISION_ALL_PERSON", "A player took it each time.")
					: w.Text("WIKI_DECISION_MIXED", "A player took it $PEOPLE$, the AI $AI$.", ("PEOPLE", w.Times(people)), ("AI", w.Times(takings.Count - people)))));
			}
		}
		if (decision.Major)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(Plain(w.Text("WIKI_DECISION_MAJOR", "It is a major decision, which the game announces to every country when it is taken.")));
		}
	}

	/// <summary>The decision: its text as the diplomacy screen's tooltip shows it, a paragraph a line; a key nothing localises as it is.</summary>
	private static void AddText(CWikiRecord r, CWikiPage page, string name)
	{
		string text = CWikiRecord.Clean(r.Words.Game(name + "_desc"));
		if (text.Length == 0)
		{
			return;
		}
		var section = new CWikiSection(r.Words.Text("WIKI_SECTION_THE_DECISION", "The decision"));
		foreach (string paragraph in text.Split('\n').Select(p => p.Trim()).Where(p => p.Length > 0))
		{
			section.Text(Plain(paragraph));
		}
		page.Sections.Add(section);
	}

	/// <summary>
	/// Consequences: what its effects did, a bullet a line, as its script writes them for the country that first took it on
	/// that day, never reckoned against the game as it stands - as an event's page words an option's; then the events it
	/// fires, each a link.
	/// </summary>
	private static void AddConsequences(CWikiRecord r, CWikiPage page, CDecision decision, List<CWikiDecisionTaking> takings)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_CONSEQUENCES", "Consequences"));
		CWikiDecisionTaking first = takings[0];
		var firing = new CWikiEventFiring(first.Hour, first.Country, 0, -1, first.Hour, EEventAnswerer.Unknown);
		if (CWikiEventPage.Effects(r, decision.Effects, firing, first.Hour) is { } lines)
		{
			string? note = takings.Count < 2 ? null : first.Country.Length > 0
				? w.Text("WIKI_EVENT_AS_WORDED_FOR", "As worded for $C$ on $DATE$, the first time.", ("C", CWikiWarPage.NameText(r, first.Country)), ("DATE", w.Date(first.Hour)))
				: w.Text("WIKI_EVENT_AS_WORDED", "As worded on $DATE$, the first time.", ("DATE", w.Date(first.Hour)));
			section.Blocks.Add(new CWikiBlock { List = lines, Note = note });
		}
		else if (decision.Effects.Count > 0)
		{
			section.Text(Plain(w.Text("WIKI_EVENT_SAYS_NOTHING", "Its effects tell nothing of themselves.")));
		}
		List<int> fires = CWikiEventPage.Fired(decision.Effects);
		if (fires.Count > 0)
		{
			section.Text(w.Runs("WIKI_EVENT_FIRES", "Events it fires: $EVENTS$.", ("EVENTS", List(w, fires.Select(id => CWikiEventPage.Link(r, id))))));
		}
		if (section.Blocks.Count > 0)
		{
			page.Sections.Add(section);
		}
	}

	/// <summary>Every taking, a row each in time order - where it was taken more than once: the date, the country, who took it.</summary>
	private static void AddTakings(CWikiRecord r, CWikiPage page, List<CWikiDecisionTaking> takings)
	{
		if (takings.Count < 2)
		{
			return;
		}
		CWikiWords w = r.Words;
		bool by = takings.Any(t => t.By != EDecisionTaker.Unknown);
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.Add((w.Text("WIKI_COL_DATE", "Date"), false));
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		if (by)
		{
			table.Columns.Add((w.Text("WIKI_COL_TAKEN_BY", "Taken by"), false));
		}
		foreach (CWikiDecisionTaking t in takings)
		{
			var cells = new List<List<CWikiRun>> { Plain(w.ShortDate(t.Hour)), t.Country.Length > 0 ? Country(r, t.Country) : Dash() };
			var keys = new List<IComparable> { t.Hour, r.Country(t.Country) };
			if (by)
			{
				string who = Taker(w, t.By);
				cells.Add(who.Length > 0 ? Plain(who) : Dash());
				keys.Add(who);
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_TIMES_TAKEN", "Times taken"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}

	private static List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };

	// ---- Elsewhere: a country's section, the list -------------------------------------------------------------------

	/// <summary>
	/// A country's "Decisions" section: the decisions with a title it took, a row each - its first taking, how often, who
	/// took it where the record kept that for every taking - and those with none counted in a line. None where it took none.
	/// </summary>
	public static CWikiSection? CountrySection(CWikiRecord r, string tag, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var titled = new List<(string Name, List<CWikiDecisionTaking> Takings)>();
		int untitled = 0;
		long untitledTimes = 0;
		foreach ((string name, List<CWikiDecisionTaking> all) in r.DecisionTakings())
		{
			List<CWikiDecisionTaking> its = all.Where(t => t.Country == tag && (access is null || access.FullAccess || access.IsDecisionTakingVisible(t))).ToList();
			if (its.Count == 0)
			{
				continue;
			}
			if (HasPage(r, name))
			{
				titled.Add((name, its));
			}
			else
			{
				untitled++;
				untitledTimes += its.Count;
			}
		}
		if (titled.Count == 0 && untitled == 0)
		{
			return null;
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_DECISIONS", "Decisions"));
		if (titled.Count > 0)
		{
			bool by = titled.Any(d => d.Takings.Any(t => t.By != EDecisionTaker.Unknown));
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.Add((w.Text("WIKI_COL_DECISION", "Decision"), false));
			table.Columns.Add((w.Text("WIKI_COL_FIRST_TAKEN", "First taken"), false));
			table.Columns.Add((w.Text("WIKI_COL_TIMES", "Times"), true));
			if (by)
			{
				table.Columns.Add((w.Text("WIKI_COL_TAKEN_BY", "Taken by"), false));
			}
			foreach ((string name, List<CWikiDecisionTaking> its) in titled.OrderBy(d => d.Takings[0].Hour).ThenBy(d => d.Name, StringComparer.Ordinal))
			{
				var cells = new List<List<CWikiRun>> { Link(r, name), Plain(w.ShortDate(its[0].Hour)), Plain(CWikiWords.Figure(its.Count)) };
				var keys = new List<IComparable> { Name(r, name), its[0].Hour, its.Count };
				if (by)
				{
					// One who for every taking, where the record kept who for each.
					var who = its.Select(t => t.By).Distinct().ToList();
					string said = who.Contains(EDecisionTaker.Unknown) ? ""
						: who.Count == 1 ? Taker(w, who[0])
						: w.Text("WIKI_DECISION_BY_BOTH", "A player and the AI");
					cells.Add(said.Length > 0 ? Plain(said) : Dash());
					keys.Add(said);
				}
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
		}
		if (untitled > 0)
		{
			section.Text(Plain(titled.Count > 0
				? w.Text("WIKI_DECISIONS_UNTITLED_MORE", "And $N$ with no title, taken $TIMES$ in all.", ("N", w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions")),
					("TIMES", w.Times(untitledTimes)))
				: untitled == 1
					? w.Text("WIKI_DECISIONS_UNTITLED_ONE", "One decision with no title was taken, $TIMES$ in all.", ("TIMES", w.Times(untitledTimes)))
					: w.Text("WIKI_DECISIONS_UNTITLED", "$N$ with no title were taken, $TIMES$ in all.", ("N", CWikiWords.Capital(w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions"))),
						("TIMES", w.Times(untitledTimes)))));
		}
		section.Explain(w.Text("WIKI_NOTE_COUNTRY_DECISIONS", "The decisions the country took since the record began, each at its first taking; those with no title, a mod's own bookkeeping, are counted together."));
		section.Text(w.Runs("WIKI_DECISIONS_SEE_LIST", "Every country's are in the $LIST$.",
			("LIST", new List<CWikiRun> { new(w.Text("WIKI_DECISIONS_LIST_LINK", "list of decisions taken"), ListAddress) })));
		return section;
	}

	/// <summary>
	/// The list of every decision with a title taken, <c>wiki://decisions</c>: a sortable table - the decision, its countries,
	/// its first and last taking, how often, whether it is a major one - and those with no title counted in a line.
	/// </summary>
	public static CWikiPage BuildList(CWikiRecord r, CWikiAccess? access = null)
	{
		CWikiWords w = r.Words;
		var page = new CWikiPage(ListAddress, w.Text("WIKI_DECISIONS_TITLE", "List of decisions taken"));
		bool filter = access is { FullAccess: false };
		List<(string Name, List<CWikiDecisionTaking> Takings)> paged = filter
			? Paged(r).Select(p => (p.Name, Takings: p.Takings.Where(access!.IsDecisionTakingVisible).ToList())).Where(p => p.Takings.Count > 0).ToList()
			: Paged(r);
		int untitled = 0;
		long untitledTimes = 0;
		foreach ((string name, List<CWikiDecisionTaking> takings) in r.DecisionTakings())
		{
			if (!HasPage(r, name))
			{
				int count = filter ? takings.Count(access!.IsDecisionTakingVisible) : takings.Count;
				if (count > 0)
				{
					untitled++;
					untitledTimes += count;
				}
			}
		}
		long times = paged.Sum(p => (long)p.Takings.Count);
		page.Lead.AddRange(paged.Count == 0
			? Plain(w.Text("WIKI_DECISIONS_NONE", "No decision with a title has been taken since $START$.", ("START", w.Date(r.Began))))
			: times == paged.Count
				? Plain(w.Text("WIKI_DECISIONS_LEAD_ONCE", "The decisions with a title that countries have taken since $START$: $N$, each taken once. Each links to its page.",
					("START", w.Date(r.Began)), ("N", w.Counted(paged.Count, "WIKI_N_DECISIONS", "decision", "decisions"))))
				: Plain(w.Text("WIKI_DECISIONS_LEAD", "The decisions with a title that countries have taken since $START$: $N$, taken $TIMES$ in all. Each links to its page.",
					("START", w.Date(r.Began)), ("N", w.Counted(paged.Count, "WIKI_N_DECISIONS", "decision", "decisions")), ("TIMES", w.Times(times)))));
		if (paged.Count > 0)
		{
			bool major = paged.Any(p => r.DecisionOf(p.Name)!.Major);
			var table = new CWikiTable { Sortable = true };
			table.Columns.Add((w.Text("WIKI_COL_DECISION", "Decision"), false));
			table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
			table.Columns.Add((w.Text("WIKI_COL_FIRST_TAKEN", "First taken"), false));
			table.Columns.Add((w.Text("WIKI_COL_LAST_TAKEN", "Last taken"), false));
			table.Columns.Add((w.Text("WIKI_COL_TIMES", "Times"), true));
			if (major)
			{
				table.Columns.Add((w.Text("WIKI_COL_MAJOR", "Major"), false));
			}
			foreach ((string name, List<CWikiDecisionTaking> takings) in paged)
			{
				List<string> countries = Countries(takings);
				var cells = new List<List<CWikiRun>>
				{
					Link(r, name),
					countries.Count == 1 ? CWikiWarPage.FlagCell(r, countries[0]) : countries.Count == 0 ? Dash()
						: Plain(w.Counted(countries.Count, "WIKI_N_COUNTRIES", "country", "countries")),
					Plain(w.ShortDate(takings[0].Hour)),
					Plain(w.ShortDate(takings[^1].Hour)),
					Plain(CWikiWords.Figure(takings.Count)),
				};
				var keys = new List<IComparable>
				{
					Name(r, name), countries.Count == 1 ? r.Country(countries[0]) : countries.Count.ToString("D4", CultureInfo.InvariantCulture),
					takings[0].Hour, takings[^1].Hour, takings.Count,
				};
				if (major)
				{
					bool isMajor = r.DecisionOf(name)!.Major;
					cells.Add(isMajor ? Plain(w.Text("WIKI_YES", "Yes")) : Dash());
					keys.Add(isMajor ? 1 : 0);
				}
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_DECISIONS", "Decisions"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			if (untitled > 0)
			{
				section.Text(Plain(w.Text("WIKI_DECISIONS_UNTITLED_MORE", "And $N$ with no title, taken $TIMES$ in all.",
					("N", w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions")), ("TIMES", w.Times(untitledTimes)))));
			}
			section.Explain(w.Text("WIKI_NOTE_DECISIONS_LIST", "A major decision is one the game announces to every country when it is taken. Those with no title, a mod's own bookkeeping, have no page and are counted together."));
			page.Sections.Add(section);
		}
		else if (untitled > 0)
		{
			page.Lead.Add(CWikiRun.Plain(" "));
			page.Lead.AddRange(Plain(untitled == 1
				? w.Text("WIKI_DECISIONS_UNTITLED_ONE", "One decision with no title was taken, $TIMES$ in all.", ("TIMES", w.Times(untitledTimes)))
				: w.Text("WIKI_DECISIONS_UNTITLED", "$N$ with no title were taken, $TIMES$ in all.", ("N", CWikiWords.Capital(w.Counted(untitled, "WIKI_N_DECISIONS", "decision", "decisions"))),
					("TIMES", w.Times(untitledTimes)))));
		}
		return page;
	}
}
