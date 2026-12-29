using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Script;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// An event the record saw fire, <c>wiki://event/1101</c> (<c>docs/mechanics/wiki.md</c>, section 4, <i>Event</i>): laid out
/// as an encyclopedia's article on a historical event - its picture, when and for whom it fired, where and how it was
/// answered in the infobox; a lead; what in the game's files fires it; its text; its options; what the option chosen did,
/// as its script writes it; and every firing where there were several. Only what the record and the files say exactly: a
/// variable of its text the record cannot give for the day it fired stays as written (<c>$CAPITAL$</c>), a key nothing
/// localises is shown as it is, and an effect whose words would need the game as it stands today is written as the
/// script writes it (<see cref="CScriptWords.AsWritten"/>). A hidden event has no page (<see cref="Shown"/>).
/// </summary>
public static class CWikiEventPage
{
	public static CWikiAddress Address(int id) => new(EWikiKind.Event, id.ToString(CultureInfo.InvariantCulture));

	/// <summary>The most countries and sources a line names before "and N others".</summary>
	private const int Named = 6;

	/// <summary>Whether an event has a page: the game declares it, the record saw it fire, and it is not hidden.</summary>
	public static bool HasPage(CWikiRecord r, int id) =>
		r.EventOf(id) is { } e && r.EventFirings().ContainsKey(id) && Shown(r, e);

	/// <summary>
	/// Whether an event's window has something to read - which the Wiki's own rule takes for an event meant to be seen, the
	/// original hiding none: a title in words - localised, or written out in words in the file, not a key nothing localises
	/// (<c>EVTNAME990000</c>) - and either a text in words other than its title, or a choice of two options or more. A mod's
	/// utility event - BlackICE's "buildings tech variable based event", its text empty, or "Whatever", its text its title,
	/// with one option "OK" - has none, and no page, no entry in its country's history, no place in search or a category.
	/// </summary>
	public static bool Shown(CWikiRecord r, CEvent e)
	{
		if (string.IsNullOrWhiteSpace(e.Title) || !r.IsWorded(e.Title))
		{
			return false;
		}
		bool text = !string.IsNullOrWhiteSpace(e.Description) && r.IsWorded(e.Description)
			&& CWikiRecord.Clean(r.Words.Game(e.Description)) != CWikiRecord.Clean(r.Words.Game(e.Title));
		return text || e.Options.Count > 1;
	}

	// ---- Its words, exact for the day it fired ----------------------------------------------------------------------

	/// <summary>
	/// The variables of an event's text the record gives exactly for a firing (<c>events.md</c>, section 11): the country's
	/// name and adjective, which never change; the year it fired; its province's name where it is still the map's own, its
	/// region and continent; and the province's owner on that hour, from the record's changes of owner - none where one
	/// was made in that very hour. Not FROM, its capital, its ruler's title, the last battle's losses or the last pride
	/// sunk, which the record does not keep for the day: those stay as written.
	/// </summary>
	public static Dictionary<string, string> Variables(CWikiRecord r, CWikiEventFiring firing)
	{
		var values = new Dictionary<string, string>();
		if (firing.Country.Length > 0 && r.State.Country(new CCountryTag(firing.Country)) is { } country)
		{
			values["THISCOUNTRY"] = country.Name;
			values["COUNTRY"] = country.Name;
			values["COUNTRYNAME"] = country.Name;
			values["COUNTRY_ADJ"] = r.Words.Game(firing.Country + "_ADJ");
		}
		values["YEAR"] = CWikiRecord.DateOf(firing.Hour).Year.ToString(CultureInfo.InvariantCulture);
		int province = firing.Province;
		if (province > 0 && province < r.State.Provinces.Count)
		{
			var here = r.State.Province(province);
			if (r.Words.Game("PROV" + province.ToString(CultureInfo.InvariantCulture)) == here.Name)
			{
				values["PROVINCENAME"] = here.Name;
			}
			values["REGIONNAME"] = here.Regions.Count > 0 && here.Regions[0] < r.State.Regions.Count ? r.Words.Game(r.State.Regions[here.Regions[0]].Name) : "";
			values["CONTINENTNAME"] = here.Continent;
			if (OwnerAt(r, province, firing.Hour) is { } owner)
			{
				values["OWNERNAME"] = owner.Length > 0 ? r.State.Country(new CCountryTag(owner))?.Name ?? "" : "";
			}
		}
		return values;
	}

	/// <summary>
	/// A province's owner at an hour, by its tag ("" for none): the one the record's first change of owner after the hour took
	/// it from, or its owner now where none came after; null where a change was made in that very hour, before or after the
	/// event not known. Read from the whole record, as of a past day too: a change after that day tells only who held it at
	/// the hour, which the cut record would leave to the owner of today (<see cref="CWikiAsOf.Held"/>).
	/// </summary>
	public static string? OwnerAt(CWikiRecord r, int province, long hour)
	{
		CPlaythroughTable owners = r.Full("province_owner");
		foreach (int row in owners.Where(CWikiRecord.C(owners, "province"), province))
		{
			if (owners.Hours[row] == hour)
			{
				return null;
			}
			if (owners.Hours[row] > hour)
			{
				return r.Text(owners[row, CWikiRecord.C(owners, "from")]);
			}
		}
		return r.State.Province(province).Owner?.Value ?? "";
	}

	/// <summary>A key's text with the variables a firing gives filled; any other left as written, a key nothing localises as it is.</summary>
	public static string Worded(CWikiRecord r, string key, CWikiEventFiring firing)
	{
		string text = r.Words.Game(key);
		if (!text.Contains('$'))
		{
			return CWikiRecord.Clean(text);
		}
		foreach ((string name, string value) in Variables(r, firing))
		{
			text = text.Replace("$" + name + "$", value, StringComparison.Ordinal);
		}
		return CWikiRecord.Clean(text);
	}

	/// <summary>A key's text as every firing words it alike; where they differ - a $COUNTRY$ of several countries - its variables as written.</summary>
	public static string Agreed(CWikiRecord r, string key, IReadOnlyList<CWikiEventFiring> firings)
	{
		string text = r.Words.Game(key);
		if (!text.Contains('$') || firings.Count == 0)
		{
			return CWikiRecord.Clean(text);
		}
		string first = Worded(r, key, firings[0]);
		return firings.All(f => Worded(r, key, f) == first) ? first : CWikiRecord.Clean(text);
	}

	/// <summary>The event's title as a heading, without the full stop some files end it with: as all its firings word it.</summary>
	public static string Title(CWikiRecord r, CEvent e, IReadOnlyList<CWikiEventFiring> firings) => Agreed(r, e.Title, firings).TrimEnd('.');

	/// <summary>Its title as one firing words it.</summary>
	public static string TitleAt(CWikiRecord r, CEvent e, CWikiEventFiring firing) => Worded(r, e.Title, firing).TrimEnd('.');

	/// <summary>An option's name as a firing words it - a key nothing localises as it is - without a closing full stop.</summary>
	public static string OptionName(CWikiRecord r, CEvent e, int option, IReadOnlyList<CWikiEventFiring> firings) =>
		option >= 0 && option < e.Options.Count ? Agreed(r, e.Options[option].Name, firings).TrimEnd('.') : "";

	/// <summary>The event's title for a page that links to it: as all its firings word it, or its key for one the game no longer declares.</summary>
	public static string Name(CWikiRecord r, int id)
	{
		CEvent? e = r.EventOf(id);
		if (e is null)
		{
			return r.Words.Text("WIKI_EVENT_N", "Event $N$", ("N", id.ToString(CultureInfo.InvariantCulture)));
		}
		return r.EventFirings().TryGetValue(id, out var firings) ? Title(r, e, firings)
			: e.Title.Length > 0 ? CWikiRecord.Clean(r.Words.Game(e.Title)).TrimEnd('.') : r.Words.Text("WIKI_EVENT_N", "Event $N$", ("N", id.ToString(CultureInfo.InvariantCulture)));
	}

	/// <summary>An event named, a link where it has a page.</summary>
	public static List<CWikiRun> Link(CWikiRecord r, int id) => new() { new CWikiRun(Name(r, id), HasPage(r, id) ? Address(id) : null) };

	/// <summary>Who answered, as a cell or the infobox says it; empty for not known.</summary>
	public static string Answerer(CWikiWords w, EEventAnswerer by) => by switch
	{
		EEventAnswerer.Ai => w.Text("WIKI_EVENT_BY_AI", "The AI"),
		EEventAnswerer.Person => w.Text("WIKI_EVENT_BY_PERSON", "A player"),
		EEventAnswerer.TimeRanOut => w.Text("WIKI_EVENT_BY_TIME", "Time ran out"),
		_ => "",
	};

	/// <summary>The most countries an event fired for that it is in the categories of (<see cref="CWikiCategories"/>).</summary>
	public const int CountryCategoriesAtMost = 3;

	/// <summary>The category of the events of a year or of a country (<see cref="CWikiCategories"/>).</summary>
	public static string CategoryKey(string yearOrTag) => "events-" + yearOrTag;

	// ---- The page ---------------------------------------------------------------------------------------------------

	public static CWikiPage? Build(CWikiRecord r, string text)
	{
		if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int id) || !HasPage(r, id))
		{
			return null;
		}
		CEvent e = r.EventOf(id)!;
		List<CWikiEventFiring> firings = r.EventFirings()[id];
		CWikiWords w = r.Words;
		string title = Title(r, e, firings);
		List<int> provinces = firings.Select(f => f.Province).Where(p => p > 0 && p < r.State.Provinces.Count).Distinct().ToList();
		var page = new CWikiPage(Address(id), title)
		{
			Kind = w.Text("WIKI_KIND_EVENT", "Event"),			InfoboxTitle = title,
			Picture = CEventWindowLayout.PicturePath(e),
			MapProvince = provinces.Count == 1 ? provinces[0] : 0,
		};
		AddInfobox(r, page, e, firings, provinces);
		AddLead(r, page, e, firings);
		AddBackground(r, page, e);
		AddText(r, page, e, firings);
		AddOptions(r, page, e, firings);
		AddConsequences(r, page, e, firings);
		AddFirings(r, page, e, firings);
		return page;
	}

	/// <summary>The countries it fired for, in the order they first did.</summary>
	private static List<string> Countries(IEnumerable<CWikiEventFiring> firings) => firings.Select(f => f.Country).Where(t => t.Length > 0).Distinct().ToList();

	/// <summary>The options chosen, by their place, with how often, the most chosen first and then in the event's order.</summary>
	private static List<(int Option, int Times)> Chosen(CEvent e, IEnumerable<CWikiEventFiring> firings) => firings
		.Where(f => f.Option >= 0 && f.Option < e.Options.Count).GroupBy(f => f.Option)
		.Select(g => (g.Key, g.Count())).OrderByDescending(p => p.Item2).ThenBy(p => p.Key).ToList();

	private static void AddInfobox(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings, List<int> provinces)
	{
		CWikiWords w = r.Words;
		if (firings.Count == 1)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(w.Date(firings[0].Hour)) });
		}
		else
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FIRED", "Fired"), Value = Plain(w.Times(firings.Count)) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FIRST", "First"), Value = Plain(w.Date(firings[0].Hour)) });
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LAST", "Last"), Value = Plain(w.Date(firings[^1].Hour)) });
		}
		List<string> countries = Countries(firings);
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
		if (provinces.Count is > 0 and <= 3)
		{
			page.Infobox.Add(new CWikiInfoRow
			{
				Label = w.Text("WIKI_INFO_LOCATION", "Location"),
				Value = provinces.Select((p, i) => i == 0 ? Province(r, p) : Join(Plain("\n"), Province(r, p))).SelectMany(x => x).ToList(),
			});
		}
		else if (provinces.Count > 3)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_LOCATION", "Location"), Value = Plain(w.Counted(provinces.Count, "WIKI_N_PROVINCES", "province", "provinces")) });
		}
		// The outcome: the option chosen where there was a choice, with how often for one fired again; who chose, for one.
		List<(int Option, int Times)> chosen = Chosen(e, firings);
		if (e.Options.Count > 1 && chosen.Count > 0)
		{
			var value = new List<CWikiRun>();
			foreach ((int option, int times) in chosen.Take(3))
			{
				if (value.Count > 0)
				{
					value.Add(CWikiRun.Plain("\n"));
				}
				value.Add(CWikiRun.Plain("“" + OptionName(r, e, option, firings) + "”"));
				if (firings.Count > 1)
				{
					value.Add(new CWikiRun(" (" + CWikiWords.Figure(times) + ")", Muted: true));
				}
			}
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_OUTCOME", "Outcome"), Value = value });
		}
		if (firings.Count == 1 && firings[0].Option >= 0 && Answerer(w, firings[0].By) is { Length: > 0 } by)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ANSWERED_BY", "Answered by"), Value = Plain(by) });
		}
	}

	/// <summary>
	/// "The Anschluss was an event of 12 March 1938 for Germany. Germany, run by the AI, chose “Ein Volk, ein Reich”." - or,
	/// fired again and again, "Pause Trading is an event that has fired 4,366 times since 2 January 1936, last on 30 December
	/// 1939, for 43 countries. The option most chosen was “Pause” (3,912 times)."
	/// </summary>
	private static void AddLead(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings)
	{
		CWikiWords w = r.Words;
		List<CWikiRun> name = Bold(page.Title);
		List<string> countries = Countries(firings);
		if (firings.Count == 1)
		{
			CWikiEventFiring f = firings[0];
			List<CWikiRun> date = Plain(w.Date(f.Hour));
			page.Lead.AddRange(f.Country.Length > 0
				? w.Runs("WIKI_EVENT_LEAD_FOR", "$NAME$ was an event of $DATE$ for $C$", ("NAME", name), ("DATE", date), ("C", Prose(r, f.Country)))
				: w.Runs("WIKI_EVENT_LEAD", "$NAME$ was an event of $DATE$", ("NAME", name), ("DATE", date)));
			if (f.Province > 0 && f.Province < r.State.Provinces.Count)
			{
				page.Lead.AddRange(w.Runs("WIKI_EVENT_LEAD_AT", ", at $P$", ("P", Province(r, f.Province))));
			}
			page.Lead.Add(CWikiRun.Plain(". "));
			if (e.Options.Count > 1 && f.Option >= 0 && f.Option < e.Options.Count)
			{
				List<CWikiRun> option = Plain("“" + OptionName(r, e, f.Option, firings) + "”");
				List<CWikiRun> who = f.Country.Length > 0 ? Capitalised(Prose(r, f.Country)) : Plain(w.Text("WIKI_EVENT_ITS_COUNTRY", "Its country"));
				page.Lead.AddRange(f.By switch
				{
					EEventAnswerer.Ai => w.Runs("WIKI_EVENT_CHOSE_AI", "$C$, run by the AI, chose $OPTION$.", ("C", who), ("OPTION", option)),
					EEventAnswerer.Person => w.Runs("WIKI_EVENT_CHOSE_PERSON", "The player of $C$ chose $OPTION$.", ("C", who), ("OPTION", option)),
					EEventAnswerer.TimeRanOut => w.Runs("WIKI_EVENT_CHOSE_TIME", "Left unanswered, it took its first option, $OPTION$, when its time ran out.", ("OPTION", option)),
					_ => w.Runs("WIKI_EVENT_CHOSE", "$C$ chose $OPTION$.", ("C", who), ("OPTION", option)),
				});
			}
			else if (f.Option < 0 && r.State.OpenEvents.Exists(open => open.Event == e && open.Country.Value == f.Country))
			{
				page.Lead.AddRange(Plain(w.Text("WIKI_EVENT_AWAITS", "It awaits an answer.")));
			}
		}
		else
		{
			List<CWikiRun> whom = countries.Count switch
			{
				0 => new List<CWikiRun>(),
				<= 3 => Join(Plain(w.Text("WIKI_EVENT_FOR", ", for ")), List(w, countries.Select(t => Prose(r, t)))),
				_ => Plain(w.Text("WIKI_EVENT_FOR", ", for ") + w.Counted(countries.Count, "WIKI_N_COUNTRIES", "country", "countries")),
			};
			page.Lead.AddRange(w.Runs("WIKI_EVENT_LEAD_MANY", "$NAME$ is an event that has fired $TIMES$ since $FIRST$, last on $LAST$",
				("NAME", name), ("TIMES", Plain(w.Times(firings.Count))), ("FIRST", Plain(w.Date(firings[0].Hour))), ("LAST", Plain(w.Date(firings[^1].Hour)))));
			page.Lead.AddRange(whom);
			page.Lead.Add(CWikiRun.Plain(". "));
			List<(int Option, int Times)> chosen = Chosen(e, firings);
			if (e.Options.Count > 1 && chosen.Count == 1 && chosen[0].Times == firings.Count)
			{
				page.Lead.AddRange(w.Runs("WIKI_EVENT_ALWAYS", "Each time, $OPTION$ was chosen.", ("OPTION", Plain("“" + OptionName(r, e, chosen[0].Option, firings) + "”"))));
			}
			else if (e.Options.Count > 1 && chosen.Count > 0)
			{
				page.Lead.AddRange(w.Runs("WIKI_EVENT_MOST_CHOSEN", "The option most chosen was $OPTION$ ($TIMES$).",
					("OPTION", Plain("“" + OptionName(r, e, chosen[0].Option, firings) + "”")), ("TIMES", Plain(w.Times(chosen[0].Times)))));
			}
		}
		if (page.Lead.Count > 0 && page.Lead[^1].Link is null)
		{
			page.Lead[^1] = page.Lead[^1] with { Text = page.Lead[^1].Text.TrimEnd() };
		}
	}

	/// <summary>
	/// Background, from the game's files: whether it fires of its own accord on a day its conditions hold, or only when
	/// something fires it; and the events and decisions whose effects fire it - the record does not say which fired it.
	/// </summary>
	private static void AddBackground(CWikiRecord r, CWikiPage page, CEvent e)
	{
		CWikiWords w = r.Words;
		List<List<CWikiRun>> sources = Sources(r, e.Id);
		var runs = new List<CWikiRun>();
		runs.AddRange(Plain(e.IsTriggeredOnly
			? w.Text("WIKI_EVENT_TRIGGERED", "It fires only when something sets it off - an event, a decision or the game itself - never of its own accord.")
			: w.Text("WIKI_EVENT_BY_CHANCE", "It may fire of its own accord on any day its conditions hold.")));
		if (sources.Count > 0)
		{
			// One more than those named is named too: never "and one others".
			List<List<CWikiRun>> named = sources.Take(sources.Count == Named + 1 ? Named + 1 : Named).ToList();
			if (sources.Count > Named + 1)
			{
				named.Add(Plain(w.Text("WIKI_N_OTHERS", "$N$ others", ("N", w.Count(sources.Count - Named)))));
			}
			runs.Add(CWikiRun.Plain(" "));
			runs.AddRange(w.Runs(e.IsTriggeredOnly ? "WIKI_EVENT_FIRED_BY" : "WIKI_EVENT_ALSO_FIRED_BY",
				e.IsTriggeredOnly ? "In the game's files it is fired by $SOURCES$." : "In the game's files it is also fired by $SOURCES$.", ("SOURCES", List(w, named))));
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_BACKGROUND", "Background"));
		section.Text(runs);
		page.Sections.Add(section);
	}

	/// <summary>The events, by their options or their immediate blocks, and the decisions whose effects fire an event, in the files' order.</summary>
	private static List<List<CWikiRun>> Sources(CWikiRecord r, int id)
	{
		CWikiWords w = r.Words;
		var sources = new List<List<CWikiRun>>();
		var seen = new HashSet<int>();
		foreach (CEvent other in r.State.Events)
		{
			if (other.Id != id && (Fires(other.Immediate.Effects, id) || other.Options.Any(o => Fires(o.Effects, id))) && seen.Add(other.Id))
			{
				sources.Add(Join(Plain(w.Text("WIKI_EVENT_THE_EVENT", "the event") + " "), Quoted(Link(r, other.Id))));
			}
		}
		foreach (CDecision decision in r.State.Decisions)
		{
			if (Fires(decision.Effects, id))
			{
				// A link where the decision has a page of its own.
				sources.Add(Join(Plain(w.Text("WIKI_EVENT_THE_DECISION", "the decision") + " "), Quoted(CWikiDecisionPage.Link(r, decision.Name))));
			}
		}
		return sources;
	}

	private static List<CWikiRun> Quoted(List<CWikiRun> runs) => Join(Plain("“"), runs, Plain("”"));

	/// <summary>Whether effects, at any depth, fire an event by its id.</summary>
	private static bool Fires(IEnumerable<CEffect> effects, int id) =>
		effects.Any(x => (x.Keyword is "country_event" or "province_event" && CConditions.WholeOf(x.Argument.Amount) == id) || Fires(x.Children, id)
			|| (x.Otherwise is { } otherwise && Fires(otherwise, id)));

	/// <summary>The events effects fire, at any depth, in order, each once.</summary>
	internal static List<int> Fired(IEnumerable<CEffect> effects)
	{
		var ids = new List<int>();
		void Walk(IEnumerable<CEffect> list)
		{
			foreach (CEffect x in list)
			{
				if (x.Keyword is "country_event" or "province_event" && (int)CConditions.WholeOf(x.Argument.Amount) is var fired && !ids.Contains(fired))
				{
					ids.Add(fired);
				}
				Walk(x.Children);
				if (x.Otherwise is { } otherwise)
				{
					Walk(otherwise);
				}
			}
		}
		Walk(effects);
		return ids;
	}

	/// <summary>The event: its text as its window shows it, a paragraph a paragraph of the file.</summary>
	private static void AddText(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings)
	{
		if (string.IsNullOrWhiteSpace(e.Description))
		{
			return;
		}
		string text = Agreed(r, e.Description, firings);
		if (text.Length == 0)
		{
			return;
		}
		var section = new CWikiSection(r.Words.Text("WIKI_SECTION_THE_EVENT", "The event"));
		foreach (string paragraph in text.Split('\n').Select(p => p.Trim()).Where(p => p.Length > 0))
		{
			section.Text(Plain(paragraph));
		}
		page.Sections.Add(section);
	}

	/// <summary>Its options in the file's order, a bullet each, the one chosen in bold - or how often each was, for one fired again. None for one option.</summary>
	private static void AddOptions(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings)
	{
		if (e.Options.Count < 2)
		{
			return;
		}
		CWikiWords w = r.Words;
		var chosen = Chosen(e, firings).ToDictionary(p => p.Option, p => p.Times);
		var list = new CWikiList();
		for (int option = 0; option < e.Options.Count; option++)
		{
			string name = OptionName(r, e, option, firings);
			if (!chosen.TryGetValue(option, out int times))
			{
				list.Items.Add(Plain(name));
			}
			else if (firings.Count == 1)
			{
				list.Items.Add(new List<CWikiRun> { new(name, Bold: true), new(" — " + w.Text("WIKI_EVENT_CHOSEN_MARK", "chosen"), Muted: true) });
			}
			else
			{
				list.Items.Add(new List<CWikiRun> { new(name, Bold: true), new(" — " + w.Text("WIKI_EVENT_CHOSEN_TIMES", "chosen $N$", ("N", w.Times(times))), Muted: true) });
			}
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_OPTIONS", "Options"));
		section.Blocks.Add(new CWikiBlock { List = list });
		page.Sections.Add(section);
	}

	/// <summary>
	/// Consequences: what its immediate block did as it fired, and what the option chosen did - each option chosen, under its
	/// name where there were several - a bullet a line, as its script writes it, never reckoned against the game as it stands
	/// (<see cref="CScriptWords.AsWritten"/>); a date it names counted from the day it was answered, the first time where it
	/// was answered so more than once. Then the events it fires, each a link.
	/// </summary>
	private static void AddConsequences(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_SECTION_CONSEQUENCES", "Consequences"));
		var fires = new List<int>();
		CWikiEventFiring first = firings[0];
		List<CWikiRun>? immediate = null;
		if (Effects(r, e.Immediate.Effects, first, first.Hour) is { Items.Count: > 0 } atOnce)
		{
			immediate = Plain(w.Text("WIKI_EVENT_AS_IT_FIRED", "As it fired:"));
			section.Text(immediate);
			section.Blocks.Add(new CWikiBlock { List = atOnce, Note = firings.Count > 1 ? AsWorded(r, first, first.Hour) : null });
			fires.AddRange(Fired(e.Immediate.Effects));
		}
		List<(int Option, int Times)> chosen = Chosen(e, firings).OrderBy(p => p.Option).ToList();
		var said = chosen.Select(p =>
		{
			CWikiEventFiring answered = firings.First(f => f.Option == p.Option);
			return (p.Option, p.Times, Answered: answered, Lines: Effects(r, e.Options[p.Option].Effects, answered, answered.Answered));
		}).ToList();
		foreach (var p in said)
		{
			fires.AddRange(Fired(e.Options[p.Option].Effects).Where(id => !fires.Contains(id)));
		}
		// Options none of which says anything - flags, variables, a mod's counters - one sentence, not one each.
		if (said.Count > 0 && immediate is null && said.All(p => p.Lines is null))
		{
			section.Text(Plain(said.Count == 1 ? w.Text("WIKI_EVENT_SAYS_NOTHING", "Its effects tell nothing of themselves.")
				: w.Text("WIKI_EVENT_NONE_SAYS", "The effects of its options tell nothing of themselves.")));
			said.Clear();
		}
		foreach (var p in said)
		{
			if (said.Count > 1 || immediate is not null)
			{
				string name = e.Options.Count > 1 ? "“" + OptionName(r, e, p.Option, firings) + "”" : w.Text("WIKI_EVENT_ITS_OPTION", "Its option");
				section.Blocks.Add(new CWikiBlock
				{
					Subheading = firings.Count > 1 ? w.Text("WIKI_EVENT_OPTION_TIMES", "$OPTION$, chosen $N$", ("OPTION", name), ("N", w.Times(p.Times))) : name,
				});
			}
			if (p.Lines is { } lines)
			{
				section.Blocks.Add(new CWikiBlock { List = lines, Note = firings.Count > 1 ? AsWorded(r, p.Answered, p.Answered.Answered) : null });
			}
			else
			{
				section.Text(Plain(w.Text("WIKI_EVENT_SAYS_NOTHING", "Its effects tell nothing of themselves.")));
			}
		}
		if (fires.Count > 0)
		{
			section.Text(w.Runs("WIKI_EVENT_FIRES", "Events it fires: $EVENTS$.", ("EVENTS", List(w, fires.Select(id => Link(r, id))))));
		}
		if (section.Blocks.Count > 0)
		{
			page.Sections.Add(section);
		}
	}

	/// <summary>Under effects worded for one of several firings: "As worded for Yunnan on 11 January 1936, the first time."</summary>
	private static string AsWorded(CWikiRecord r, CWikiEventFiring firing, long hour) => firing.Country.Length > 0
		? r.Words.Text("WIKI_EVENT_AS_WORDED_FOR", "As worded for $C$ on $DATE$, the first time.", ("C", CWikiWarPage.NameText(r, firing.Country)), ("DATE", r.Words.Date(hour)))
		: r.Words.Text("WIKI_EVENT_AS_WORDED", "As worded on $DATE$, the first time.", ("DATE", r.Words.Date(hour)));

	/// <summary>
	/// Effects as their script writes them, a bullet a line, for the country and province of a firing, worded as on the hour
	/// given; null where they say nothing.
	/// </summary>
	internal static CWikiList? Effects(CWikiRecord r, IReadOnlyList<CEffect> effects, CWikiEventFiring firing, long hour)
	{
		if (effects.Count == 0)
		{
			return null;
		}
		var words = new CScriptWords(r.Words.Game, r.State, null)
		{
			Today = CWikiRecord.DateOf(hour),
			TodayHour = (int)(hour % CGameState.HoursPerDay),
			AsWritten = true,
			// The Wiki's own words where the original's leave a reader guessing: "Germany loses 10 in neutrality."
			Prose = (key, english) => r.Words.Text(key, english),
		};
		var scope = CEventScope.Start(firing.Country.Length > 0 ? new CCountryTag(firing.Country) : null, firing.Province);
		string text = CWikiRecord.Clean(CEffectText.For(words, effects, scope));
		var list = new CWikiList { Cap = 15 };
		foreach (string line in text.Split('\n'))
		{
			// The original's indents and the spaces of a name it left empty, each one space.
			string said = System.Text.RegularExpressions.Regex.Replace(line.Trim(), @"\s{2,}", " ");
			if (said.Length > 0)
			{
				list.Items.Add(Plain(said));
			}
		}
		return list.Items.Count > 0 ? list : null;
	}

	/// <summary>Every firing, a row each in time order - where it fired more than once: the date, the country, the province, the option, who chose.</summary>
	private static void AddFirings(CWikiRecord r, CWikiPage page, CEvent e, List<CWikiEventFiring> firings)
	{
		if (firings.Count < 2)
		{
			return;
		}
		CWikiWords w = r.Words;
		bool places = firings.Any(f => f.Province > 0), options = e.Options.Count > 1, by = firings.Any(f => f.By != EEventAnswerer.Unknown);
		var table = new CWikiTable { Sortable = true, Cap = 15 };
		table.Columns.Add((w.Text("WIKI_COL_DATE", "Date"), false));
		table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		if (places)
		{
			table.Columns.Add((w.Text("WIKI_COL_PROVINCE", "Province"), false));
		}
		if (options)
		{
			table.Columns.Add((w.Text("WIKI_COL_CHOICE", "Choice"), false));
		}
		if (by)
		{
			table.Columns.Add((w.Text("WIKI_COL_ANSWERED_BY", "Answered by"), false));
		}
		List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
		foreach (CWikiEventFiring f in firings)
		{
			var cells = new List<List<CWikiRun>> { Plain(w.ShortDate(f.Hour)), f.Country.Length > 0 ? Country(r, f.Country) : Dash() };
			var keys = new List<IComparable> { f.Hour, r.Country(f.Country) };
			if (places)
			{
				cells.Add(f.Province > 0 ? Province(r, f.Province) : Dash());
				keys.Add(f.Province > 0 ? r.Province(f.Province) : "");
			}
			if (options)
			{
				string option = f.Option >= 0 ? Worded(r, e.Options.ElementAtOrDefault(f.Option)?.Name ?? "", f).TrimEnd('.') : "";
				cells.Add(option.Length > 0 ? Plain(option) : Dash());
				keys.Add(option);
			}
			if (by)
			{
				string who = f.Option >= 0 ? Answerer(w, f.By) : "";
				cells.Add(who.Length > 0 ? Plain(who) : Dash());
				keys.Add(who);
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		var section = new CWikiSection(w.Text("WIKI_SECTION_FIRINGS", "Firings"));
		section.Blocks.Add(new CWikiBlock { Table = table });
		page.Sections.Add(section);
	}
}
