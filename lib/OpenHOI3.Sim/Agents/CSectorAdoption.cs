using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>, once a week after the relief: a division at rest in the sector of a corps that has fewer than
/// its sector wants comes under that corps, where it cannot walk to its own corps' sector or, at peace, its own has enough
/// without it. Ours; see <c>docs/mechanics/sectors.md</c>, section 6.5.
/// </summary>
public static class CSectorAdoption
{
	/// <summary>The divisions a corps takes, as the ladder of commands has it.</summary>
	private const int Room = 5;

	/// <summary>What a corps' sector wants, what it has for it on the sector's land, and all the divisions under it.</summary>
	private sealed class CHolder
	{
		public required CUnit Corps { get; init; }

		public HashSet<int> Lands { get; } = new();

		/// <summary>In thousandths: a place several corps share counts for each by its part.</summary>
		public long Want { get; set; }

		public int Have { get; set; }

		public int Under { get; set; }
	}

	private sealed record CMove(CUnit Division, CHolder From, CHolder To, bool Stranded, bool SameArmy, long Away);

	/// <summary>
	/// After the line's pass and not with the commands' own: what the places want is not saved, and is made afresh by that pass.
	/// </summary>
	public static void Run(CGameState state, CCountry country, CAgent agent, CUnit top)
	{
		if (!country.UnitAi.RunsUnits && !top.Plan.AllowHqReorg)
		{
			return;
		}
		CSupplyNetwork network = CSupplyNetworks.Refresh(state);
		List<CHolder> holders = Holders(agent, top, LandOf);
		var homes = new CSectorHomes(state, top);
		var moves = new List<CMove>();
		foreach (CHolder from in holders)
		{
			foreach (CUnit division in from.Corps.Children)
			{
				int place = division.Location;
				if (!Counts(agent, division) || CCommandLadder.IsBlocked(division) || from.Corps.Sector!.Provinces.Contains(place)
					|| !CSectorRelief.IsFree(state, country, agent, division, place))
				{
					continue;
				}
				// A corps most of whose divisions are here is not one that has lost a division, but one whose sector is to follow it.
				bool stranded = LandOf(place) is >= 0 and var land && !from.Lands.Contains(land) && 2 * CountOn(from.Corps, land) <= from.Under;
				if (!stranded && (agent.FrontierAtWar || !from.Lands.Contains(LandOf(place))))
				{
					continue;
				}
				foreach (CHolder to in holders)
				{
					if (!ReferenceEquals(to, from) && to.Corps.Sector!.Provinces.Contains(place))
					{
						moves.Add(new CMove(division, from, to, stranded, ReferenceEquals(from.Corps.Parent, to.Corps.Parent),
							homes.Distance(division, place)));
					}
				}
			}
		}
		moves.Sort((a, b) => a.Stranded != b.Stranded ? b.Stranded.CompareTo(a.Stranded) : a.SameArmy != b.SameArmy ? b.SameArmy.CompareTo(a.SameArmy)
			: a.Away != b.Away ? b.Away.CompareTo(a.Away) : a.Division.Id != b.Division.Id ? a.Division.Id.CompareTo(b.Division.Id)
			: a.To.Corps.Id.CompareTo(b.To.Corps.Id));
		var moved = new HashSet<CUnit>();
		foreach (CMove move in moves)
		{
			// Asked with those before it counted, so that no corps gives or takes one too many.
			if (moved.Contains(move.Division) || move.To.Under >= Room || (move.To.Have + 1) * CFixedPoint.Scale > move.To.Want || move.From.Under < 2
				|| (!move.Stranded && (move.From.Have - 1) * CFixedPoint.Scale < move.From.Want))
			{
				continue;
			}
			moved.Add(move.Division);
			move.From.Under--;
			move.From.Have -= move.Stranded ? 0 : 1;
			move.To.Under++;
			move.To.Have++;
			string why = move.Stranded ? "to the corps whose sector it is stranded in" : "to the corps whose sector it stands in";
			state.AttachTrace?.Invoke(move.Division, move.To.Corps, why);
			if (state.AiTrace is { } trace && trace.Country == country.Tag)
			{
				trace.Write($"  adoption: {move.Division.Name} at {move.Division.Location} from {move.From.Corps.Name} {why}, {move.To.Corps.Name}");
			}
			state.Outbox.Add(new CAttachUnitCommand(country.Tag, move.Division.Id, move.To.Corps.Id));
		}

		int LandOf(int province) => network.AreaOf(province)?.RegionGroup?.Order ?? -1;

		int CountOn(CUnit corps, int land) => corps.Children.FindAll(child => child.Kind == EUnitKind.Division && !child.IsRemoved
			&& LandOf(CAgentUnits.DestinationOrPlace(child)) == land).Count;
	}

	/// <summary>The corps with a stretch of the line, by number.</summary>
	private static List<CHolder> Holders(CAgent agent, CUnit top, Func<int, int> landOf)
	{
		var wants = new Dictionary<int, long>();
		foreach (CPosition position in agent.LinePositions)
		{
			wants[position.Province] = Math.Max(position.Want, 0);
		}
		foreach ((int province, int want) in agent.GarrisonPosts)
		{
			wants[province] = wants.GetValueOrDefault(province) + want;
		}
		var holders = new List<CHolder>();
		var sharers = new Dictionary<int, int>();
		foreach (CUnit unit in top.WithAllBelow())
		{
			if (unit.IsRemoved || unit.Sector is not { Provinces.Count: > 0 } sector)
			{
				continue;
			}
			foreach (int province in sector.Provinces)
			{
				sharers[province] = sharers.GetValueOrDefault(province) + 1;
			}
			if (unit.Kind == EUnitKind.Corps)
			{
				holders.Add(new CHolder { Corps = unit });
			}
		}
		foreach (CHolder holder in holders)
		{
			foreach (int province in holder.Corps.Sector!.Provinces)
			{
				holder.Want += wants.GetValueOrDefault(province) * CFixedPoint.Scale / sharers[province];
				if (landOf(province) is >= 0 and var land)
				{
					holder.Lands.Add(land);
				}
			}
			foreach (CUnit child in holder.Corps.Children)
			{
				if (child.Kind != EUnitKind.Division || child.IsRemoved)
				{
					continue;
				}
				holder.Under++;
				if (Counts(agent, child) && holder.Lands.Contains(landOf(CAgentUnits.DestinationOrPlace(child))))
				{
					holder.Have++;
				}
			}
		}
		holders.Sort((a, b) => a.Corps.Id.CompareTo(b.Corps.Id));
		return holders;
	}

	/// <summary>The divisions a sector is cut for (section 2).</summary>
	private static bool Counts(CAgent agent, CUnit unit)
	{
		return unit.Kind == EUnitKind.Division && !unit.IsRemoved && unit.SealiftTarget <= 0 && unit.Location > 0
			&& CArmyRole.Of(unit) is var role && role != CArmyRole.Garrison && (role != CArmyRole.Airborne || agent.AirTransports.Count == 0);
	}
}
