using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The choice <c>front_sectors</c>: each command under an agent's headquarters given a stretch of the agent's line, kept as
/// the line changes and cut again only where it has gone out of proportion. Ours; the original's line never asks who
/// commands a division. See <c>docs/mechanics/sectors.md</c>, sections 3 and 4.
/// </summary>
public static class CFrontSectors
{
	public const string MisfitDefine = "OPENHOI_SECTOR_MISFIT";

	public const string RecutDefine = "OPENHOI_SECTOR_RECUT_DAYS";

	private const long Whole = 1000;

	/// <summary>The hours after a country's own that its agents' full pass comes (agents.md, section 3).</summary>
	private const int DailyHour = 6;

	/// <summary>The misfit over which a command's sector is cut again, in thousandths.</summary>
	private const long Misfit = 250;

	/// <summary>The days a cut stands at least, in thousandths.</summary>
	private const long RecutDays = 7 * Whole;

	/// <summary>How far off a place in the row is, in kilometres, that counts for half as much when a newcomer is let in.</summary>
	private const long HalfAsGood = 100;

	/// <summary>How many commands that have to move on for it do the same.</summary>
	private const long HalfAsGoodBetween = 4;

	/// <summary>How far apart two stretches exchanged for the sake of the armies may lie, in kilometres.</summary>
	private const long Exchange = 200;

	/// <summary>
	/// Whether it is the hour of a country's agents' daily pass. By the clock and not by the full pass, which a load asks for
	/// at once: a loaded game would cut its sectors another day.
	/// </summary>
	public static bool IsDaily(CGameState state, CCountry country)
	{
		return state.TotalHours % CGameState.HoursPerDay == (country.Index + 1 + DailyHour) % CGameState.HoursPerDay;
	}

	/// <summary>
	/// The sectors brought up to the line as it now is. A command never cut is cut at any pass;
	/// <paramref name="daily"/>, the rest are asked too.
	/// </summary>
	public static void Update(CGameState state, CCountry country, CAgent agent, CUnit top, bool daily)
	{
		var pass = new CPass(state, country, agent, top);
		pass.Follow(daily);
		pass.Ask(top, daily);
	}

	/// <summary>
	/// An agent that fills no line keeps its sectors as they are, for a front that comes and goes, but for the places now of
	/// another agent's line: those a corps given to this one brought along.
	/// </summary>
	public static void LeaveToOthers(CCountry country, CAgent agent, CUnit top)
	{
		var mine = new HashSet<int>(agent.LinePositions.ConvertAll(position => position.Province));
		var others = new HashSet<int>();
		foreach (CAgent other in country.UnitAi.Agents)
		{
			foreach (CPosition position in other.LinePositions)
			{
				if (!mine.Contains(position.Province))
				{
					others.Add(position.Province);
				}
			}
		}
		foreach (CUnit unit in top.WithAllBelow())
		{
			unit.Sector?.Provinces.RemoveAll(others.Contains);
		}
	}

	/// <summary>
	/// Half the sum of the differences between each part's share of what the positions want and its share of the divisions,
	/// in thousandths: nought where they agree, 200 for two equal corps with 70% and 30% of the wants.
	/// </summary>
	public static long MisfitOf(IReadOnlyList<(long Want, long Strength)> parts)
	{
		long wants = 0, strength = 0;
		foreach ((long want, long mine) in parts)
		{
			wants += want;
			strength += mine;
		}
		if (wants <= 0 || strength <= 0)
		{
			return 0;
		}
		long sum = 0;
		foreach ((long want, long mine) in parts)
		{
			sum += Math.Abs(want * strength - mine * wants);
		}
		return sum * Whole / (2 * wants * strength);
	}

	/// <summary>One look at an agent's sectors: the commands with divisions, and the line's positions.</summary>
	private sealed class CPass
	{
		private readonly CGameState _state;

		private readonly CCountry _country;

		private readonly CUnit _top;

		private readonly CSupplyNetwork _network;

		private readonly int _today;

		private readonly bool _atWar;

		/// <summary>For the trace: which of the rules asked for the last cut.</summary>
		private string _why = "the first";

		/// <summary>The divisions that count for a command, at any depth: those of the agent's that can be sent to the line.</summary>
		private readonly Dictionary<CUnit, List<CUnit>> _divisions = new();

		/// <summary>The commands with any, directly under each.</summary>
		private readonly Dictionary<CUnit, List<CUnit>> _parts = new();

		/// <summary>What each place of the agent's wants: the line's positions, and the garrison posts with them.</summary>
		private readonly SortedDictionary<int, long> _positions = new();

		private readonly HashSet<int> _line = new();

		/// <summary>Each position's place in the order along the front, all blocks one after another; made on first use.</summary>
		private Dictionary<int, int>? _along;

		public CPass(CGameState state, CCountry country, CAgent agent, CUnit top)
		{
			_state = state;
			_country = country;
			_top = top;
			_network = CSupplyNetworks.Refresh(state);
			_today = state.Date.DayNumber;
			_atWar = agent.FrontierAtWar;
			bool airTransports = agent.AirTransports.Count > 0;
			foreach (CPosition position in agent.LinePositions)
			{
				if (_line.Add(position.Province))
				{
					_positions.Add(position.Province, Math.Max(position.Want, 0));
				}
			}
			foreach ((int province, int want) in agent.GarrisonPosts)
			{
				_positions[province] = _positions.GetValueOrDefault(province) + want;
			}
			Gather(top, unit => CArmyRole.Of(unit) is var role && role != CArmyRole.Garrison
				&& (role != CArmyRole.Airborne || !airTransports) && unit.SealiftTarget <= 0 && unit.Location > 0);
		}

		private List<CUnit> Gather(CUnit command, Predicate<CUnit> counts)
		{
			var divisions = new List<CUnit>();
			var parts = new List<CUnit>();
			foreach (CUnit child in command.Children)
			{
				if (child.IsRemoved || child.Kind is EUnitKind.Navy or EUnitKind.Air)
				{
					continue;
				}
				if (child.Kind == EUnitKind.Division)
				{
					if (counts(child))
					{
						divisions.Add(child);
					}
					continue;
				}
				List<CUnit> below = Gather(child, counts);
				if (below.Count > 0)
				{
					parts.Add(child);
					divisions.AddRange(below);
				}
				else
				{
					// Nobody left to hold it: its positions go to those beside it.
					child.Sector = null;
				}
			}
			parts.Sort((a, b) => a.Id.CompareTo(b.Id));
			_divisions[command] = divisions;
			_parts[command] = parts;
			return divisions;
		}

		/// <summary>The commands with a sector of their own, those with no command below them, in number's order at each level.</summary>
		private IEnumerable<CUnit> Holders(CUnit command)
		{
			if (_parts[command].Count == 0)
			{
				if (!ReferenceEquals(command, _top))
				{
					yield return command;
				}
				yield break;
			}
			foreach (CUnit part in _parts[command])
			{
				foreach (CUnit holder in Holders(part))
				{
					yield return holder;
				}
			}
		}

		/// <summary>
		/// The positions that left the line dropped, and each new one given to the command that holds the most beside it -
		/// equals, to the one with the least want for its divisions - or, with none beside it, to the nearest.
		/// </summary>
		public void Follow(bool daily)
		{
			HandDown(_top);
			var owned = new Dictionary<int, List<CUnit>>();
			var wants = new Dictionary<CUnit, long>();
			var holders = new List<CUnit>(Holders(_top));
			foreach (CUnit holder in holders)
			{
				wants[holder] = 0;
				if (holder.Sector is not { } sector)
				{
					continue;
				}
				sector.Provinces.RemoveAll(province => !_positions.ContainsKey(province));
				foreach (int province in sector.Provinces)
				{
					Note(holder, province);
				}
			}
			void Note(CUnit holder, int province)
			{
				if (!owned.TryGetValue(province, out List<CUnit>? by))
				{
					owned[province] = by = new List<CUnit>();
				}
				by.Add(holder);
				wants[holder] += Want(province);
			}
			void Give(CUnit holder, int province)
			{
				holder.Sector ??= new CSector();
				holder.Sector.Provinces.Add(province);
				holder.Sector.Provinces.Sort();
				Note(holder, province);
			}
			// With nobody holding any of the line the whole is cut afresh, however lately it was cut before.
			if (!_line.Overlaps(owned.Keys))
			{
				if (_top.Sector is { } whole)
				{
					whole.CutDay = 0;
				}
				return;
			}
			var left = new List<int>();
			foreach (int province in _positions.Keys)
			{
				if (!owned.ContainsKey(province))
				{
					left.Add(province);
				}
			}
			bool any = true;
			while (any && left.Count > 0)
			{
				any = false;
				for (int index = 0; index < left.Count; index++)
				{
					if (Beside(left[index], owned, wants) is { } holder)
					{
						Give(holder, left[index]);
						left.RemoveAt(index--);
						any = true;
					}
				}
			}
			foreach (int province in left)
			{
				CUnit? nearest = null;
				long least = long.MaxValue;
				CProvince here = _state.Province(province);
				foreach (CUnit holder in holders)
				{
					if (CStickyCorps.Middle(_state, _divisions[holder], null) is { } middle
						&& CStickyCorps.Between(_state, middle, (here.CentreX, here.CentreY)) is var distance && distance < least)
					{
						least = distance;
						nearest = holder;
					}
				}
				if (nearest is not null)
				{
					Give(nearest, province);
				}
			}
			TakeIn(holders, daily);
			if (daily)
			{
				Regroup(holders);
				EvenOut(holders);
			}
		}

		/// <summary>
		/// Each command a stretch of its own while there are places enough: one with none, come from elsewhere, and once a day one
		/// that only shares or whose stretch is all on another block than it stands on, is let in among the others. Where nobody has
		/// two places it shares the nearest, of its own army's where that is there.
		/// </summary>
		private void TakeIn(List<CUnit> holders, bool daily)
		{
			List<CUnit> without = holders.FindAll(holder => holder.Sector is not { Provinces.Count: > 0 });
			if (daily)
			{
				foreach (CUnit holder in holders)
				{
					if (holder.Sector is { Provinces.Count: > 0 } own && BlockOf(holder) is var stands && !own.Provinces.Exists(province =>
						LandOf(province) == stands && !holders.Exists(other => !ReferenceEquals(other, holder) && other.Sector?.Provinces.Contains(province) == true)))
					{
						LetIn(holder, holders);
					}
				}
			}
			foreach (CUnit newcomer in without)
			{
				if (!LetIn(newcomer, holders) && Nearest(newcomer, holders) is > 0 and var province)
				{
					newcomer.Sector ??= new CSector();
					newcomer.Sector.Provinces = new List<int> { province };
				}
			}
		}

		/// <summary>
		/// A command let in between two others along the front, beside its own army where that is there and never within another's
		/// while there is a choice. One with two places or more makes room: at its side, with part of its stretch; further off, with
		/// one place, each between them moving on by one. So the armies stay whole and nobody marches far.
		/// </summary>
		private bool LetIn(CUnit newcomer, List<CUnit> holders)
		{
			if (CStickyCorps.Middle(_state, _divisions[newcomer], null) is not { } middle)
			{
				return false;
			}
			int land = BlockOf(newcomer);
			List<(int At, CUnit Holder, List<int> Places)> row = Row(holders.FindAll(holder => !ReferenceEquals(holder, newcomer)), land);
			CUnit? army = newcomer.Parent, group = army?.Parent;
			bool hasArmy = row.Exists(entry => ReferenceEquals(entry.Holder.Parent, army));
			bool hasGroup = row.Exists(entry => ReferenceEquals(entry.Holder.Parent?.Parent, group));
			int slot = -1, giver = -1, leastRank = int.MaxValue;
			long most = -1;
			for (int at = 0; at <= row.Count; at++)
			{
				CUnit? before = at > 0 ? row[at - 1].Holder : null, after = at < row.Count ? row[at].Holder : null;
				int rank = (hasArmy ? Misplaced(before?.Parent, after?.Parent, army) * 4 : Within(before?.Parent, after?.Parent, army) * 4)
					+ (hasGroup ? Misplaced(before?.Parent?.Parent, after?.Parent?.Parent, group) : Within(before?.Parent?.Parent, after?.Parent?.Parent, group));
				long way = Math.Min(at > 0 ? Way(middle, row[at - 1].Places[^1]) : long.MaxValue, at < row.Count ? Way(middle, row[at].Places[0]) : long.MaxValue);
				for (int from = 0; from < row.Count && rank <= leastRank; from++)
				{
					if (row[from].Places.Count < 2)
					{
						continue;
					}
					int between = from < at ? at - 1 - from : from - at;
					long key = Load(row[from].Places) * Whole * Whole * Whole
						/ (_divisions[row[from].Holder].Count * (HalfAsGood + way) * (HalfAsGoodBetween + between));
					if (rank < leastRank || key > most)
					{
						(leastRank, most, slot, giver) = (rank, key, at, from);
					}
				}
			}
			if (giver < 0)
			{
				return false;
			}
			newcomer.Sector ??= new CSector();
			int step = giver < slot ? 1 : -1;
			int last = giver < slot ? slot - 1 : slot;
			List<int> given = giver == last ? Share(row[giver].Places, row[giver].Holder, newcomer, fromEnd: step > 0) : new List<int> { End(giver) };
			row[giver].Holder.Sector!.Provinces.RemoveAll(given.Contains);
			for (int at = giver; at != last; at += step)
			{
				int next = at + step, passed = End(next);
				CSector sector = row[next].Holder.Sector!;
				sector.Provinces.Remove(passed);
				sector.Provinces.AddRange(given.FindAll(province => !sector.Provinces.Contains(province)));
				sector.Provinces.Sort();
				given = new List<int> { passed };
			}
			given.Sort();
			newcomer.Sector.Provinces = given;
			if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
			{
				trace.Write($"  sector of {newcomer.Name}: let in at [{string.Join(",", given)}], room made by {row[giver].Holder.Name}, {Math.Abs(last - giver)} between");
			}
			return true;

			int End(int at) => step > 0 ? row[at].Places[^1] : row[at].Places[0];

			static int Misplaced(CUnit? before, CUnit? after, CUnit? own) => ReferenceEquals(before, own) || ReferenceEquals(after, own) ? 0 : 2;

			static int Within(CUnit? before, CUnit? after, CUnit? own) => before is not null && ReferenceEquals(before, after) && !ReferenceEquals(before, own) ? 1 : 0;
		}

		/// <summary>The commands with places on a block, in the order their middle places have along the front, each with its places in it.</summary>
		private List<(int At, CUnit Holder, List<int> Places)> Row(List<CUnit> holders, int land)
		{
			var row = new List<(int At, CUnit Holder, List<int> Places)>();
			foreach (CUnit holder in holders)
			{
				if (On(holder, land) is { Count: > 0 } places)
				{
					places = InOrder(places);
					row.Add((_along![places[places.Count / 2]], holder, places));
				}
			}
			row.Sort((a, b) => a.At != b.At ? a.At.CompareTo(b.At)
				: a.Holder.Parent!.Id != b.Holder.Parent!.Id ? a.Holder.Parent.Id.CompareTo(b.Holder.Parent.Id) : a.Holder.Id.CompareTo(b.Holder.Id));
			return row;
		}

		/// <summary>
		/// Once a day: two commands near each other exchange their stretches where then more neighbours along the front are of one
		/// army, an army group's counting half. Each does so once a day at the most, and none that fights. Every exchange
		/// brings the row nearer to whole armies, so it comes to an end and nothing goes to and fro.
		/// </summary>
		private void Regroup(List<CUnit> holders)
		{
			var lands = new SortedSet<int>();
			foreach (int province in _positions.Keys)
			{
				lands.Add(LandOf(province));
			}
			foreach (int land in lands)
			{
				List<(int At, CUnit Holder, List<int> Places)> row = Row(holders, land);
				CUnit[] order = row.ConvertAll(entry => entry.Holder).ToArray();
				List<int>[] places = row.ConvertAll(entry => entry.Places).ToArray();
				var count = new Dictionary<int, int>();
				foreach (List<int> mine in places)
				{
					mine.ForEach(province => count[province] = count.GetValueOrDefault(province) + 1);
				}
				bool[] stays = Array.ConvertAll(order, holder => _divisions[holder].Exists(unit => unit.IsFighting)
					|| On(holder, land).Exists(province => count[province] > 1));
				while (true)
				{
					int now = Together(order), most = now, one = -1, two = -1;
					long least = long.MaxValue;
					for (int first = 0; first < order.Length; first++)
					{
						for (int second = first + 1; second < order.Length && !stays[first]; second++)
						{
							if (stays[second] || ReferenceEquals(order[first].Parent, order[second].Parent))
							{
								continue;
							}
							CProvince here = _state.Province(places[first][places[first].Count / 2]);
							long way = Way((here.CentreX, here.CentreY), places[second][places[second].Count / 2]);
							if (way > Exchange)
							{
								continue;
							}
							(order[first], order[second]) = (order[second], order[first]);
							int then = Together(order);
							(order[first], order[second]) = (order[second], order[first]);
							if (then > most || (then == most && then > now && way < least))
							{
								(most, least, one, two) = (then, way, first, second);
							}
						}
					}
					if (one < 0)
					{
						break;
					}
					CSector a = order[one].Sector!, b = order[two].Sector!;
					a.Provinces.RemoveAll(places[one].Contains);
					b.Provinces.RemoveAll(places[two].Contains);
					a.Provinces.AddRange(places[two]);
					b.Provinces.AddRange(places[one]);
					a.Provinces.Sort();
					b.Provinces.Sort();
					(order[one], order[two]) = (order[two], order[one]);
					stays[one] = stays[two] = true;
					if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
					{
						trace.Write($"  sector of {order[one].Name} and of {order[two].Name} exchanged, {least} km apart, for their armies: {now} to {most}");
					}
				}
			}

			// Two for each two neighbours of one army and one for each two of one army group.
			static int Together(CUnit[] order)
			{
				int sum = 0;
				for (int index = 1; index < order.Length; index++)
				{
					sum += ReferenceEquals(order[index - 1].Parent, order[index].Parent) ? 2
						: ReferenceEquals(order[index - 1].Parent?.Parent, order[index].Parent?.Parent) ? 1 : 0;
				}
				return sum;
			}
		}

		/// <summary>Of a stretch one end, as much of what it wants as the taker's share of the two's divisions; each has one place at least.</summary>
		private List<int> Share(List<int> places, CUnit giver, CUnit taker, bool fromEnd)
		{
			long mine = _divisions[taker].Count, both = mine + _divisions[giver].Count, all = Load(places), sum = 0, least = long.MaxValue;
			int take = 1;
			for (int count = 1; count < places.Count; count++)
			{
				sum += Weight(fromEnd ? places[^count] : places[count - 1]);
				long apart = Math.Abs(sum * both - all * mine);
				if (apart < least)
				{
					least = apart;
					take = count;
				}
			}
			return fromEnd ? places.GetRange(places.Count - take, take) : places.GetRange(0, take);
		}

		/// <summary>The place held on its block nearest to a command, one of its own army's where that holds any; 0 for none.</summary>
		private int Nearest(CUnit command, List<CUnit> holders)
		{
			int nearest = 0;
			if (CStickyCorps.Middle(_state, _divisions[command], null) is { } middle)
			{
				int land = BlockOf(command);
				bool kin = false;
				long least = long.MaxValue;
				foreach (CUnit holder in holders)
				{
					bool own = ReferenceEquals(holder.Parent, command.Parent);
					foreach (int province in On(holder, land))
					{
						if (Way(middle, province) is var way && (own && !kin || own == kin && way < least))
						{
							least = way;
							nearest = province;
							kin = own;
						}
					}
				}
			}
			return nearest;
		}

		/// <summary>
		/// Once a day, along the front of each block: the place where two stretches meet goes to the one with less wanted of its
		/// divisions, where the harder pressed of the two is then pressed a fifth less. Nobody gives his last.
		/// </summary>
		private void EvenOut(List<CUnit> holders)
		{
			var owner = new Dictionary<int, CUnit?>();
			var load = new Dictionary<CUnit, long>();
			var held = new Dictionary<(CUnit, int), int>();
			foreach (CUnit holder in holders)
			{
				load[holder] = Load(holder.Sector?.Provinces ?? new List<int>());
				foreach (int province in holder.Sector?.Provinces ?? new List<int>())
				{
					// A shared place stays with those that share it.
					owner[province] = owner.ContainsKey(province) ? null : holder;
					held[(holder, LandOf(province))] = held.GetValueOrDefault((holder, LandOf(province))) + 1;
				}
			}
			List<int> along = InOrder(_positions.Keys);
			bool any = true;
			for (int round = 0; any && round < along.Count; round++)
			{
				any = false;
				for (int index = 1; index < along.Count; index++)
				{
					int before = along[index - 1], after = along[index];
					if (LandOf(before) != LandOf(after) || owner.GetValueOrDefault(before) is not { } one || owner.GetValueOrDefault(after) is not { } other
						|| ReferenceEquals(one, other))
					{
						continue;
					}
					long mine = load[one] * _divisions[other].Count, theirs = load[other] * _divisions[one].Count;
					(CUnit from, CUnit to, int place) = mine > theirs ? (one, other, before) : (other, one, after);
					long weight = Weight(place), less = load[from] - weight, more = load[to] + weight;
					int fromCount = _divisions[from].Count, toCount = _divisions[to].Count;
					if (held[(from, LandOf(place))] < 2 || 5 * less > 4 * load[from] || 5 * more * fromCount > 4 * load[from] * toCount)
					{
						continue;
					}
					from.Sector!.Provinces.Remove(place);
					to.Sector!.Provinces.Add(place);
					to.Sector.Provinces.Sort();
					owner[place] = to;
					load[from] = less;
					load[to] = more;
					held[(from, LandOf(place))]--;
					held[(to, LandOf(place))]++;
					any = true;
					if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
					{
						trace.Write($"  sector: {to.Name} takes {place} from {from.Name}, harder pressed");
					}
				}
			}
		}

		private List<int> On(CUnit holder, int land)
		{
			return holder.Sector?.Provinces.FindAll(province => LandOf(province) == land) ?? new List<int>();
		}

		private long Way((long X, long Y) from, int province)
		{
			return CStickyCorps.Between(_state, from, (_state.Province(province).CentreX, _state.Province(province).CentreY));
		}

		/// <summary>What a place weighs against others: mostly the divisions it wants, and one that wants none a little.</summary>
		private long Weight(int province) => 10 * Want(province) + 1;

		private long Load(List<int> provinces)
		{
			long sum = 0;
			foreach (int province in provinces)
			{
				sum += Weight(province);
			}
			return sum;
		}

		/// <summary>A command that has come to have commands below it gives them the positions it held itself, to be cut among them.</summary>
		private void HandDown(CUnit command)
		{
			List<CUnit> parts = _parts[command];
			if (parts.Count > 0 && command.Sector is { Provinces.Count: > 0 } sector)
			{
				CSector to = parts[0].Sector ??= new CSector();
				foreach (int province in sector.Provinces)
				{
					if (!to.Provinces.Contains(province))
					{
						to.Provinces.Add(province);
					}
				}
				to.Provinces.Sort();
				sector.Provinces.Clear();
				sector.CutDay = 0;
			}
			foreach (CUnit part in parts)
			{
				HandDown(part);
			}
		}

		private CUnit? Beside(int province, Dictionary<int, List<CUnit>> owned, Dictionary<CUnit, long> wants)
		{
			var beside = new Dictionary<CUnit, int>();
			foreach (CProvinceEdge edge in _state.Province(province).Edges)
			{
				if (edge.Kind != EProvinceEdgeKind.Impassable && owned.TryGetValue(edge.To, out List<CUnit>? holders))
				{
					foreach (CUnit holder in holders)
					{
						beside[holder] = beside.GetValueOrDefault(holder) + 1;
					}
				}
			}
			CUnit? best = null;
			foreach ((CUnit holder, int count) in beside)
			{
				if (best is null || count > beside[best] || (count == beside[best] && IsShorter(holder, best)))
				{
					best = holder;
				}
			}
			return best;

			bool IsShorter(CUnit a, CUnit b)
			{
				long mine = wants[a] * _divisions[b].Count, theirs = wants[b] * _divisions[a].Count;
				return mine != theirs ? mine < theirs : a.Id < b.Id;
			}
		}

		/// <summary>Whether the command's sector is to be cut again among the commands under it, from the top down.</summary>
		public void Ask(CUnit command, bool daily)
		{
			List<CUnit> parts = _parts[command];
			if (parts.Count == 0)
			{
				return;
			}
			List<int> sector = SectorOf(command);
			if (sector.Count == 0)
			{
				return;
			}
			int cut = command.Sector?.CutDay ?? 0;
			long misfit = -1;
			_why = "the first";
			if (cut == 0 || (daily && IsDue(cut, parts, sector, out misfit)))
			{
				Cut(command, sector, misfit);
				return;
			}
			foreach (CUnit part in parts)
			{
				Ask(part, daily);
			}
		}

		private bool IsDue(int cut, List<CUnit> parts, List<int> sector, out long misfit)
		{
			misfit = -1;
			if (parts.Count < 2 || (_today - cut) * Whole < CStickyCorps.Define(_state, RecutDefine, RecutDays))
			{
				return false;
			}
			// Block by block: nobody can make up on one for what is short on another.
			var lands = new SortedDictionary<int, List<(long, long)>>();
			foreach (int province in sector)
			{
				lands.TryAdd(LandOf(province), new List<(long, long)>());
			}
			bool without = false;
			foreach (CUnit part in parts)
			{
				List<int> mine = SectorOf(part);
				without |= mine.Count == 0;
				var wants = new Dictionary<int, long>();
				foreach (int province in mine)
				{
					int land = LandOf(province);
					wants[land] = wants.GetValueOrDefault(land) + Want(province);
				}
				var strengths = new Dictionary<int, long>();
				foreach (CUnit holder in Holders(part))
				{
					if (holder.Sector is not { Provinces.Count: > 0 } own)
					{
						continue;
					}
					int home = MostlyOn(own.Provinces);
					strengths[home] = strengths.GetValueOrDefault(home) + _divisions[holder].Count;
					if (BlockOf(holder) is var stands && stands != home && lands.ContainsKey(stands))
					{
						_why = $"{holder.Name} stands on another block";
						// It can never walk to where it is wanted, and is wanted where it is too.
						return true;
					}
				}
				foreach ((int land, long strength) in strengths)
				{
					lands[land].Add((wants.GetValueOrDefault(land), strength));
				}
			}
			if (without && sector.Count >= parts.Count)
			{
				_why = "a part without any";
				return true;
			}
			foreach (List<(long, long)> shares in lands.Values)
			{
				if (shares.Count > 1)
				{
					misfit = Math.Max(misfit, MisfitOf(shares));
				}
			}
			// Not with the frontier at war: a pocket falls to pieces by itself, and its armies' stretches with it, and mending that has
			// the whole theatre march in the midst of the fighting.
			if (!_atWar && IsBroken(parts, sector))
			{
				misfit = -1;
				_why = "a part in pieces";
				return true;
			}
			_why = "misfit";
			return misfit > CStickyCorps.Define(_state, MisfitDefine, Misfit) * (_atWar ? 2 : 1);
		}

		/// <summary>
		/// Whether a part's stretch lies in pieces with others' between them: over a quarter of its places on a block outside the
		/// longest run of them along the front.
		/// </summary>
		private bool IsBroken(List<CUnit> parts, List<int> sector)
		{
			var lands = new SortedDictionary<int, List<int>>();
			foreach (int province in InOrder(sector))
			{
				int land = LandOf(province);
				if (!lands.TryGetValue(land, out List<int>? block))
				{
					lands[land] = block = new List<int>();
				}
				block.Add(province);
			}
			foreach (CUnit part in parts)
			{
				var mine = new HashSet<int>(SectorOf(part));
				foreach (List<int> block in lands.Values)
				{
					int all = 0, run = 0, longest = 0;
					foreach (int province in block)
					{
						run = mine.Contains(province) ? run + 1 : 0;
						all += run > 0 ? 1 : 0;
						longest = Math.Max(longest, run);
					}
					if (4 * (all - longest) > all)
					{
						return true;
					}
				}
			}
			return false;
		}

		/// <summary>Some of the positions in their order along the front.</summary>
		private List<int> InOrder(IEnumerable<int> provinces)
		{
			if (_along is null)
			{
				_along = new Dictionary<int, int>();
				var lands = new SortedDictionary<int, List<CSectorPlace>>();
				foreach (CSectorPlace place in PlacesOf(new List<int>(_positions.Keys)))
				{
					if (!lands.TryGetValue(place.Land, out List<CSectorPlace>? block))
					{
						lands[place.Land] = block = new List<CSectorPlace>();
					}
					block.Add(place);
				}
				foreach (List<CSectorPlace> block in lands.Values)
				{
					foreach (CSectorPlace place in CSectorOrder.Along(block, _line.Contains, _state.MapWidth))
					{
						_along[place.Province] = _along.Count;
					}
				}
			}
			var ordered = new List<int>(provinces);
			ordered.Sort((a, b) => _along[a].CompareTo(_along[b]));
			return ordered;
		}

		/// <summary>
		/// The block of land a command stands on: that of more than half its divisions; with none, its sector's; with no sector
		/// either, that of the most of them.
		/// </summary>
		private int BlockOf(CUnit holder)
		{
			List<int> places = _divisions[holder].ConvertAll(CAgentUnits.DestinationOrPlace);
			int most = MostlyOn(places);
			return 2 * places.FindAll(place => LandOf(place) == most).Count <= places.Count && holder.Sector is { Provinces.Count: > 0 } sector
				? MostlyOn(sector.Provinces) : most;
		}

		/// <summary>The positions of a command and all below it; the whole line for the agent's own headquarters.</summary>
		private List<int> SectorOf(CUnit command)
		{
			if (ReferenceEquals(command, _top))
			{
				return new List<int>(_positions.Keys);
			}
			var sector = new SortedSet<int>();
			foreach (CUnit holder in Holders(command))
			{
				if (holder.Sector is { } own)
				{
					sector.UnionWith(own.Provinces);
				}
			}
			return new List<int>(sector);
		}

		/// <summary>
		/// A command's sector cut among all the commands below it: first who is on which block of land, then each block from the
		/// top down among those on it.
		/// </summary>
		private void Cut(CUnit command, List<int> sector, long misfit)
		{
			var holders = new List<CUnit>(Holders(command));
			var had = new Dictionary<CUnit, List<int>>();
			var shares = new Dictionary<CUnit, List<int>>();
			var parts = new List<CSectorPart>();
			sector = InOrder(sector);
			foreach (CUnit holder in holders)
			{
				had[holder] = holder.Sector is { } own ? new List<int>(own.Provinces) : new List<int>();
				shares[holder] = new List<int>();
				(long x, long y) = CStickyCorps.Middle(_state, _divisions[holder], null) ?? (0, 0);
				parts.Add(new CSectorPart(holder.Id, _divisions[holder].Count, x, y, BlockOf(holder)));
			}
			foreach ((List<CSectorPlace> land, List<CSectorPart> on) in CSectorCut.ShareLands(PlacesOf(sector), parts, _state.MapWidth))
			{
				CutBlock(command, InOrder(land.ConvertAll(place => place.Province)), holders.FindAll(holder => on.Exists(part => part.Id == holder.Id)), had, shares);
			}
			foreach (CUnit holder in holders)
			{
				shares[holder].Sort();
				holder.Sector ??= new CSector();
				holder.Sector.Provinces = shares[holder];
			}
			Mark(command);

			void Mark(CUnit cut)
			{
				List<CUnit> below = _parts[cut];
				if (below.Count == 0)
				{
					return;
				}
				cut.Sector ??= new CSector();
				cut.Sector.Provinces.Clear();
				cut.Sector.CutDay = _today;
				Journal.CAiJournal.Of(_state, _country)?.Write(new Journal.CJournalSectorCut(_state.TotalHours, _top.Id, cut.Id, misfit,
					below.ConvertAll(part => new Journal.CJournalSectorShare(part.Id, _divisions[part].Count, SectorOf(part)))));
				if (_state.AiTrace is { } trace && trace.Country == _country.Tag)
				{
					trace.Write($"  sector of {cut.Name} cut, {_why} {misfit}, at war {_atWar}: " + string.Join("; ", below.ConvertAll(part =>
						$"{part.Name} {_divisions[part].Count} [{string.Join(",", SectorOf(part))}]")));
				}
				foreach (CUnit part in below)
				{
					Mark(part);
				}
			}
		}

		/// <summary>The places of one block, in their order along the front, cut among a command's parts with anybody on it, and each part's among its own.</summary>
		private void CutBlock(CUnit command, List<int> block, List<CUnit> on, Dictionary<CUnit, List<int>> had, Dictionary<CUnit, List<int>> shares)
		{
			if (_parts[command].Count == 0)
			{
				shares[command].AddRange(block);
				return;
			}
			var parts = new List<CUnit>();
			var cut = new List<CSectorPart>();
			var mine = new Dictionary<CUnit, List<CUnit>>();
			List<CSectorPlace> along = PlacesOf(block);
			foreach (CUnit part in _parts[command])
			{
				long strength = _divisions[part].Count;
				var before = new List<int>();
				var divisions = new List<CUnit>();
				mine[part] = new List<CUnit>();
				foreach (CUnit holder in Holders(part))
				{
					if (!on.Contains(holder))
					{
						strength -= _divisions[holder].Count;
						continue;
					}
					mine[part].Add(holder);
					divisions.AddRange(_divisions[holder]);
					foreach (int province in had[holder])
					{
						if (block.IndexOf(province) is >= 0 and var at)
						{
							before.Add(at);
						}
					}
				}
				if (mine[part].Count == 0)
				{
					continue;
				}
				// Each stands where its sector was, the middle of its places along the front, so that a new cut shifts the
				// boundaries and leaves the order; only one that had none here, where its divisions are.
				before.Sort();
				int stands = before.Count > 0 ? before[before.Count / 2]
					: CStickyCorps.Middle(_state, divisions, null) is var (x, y) ? CSectorOrder.Nearest(along, x, y, _state.MapWidth) : 0;
				parts.Add(part);
				cut.Add(new CSectorPart(part.Id, strength, 0, 0, 0, stands, mine[part].Count));
			}
			Dictionary<int, List<int>> cuts = CSectorCut.Cut(along, cut, _state.MapWidth);
			foreach (CUnit part in parts)
			{
				CutBlock(part, cuts[part.Id], mine[part], had, shares);
			}
		}

		private List<CSectorPlace> PlacesOf(List<int> provinces)
		{
			return provinces.ConvertAll(id =>
			{
				CProvince province = _state.Province(id);
				return new CSectorPlace(id, province.CentreX, province.CentreY, Want(id), LandOf(id));
			});
		}

		private long Want(int province) => _positions.GetValueOrDefault(province);

		private int LandOf(int province) => _network.AreaOf(province)?.RegionGroup?.Order ?? -1;

		private int MostlyOn(List<int> places)
		{
			var counts = new SortedDictionary<int, int>();
			foreach (int place in places)
			{
				int land = LandOf(place);
				counts[land] = counts.GetValueOrDefault(land) + 1;
			}
			int best = -1, most = 0;
			foreach ((int land, int count) in counts)
			{
				if (count > most)
				{
					most = count;
					best = land;
				}
			}
			return best;
		}
	}
}
