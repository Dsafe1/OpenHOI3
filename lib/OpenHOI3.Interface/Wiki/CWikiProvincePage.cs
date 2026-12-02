using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A province's page (<c>docs/mechanics/wiki.md</c>, section 4): its owner and holder, ground, victory points and cores;
/// what happened there - the battles fought on it, the hands it passed through, the pockets named after it, the units
/// lost on it and the events that named it.
/// </summary>
public static class CWikiProvincePage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		if (id <= 0 || id >= r.State.Provinces.Count)
		{
			return null;
		}
		CWikiWords w = r.Words;
		var province = r.State.Province(id);
		string name = r.Province(id);
		string owner = province.Owner?.Value ?? "", controller = province.Controller?.Value ?? "";
		var battles = r.AllBattles().Where(b => r.Eng(b).Province == id).OrderBy(b => r.Eng(b).Start).ToList();
		var control = r.ControlOf(id);
		CPlaythroughTable removed = r.T("unit_removed"), events = r.T("event"), pockets = r.T("pocket_started");
		var lost = Enumerable.Range(0, removed.Count).Where(row => removed[row, CWikiRecord.C(removed, "province")] == id).ToList();
		var told = events.Where(CWikiRecord.C(events, "province"), id);
		var pocketRows = pockets.Where(CWikiRecord.C(pockets, "province"), id);

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Province, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_PROVINCE", "Province"),
			From = owner.Length > 0 ? Join(Plain(w.Text("WIKI_PROVINCE_OF", "A province of ")), Country(r, owner)) : new(),
			Flag = owner.Length > 0 ? owner : null,
			InfoboxTitle = name,
			MapProvince = id,
		};
		if (owner.Length > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_OWNER", "Owner"), Value = Country(r, owner) });
		}
		if (controller.Length > 0 && controller != owner)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_HELD_BY", "Occupied by"), Value = Country(r, controller) });
		}
		if (province.Terrain is { } terrain)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TERRAIN", "Terrain"), Value = Plain(w.Game(terrain.Name)) });
		}
		if (province.Points > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_POINTS", "Victory points"), Value = Plain(province.Points.ToString()) });
		}
		if (province.Cores.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_CORES", "Core of"),
				Value = List(w, province.Cores.Select(c => Country(r, c.Value))) });
		}
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(battles.Count.ToString()) });

		page.Lead.AddRange(province.IsSea
			? w.Runs("WIKI_SEA_LEAD", "$NAME$ is a sea zone. ", ("NAME", Bold(name)))
			: w.Runs("WIKI_PROVINCE_LEAD", "$NAME$ is a province$OF$$POINTS$. ", ("NAME", Bold(name)),
				("OF", owner.Length > 0 ? Join(Plain(w.Text("WIKI_OF", " of ")), Prose(r, owner)) : new()),
				("POINTS", Plain(province.Points > 0 ? w.Text("WIKI_PROVINCE_POINTS", ", worth $N$ victory points", ("N", province.Points.ToString())) : ""))));
		if (controller.Length > 0 && controller != owner)
		{
			page.Lead.AddRange(w.Runs("WIKI_PROVINCE_HELD", "It is occupied by $C$. ", ("C", Prose(r, controller))));
		}
		page.Lead.AddRange(Plain(CWikiWords.Capital(w.Text("WIKI_PROVINCE_RECORD", "$B$ fought there, and $HANDS$.",
			("B", battles.Count == 1 ? w.Text("WIKI_ONE_BATTLE_WAS", "one battle was") : w.Text("WIKI_N_BATTLES_WERE", "$N$ battles were", ("N", w.CountNone(battles.Count)))),
			("HANDS", control.Count == 0 ? w.Text("WIKI_NEVER_CHANGED_HANDS", "it never changed hands")
				: w.Text("WIKI_CHANGED_HANDS", "it changed hands $N$", ("N", w.Times(control.Count))))))));

		if (battles.Count > 0)
		{
			var table = new CWikiTable { Sortable = true };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false),
				(w.Text("WIKI_COL_ATTACKERS", "Attackers"), false), (w.Text("WIKI_COL_DEFENDERS", "Defenders"), false), (w.Text("WIKI_COL_VICTOR", "Victor"), false) });
			foreach (int battle in battles)
			{
				var list = r.EngagementsOf(battle);
				int victor = r.Victor(battle);
				string a = r.CampCountries(battle, 1).FirstOrDefault() ?? "", d = r.CampCountries(battle, 2).FirstOrDefault() ?? "";
				string v = victor == 1 ? r.Adjective(a) : victor == 2 ? r.Adjective(d) : "–";
				long end = list.Max(e => r.Eng(e).End);
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(w.Span(r.Eng(list[0]).Start, end)), Country(r, a), Country(r, d), Plain(v) }, false));
				table.Keys.Add(new System.IComparable[] { r.BattleName(battle), r.Eng(list[0]).Start, r.Country(a), r.Country(d), v });
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		// A change of hands or two is told; more are a table.
		if (control.Count is > 0 and <= 2)
		{
			var hands = new List<CWikiRun>();
			foreach ((long hour, string from, string to) in control)
			{
				hands.AddRange(w.Runs("WIKI_PROVINCE_CHANGE", "On $DATE$ it passed from $FROM$ to $TO$. ", ("DATE", Plain(w.Date(hour))), ("FROM", Prose(r, from)), ("TO", Prose(r, to))));
			}
			page.Sections.Add(new CWikiSection(w.Text("WIKI_SECTION_HANDS", "Changes of hands")).Text(hands));
		}
		else if (control.Count > 2)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_DATE", "Date"), false), (w.Text("WIKI_COL_FROM", "From"), false), (w.Text("WIKI_COL_TO", "To"), false) });
			foreach ((long hour, string from, string to) in control)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Plain(w.Date(hour)), Country(r, from), Country(r, to) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_HANDS", "Changes of hands"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		if (pocketRows.Count > 0 || lost.Count > 0 || told.Count > 0)
		{
			var section = new CWikiSection(w.Text("WIKI_SECTION_ALSO_HERE", "Pockets, units lost and events"));
			foreach (int row in pocketRows)
			{
				section.Text(Join(Plain("• "), new List<CWikiRun> { new(CWikiPocketPage.Name(r, row),
					new CWikiAddress(EWikiKind.Pocket, pockets[row, CWikiRecord.C(pockets, "pocket")].ToString())) },
					Plain(", " + w.Date(pockets[row, CWikiRecord.C(pockets, "formed")]))));
			}
			foreach (int row in lost.Take(30))
			{
				section.Text(Join(Plain("• "), Unit(r, removed[row, CWikiRecord.C(removed, "unit")]),
					Plain(" " + w.Text("WIKI_LOST_HERE", "– $WHY$, $DATE$", ("WHY", CWikiUnitPage.Why(w, (EUnitRemoval)removed[row, CWikiRecord.C(removed, "reason")])),
						("DATE", w.Date(removed.Hours[row]))))));
			}
			foreach (int row in told.Take(30))
			{
				string tag = r.Text(events[row, CWikiRecord.C(events, "country")]);
				(string title, string? body) = r.EventText(events[row, CWikiRecord.C(events, "event")], tag, id);
				section.Text(Join(Plain("• "), Country(r, tag), Plain(": "), new List<CWikiRun> { new CWikiRun(title, Detail: body) },
					Plain(", " + w.Date(events.Hours[row]))));
			}
			page.Sections.Add(section);
		}
		return page;
	}
}
