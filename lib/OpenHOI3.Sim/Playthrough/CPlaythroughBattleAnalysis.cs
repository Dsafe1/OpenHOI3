using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's account of why a land battle went as it did (<c>docs/mechanics/playthrough.md</c>, section 2):
/// for each side, the attack its units brought and each thing the hour multiplied in down to what they fired, the same for
/// the shots they could meet, the shots fired, met, landed and the dice's average of those landed, the tactics picked, and
/// each side's front, strength and organisation at the start of each day of fighting and at the end. It is told from inside
/// the battle's hour (<see cref="CBattleTrace"/>) and only reads: nothing here is read by the game, and nothing of the
/// game is changed. Summed over the battle, kept in the save while it is fought, and written as its rows at its end.
/// </summary>
public sealed class CPlaythroughBattleAnalysis
{
	private readonly CPlaythroughTable _fire, _factor, _tactic, _day;
	private readonly Func<string?, int> _text;

	/// <summary>A tally's shot figures are kept in millionths of a shot, and written in hundredths.</summary>
	public const long Fine = 1_000_000;

	/// <summary>What a written shot figure is counted in: a hundredth of a shot.</summary>
	public const long Written = 100;

	/// <summary>A shot's chance of landing is kept in ten-thousandths of a hit, and written in hundredths.</summary>
	public const long ChanceScale = 10_000;

	/// <summary>The hours of a day of fighting, at the start of each of which the sides are looked at.</summary>
	public const int DayHours = 24;

	/// <summary>One thing the hour multiplied in, summed over the unit-hours it was on a firing unit.</summary>
	public sealed class CFactor
	{
		/// <summary>The hours of a unit on the front, firing, that had it.</summary>
		public long UnitHours { get; set; }

		/// <summary>Its figure for the attack over those hours, in thousandths: -0.5 is half off.</summary>
		public long Figure { get; set; }

		/// <summary>What it changed of the side's attack, each unit's in shots of its own, in millionths of a shot.</summary>
		public long Attack { get; set; }

		/// <summary>What it changed of the shots the side could meet, each unit's of its own, in millionths of a shot.</summary>
		public long Defence { get; set; }
	}

	/// <summary>One side's sums over a battle.</summary>
	public sealed class CSide
	{
		/// <summary>The hours of a unit on the front that fired at a target.</summary>
		public long UnitHours { get; set; }

		/// <summary>The shots its units brought - their attack against the target each drew, before the hour's things - in millionths.</summary>
		public long Brought { get; set; }

		/// <summary>The attack they fired, in millionths of a shot: what was brought with every thing the hour multiplied in.</summary>
		public long Fired { get; set; }

		/// <summary>What a landing's progress did to the attack after the hour's things (<c>transport.md</c>, section 9), in millionths.</summary>
		public long Landing { get; set; }

		/// <summary>The shots its units could have met with their defensiveness or toughness alone, in millionths.</summary>
		public long StandBrought { get; set; }

		/// <summary>The shots they could meet with every thing of the hour, in millionths.</summary>
		public long StandHad { get; set; }

		/// <summary>What a landing's progress did to that, in millionths.</summary>
		public long StandLanding { get; set; }

		/// <summary>Shots the side fired that were rolled for.</summary>
		public long Shots { get; set; }

		/// <summary>Of those, the ones the target met with its defence, at the better chance.</summary>
		public long Met { get; set; }

		/// <summary>And the ones beyond its defence, at the worse.</summary>
		public long Beyond { get; set; }

		/// <summary>Of those, the ones that landed.</summary>
		public long Hits { get; set; }

		/// <summary>Each shot's chance of landing as it stood before its rolls, summed, in ten-thousandths of a hit.</summary>
		public long Expected { get; set; }

		/// <summary>Each thing the hour multiplied in, by kind.</summary>
		public SortedDictionary<ECombatModifier, CFactor> Factors { get; } = new();
	}

	/// <summary>A side's tactic as picked: when, the battle's rounds by then, whether it picked first, whether the other's countered it, its leader's skill.</summary>
	public readonly record struct CTactic(int Side, string Name, long At, int Round, bool First, bool Countered, int Skill);

	/// <summary>A side as it stood: when, the rounds fought by then, its front and reserves, its strength and organisation summed in thousandths, its brigades.</summary>
	public readonly record struct CDay(int Side, long At, int Round, int Front, int Reserves, long Strength, long Organisation, int Brigades);

	/// <summary>Everything kept of one battle while it is fought.</summary>
	public sealed class CTally
	{
		/// <summary>The attacker's, then the defender's.</summary>
		public CSide[] Sides { get; } = { new(), new() };

		public List<CTactic> Tactics { get; } = new();

		public List<CDay> Days { get; } = new();

		public CSide Of(bool attacker) => Sides[attacker ? 0 : 1];
	}

	private readonly Dictionary<CCombat, CTally> _tallies = new(ReferenceEqualityComparer.Instance);

	/// <summary>The land battles a save from before this was kept had open: their tally would start part way, so none is kept.</summary>
	private readonly HashSet<CCombat> _partial = new(ReferenceEqualityComparer.Instance);

	public CPlaythroughBattleAnalysis(Func<string, string, CPlaythroughTable> table, Func<string?, int> text)
	{
		_text = text;
		_fire = table("battle_fire", "*battle side unit_hours brought fired landing stand_brought stand_had stand_landing shots met beyond hits expected");
		_factor = table("battle_factor", "*battle side $factor unit_hours figure attack defence");
		_tactic = table("battle_tactic", "*battle side $tactic at round first countered skill");
		_day = table("battle_day", "*battle side at round front reserves strength organisation brigades");
	}

	public void Clear()
	{
		_tallies.Clear();
		_partial.Clear();
		_reopened.Clear();
		_reopenedPartial.Clear();
		// As a save is loaded: one whose record kept no tallies - or no record at all - has every land battle it had open
		// begun before what is kept here, until its block says otherwise (Reopen).
		_kept = false;
	}

	private CTally? TallyOf(CCombat combat)
	{
		if (combat.Kind != ECombatKind.Land || _partial.Contains(combat))
		{
			return null;
		}
		if (!_tallies.TryGetValue(combat, out CTally? tally))
		{
			tally = new CTally();
			_tallies[combat] = tally;
		}
		return tally;
	}

	/// <summary>The tally of a battle being fought, or null - for a page, asked while no hours run.</summary>
	public CTally? Open(CCombat combat) => _tallies.GetValueOrDefault(combat);

	/// <summary>Whether a battle being fought was open in a save from before its tally was kept, and so has none.</summary>
	public bool IsPartial(CCombat combat) => _partial.Contains(combat);

	// ---- Told from the battle's hour --------------------------------------------------------------------------------

	/// <summary>
	/// A unit on the front about to fire: the shots it brings against the target it drew (thousandths) and the factor its
	/// attack is fired with, the landing's scale in it. Each thing on its list is multiplied in again here, as the hour did, to
	/// find what each changed - the engine's own steps, read off and not changed.
	/// </summary>
	public void Fired(CGameState state, CCombat combat, CCombatSide side, CUnit unit, long brought, long figure)
	{
		if (TallyOf(combat) is not { } tally)
		{
			return;
		}
		CSide s = tally.Of(side.IsAttacker);
		// A unit is met with its defensiveness where it defends and its toughness where it attacks (CLandFire.Fire).
		long stand = CUnitTotals.Sum(unit, side.IsAttacker ? CSubUnitStats.Toughness : CUnitTotals.Defensiveness).Raw;
		long attack = CFixedPoint.Scale, defence = CFixedPoint.Scale;
		foreach (CCombatModifier modifier in unit.CombatModifiers)
		{
			long nextAttack = Math.Max(modifier.Attack.Raw + CFixedPoint.Scale, Least) * attack / CFixedPoint.Scale;
			long nextDefence = defence * Math.Max(modifier.Defence.Raw + CFixedPoint.Scale, Least) / CFixedPoint.Scale;
			if (!s.Factors.TryGetValue(modifier.Kind, out CFactor? factor))
			{
				factor = new CFactor();
				s.Factors[modifier.Kind] = factor;
			}
			factor.UnitHours++;
			factor.Figure += modifier.Attack.Raw;
			factor.Attack += (nextAttack - attack) * brought;
			factor.Defence += (nextDefence - defence) * stand;
			attack = nextAttack;
			defence = nextDefence;
		}
		long had = unit.CombatDefence.Raw * unit.LandingDefence.Raw / CFixedPoint.Scale;
		s.UnitHours++;
		s.Brought += CFixedPoint.Scale * brought;
		s.Fired += figure * brought;
		s.Landing += (figure - unit.CombatAttack.Raw) * brought;
		s.StandBrought += CFixedPoint.Scale * stand;
		s.StandHad += had * stand;
		s.StandLanding += (had - unit.CombatDefence.Raw) * stand;
		// Where something besides the list set the products (none does), the rest of the step stays unexplained: put
		// on the landing's line, which is what sits between the list and what was fired.
		s.Landing += (unit.CombatAttack.Raw - attack) * brought;
		s.StandLanding += (unit.CombatDefence.Raw - defence) * stand;
	}

	/// <summary>The least any one thing leaves of a unit's attack or defence, in thousandths, as the hour has it.</summary>
	private const long Least = 10;

	/// <summary>A shot rolled for: its chance of landing before its rolls, in ten-thousandths, whether the target met it with its defence, and whether it landed.</summary>
	public void Shot(CCombat combat, CCombatSide side, long chance, bool met, bool landed)
	{
		if (TallyOf(combat) is not { } tally)
		{
			return;
		}
		CSide s = tally.Of(side.IsAttacker);
		s.Shots++;
		if (met)
		{
			s.Met++;
		}
		else
		{
			s.Beyond++;
		}
		if (landed)
		{
			s.Hits++;
		}
		s.Expected += chance;
	}

	/// <summary>At the top of a land battle's hour: at the start of each day of fighting, each side as it stands.</summary>
	public void Hour(CGameState state, CCombat combat)
	{
		if (combat.Duration % DayHours == 0 && TallyOf(combat) is { } tally)
		{
			Look(state, combat, tally);
		}
	}

	private static void Look(CGameState state, CCombat combat, CTally tally)
	{
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			long strength = 0, organisation = 0;
			int brigades = 0;
			foreach (CUnit unit in side.Units)
			{
				foreach (CSubUnit brigade in unit.SubUnits)
				{
					strength += brigade.Strength.Raw;
					organisation += brigade.Organisation.Raw;
					brigades++;
				}
			}
			tally.Days.Add(new CDay(side.IsAttacker ? 1 : 2, state.TotalHours, combat.Duration, side.Front.Count, side.Reserves.Count,
				strength, organisation, brigades));
		}
	}

	/// <summary>
	/// After the tactics were picked: each side's, where both sides picked - at the start of each day, and whenever a pick
	/// made in between gave a side another. The side whose leader has less skill picks first, the attacker of two alike.
	/// </summary>
	public void Picked(CGameState state, CCombat combat)
	{
		if (combat.Attacker.Standing.Count == 0 || combat.Defender.Standing.Count == 0 || TallyOf(combat) is not { } tally)
		{
			return;
		}
		int attack = CCombatTactics.LeaderSkill(combat.Attacker), defence = CCombatTactics.LeaderSkill(combat.Defender);
		foreach (CCombatSide side in new[] { combat.Attacker, combat.Defender })
		{
			int number = side.IsAttacker ? 1 : 2;
			string name = side.Tactic?.Name ?? "";
			bool due = combat.Duration % DayHours == 0;
			if (!due && tally.Tactics.LastOrDefault(t => t.Side == number) is { Name: { } last } && last == name)
			{
				continue;
			}
			bool first = side.IsAttacker ? attack <= defence : defence < attack;
			tally.Tactics.Add(new CTactic(number, name, state.TotalHours, combat.Duration, first,
				CCombatTactics.Counters(combat.Other(side).Tactic, side.Tactic), side.IsAttacker ? attack : defence));
		}
	}

	/// <summary>As a battle ends, with the number the record gave it: its sides as they stand last, and every row of it written.</summary>
	public void Ended(CGameState state, CCombat combat, int battle)
	{
		_partial.Remove(combat);
		if (!_tallies.Remove(combat, out CTally? tally))
		{
			return;
		}
		Look(state, combat, tally);
		Write(state.TotalHours, battle, tally);
	}

	private void Write(long hour, int battle, CTally tally)
	{
		for (int i = 0; i < 2; i++)
		{
			CSide s = tally.Sides[i];
			if (s.UnitHours == 0 && s.Shots == 0)
			{
				continue;
			}
			_fire.Add(hour, battle, i + 1, Whole(s.UnitHours), Shots(s.Brought), Shots(s.Fired), Shots(s.Landing), Shots(s.StandBrought),
				Shots(s.StandHad), Shots(s.StandLanding), Whole(s.Shots), Whole(s.Met), Whole(s.Beyond), Whole(s.Hits),
				Whole(Round(s.Expected, ChanceScale / Written)));
		}
		for (int i = 0; i < 2; i++)
		{
			foreach ((ECombatModifier kind, CFactor f) in tally.Sides[i].Factors)
			{
				_factor.Add(hour, battle, i + 1, _text(KeyOf(kind)), Whole(f.UnitHours), Whole(f.Figure), Shots(f.Attack), Shots(f.Defence));
			}
		}
		foreach (CTactic t in tally.Tactics)
		{
			_tactic.Add(hour, battle, t.Side, _text(t.Name), Whole(t.At), t.Round, t.First ? 1 : 0, t.Countered ? 1 : 0, t.Skill);
		}
		foreach (CDay d in tally.Days)
		{
			_day.Add(hour, battle, d.Side, Whole(d.At), d.Round, d.Front, d.Reserves, Whole(d.Strength), Whole(d.Organisation), d.Brigades);
		}
	}

	/// <summary>The original's name of a thing an hour multiplies in (<c>BM_TERRAIN</c>), or the engine's own where it has none.</summary>
	public static string KeyOf(ECombatModifier kind) =>
		Array.Find(CCombatModifierKeys.All, pair => pair.Kind == kind).Key ?? kind.ToString();

	private static int Shots(long fine) => Whole(Round(fine, Fine / Written));

	/// <summary>A figure divided and rounded to the nearest, a half away from nought.</summary>
	public static long Round(long value, long by) => value >= 0 ? (value + by / 2) / by : -((-value + by / 2) / by);

	private static int Whole(long figure) => (int)Math.Clamp(figure, int.MinValue, int.MaxValue);

	// ---- In the save --------------------------------------------------------------------------------------------------

	/// <summary>Each land battle being fought and its tally, by the number the record gave it, in that order: what a save keeps.</summary>
	public IReadOnlyList<(int Battle, CTally Tally)> OpenTallies(Func<CCombat, int> number) =>
		_tallies.Select(pair => (number(pair.Key), pair.Value)).Where(pair => pair.Item1 > 0).OrderBy(pair => pair.Item1).ToList();

	/// <summary>
	/// A save's tallies, read with its rows, set back on the game's battles as the record starts (<see cref="SetBack"/>); and
	/// whether the save kept them at all - one from before did not, and every land battle it had open has none.
	/// </summary>
	public void Reopen(IEnumerable<(int Battle, CTally Tally)> tallies, bool kept)
	{
		_reopened.Clear();
		_reopened.AddRange(tallies);
		_kept = kept;
	}

	private readonly List<(int Battle, CTally Tally)> _reopened = new();
	private bool _kept = true;

	/// <summary>As the record starts on a loaded game: the save's tallies put back on its battles, by their numbers.</summary>
	public void SetBack(IReadOnlyDictionary<CCombat, int> battles)
	{
		foreach ((int number, CTally tally) in _reopened)
		{
			if (battles.FirstOrDefault(pair => pair.Value == number).Key is { Kind: ECombatKind.Land } combat)
			{
				_tallies[combat] = tally;
			}
		}
		if (!_kept)
		{
			_partial.UnionWith(battles.Keys.Where(combat => combat.Kind == ECombatKind.Land && !_tallies.ContainsKey(combat)));
		}
		// And those a save made since kept as partial, so that a second save and load starts no tally part way.
		_partial.UnionWith(battles.Where(pair => pair.Key.Kind == ECombatKind.Land && _reopenedPartial.Contains(pair.Value)
			&& !_tallies.ContainsKey(pair.Key)).Select(pair => pair.Key));
		_reopened.Clear();
		_reopenedPartial.Clear();
		_kept = true;
	}

	/// <summary>The land battles being fought that have no tally (<see cref="IsPartial"/>), by the record's numbers in order: what a save keeps of them.</summary>
	public IReadOnlyList<int> PartialBattles(Func<CCombat, int> number) =>
		_partial.Select(number).Where(n => n > 0).OrderBy(n => n).ToList();

	/// <summary>A save's partial battles (<see cref="PartialBattles"/>), set back by number with its tallies (<see cref="SetBack"/>).</summary>
	public void ReopenPartial(IEnumerable<int> battles)
	{
		_reopenedPartial.Clear();
		_reopenedPartial.AddRange(battles);
	}

	private readonly List<int> _reopenedPartial = new();
}
