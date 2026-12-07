using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A battle at sea's order of battle as an encyclopedia's lists a naval battle's (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Battle</i>): a table a camp, a ship a row - its name, its type as the game names it, its fleet, what the battle took
/// off its strength and organisation of what it had as it was first engaged, and its fate: sunk and by which ship,
/// damaged or undamaged, and whether it retreated or held the field (<see cref="CWikiBattleShips"/>).
/// </summary>
public static class CWikiNavalOrderOfBattle
{
	/// <summary>A camp's table: its ships by fleet in the order given, each fleet's capital ships first, then by number.</summary>
	public static CWikiTable Table(CWikiRecord r, IReadOnlyList<CWikiBattleShip> ships, List<int> fleets, bool coalition, bool several)
	{
		CWikiWords w = r.Words;
		var table = new CWikiTable();
		table.Columns.Add((w.Text("WIKI_COL_SHIP", "Ship"), false));
		table.Columns.Add((w.Text("WIKI_COL_TYPE", "Type"), false));
		table.Columns.Add((w.Text("WIKI_COL_FLEET", "Fleet"), false));
		if (coalition)
		{
			table.Columns.Add((w.Text("WIKI_COL_COUNTRY", "Country"), false));
		}
		table.Columns.Add((w.Text("WIKI_COL_STRENGTH_LOST", "Strength lost"), true));
		table.Columns.Add((w.Text("WIKI_COL_ORGANISATION_LOST", "Organisation lost"), true));
		if (several)
		{
			table.Columns.Add((w.Text("WIKI_COL_ENGAGEMENTS", "Engagements"), true));
		}
		table.Columns.Add((w.Text("WIKI_COL_FATE", "Fate"), false));
		int Place(int fleet) => fleets.IndexOf(fleet) is int at and >= 0 ? at : int.MaxValue;
		foreach (CWikiBattleShip s in ships.OrderBy(s => Place(s.Fleet)).ThenBy(s => s.Fleet)
			.ThenBy(s => r.CapitalShip(r.Brigade(s.Ship).Type) == true ? 0 : 1).ThenBy(s => s.Ship))
		{
			string type = r.Brigade(s.Ship).Type;
			var cells = new List<List<CWikiRun>>
			{
				Name(r, s.Ship),
				Plain(type.Length > 0 ? w.Game(type) : "–"),
				Unit(r, s.Fleet),
			};
			if (coalition)
			{
				cells.Add(CWikiWarPage.FlagCell(r, s.Owner));
			}
			cells.Add(Lost(w, s.Recorded, s.StrengthTaken, s.StrengthStart));
			cells.Add(Lost(w, s.Recorded, s.OrganisationTaken, s.OrganisationStart));
			if (several)
			{
				cells.Add(Plain(s.Engagements.ToString()));
			}
			cells.Add(Fate(r, s));
			table.Rows.Add((cells, false));
		}
		return table;
	}

	/// <summary>A ship by its name, a link to its page where it has one - a convoy's has none.</summary>
	public static List<CWikiRun> Name(CWikiRecord r, int ship) => r.IsShip(ship) ? Ship(r, ship) : Plain(r.ShipName(ship));

	/// <summary>What was taken of what it had: "23.4 of 100"; a dash for nothing, and "Not recorded" where the record has no figure.</summary>
	private static List<CWikiRun> Lost(CWikiWords w, bool recorded, long taken, long start) =>
		!recorded ? new List<CWikiRun> { new(w.Text("WIKI_NOT_RECORDED_CELL", "Not recorded"), Muted: true) }
		: taken <= 0 ? Plain("–")
		: Plain(w.Text("WIKI_N_OF_M", "$N$ of $M$", ("N", Points(taken)), ("M", Points(start))));

	/// <summary>
	/// A figure in thousandths of a point as a page writes it: whole where it is, else to a tenth, rounded; one under a
	/// twentieth "<0.1", never a nought for something lost.
	/// </summary>
	public static string Points(long thousandths)
	{
		long tenths = (thousandths + 50) / 100;
		return thousandths > 0 && tenths == 0 ? "<0.1"
			: tenths % 10 == 0 ? CWikiWords.Figure(tenths / 10) : $"{CWikiWords.Figure(tenths / 10)}.{tenths % 10}";
	}

	/// <summary>
	/// A ship's fate as an encyclopedia's order of battle gives it: "Sunk by Hood", "Damaged; retreated", "Undamaged; held the
	/// field" - not recorded, "Damaged" only where the record saw it hit, else how it came out alone.
	/// </summary>
	public static List<CWikiRun> Fate(CWikiRecord r, CWikiBattleShip s)
	{
		CWikiWords w = r.Words;
		if (s.Lot == EWikiShipLot.Sunk)
		{
			return s.SunkBy > 0
				? w.Runs("WIKI_SHIP_SUNK_BY", "Sunk by $SHIP$", ("SHIP", Name(r, s.SunkBy)))
				: Plain(w.Text("WIKI_SHIP_FATE_SUNK", "Sunk"));
		}
		string? state = s.Recorded
			? s.StrengthTaken > 0 ? w.Text("WIKI_SHIP_DAMAGED", "Damaged") : w.Text("WIKI_SHIP_UNDAMAGED", "Undamaged")
			: s.Hit ? w.Text("WIKI_SHIP_DAMAGED", "Damaged") : null;
		string? lot = s.Lot switch
		{
			EWikiShipLot.Retreated => w.Text("WIKI_SHIP_RETREATED", "retreated"),
			EWikiShipLot.HeldField => w.Text("WIKI_SHIP_HELD_FIELD", "held the field"),
			EWikiShipLot.Fighting => w.Text("WIKI_SHIP_FIGHTING", "still engaged"),
			EWikiShipLot.Detached => w.Text("WIKI_SHIP_DETACHED", "left its fleet"),
			_ => null,
		};
		return Plain(state is not null && lot is not null ? w.Text("WIKI_SHIP_STATE_AND_LOT", "$STATE$; $LOT$", ("STATE", state), ("LOT", lot))
			: state ?? (lot is not null ? CWikiWords.Capital(lot) : "–"));
	}

	/// <summary>
	/// The note under a battle's ships where some were not recorded: what is shown of them, and - where the record keeps
	/// ships' damage from some day - since when.
	/// </summary>
	public static string? NotRecordedNote(CWikiRecord r, IReadOnlyList<CWikiBattleShip> ships)
	{
		if (ships.All(s => s.Recorded))
		{
			return null;
		}
		CWikiWords w = r.Words;
		OpenHOI3.Sim.Playthrough.CPlaythroughTable kept = r.T("battle_ship");
		string note = w.Text("WIKI_NOTE_SHIPS_NOT_RECORDED", "Each ship's damage was not recorded in this battle: its ships are those each fleet held as it left the battle or the battle ended, and those sunk in it; a ship is called damaged only where the record saw an enemy's fire hit it.");
		return kept.Count > 0
			? note + " " + w.Text("WIKI_NOTE_SHIPS_RECORDED_FROM", "The record keeps each ship's damage from $DATE$.", ("DATE", w.Date(kept.Hours[0])))
			: note;
	}
}
