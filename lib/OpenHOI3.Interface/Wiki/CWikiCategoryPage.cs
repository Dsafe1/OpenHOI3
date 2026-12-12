using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A category's page, <c>wiki://category/&lt;key&gt;</c> (<c>docs/mechanics/wiki.md</c>, section 4): what it holds and how
/// many, then its members in a sortable table, the weightiest first - a battle's row its dates, place, victor and men lost,
/// a commander's his country, service, skill and battles led, and so for each kind of member. And the rows each kind's
/// table has, which the list articles share (<see cref="CWikiListPage"/>).
/// </summary>
public static class CWikiCategoryPage
{
	/// <summary>How many rows a member table draws before "Show all".</summary>
	public const int Shown = 25;

	public static CWikiPage? Build(CWikiCategories categories, string key)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		if (categories.Title(key) is not { } title || categories.Says(key) is not { } says)
		{
			return null;
		}
		IReadOnlyList<CWikiAddress> members = categories.Members(key);
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Category, key), title)
		{
			Kind = w.Text("WIKI_KIND_CATEGORY", "Category"),		};
		page.Lead.AddRange(says);
		page.Lead.Add(CWikiRun.Plain(" " + (members.Count switch
		{
			0 => w.Text("WIKI_CAT_EMPTY", "No page is in it yet."),
			1 => w.Text("WIKI_CAT_ONE", "One page is in it."),
			<= CWikiCategories.Most => w.Text("WIKI_CAT_N", "$N$ pages are in it.", ("N", CWikiWords.Capital(w.Count(members.Count)))),
			_ => w.Text("WIKI_CAT_N_MOST", "$N$ pages are in it; the $MOST$ that count most are listed.", ("N", CWikiWords.Figure(members.Count)),
				("MOST", CWikiWords.Figure(CWikiCategories.Most))),
		})));
		if (members.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_CAT_PAGES", "Pages in this category"));
			section.Blocks.Add(new CWikiBlock { Table = Table(categories, members.Take(CWikiCategories.Most).ToList(), slim: false) });
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// Members of one kind in a sortable table, in the order given: each kind's row (<see cref="Row"/>), with a rank and a
	/// figure before and after it for a list article; <paramref name="slim"/> its name and what places it alone.
	/// </summary>
	public static CWikiTable Table(CWikiCategories categories, IReadOnlyList<CWikiAddress> members, bool slim,
		string? figureHeading = null, IReadOnlyList<long>? figures = null)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		var table = new CWikiTable { Sortable = true, Cap = Shown };
		EWikiKind kind = members.Count > 0 ? members[0].Kind : EWikiKind.Battle;
		// As of a past day before any month was counted, a country's industry is not known: its column left out.
		if (kind == EWikiKind.Country && r.Past && CWikiAsOf.IcCounted(r) is null)
		{
			slim = true;
		}
		bool ranked = figures is not null;
		if (ranked)
		{
			table.Columns.Add((w.Text("WIKI_COL_RANK", "#"), true));
		}
		table.Columns.AddRange(Columns(r, kind, slim));
		if (ranked)
		{
			table.Columns.Add((figureHeading ?? "", true));
		}
		for (int i = 0; i < members.Count; i++)
		{
			(List<List<CWikiRun>> cells, List<IComparable> keys) = Row(categories, members[i], slim);
			if (ranked)
			{
				cells.Insert(0, Plain(CWikiWords.Figure(i + 1)));
				keys.Insert(0, i + 1);
				cells.Add(Plain(CWikiWords.Figure(figures![i])));
				keys.Add(figures[i]);
			}
			table.Rows.Add((cells, false));
			table.Keys.Add(keys.ToArray());
		}
		return table;
	}

	/// <summary>The columns of a kind's rows: its name first, then what tells it apart.</summary>
	private static IEnumerable<(string, bool)> Columns(CWikiRecord r, EWikiKind kind, bool slim)
	{
		CWikiWords w = r.Words;
		string country = w.Text("WIKI_COL_COUNTRY", "Country");
		// A country's industry: today's, or as of a past day the last month's count by then, dated (CWikiAsOf.Ic).
		string ic = CWikiAsOf.IcCounted(r) is { } month ? w.Text("WIKI_COL_IC_COUNTED", "IC ($DATE$)", ("DATE", w.Date(month))) : w.Text("WIKI_COL_IC", "IC");
		return (kind, slim) switch
		{
			(EWikiKind.Battle, false) => new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
				(w.Text("WIKI_COL_LOCATION", "Location"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false), (w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) },
			(EWikiKind.Battle, true) => new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false) },
			(EWikiKind.Campaign, _) => new[] { (w.Text("WIKI_COL_CAMPAIGN", "Campaign"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true) },
			(EWikiKind.War, _) => new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_BEGAN", "Began"), false) },
			(EWikiKind.Country, false) => new[] { (country, false), (ic, true) },
			(EWikiKind.Country, true) => new[] { (country, false) },
			(EWikiKind.Leader, false) => new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (country, false), (w.Text("WIKI_COL_SERVICE", "Service"), false),
				(w.Text("WIKI_COL_SKILL", "Skill"), true), (w.Text("WIKI_COL_BATTLES_LED", "Battles led"), true) },
			(EWikiKind.Leader, true) => new[] { (w.Text("WIKI_COL_COMMANDER", "Commander"), false), (country, false), (w.Text("WIKI_COL_BATTLES_LED", "Battles led"), true) },
			(EWikiKind.Unit, false) => new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (country, false), (w.Text("WIKI_COL_TYPE", "Type"), false),
				(w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_FATE", "Fate"), false) },
			(EWikiKind.Unit, true) => new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (country, false), (w.Text("WIKI_COL_TYPE", "Type"), false) },
			(EWikiKind.Ship, _) => new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (country, false), (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_FATE", "Fate"), false) },
			(EWikiKind.Event, _) => new[] { (w.Text("WIKI_COL_EVENT", "Event"), false), (w.Text("WIKI_COL_FIRST_FIRED", "First fired"), false), (country, false),
				(w.Text("WIKI_COL_FIRED", "Fired"), true) }.Take(slim ? 2 : 4),
			(EWikiKind.Decision, _) => new[] { (w.Text("WIKI_COL_DECISION", "Decision"), false), (w.Text("WIKI_COL_FIRST_TAKEN", "First taken"), false), (country, false),
				(w.Text("WIKI_COL_TIMES", "Times"), true) }.Take(slim ? 2 : 4),
			_ => new[] { (w.Text("WIKI_COL_ENCIRCLEMENT", "Encirclement"), false), (w.Text("WIKI_COL_FORMED", "Formed"), false),
				(w.Text("WIKI_COL_TRAPPED", "Trapped"), false), (w.Text("WIKI_COL_MEN", "Men"), true) }.Take(slim ? 3 : 4),
		};
	}

	/// <summary>A member's row - its cells and the keys its columns sort by - as <see cref="Columns"/> heads it.</summary>
	private static (List<List<CWikiRun>> Cells, List<IComparable> Keys) Row(CWikiCategories categories, CWikiAddress member, bool slim)
	{
		CWikiRecord r = categories.Record;
		CWikiWords w = r.Words;
		int.TryParse(member.Id, NumberStyles.None, CultureInfo.InvariantCulture, out int id);
		List<CWikiRun> Dash() => new() { new CWikiRun("–", Muted: true) };
		List<CWikiRun> Count(long n) => n == 0 ? Dash() : Plain(CWikiWords.Figure(n));
		switch (member.Kind)
		{
			case EWikiKind.Battle:
			{
				long start = r.Eng(id).Start, men = r.LandMenLost(id);
				string victor = CWikiBattlesPage.VictorName(r, id);
				var cells = new List<List<CWikiRun>> { Battle(r, id), Plain(r.BattleDates(id)) };
				var keys = new List<IComparable> { r.BattleName(id), start };
				if (!slim)
				{
					cells.Add(Province(r, r.Eng(id).Province));
					keys.Add(r.Province(r.Eng(id).Province));
				}
				cells.Add(CWikiBattlesPage.VictorCell(r, id));
				keys.Add(victor);
				if (!slim)
				{
					cells.Add(r.Eng(id).Kind == ECombatKind.Land ? Count(men) : Dash());
					keys.Add(men);
				}
				return (cells, keys);
			}
			case EWikiKind.Campaign when r.Campaign(id) is { } c:
				return (new() { CWikiBattlesPage.CampaignLink(r, c), Plain(r.CampaignDates(c, cell: true)), Count(c.Battles.Count) },
					new() { c.Display, c.Engagements[0].Start, c.Battles.Count });
			case EWikiKind.War:
			{
				long begun = categories.WarBegun(id);
				return (new() { War(r, id), Plain(begun < 0 ? w.Text("WIKI_AT_THE_START_CELL", "At the start") : w.ShortDate(begun)) },
					new() { r.WarName(id), begun });
			}
			case EWikiKind.Country:
			{
				long ic = r.State.Country(new OpenHOI3.Sim.Countries.CCountryTag(member.Id)) is { } held ? CWikiAsOf.Ic(r, held) : 0;
				return slim ? (new() { Country(r, member.Id) }, new() { r.Country(member.Id) })
					: (new() { Country(r, member.Id), Count(ic) }, new() { r.Country(member.Id), ic });
			}
			case EWikiKind.Leader:
			{
				r.State.Leaders.TryGetValue(id, out var leader);
				string tag = leader is null ? "" : CWikiAsOf.LeaderCountry(r, leader);
				int led = categories.Led(id).Count;
				var cells = new List<List<CWikiRun>> { Leader(r, id), CWikiWarPage.FlagCell(r, tag) };
				var keys = new List<IComparable> { r.Leader(id), r.Country(tag) };
				if (!slim)
				{
					string service = leader is null ? "" : CWikiWords.Capital(CWikiWarPage.Service(w, leader.Type));
					cells.Add(Plain(service));
					keys.Add(service);
					int skill = leader is null ? 0 : CWikiAsOf.Skill(r, leader);
					cells.Add(Plain(CWikiWords.Figure(skill)));
					keys.Add(skill);
				}
				cells.Add(Count(led));
				keys.Add(led);
				return (cells, keys);
			}
			case EWikiKind.Unit:
			{
				string owner = categories.LastOwner(id);
				string type = CWikiWords.Capital(CWikiUnitPage.KindName(w, r.UnitKind(id)));
				var cells = new List<List<CWikiRun>> { Unit(r, id), CWikiWarPage.FlagCell(r, owner), Plain(type) };
				var keys = new List<IComparable> { r.UnitName(id), r.Country(owner), type };
				if (!slim)
				{
					CPlaythroughTable created = r.T("unit_created"), removed = r.T("unit_removed");
					int made = created.Where(CWikiRecord.C(created, "unit"), id).FirstOrDefault(-1);
					int gone = removed.Where(CWikiRecord.C(removed, "unit"), id).LastOrDefault(-1);
					long from = made < 0 ? -1 : created.Hours[made];
					cells.Add(Plain(CWikiUnitPage.Begun(r, from)));
					keys.Add(from);
					string fate = gone < 0 ? "" : w.Text("WIKI_CAT_FATE", "$WHY$, $DATE$", ("WHY", CWikiUnitPage.Why(w, (EUnitRemoval)removed[gone, CWikiRecord.C(removed, "reason")])),
						("DATE", w.ShortDate(removed.Hours[gone])));
					cells.Add(fate.Length == 0 ? Dash() : Plain(fate));
					keys.Add(gone < 0 ? long.MaxValue : removed.Hours[gone]);
				}
				return (cells, keys);
			}
			case EWikiKind.Ship:
			{
				CPlaythroughTable created = r.T("brigade_created"), sunk = r.T("ship_sunk");
				int made = created.Where(CWikiRecord.C(created, "brigade"), id).FirstOrDefault(-1);
				int lost = sunk.Where(CWikiRecord.C(sunk, "brigade"), id).FirstOrDefault(-1);
				string owner = made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : lost >= 0 ? r.Text(sunk[lost, CWikiRecord.C(sunk, "owner")]) : "";
				string type = r.Brigade(id).Type is { Length: > 0 } t ? w.Game(t) : "";
				return (new() { Ship(r, id), CWikiWarPage.FlagCell(r, owner), Plain(type),
						lost < 0 ? Dash()
						: r.ShipEnd(lost) is var ending && ending == EUnitRemoval.Sunk ? Plain(w.Text("WIKI_CAT_SUNK_ON", "Sunk, $DATE$", ("DATE", w.ShortDate(sunk.Hours[lost]))))
						: Plain(w.Text("WIKI_CAT_GONE_ON", "$WHY$, $DATE$", ("WHY", CWikiUnitPage.Why(w, ending)), ("DATE", w.ShortDate(sunk.Hours[lost])))) },
					new() { r.ShipName(id), r.Country(owner), type, lost < 0 ? long.MaxValue : sunk.Hours[lost] });
			}
			case EWikiKind.Event when r.EventFirings().TryGetValue(id, out var firings):
			{
				// One country by its flag; several counted.
				var countries = firings.Select(f => f.Country).Where(t => t.Length > 0).Distinct().ToList();
				var cells = new List<List<CWikiRun>> { CWikiEventPage.Link(r, id), Plain(w.ShortDate(firings[0].Hour)) };
				var keys = new List<IComparable> { CWikiEventPage.Name(r, id), firings[0].Hour };
				if (!slim)
				{
					cells.Add(countries.Count == 1 ? CWikiWarPage.FlagCell(r, countries[0]) : countries.Count == 0 ? Dash()
						: Plain(w.Counted(countries.Count, "WIKI_N_COUNTRIES", "country", "countries")));
					keys.Add(countries.Count == 1 ? r.Country(countries[0]) : countries.Count.ToString("D4", CultureInfo.InvariantCulture));
					cells.Add(Count(firings.Count));
					keys.Add(firings.Count);
				}
				return (cells, keys);
			}
			case EWikiKind.Decision when r.DecisionTakings().TryGetValue(member.Id, out var takings):
			{
				// One country by its flag; several counted.
				List<string> countries = CWikiDecisionPage.Countries(takings);
				var cells = new List<List<CWikiRun>> { CWikiDecisionPage.Link(r, member.Id), Plain(w.ShortDate(takings[0].Hour)) };
				var keys = new List<IComparable> { CWikiDecisionPage.Name(r, member.Id), takings[0].Hour };
				if (!slim)
				{
					cells.Add(countries.Count == 1 ? CWikiWarPage.FlagCell(r, countries[0]) : countries.Count == 0 ? Dash()
						: Plain(w.Counted(countries.Count, "WIKI_N_COUNTRIES", "country", "countries")));
					keys.Add(countries.Count == 1 ? r.Country(countries[0]) : countries.Count.ToString("D4", CultureInfo.InvariantCulture));
					cells.Add(Count(takings.Count));
					keys.Add(takings.Count);
				}
				return (cells, keys);
			}
			default:
			{
				CPlaythroughTable started = r.T("pocket_started");
				int row = started.Where(CWikiRecord.C(started, "pocket"), id).FirstOrDefault(-1);
				var cells = new List<List<CWikiRun>>();
				var keys = new List<IComparable>();
				if (row < 0)
				{
					cells.AddRange(new[] { Plain(member.ToString()), Dash(), Dash() });
					keys.AddRange(new IComparable[] { member.ToString(), 0L, "" });
				}
				else
				{
					string name = CWikiPocketPage.Name(r, row), trapped = r.Text(started[row, CWikiRecord.C(started, "country")]);
					long formed = started[row, CWikiRecord.C(started, "formed")];
					cells.AddRange(new[] { new List<CWikiRun> { new(name, member) }, Plain(w.ShortDate(formed)), CWikiWarPage.FlagCell(r, trapped) });
					keys.AddRange(new IComparable[] { name, formed, r.Country(trapped) });
				}
				if (!slim)
				{
					long men = categories.PocketMen(id);
					cells.Add(Count(men));
					keys.Add(men);
				}
				return (cells, keys);
			}
		}
	}
}
