using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A ship's page (<c>docs/mechanics/wiki.md</c>, section 4): its class, country, the fleets it sailed in, the battles
/// its fleets fought while it was in them, the ships it sank, and its fate - each from the record's brigades and
/// sinkings (<c>brigade_created</c>, <c>brigade_moved</c>, <c>ship_sunk</c>).
/// </summary>
public static class CWikiShipPage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable created = r.T("brigade_created"), moved = r.T("brigade_moved"), sunk = r.T("ship_sunk"), units = r.T("battle_unit");
		int made = created.Where(CWikiRecord.C(created, "brigade"), id).FirstOrDefault(-1);
		int lost = sunk.Where(CWikiRecord.C(sunk, "brigade"), id).FirstOrDefault(-1);
		if (made < 0 && lost < 0)
		{
			return null;
		}
		string name = r.ShipName(id);
		string type = r.Brigade(id).Type;
		string owner = made >= 0 ? r.Text(created[made, CWikiRecord.C(created, "owner")]) : r.Text(sunk[lost, CWikiRecord.C(sunk, "owner")]);
		long since = made >= 0 ? created.Hours[made] : -1;

		// Its fleets, each from the hour it joined.
		var fleets = new List<(long From, int Fleet)>();
		if (made >= 0)
		{
			fleets.Add((since, created[made, CWikiRecord.C(created, "unit")]));
		}
		foreach (int row in moved.Where(CWikiRecord.C(moved, "brigade"), id))
		{
			fleets.Add((moved.Hours[row], moved[row, CWikiRecord.C(moved, "to")]));
		}
		long end = lost >= 0 ? sunk.Hours[lost] : long.MaxValue;
		int FleetAt(long hour) => fleets.LastOrDefault(f => f.From <= hour).Fleet;

		// The battles its fleets fought while it sailed in them.
		var battles = new List<int>();
		foreach ((long from, int fleet) in fleets)
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "unit"), fleet))
			{
				int engagement = units[row, CWikiRecord.C(units, "battle")];
				if (r.IsEngagement(engagement) && r.Eng(engagement).Start >= from && r.Eng(engagement).Start <= end && FleetAt(r.Eng(engagement).Start) == fleet)
				{
					battles.Add(r.BattleOf(engagement));
				}
			}
		}
		battles = battles.Distinct().OrderBy(b => r.Eng(b).Start).ToList();
		var kills = sunk.Where(CWikiRecord.C(sunk, "by"), id);

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Ship, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_SHIP", "Ship"),
			From = Join(Plain(w.Text("WIKI_SHIP_OF", "A ship of ")), Country(r, owner)),
			Flag = owner,
			InfoboxTitle = name,
			Picture = type.Length > 0 ? "GFX_counter_" + type : null,
			PictureSymbol = true,
			// Where its fleet - the last it sailed in - was last seen.
			MapProvince = fleets.Count > 0 ? r.LastPlace(fleets[^1].Fleet) : 0,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TYPE", "Type"), Value = Plain(type.Length > 0 ? w.Game(type) : "–") });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_IN_SERVICE", "In service"),
			Value = Plain(since <= 0 ? w.Text("WIKI_AT_START", "at the start") : w.Date(since)) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_BATTLES", "Battles"), Value = Plain(battles.Count.ToString()) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SANK", "Ships sunk"), Value = Plain(kills.Count.ToString()) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_FATE", "Fate"),
			Value = Plain(lost >= 0 ? w.Text("WIKI_SUNK_ON", "Sunk, $DATE$", ("DATE", w.Date(sunk.Hours[lost]))) : w.Text("WIKI_IN_SERVICE", "In service")) });

		// Told as an encyclopedia tells a ship: present while it sails, its class in lower case, its country as running text.
		string cls = type.Length > 0 ? w.Game(type).ToLowerInvariant() : w.Text("WIKI_SHIP_LOWER", "ship");
		string adjective = r.Adjective(owner);
		page.Lead.AddRange(w.Runs(lost >= 0 ? "WIKI_SHIP_LEAD_WAS" : "WIKI_SHIP_LEAD", lost >= 0 ? "$NAME$ was $A$ $ADJ$ $CLASS$, $SINCE$. " : "$NAME$ is $A$ $ADJ$ $CLASS$, $SINCE$. ",
			("NAME", Bold(name)), ("A", Plain(w.A(adjective))), ("ADJ", Plain(adjective)), ("CLASS", Plain(cls)),
			("SINCE", Plain(since <= 0 || r.AtStart(since) ? w.Text("WIKI_SHIP_AT_START", "in service since before the war") : w.Text("WIKI_SHIP_SINCE", "in service since $DATE$", ("DATE", w.Date(since)))))));
		var fleetIds = fleets.Select(f => f.Fleet).Distinct().ToList();
		if (fleetIds.Count > 0)
		{
			// Its last fleet named, the others counted: the dated list is below.
			page.Lead.AddRange(fleetIds.Count == 1
				? w.Runs("WIKI_SHIP_FLEET", "It sailed with the $FLEET$. ", ("FLEET", Unit(r, fleetIds[0])))
				: w.Runs("WIKI_SHIP_FLEETS", "It sailed with the $FLEET$ and $N$. ", ("FLEET", Unit(r, fleetIds[^1])),
					("N", Plain(w.Counted(fleetIds.Count - 1, "WIKI_N_OTHER_FLEETS", "other fleet", "other fleets")))));
		}
		page.Lead.AddRange(Plain(w.Text("WIKI_SHIP_RECORD", "Its fleets fought $N$ while it was with them, and it sank $K$. ",
			("N", w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles", none: true)),
			("K", w.Counted(kills.Count, "WIKI_N_SHIPS", "ship", "ships", none: true)))));
		if (lost >= 0)
		{
			int battle = sunk[lost, CWikiRecord.C(sunk, "battle")];
			int by = sunk[lost, CWikiRecord.C(sunk, "by")];
			page.Lead.AddRange(w.Runs("WIKI_SHIP_SUNK", "It was sunk on $DATE$$BATTLE$$BY$.",
				("DATE", Plain(w.Date(sunk.Hours[lost]))),
				("BATTLE", battle != 0 && r.IsEngagement(battle) ? Join(Plain(w.Text("WIKI_AT_THE", " at the ")), Battle(r, battle)) : new()),
				("BY", by != 0 ? Join(Plain(w.Text("WIKI_BY", " by ")), Ship(r, by)) : new())));
		}

		// Its battles: its side's result, and what it sank in each.
		var sankIn = kills.Where(row => sunk[row, CWikiRecord.C(sunk, "battle")] != 0 && r.IsEngagement(sunk[row, CWikiRecord.C(sunk, "battle")]))
			.GroupBy(row => r.BattleOf(sunk[row, CWikiRecord.C(sunk, "battle")])).ToDictionary(g => g.Key, g => g.ToList());
		if (battles.Count > 0)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_BATTLE", "Battle"), false), (w.Text("WIKI_COL_DATES", "Dates"), false), (w.Text("WIKI_COL_RESULT", "Result"), false),
				(w.Text("WIKI_COL_SANK", "Sank"), false) });
			foreach (int battle in battles)
			{
				// Its side: the side its fleet fought on there.
				int camp = 0;
				foreach (int n in r.EngagementsOf(battle))
				{
					int row = units.Where(CWikiRecord.C(units, "battle"), n).FirstOrDefault(x => fleetIds.Contains(units[x, CWikiRecord.C(units, "unit")]), -1);
					if (row >= 0)
					{
						camp = r.Camp(n, units[row, CWikiRecord.C(units, "side")]);
						break;
					}
				}
				var sank = sankIn.TryGetValue(battle, out var victims) ? victims : new List<int>();
				var named = sank.Select(row => sunk[row, CWikiRecord.C(sunk, "brigade")]).Where(v => r.Brigade(v).Name.Length > 0).Select(v => Ship(r, v)).ToList();
				int unnamed = sank.Count - named.Count;
				var cell = List(w, named);
				if (unnamed > 0)
				{
					cell = Join(cell, Plain((named.Count > 0 ? w.Text("WIKI_AND_PLAIN_SHORT", " and ") : "") + w.Counted(unnamed, "WIKI_N_OTHER_SHIPS", "other ship", "other ships")));
				}
				table.Rows.Add((new List<List<CWikiRun>> { Battle(r, battle), Plain(w.Span(r.Eng(battle).Start, r.BattleEnd(battle))),
					Plain(camp == 0 ? CWikiBattlesPage.VictorName(r, battle) : CWikiUnitPage.Result(r, battle, camp)), cell.Count == 0 ? Plain("–") : cell }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		// Ships it sank outside any battle, as raiders do convoys.
		var elsewhere = kills.Where(row => sunk[row, CWikiRecord.C(sunk, "battle")] == 0 || !r.IsEngagement(sunk[row, CWikiRecord.C(sunk, "battle")])).ToList();
		if (elsewhere.Count > 0)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_SHIP", "Ship"), false), (w.Text("WIKI_COL_COUNTRY", "Country"), false), (w.Text("WIKI_COL_TYPE", "Type"), false),
				(w.Text("WIKI_COL_DATE", "Date"), false) });
			foreach (int row in elsewhere)
			{
				int victim = sunk[row, CWikiRecord.C(sunk, "brigade")];
				table.Rows.Add((new List<List<CWikiRun>> { Ship(r, victim), Country(r, r.Text(sunk[row, CWikiRecord.C(sunk, "owner")])),
					Plain(w.Game(r.Text(sunk[row, CWikiRecord.C(sunk, "type")]))), Plain(w.Date(sunk.Hours[row])) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_SANK_ELSEWHERE", "Ships sunk outside battle"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(section);
		}
		// The fleets it sailed with, and when it joined each.
		if (fleets.Count > 1)
		{
			var table = new CWikiTable();
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_FLEET", "Fleet"), false), (w.Text("WIKI_COL_JOINED", "Joined"), false) });
			foreach ((long from, int fleet) in fleets)
			{
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, fleet), Plain(from <= 0 || r.AtStart(from) ? w.Text("WIKI_AT_THE_START", "In service at the start") : w.Date(from)) }, false));
			}
			var section = new CWikiSection(w.Text("WIKI_SECTION_FLEETS", "Fleets"));
			section.Blocks.Add(new CWikiBlock { Table = table });
			page.Statistics.Add(section);
		}
		return page;
	}
}
