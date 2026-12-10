using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// Whether each unit's pointer is shown and in which frame, as the original keeps it on the unit's counters: shown green
/// as a path is given; on joining a battle hidden, or shown red for a unit on a support attack in a battle a unit of the
/// player's is in; hidden on arriving. What the pointer shows is the last of these to happen, so a unit that fought on its
/// way shows none until it is given a way again. Worked out from what each frame finds changed. See
/// <c>docs/mechanics/mapunits.md</c>, section 2.
/// </summary>
public sealed class CMovePointers
{
	/// <summary>The green frame, a unit on the move.</summary>
	public const int Marching = 0;

	/// <summary>The red frame, a support attack in a battle of the player's.</summary>
	public const int Supporting = 1;

	private sealed class CSeen
	{
		public bool Moving;
		public int Destination;
		public int Battles;
		public int? Frame;
	}

	private readonly Dictionary<int, CSeen> _seen = new();

	/// <summary>The frame a unit's pointer shows, or null where it shows none.</summary>
	public int? FrameOf(CUnit unit) => _seen.TryGetValue(unit.Id, out CSeen? seen) ? seen.Frame : null;

	/// <summary>
	/// Each unit's pointer brought up to date with what changed since the last call. A unit seen for the first time takes
	/// what the original's entering does: a unit in a battle the battle's rule, one on the move green.
	/// </summary>
	public void Update(IEnumerable<CUnit> units, CCountryTag? player)
	{
		// Kept from one call to the next, as a call comes with every hour: no set of every unit made each time.
		HashSet<int> present = _present;
		present.Clear();
		foreach (CUnit unit in units)
		{
			present.Add(unit.Id);
			int destination = unit.IsMoving ? unit.Path[^1] : 0;
			int battles = Battles(unit);
			if (!_seen.TryGetValue(unit.Id, out CSeen? seen))
			{
				seen = new CSeen { Moving = unit.IsMoving, Destination = destination, Battles = battles };
				seen.Frame = battles > 0 ? Fighting(unit, player) : unit.IsMoving ? Marching : null;
				_seen[unit.Id] = seen;
				continue;
			}
			// A way given: the original's ShowMoving, green.
			if (unit.IsMoving && (!seen.Moving || destination != seen.Destination))
			{
				seen.Frame = Marching;
			}
			// Arrived: hidden.
			else if (!unit.IsMoving && seen.Moving)
			{
				seen.Frame = null;
			}
			// A battle joined: the original's ShowFighting.
			if (battles > seen.Battles)
			{
				seen.Frame = Fighting(unit, player);
			}
			seen.Moving = unit.IsMoving;
			seen.Destination = destination;
			seen.Battles = battles;
		}
		List<int> gone = _gone;
		gone.Clear();
		foreach (int id in _seen.Keys)
		{
			if (!present.Contains(id))
			{
				gone.Add(id);
			}
		}
		foreach (int id in gone)
		{
			_seen.Remove(id);
		}
	}

	private readonly HashSet<int> _present = new();
	private readonly List<int> _gone = new();

	/// <summary>On joining a battle: red for a support attack in a battle a unit of the player's is in, else none.</summary>
	public static int? Fighting(CUnit unit, CCountryTag? player)
	{
		if (unit.Order != EUnitOrder.SupportAttack || player is not { } us)
		{
			return null;
		}
		foreach (Sim.Combat.CCombat combat in unit.Combats)
		{
			if (Holds(combat.Attacker, us) || Holds(combat.Defender, us))
			{
				return Supporting;
			}
		}
		return null;
	}

	private static bool Holds(Sim.Combat.CCombatSide side, CCountryTag country)
	{
		foreach (CUnit unit in side.Units)
		{
			if (unit.Owner == country)
			{
				return true;
			}
		}
		return false;
	}

	private static int Battles(CUnit unit) => unit.Combats.Count;
}
