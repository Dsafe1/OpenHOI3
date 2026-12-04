using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's account of why a land battle went as it did (<c>docs/mechanics/playthrough.md</c>, sections 2 and 3;
/// 2026-12-04): each thing the hour multiplied in, what it changed of each side's attack and defence, the shots, hits and
/// the dice's average, the tactics and the days - told from inside the battle's hour, which it must leave as it was; kept
/// over a save while the battle is fought; and none written for a battle a save from before had open.
/// </summary>
public class PlaythroughBattleAnalysisTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static CSubUnitType Infantry()
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		void Set(string statistic, string value) => type.Stats.Values.Set(statistic, CFixedPoint.Parse(value));
		Set(CSubUnitType.MaxStrength, "30");
		Set(CSubUnitType.DefaultOrganisation, "30");
		Set(CSubUnitType.Officers, "100");
		Set(CSubUnitType.CombatWidth, "1");
		Set(CSubUnitStats.BuildCostManpower, "2.33");
		Set(CMovementSpeed.MaximumSpeed, "4");
		Set(CUnitTotals.SoftAttack, "2");
		Set(CUnitTotals.HardAttack, "0.67");
		Set(CUnitTotals.Defensiveness, "4");
		Set(CSubUnitStats.Toughness, "3");
		Set(CUnitTotals.Softness, "1");
		return type;
	}

	/// <summary>Germany at war with Poland: Berlin (1) beside Posen (2) across a river, both land; the base game's defines for a battle.</summary>
	private static CGameState Game(bool recorded)
	{
		var defines = new CDefines();
		void Define(string name, string value) => defines.Set(CManpower.MilitarySection, name, CFixedPoint.Parse(value));
		Define(CMovementSpeed.LandSpeedModifier, "0.05");
		Define(CMovementSpeed.CombatMovementSpeed, "0.33");
		Define(CFrontLine.BaseWidth, "10");
		Define(CFrontLine.AdditionalWidth, "5");
		Define(CLandFire.OrganisationDice, "4");
		Define(CLandFire.StrengthDice, "2");
		Define(CLandFire.OrganisationDiceOnSoft, "5");
		Define(CLandFire.StrengthDiceOnSoft, "2");
		Define(CLandFire.OrganisationDeflection, "0.5");
		Define(CLandFire.StrengthDeflection, "0.5");
		Define(CLandFire.OrganisationDamage, "7.5");
		Define(CLandFire.StrengthDamage, "0.6");
		Define(CLandFire.ChanceToAvoid, "70");
		Define(CLandFire.ChanceToAvoidUndefended, "48");
		Define(CCombatDamage.OfficerLoss, "0.007");
		Define(CCombatRetreat.RetreatProgress, "0.9");
		Define(CAttackDelay.Delay, "168");
		Define(CAttackDelay.DelayPeriod, "12");
		Define(CAttackDelay.DelayModify, "10");
		Define(CCombatModifiers.RiverPenalty, "-0.5");
		Define(CCombatModifiers.NightPenalty, "-0.5");
		var war = new CWar("war");
		war.Attackers.Add(Ger);
		war.Defenders.Add(Pol);
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger,
					Edges = new[] { new CProvinceEdge(2, EProvinceEdgeKind.River, 0, CFixedPoint.One) } },
				new CProvince(2, "Posen", isSea: false) { Owner = Pol, Controller = Pol,
					Edges = new[] { new CProvinceEdge(1, EProvinceEdgeKind.River, 0, CFixedPoint.One) } },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
			}, defines: defines, wars: new[] { war }, buildings: CTestRoads.With(new CBuilding[0])).Paved();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.TurnedOff = !recorded;
		Division(state, Ger, 1, 3);
		Division(state, Pol, 2, 2);
		state.Playthrough.Start(state);
		return state;
	}

	private static void Division(CGameState state, CCountryTag owner, int province, int brigades)
	{
		var unit = new CUnit(EUnitKind.Division, owner) { Id = ++state.LastUnitId, Location = province, Name = "Division" };
		for (int i = 0; i < brigades; i++)
		{
			CSubUnitType type = Infantry();
			var brigade = new CSubUnit(type)
			{
				Id = ++state.LastUnitId, Unit = unit, Strength = CFixedPoint.Parse("30"), Highest = CFixedPoint.Parse("30"),
				Organisation = CFixedPoint.Parse("30"), Experience = CFixedPoint.Zero,
			};
			brigade.Stats.CopyFrom(type.Stats);
			unit.SubUnits.Add(brigade);
		}
		state.Country(owner)!.Units.Add(unit);
		state.ForgetPositions();
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.SeedHour();
		CMovement.RunHourly(state);
		CCombats.RunHourly(state);
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>Each brigade's strength and organisation and the generator's draws: what a battle's hour changes.</summary>
	private static string Look(CGameState state) => state.Random.Draws + " " + string.Join(" ", state.Countries.SelectMany(c => c.Units)
		.SelectMany(u => u.SubUnits).Select(b => $"{b.Strength.Raw}/{b.Organisation.Raw}"));

	private static CPlaythroughTable T(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	private static int F(CPlaythroughTable table, int row, string column) => table[row, table.ColumnOf(column)];

	[Fact]
	public void Recording_a_battle_changes_nothing_of_it()
	{
		CGameState recorded = Game(recorded: true), not = Game(recorded: false);
		foreach (CGameState state in new[] { recorded, not })
		{
			state.Country(Ger)!.Units[0].Path.Add(2);
		}
		for (int hour = 0; hour < 400 && (hour == 0 || recorded.Combats.Count > 0); hour++)
		{
			Hour(recorded);
			Hour(not);
			Assert.Equal(Look(not), Look(recorded));
		}
		Assert.Empty(recorded.Combats);
		Assert.True(T(recorded, "battle_fire").Count > 0);
		Assert.Equal(0, T(not, "battle_fire").Count);
	}

	[Fact]
	public void The_factor_lines_add_up_to_what_was_fired_and_the_shots_to_the_hits()
	{
		CGameState state = Game(recorded: true);
		state.Country(Ger)!.Units[0].Path.Add(2);
		for (int hour = 0; hour < 30; hour++)
		{
			Hour(state);
		}
		CCombat battle = Assert.Single(state.Combats);
		CPlaythroughBattleAnalysis.CTally tally = state.Playthrough.OpenAnalysisOf(state.Playthrough.EngagementOf(battle))!;
		CPlaythroughBattleAnalysis.CSide attacker = tally.Sides[0];
		// To the millionth of a shot: what was brought, every line, and what was fired.
		Assert.Equal(attacker.Fired, attacker.Brought + attacker.Factors.Values.Sum(f => f.Attack) + attacker.Landing);
		Assert.Equal(attacker.StandHad, attacker.StandBrought + attacker.Factors.Values.Sum(f => f.Defence) + attacker.StandLanding);
		// The attacker crossed a river every hour it fired, at half its attack.
		CPlaythroughBattleAnalysis.CFactor river = attacker.Factors[ECombatModifier.River];
		Assert.Equal(attacker.UnitHours, river.UnitHours);
		Assert.Equal(-500 * river.UnitHours, river.Figure);
		Assert.Equal(-attacker.Brought / 2, river.Attack);
		Assert.Equal(attacker.Shots, attacker.Met + attacker.Beyond);
		Assert.InRange(attacker.Hits, 0, attacker.Shots);
		// Every shot met at the better chance lands 30 in a hundred, every one beyond 52; a shot at the edge between.
		Assert.InRange(attacker.Expected, attacker.Met * 3000 + attacker.Beyond * 3000, attacker.Met * 3000 + attacker.Beyond * 5200);
		// The sides as each day's fighting began: its first hour, and 24 hours on.
		Assert.Equal(new[] { 1, 2, 1, 2 }, tally.Days.Select(d => d.Side));
		Assert.Equal(new[] { 0, 0, 24, 24 }, tally.Days.Select(d => d.Round));
	}

	[Fact]
	public void A_shots_chance_to_land_is_the_better_chance_while_defence_lasts_and_the_worse_after()
	{
		CGameState state = Game(recorded: false);
		CUnit target = state.Country(Pol)!.Units[0];
		// A defence of 2.5 shots: two met for sure, the third met one time in two.
		Assert.Equal(3000, CLandFire.LandingChance(state, target, 2500, 0));
		Assert.Equal(3000, CLandFire.LandingChance(state, target, 2500, 1));
		Assert.Equal(50 * 30 + 50 * 52, CLandFire.LandingChance(state, target, 2500, 2));
		Assert.Equal(5200, CLandFire.LandingChance(state, target, 2500, 3));
		// The land fire reads the target's two chances once for all its shots and hands them on: the same chance each time.
		long met = CLandFire.ChanceToAvoidMet(state, target);
		long beyond = state.Defines[CManpower.MilitarySection, CLandFire.ChanceToAvoidUndefended].Raw;
		for (int used = 0; used <= 3; used++)
		{
			Assert.Equal(CLandFire.LandingChance(state, target, 2500, used), CLandFire.LandingChance(2500, used, met, beyond));
		}
	}

	[Fact]
	public void A_shot_rolled_with_its_chances_read_before_lands_as_one_that_reads_them()
	{
		CGameState one = Game(recorded: false), other = Game(recorded: false);
		CUnit a = one.Country(Pol)!.Units[0], b = other.Country(Pol)!.Units[0];
		long met = CLandFire.ChanceToAvoidMet(other, b);
		long beyond = other.Defines[CManpower.MilitarySection, CLandFire.ChanceToAvoidUndefended].Raw;
		for (int shot = 0; shot < 40; shot++)
		{
			Assert.Equal(CLandFire.Hits(one, a, 2500), CLandFire.Hits(other, b, 2500, met, beyond));
			Assert.Equal(a.DefencesUsed, b.DefencesUsed);
		}
		Assert.Equal(one.Random.Draws, other.Random.Draws);
	}

	/// <summary>An hour with no battle fought in it: the record's look alone.</summary>
	private static void Tick(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	private static CGameState Load(string save, Action<CGameState> asSaved, bool fromBefore = false)
	{
		CGameState loaded = Game(recorded: true);
		asSaved(loaded);
		loaded.Playthrough.Clear();
		ClausewitzNode block = ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key);
		if (fromBefore)
		{
			// A save of 3 December 2026: no tallies kept.
			block.Children.RemoveAll(node => node.Key is CSaveBattleAnalysis.KeptKey or CSaveBattleAnalysis.OpenKey);
		}
		CSavePlaythrough.Read(loaded, block, new CSaveReport());
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	private static List<string> Rows(CGameState state, string table) => Enumerable.Range(0, T(state, table).Count)
		.Select(row => string.Join(",", Enumerable.Range(0, T(state, table).Columns.Length)
			.Select(c => T(state, table).IsText[c] ? state.Playthrough.Texts.Text(T(state, table)[row, c]) : T(state, table)[row, c].ToString()))).ToList();

	/// <summary>A battle of Germany's on Posen, its units at an hour's figures: the attacker across the river by night, the defender dug in.</summary>
	private static CCombat Battle(CGameState state)
	{
		var battle = new CCombat(2, ECombatKind.Land);
		battle.Attacker.Add(state.Country(Ger)!.Units[0]);
		battle.Defender.Add(state.Country(Pol)!.Units[0]);
		state.Combats.Add(battle);
		return battle;
	}

	/// <summary>An hour's fire told to the record as the battle's hour tells it: each unit's list, then its shots.</summary>
	private static void Fire(CGameState state, CCombat battle)
	{
		CUnit attacker = battle.Attacker.Units[0], defender = battle.Defender.Units[0];
		attacker.CombatModifiers.Clear();
		attacker.CombatModifiers.Add(new CCombatModifier(ECombatModifier.River, new CFixedPoint(-500), new CFixedPoint(-500)));
		attacker.CombatModifiers.Add(new CCombatModifier(ECombatModifier.Night, new CFixedPoint(-500), CFixedPoint.Zero));
		attacker.CombatAttack = new CFixedPoint(250);
		attacker.CombatDefence = new CFixedPoint(500);
		defender.CombatModifiers.Clear();
		defender.CombatModifiers.Add(new CCombatModifier(ECombatModifier.DugIn, new CFixedPoint(200), new CFixedPoint(200)));
		defender.CombatAttack = new CFixedPoint(1200);
		defender.CombatDefence = new CFixedPoint(1200);
		CBattleTrace.Fired(state, battle, battle.Attacker, attacker, 8010, 250);
		CBattleTrace.Fired(state, battle, battle.Defender, defender, 5340, 1200);
		CBattleTrace.Shot(state, battle, battle.Attacker, defender, 9600, 0, landed: true);
		CBattleTrace.Shot(state, battle, battle.Defender, attacker, 4500, 4, landed: false);
	}

	private static readonly string[] Analysis = { "battle_fire", "battle_factor", "battle_tactic", "battle_day" };

	[Fact]
	public void A_battle_saved_half_fought_writes_its_whole_account_after_a_load()
	{
		CGameState straight = Game(recorded: true);
		CCombat battle = Battle(straight);
		Tick(straight);
		Fire(straight, battle);
		string save = Save(straight);
		Assert.Contains("battle_analysis=yes", save, StringComparison.Ordinal);
		Assert.Contains("open_battle_analysis", save, StringComparison.Ordinal);

		CCombat? again = null;
		CGameState loaded = Load(save, state =>
		{
			again = Battle(state);
			state.AdvanceOneHour();
		});
		Assert.Equal(save, Save(loaded));
		foreach ((CGameState state, CCombat fought) in new[] { (straight, battle), (loaded, again!) })
		{
			Fire(state, fought);
			state.Playthrough.BattleEnded(state, fought);
		}
		foreach (string table in Analysis)
		{
			Assert.Equal(Rows(straight, table), Rows(loaded, table));
		}
		CPlaythroughTable fire = T(straight, "battle_fire"), factor = T(straight, "battle_factor");
		// Two hours of 8.01 shots brought, a quarter of them fired: the river took half, the night half of what was left.
		Assert.Equal(1602, F(fire, 0, "brought"));
		Assert.Equal(401, F(fire, 0, "fired"));
		int river = Enumerable.Range(0, factor.Count).Single(row => straight.Playthrough.Texts.Text(F(factor, row, "factor")) == "BM_RIVER_PENALTY");
		Assert.Equal(-801, F(factor, river, "attack"));
		Assert.Equal(2, F(fire, 0, "hits"));
		// Each landed shot's chance: a defence of 9.6 with none spent, at the better chance - 30 hundredths of a hit.
		Assert.Equal(60, F(fire, 0, "expected"));
	}

	[Fact]
	public void A_land_battle_open_in_a_save_from_before_writes_no_account()
	{
		CGameState straight = Game(recorded: true);
		CCombat battle = Battle(straight);
		Tick(straight);
		Fire(straight, battle);
		CGameState loaded = Load(Save(straight), state =>
		{
			Battle(state);
			state.AdvanceOneHour();
		}, fromBefore: true);
		CCombat kept = loaded.Combats.Single();
		Fire(loaded, kept);
		loaded.Playthrough.BattleEnded(loaded, kept);
		foreach (string table in Analysis)
		{
			Assert.Equal(0, T(loaded, table).Count);
		}
		Assert.True(T(loaded, "battle_ended").Count > 0);
	}

	[Fact]
	public void A_land_battle_open_in_a_save_from_before_stays_without_an_account_over_a_second_save_and_load()
	{
		CGameState straight = Game(recorded: true);
		CCombat battle = Battle(straight);
		Tick(straight);
		Fire(straight, battle);
		CGameState once = Load(Save(straight), state =>
		{
			Battle(state);
			state.AdvanceOneHour();
		}, fromBefore: true);
		Fire(once, once.Combats.Single());
		string again = Save(once);
		Assert.Contains("partial_analysis", again, StringComparison.Ordinal);

		CGameState twice = Load(again, state =>
		{
			Battle(state);
			state.AdvanceOneHour();
		});
		Assert.Equal(again, Save(twice));
		CCombat kept = twice.Combats.Single();
		Assert.Equal(new[] { 1 }, twice.Playthrough.Analysis.PartialBattles(combat => combat == kept ? 1 : 0));
		Fire(twice, kept);
		twice.Playthrough.BattleEnded(twice, kept);
		foreach (string table in Analysis)
		{
			Assert.Equal(0, T(twice, table).Count);
		}
	}
}
