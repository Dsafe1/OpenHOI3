using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's account of each ship in a battle at sea (<c>battle_ship</c>; <c>docs/mechanics/playthrough.md</c>,
/// section 2): its strength and organisation as it was first settled in the battle and after its last settling, what the
/// battle's settling took off it, and its fate - sunk, its fleet gone before the end, or there at the end. Told from
/// inside the battle's hour (<see cref="CDamageTrace.Settled"/>, every ship of each side settled each round, hit or not),
/// so it only reads: nothing here is read by the game, and nothing of the game is changed. Kept in the save while the
/// battle is fought, and written as its rows as a ship's fleet leaves the battle or the battle ends (2026-12-07).
/// </summary>
public sealed class CPlaythroughShipDamage
{
	private readonly CPlaythroughTable _ship;
	private readonly CPlaythroughTexts _texts;

	/// <summary>
	/// A ship in a battle being fought: the fleet it was last settled in, its owner (a text of the record's) and side as
	/// first settled, its strength and organisation before its first settling and after its last, in thousandths, and what
	/// the battle's settling took off it, summed.
	/// </summary>
	public readonly record struct CShip(int Unit, int Owner, int Side, long StrengthStart, long OrganisationStart,
		long Strength, long Organisation, long StrengthTaken, long OrganisationTaken);

	/// <summary>The ships of each battle at sea being fought, by ship.</summary>
	private readonly Dictionary<CCombat, Dictionary<int, CShip>> _battles = new(ReferenceEqualityComparer.Instance);

	/// <summary>
	/// The battles at sea a save from before this was kept had open, or that were being fought as a record began at a
	/// load: their ships' figures would start part way, so none is kept.
	/// </summary>
	private readonly HashSet<CCombat> _partial = new(ReferenceEqualityComparer.Instance);

	public CPlaythroughShipDamage(Func<string, string, CPlaythroughTable> table, CPlaythroughTexts texts)
	{
		_texts = texts;
		_ship = table("battle_ship", "*battle *ship *unit *$owner side fate strength_start strength_end organisation_start organisation_end strength_taken organisation_taken");
	}

	public void Clear()
	{
		_battles.Clear();
		_partial.Clear();
		_reopened.Clear();
		_reopenedPartial.Clear();
		// As a save is loaded: one whose record kept no ships - or no record at all - has every battle at sea it had open
		// begun before what is kept here, until its block says otherwise (Reopen).
		_kept = false;
	}

	/// <summary>
	/// A ship settled in a battle at sea (<see cref="CNavalLosses.Settle"/>), as it now stands, with what the settling took
	/// off it: the first time in the battle, its figures before are its start.
	/// </summary>
	public void Settled(CCombat battle, CSubUnit ship, CUnit fleet, int side, int owner, long strengthTaken, long organisationTaken)
	{
		if (battle.Kind != ECombatKind.Naval || _partial.Contains(battle))
		{
			return;
		}
		if (!_battles.TryGetValue(battle, out Dictionary<int, CShip>? ships))
		{
			_battles[battle] = ships = new Dictionary<int, CShip>();
		}
		long strength = ship.Strength.Raw, organisation = ship.Organisation.Raw;
		CShip was = ships.TryGetValue(ship.Id, out CShip kept) ? kept
			: new CShip(fleet.Id, owner, side, strength + strengthTaken, organisation + organisationTaken, 0, 0, 0, 0);
		ships[ship.Id] = was with
		{
			Unit = fleet.Id, Strength = strength, Organisation = organisation,
			StrengthTaken = was.StrengthTaken + strengthTaken, OrganisationTaken = was.OrganisationTaken + organisationTaken,
		};
	}

	/// <summary>
	/// A fleet gone from a battle before its end (<see cref="CCombatSide.Remove"/>): its ships' rows, by ship - each gone
	/// with it, or gone from it before (<see cref="EShipFate.Gone"/>).
	/// </summary>
	public void Left(long hour, int battle, CCombat combat, CUnit fleet)
	{
		if (!_battles.TryGetValue(combat, out Dictionary<int, CShip>? ships))
		{
			return;
		}
		foreach (int ship in ships.Where(pair => pair.Value.Unit == fleet.Id).Select(pair => pair.Key).OrderBy(id => id).ToList())
		{
			Write(hour, battle, ship, ships[ship], Holds(fleet, ship) ? EShipFate.Left : EShipFate.Gone);
			ships.Remove(ship);
		}
	}

	/// <summary>
	/// As a battle ends, with the number the record gave it: every ship still kept, by ship - there at the end where its
	/// fleet is on a side and holds it, gone from it where its fleet is on a side without it, else gone before the end unseen.
	/// </summary>
	public void Ended(long hour, int battle, CCombat combat)
	{
		_partial.Remove(combat);
		if (!_battles.Remove(combat, out Dictionary<int, CShip>? ships))
		{
			return;
		}
		foreach ((int ship, CShip s) in ships.OrderBy(pair => pair.Key))
		{
			CUnit? fleet = combat.Attacker.Units.FirstOrDefault(unit => unit.Id == s.Unit) ?? combat.Defender.Units.FirstOrDefault(unit => unit.Id == s.Unit);
			Write(hour, battle, ship, s, fleet is null ? EShipFate.Left : Holds(fleet, ship) ? EShipFate.Stayed : EShipFate.Gone);
		}
	}

	private static bool Holds(CUnit fleet, int ship) => fleet.SubUnits.Any(s => s.Id == ship);

	private void Write(long hour, int battle, int ship, CShip s, EShipFate afloat)
	{
		EShipFate fate = s.Strength < CNavalLosses.LeastStrengthAfloat.Raw ? EShipFate.Sunk : afloat;
		_ship.Add(hour, battle, ship, s.Unit, s.Owner, s.Side, (int)fate, Whole(s.StrengthStart), Whole(s.Strength),
			Whole(s.OrganisationStart), Whole(s.Organisation), Whole(s.StrengthTaken), Whole(s.OrganisationTaken));
	}

	private static int Whole(long figure) => (int)Math.Clamp(figure, int.MinValue, int.MaxValue);

	// ---- For a page, and in the save ----------------------------------------------------------------------------------

	/// <summary>
	/// Each battle at sea being fought and its ships so far, by the number the record gave it and by ship, the owner as its
	/// text: what a save keeps, and what a page shows of an engagement not yet ended.
	/// </summary>
	public IReadOnlyList<(int Battle, int Ship, CShip Figures, string Owner)> Open(Func<CCombat, int> number)
	{
		var open = new List<(int, int, CShip, string)>();
		foreach ((CCombat combat, Dictionary<int, CShip> ships) in _battles)
		{
			int battle = number(combat);
			if (battle <= 0)
			{
				continue;
			}
			open.AddRange(ships.Select(pair => (battle, pair.Key, pair.Value, _texts.Text(pair.Value.Owner))));
		}
		return open.OrderBy(entry => entry.Item1).ThenBy(entry => entry.Item2).ToList();
	}

	/// <summary>
	/// A save's ships, read with its rows, set back on the game's battles as the record starts (<see cref="SetBack"/>), the
	/// owner as its text; and whether the save kept them at all - one from before did not, and every battle at sea it had
	/// open has none.
	/// </summary>
	public void Reopen(IEnumerable<(int Battle, int Ship, CShip Figures, string Owner)> ships, bool kept)
	{
		_reopened.Clear();
		_reopened.AddRange(ships);
		_kept = kept;
	}

	private readonly List<(int Battle, int Ship, CShip Figures, string Owner)> _reopened = new();
	private bool _kept = true;

	/// <summary>As the record starts on a loaded game: the save's ships put back on its battles, by their numbers.</summary>
	public void SetBack(IReadOnlyDictionary<CCombat, int> battles)
	{
		foreach ((int number, int ship, CShip figures, string owner) in _reopened)
		{
			if (battles.FirstOrDefault(pair => pair.Value == number).Key is not { Kind: ECombatKind.Naval } combat)
			{
				continue;
			}
			if (!_battles.TryGetValue(combat, out Dictionary<int, CShip>? ships))
			{
				_battles[combat] = ships = new Dictionary<int, CShip>();
			}
			ships[ship] = figures with { Owner = _texts.Of(owner) };
		}
		if (!_kept)
		{
			_partial.UnionWith(battles.Keys.Where(combat => combat.Kind == ECombatKind.Naval && !_battles.ContainsKey(combat)));
		}
		// And those a save made since kept as partial, so that a second save and load starts no ship part way.
		_partial.UnionWith(battles.Where(pair => pair.Key.Kind == ECombatKind.Naval && _reopenedPartial.Contains(pair.Value)
			&& !_battles.ContainsKey(pair.Key)).Select(pair => pair.Key));
		_reopened.Clear();
		_reopenedPartial.Clear();
		_kept = true;
	}

	/// <summary>The battles at sea being fought that keep no ships - open in a save from before - by the record's numbers in order: what a save keeps of them.</summary>
	public IReadOnlyList<int> PartialBattles(Func<CCombat, int> number) =>
		_partial.Select(number).Where(n => n > 0).OrderBy(n => n).ToList();

	/// <summary>A save's partial battles (<see cref="PartialBattles"/>), set back by number with its ships (<see cref="SetBack"/>).</summary>
	public void ReopenPartial(IEnumerable<int> battles)
	{
		_reopenedPartial.Clear();
		_reopenedPartial.AddRange(battles);
	}

	private readonly List<int> _reopenedPartial = new();
}
