using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A ship's page (<c>docs/mechanics/pedia.md</c>, section 4): its class, country, the fleets it sailed in, the battles
/// its fleets fought while it was in them, the ships it sank, and its fate - each from the record's brigades and
/// sinkings (<c>brigade_created</c>, <c>brigade_moved</c>, <c>ship_sunk</c>).
/// </summary>
public static class CPediaShipPage
{
	public static CPediaPage? Build(CPediaRecord r, int id)
	{
		CPediaWords w = r.Words;
		CPlaythroughTable created = r.T("brigade_created"), moved = r.T("brigade_moved"), sunk = r.T("ship_sunk"), units = r.T("battle_unit");
		int made = created.Where(CPediaRecord.C(created, "brigade"), id).FirstOrDefault(-1);
		int lost = sunk.Where(CPediaRecord.C(sunk, "brigade"), id).FirstOrDefault(-1);
		if (made < 0 && lost < 0)
		{
			return null;
		}
		string name = r.ShipName(id);
		string type = r.Brigade(id).Type;
		string owner = made >= 0 ? r.Text(created[made, CPediaRecord.C(created, "owner")]) : r.Text(sunk[lost, CPediaRecord.C(sunk, "owner")]);
		long since = made >= 0 ? created.Hours[made] : -1;

		// Its fleets, each from the hour it joined.
		var fleets = new List<(long From, int Fleet)>();
		if (made >= 0)
		{
			fleets.Add((since, created[made, CPediaRecord.C(created, "unit")]));
		}
		foreach (int row in moved.Where(CPediaRecord.C(moved, "brigade"), id))
		{
			fleets.Add((moved.Hours[row], moved[row, CPediaRecord.C(moved, "to")]));
		}
		long end = lost >= 0 ? sunk.Hours[lost] : long.MaxValue;
		int FleetAt(long hour) => fleets.LastOrDefault(f => f.From <= hour).Fleet;

		// The battles its fleets fought while it sailed in them.
		var battles = new List<int>();
		foreach ((long from, int fleet) in fleets)
		{
			foreach (int row in units.Where(CPediaRecord.C(units, "unit"), fleet))
			{
				int engagement = units[row, CPediaRecord.C(units, "battle")];
				if (r.IsEngagement(engagement) && r.Eng(engagement).Start >= from && r.Eng(engagement).Start <= end && FleetAt(r.Eng(engagement).Start) == fleet)
				{
					battles.Add(r.BattleOf(engagement));
				}
			}
		}
		battles = battles.Distinct().OrderBy(b => r.Eng(b).Start).ToList();
		var kills = sunk.Where(CPediaRecord.C(sunk, "by"), id);

		var page = new CPediaPage(new CPediaAddress(EPediaKind.Ship, id.ToString()), name)
		{
			Kind = w.Text("OHP_KIND_SHIP", "Ship"),
			From = Join(Plain(w.Text("OHP_SHIP_OF", "A ship of ")), Country(r, owner)),
			Flag = owner,
			InfoboxTitle = name,
			Picture = type.Length > 0 ? "GFX_counter_" + type : null,
			PictureSymbol = true,
			// Where its fleet - the last it sailed in - was last seen.
			MapProvince = fleets.Count > 0 ? r.LastPlace(fleets[^1].Fleet) : 0,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COUNTRY", "Country"), Value = Country(r, owner) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_TYPE", "Type"), Value = Plain(type.Length > 0 ? w.Game(type) : "–") });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_IN_SERVICE", "In service"),
			Value = Plain(since <= 0 ? w.Text("OHP_AT_START", "at the start") : w.Date(since)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BATTLES", "Battles"), Value = Plain(battles.Count.ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SANK", "Ships sunk"), Value = Plain(kills.Count.ToString()) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_FATE", "Fate"),
			Value = Plain(lost >= 0 ? w.Text("OHP_SUNK_ON", "Sunk, $DATE$", ("DATE", w.Date(sunk.Hours[lost]))) : w.Text("OHP_IN_SERVICE", "In service")) });

		page.Lead.AddRange(w.Runs("OHP_SHIP_LEAD", "$NAME$ was a $TYPE$ of $C$, $SINCE$. ",
			("NAME", Bold(name)), ("TYPE", Plain(type.Length > 0 ? w.Game(type) : w.Text("OHP_SHIP_LOWER", "ship"))), ("C", Country(r, owner)),
			("SINCE", Plain(since <= 0 ? w.Text("OHP_SHIP_AT_START", "in service as the record began") : w.Text("OHP_SHIP_SINCE", "in service from $DATE$", ("DATE", w.Date(since)))))));
		if (fleets.Count > 0)
		{
			page.Lead.AddRange(w.Runs("OHP_SHIP_FLEETS", "It sailed in $FLEETS$. ",
				("FLEETS", List(w, fleets.Select(f => f.Fleet).Distinct().Select(f => Unit(r, f))))));
		}
		page.Lead.AddRange(w.Runs("OHP_SHIP_RECORD", "Its fleets fought $N$ while it was with them, and it sank $K$. ",
			("N", Plain(w.Counted(battles.Count, "OHP_N_BATTLES", "battle", "battles", none: true))),
			("K", Plain(w.Counted(kills.Count, "OHP_N_SHIPS", "ship", "ships", none: true)))));
		if (lost >= 0)
		{
			int battle = sunk[lost, CPediaRecord.C(sunk, "battle")];
			int by = sunk[lost, CPediaRecord.C(sunk, "by")];
			page.Lead.AddRange(w.Runs("OHP_SHIP_SUNK", "It was sunk on $DATE$$BATTLE$$BY$.",
				("DATE", Plain(w.Date(sunk.Hours[lost]))),
				("BATTLE", battle != 0 && r.IsEngagement(battle) ? Join(Plain(w.Text("OHP_AT_THE", " at the ")), Battle(r, battle)) : new()),
				("BY", by != 0 ? Join(Plain(w.Text("OHP_BY", " by ")), Ship(r, by)) : new())));
		}

		if (battles.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_DATES", "Dates"), false), (w.Text("OHP_COL_VICTOR", "Victor"), false) });
			foreach (int battle in battles)
			{
				var list = r.EngagementsOf(battle);
				int victor = r.Victor(battle);
				table.Rows.Add((new List<List<CPediaRun>> { Battle(r, battle), Plain(w.Span(r.Eng(list[0]).Start, list.Max(e => r.Eng(e).End))),
					Plain(victor == 0 ? "–" : r.Adjective(r.CampCountries(battle, victor).FirstOrDefault() ?? "")) }, false));
			}
			var section = new CPediaSection(w.Text("OHP_SECTION_BATTLES", "Battles"));
			section.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(section);
		}
		if (kills.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_SHIP", "Ship"), false), (w.Text("OHP_COL_COUNTRY", "Country"), false), (w.Text("OHP_COL_TYPE", "Type"), false),
				(w.Text("OHP_COL_DATE", "Date"), false) });
			foreach (int row in kills)
			{
				int victim = sunk[row, CPediaRecord.C(sunk, "brigade")];
				table.Rows.Add((new List<List<CPediaRun>> { Ship(r, victim), Country(r, r.Text(sunk[row, CPediaRecord.C(sunk, "owner")])),
					Plain(w.Game(r.Text(sunk[row, CPediaRecord.C(sunk, "type")]))), Plain(w.Date(sunk.Hours[row])) }, false));
			}
			var section = new CPediaSection(w.Text("OHP_SECTION_SANK", "Ships sunk"));
			section.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(section);
		}
		return page;
	}
}
