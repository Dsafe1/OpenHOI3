using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The ships of a battle at sea, each with its damage and fate, as an encyclopedia's order of battle lists a naval
/// battle's (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>). Where the record kept them (<c>battle_ship</c>, from
/// 2026-12-07) each ship's strength and organisation as it was first engaged and after, and how it came out; an
/// engagement still being fought from the record's open ships; and one recorded before - or open in a save from before -
/// its ships made out of its fleets as they fought: the ships each fleet held as it left the battle or the battle ended,
/// and those sunk in it, with no figures - sunk, by whom, and hit where the record says so (<c>ship_hit</c>), and nothing
/// guessed.
/// </summary>
public static class CWikiBattleShips
{
	private readonly record struct Part(int Engagement, int Camp, int Ship, int Fleet, string Owner, bool Recorded, long StrengthStart,
		long Strength, long OrganisationStart, long Organisation, long StrengthTaken, long OrganisationTaken, EWikiShipLot Lot, bool Hit);

	/// <summary>Every ship of the engagements, by camp, in the order they were first met.</summary>
	public static List<CWikiBattleShip> Of(CWikiRecord r, IReadOnlyList<int> engagements)
	{
		CPlaythroughTable rows = r.T("battle_ship"), sunk = r.T("ship_sunk");
		var open = r.Past ? new Dictionary<int, List<(int Battle, int Ship, CPlaythroughShipDamage.CShip Figures, string Owner)>>()
			: r.Record.OpenShips().GroupBy(s => s.Battle).ToDictionary(g => g.Key, g => g.ToList());
		var parts = new List<Part>();
		foreach (int n in engagements)
		{
			CWikiRecord.CEngagement e = r.Eng(n);
			// As of a past day, one still being fought has no ships: what it cost is known only once it ends, as its fleets' losses.
			if (r.Past && e.Ongoing)
			{
				continue;
			}
			// Afloat, as its fleet stood at the end: there on the side that won the field, or gone - beaten, or before the end.
			EWikiShipLot Afloat(int camp, bool there) => !there ? EWikiShipLot.Retreated : e.Winner == 0 ? EWikiShipLot.None
				: r.Camp(n, e.Winner) == camp ? EWikiShipLot.HeldField : EWikiShipLot.Retreated;
			List<int> told = rows.Where(CWikiRecord.C(rows, "battle"), n);
			if (told.Count > 0)
			{
				foreach (int row in told)
				{
					int camp = r.Camp(n, rows[row, CWikiRecord.C(rows, "side")]);
					var fate = (EShipFate)rows[row, CWikiRecord.C(rows, "fate")];
					// Gone from its fleet in the battle: sunk where the record saw it sunk by then - by aircraft over the same sea - else moved.
					if (fate == EShipFate.Gone)
					{
						int lost = r.ShipGoneRow(rows[row, CWikiRecord.C(rows, "ship")]);
						fate = lost >= 0 && sunk.Hours[lost] <= rows.Hours[row] && r.ShipEnd(lost) == EUnitRemoval.Sunk ? EShipFate.Sunk : EShipFate.Gone;
					}
					parts.Add(new Part(n, camp, rows[row, CWikiRecord.C(rows, "ship")], rows[row, CWikiRecord.C(rows, "unit")],
						r.Text(rows[row, CWikiRecord.C(rows, "owner")]), true,
						rows[row, CWikiRecord.C(rows, "strength_start")], rows[row, CWikiRecord.C(rows, "strength_end")],
						rows[row, CWikiRecord.C(rows, "organisation_start")], rows[row, CWikiRecord.C(rows, "organisation_end")],
						rows[row, CWikiRecord.C(rows, "strength_taken")], rows[row, CWikiRecord.C(rows, "organisation_taken")],
						fate switch
						{
							EShipFate.Sunk => EWikiShipLot.Sunk,
							EShipFate.Gone => EWikiShipLot.Detached,
							_ => Afloat(camp, fate == EShipFate.Stayed),
						}, false));
				}
			}
			// Still being fought: its ships so far, beside those whose fleets have left it.
			if (open.TryGetValue(n, out var fighting))
			{
				foreach ((_, int ship, CPlaythroughShipDamage.CShip s, string owner) in fighting)
				{
					parts.Add(new Part(n, r.Camp(n, s.Side), ship, s.Unit, owner, true, s.StrengthStart, s.Strength, s.OrganisationStart,
						s.Organisation, s.StrengthTaken, s.OrganisationTaken, EWikiShipLot.Fighting, false));
				}
			}
			else if (told.Count == 0 && !e.Ongoing)
			{
				parts.AddRange(Unrecorded(r, n, Afloat));
			}
		}
		var ships = new List<CWikiBattleShip>();
		foreach (var ship in parts.GroupBy(p => (p.Camp, p.Ship)))
		{
			List<Part> its = ship.ToList();
			Part first = its[0], last = its[^1];
			bool wasSunk = its.Any(p => p.Lot == EWikiShipLot.Sunk);
			int lost = r.ShipGoneRow(first.Ship);
			int by = wasSunk && lost >= 0 ? sunk[lost, CWikiRecord.C(sunk, "by")] : 0;
			ships.Add(new CWikiBattleShip(first.Ship, first.Camp, first.Fleet, first.Owner, its.All(p => p.Recorded),
				first.StrengthStart, last.Strength, first.OrganisationStart, last.Organisation, its.Sum(p => p.StrengthTaken),
				its.Sum(p => p.OrganisationTaken), wasSunk ? EWikiShipLot.Sunk : last.Lot, by, its.Select(p => p.Engagement).Distinct().Count(),
				its.Any(p => p.Hit)));
		}
		return ships;
	}

	/// <summary>
	/// An engagement the record kept no ships of: each fleet's ships as the fleet's <c>battle_unit</c> row was written - as it
	/// left or the battle ended - and those of it sunk in it, sunk and hit as the record says, no figures.
	/// </summary>
	private static IEnumerable<Part> Unrecorded(CWikiRecord r, int n, System.Func<int, bool, EWikiShipLot> afloat)
	{
		CPlaythroughTable units = r.T("battle_unit"), sunk = r.T("ship_sunk"), hit = r.T("ship_hit"), made = r.T("brigade_created"),
			removed = r.T("brigade_removed");
		CWikiRecord.CEngagement e = r.Eng(n);
		var hits = hit.Where(CWikiRecord.C(hit, "battle"), n).Select(row => hit[row, CWikiRecord.C(hit, "ship")]).ToHashSet();
		var sunkIn = sunk.Where(CWikiRecord.C(sunk, "battle"), n)
			.Select(row => (Ship: sunk[row, CWikiRecord.C(sunk, "brigade")], Hour: (long)sunk.Hours[row])).ToList();
		// Each fleet once, at its first row: a later one is a record's of before 2026-12-05, written at the end for fire settled after it left.
		var fleets = new Dictionary<int, (int Camp, long Hour, string Owner)>();
		foreach (int row in units.Where(CWikiRecord.C(units, "battle"), n))
		{
			int fleet = units[row, CWikiRecord.C(units, "unit")];
			if (r.UnitKind(fleet) == EUnitKind.Navy && !fleets.ContainsKey(fleet))
			{
				fleets[fleet] = (r.UnitCamp(units, row), units.Hours[row], r.Text(units[row, CWikiRecord.C(units, "owner")]));
			}
		}
		bool Gone(int ship, long hour)
		{
			int lost = r.ShipGoneRow(ship);
			return lost >= 0 && sunk.Hours[lost] <= hour
				|| removed.Where(CWikiRecord.C(removed, "brigade"), ship).Any(row => removed.Hours[row] <= hour);
		}
		bool MadeBy(int ship, long hour) => made.Where(CWikiRecord.C(made, "brigade"), ship).Any(row => made.Hours[row] <= hour);
		foreach ((int fleet, (int camp, long hour, string owner)) in fleets)
		{
			var ships = r.BrigadesOf(fleet).Where(ship => r.IsShip(ship) && MadeBy(ship, hour) && r.UnitOfBrigadeAt(ship, hour) == fleet && !Gone(ship, hour))
				.Select(ship => (Ship: ship, Sunk: false))
				.Concat(sunkIn.Where(s => r.UnitOfBrigadeAt(s.Ship, s.Hour) == fleet).Select(s => (s.Ship, Sunk: true)))
				.DistinctBy(s => s.Ship).OrderBy(s => s.Ship);
			foreach ((int ship, bool wasSunk) in ships)
			{
				yield return new Part(n, camp, ship, fleet, owner, false, 0, 0, 0, 0, 0, 0,
					wasSunk ? EWikiShipLot.Sunk : afloat(camp, hour >= e.End), hits.Contains(ship));
			}
		}
	}
}
