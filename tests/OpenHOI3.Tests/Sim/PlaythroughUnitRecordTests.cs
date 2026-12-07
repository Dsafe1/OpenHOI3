using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What the playthrough record keeps of units beyond a land battle (<c>docs/mechanics/playthrough.md</c>, sections 2 and 3;
/// 2026-12-03): the damage dealt and taken in a battle at sea, in the air and in a bombing, shared out by what each shot
/// asked; what bombs took off a province (<c>bombing</c>); an air unit's and a fleet's orders (<c>unit_mission</c>); land
/// units carried and landed (<c>unit_carried</c>); a unit's organisation and experience a month - and each of the open
/// ones saved half done and loaded, going on as without the load.
/// </summary>
public class PlaythroughUnitRecordTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CSubUnitType Cruiser = new("light_cruiser", EUnitBranch.Naval);
	private static readonly CSubUnitType Bomber = new("tactical_bomber", EUnitBranch.Air);
	private static readonly CSubUnitType Infantry = new("infantry_brigade", EUnitBranch.Land);

	/// <summary>
	/// Germany at war with England: two German fleets and an English one in the North Sea, a German bomber group in Berlin,
	/// an English division in London and a German one in Berlin; the record begun.
	/// </summary>
	private static CGameState Game(bool recorded = true, CDate? date = null)
	{
		var state = new CGameState(date ?? new CDate(1940, 6, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "North Sea", isSea: true),
				new CProvince(3, "London", isSea: false) { Owner = Eng, Controller = Eng },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Eng, Name = "United Kingdom", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Unit(state, Ger, EUnitKind.Navy, 1, 2, Cruiser, 2);
		Unit(state, Ger, EUnitKind.Navy, 2, 2, Cruiser, 1);
		Unit(state, Eng, EUnitKind.Navy, 3, 2, Cruiser, 2);
		Unit(state, Ger, EUnitKind.Air, 4, 1, Bomber, 2);
		Unit(state, Eng, EUnitKind.Division, 5, 3, Infantry, 1);
		Unit(state, Ger, EUnitKind.Division, 6, 1, Infantry, 1);
		new CStartWarCommand(Ger, Eng).Execute(state);
		if (recorded)
		{
			state.Playthrough.Start(state);
			Hour(state);
		}
		return state;
	}

	private static CUnit Unit(CGameState state, CCountryTag owner, EUnitKind kind, int id, int location, CSubUnitType type, int parts)
	{
		var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
		for (int i = 0; i < parts; i++)
		{
			unit.SubUnits.Add(new CSubUnit(type) { Id = id * 10 + i, Unit = unit, Name = $"Part {id * 10 + i}",
				Strength = new CFixedPoint(10000), Organisation = new CFixedPoint(30000) });
		}
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(country => country.Units).Single(unit => unit.Id == id);

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>A naval battle in the North Sea: the two German fleets against the English one.</summary>
	private static CCombat SeaBattle(CGameState state)
	{
		var battle = new CCombat(2, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Attacker.Add(U(state, 2));
		battle.Defender.Add(U(state, 3));
		state.Combats.Add(battle);
		return battle;
	}

	/// <summary>
	/// An hour's fire at the first English ship: the first German fleet's shot asks 3,000 of its strength and 1,000 of its
	/// organisation, the second's 1,000 and 3,000, and something no shot told of - a province's guns - another 4,000 of
	/// strength; settling takes 2,000 and 400 off it.
	/// </summary>
	private static void FireAndSettle(CGameState state, CCombat battle)
	{
		CSubUnit ship = U(state, 3).SubUnits[0];
		CDamageTrace.Shot(state, battle, U(state, 1), ship, 3000, 1000);
		CDamageTrace.Shot(state, battle, U(state, 2), ship, 1000, 3000);
		(long strength, long organisation) = (ship.Strength.Raw, ship.Organisation.Raw);
		ship.Strength = new CFixedPoint(strength - 2000);
		ship.Organisation = new CFixedPoint(organisation - 400);
		CDamageTrace.Settled(state, battle, ship, 8000, 4000, strength, organisation, brigades: 2);
	}

	private static Dictionary<int, (int StrengthDealt, int StrengthTaken, int OrganisationDealt, int OrganisationTaken)> Units(CGameState state)
	{
		CPlaythroughTable units = state.Playthrough.TableNamed("battle_unit")!;
		return Enumerable.Range(0, units.Count).ToDictionary(row => units[row, units.ColumnOf("unit")], row =>
			(units[row, units.ColumnOf("strength_dealt")], units[row, units.ColumnOf("strength_taken")],
				units[row, units.ColumnOf("organisation_dealt")], units[row, units.ColumnOf("organisation_taken")]));
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	/// <summary>The save read into a game made as the save's, as the loader reads it: forgotten, read, and the record started.</summary>
	private static CGameState Load(string save, Action<CGameState> asSaved)
	{
		CGameState loaded = Game(recorded: false);
		asSaved(loaded);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	/// <summary>Every row of every table, a line each, with its hour, for two games to be set beside each other.</summary>
	private static List<string> Rows(CGameState state)
	{
		var rows = new List<string>();
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			for (int row = 0; row < table.Count; row++)
			{
				rows.Add($"{table.Name} {table.Hours[row]}: " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
					.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())));
			}
		}
		return rows;
	}

	[Fact]
	public void What_settling_takes_off_a_ship_is_shared_out_to_those_who_hit_it_by_what_each_asked()
	{
		CGameState state = Game();
		CCombat battle = SeaBattle(state);

		FireAndSettle(state, battle);
		state.Playthrough.BattleEnded(state, battle);

		var units = Units(state);
		// 2,000 taken of notes of 8,000: three eighths to the first, an eighth to the second, half to nobody. Organisation
		// as the target's average: 400 over its two ships, by the shots' 1,000 and 3,000 of 4,000.
		Assert.Equal((750, 0, 50, 0), units[1]);
		Assert.Equal((250, 0, 150, 0), units[2]);
		Assert.Equal((0, 2000, 0, 400), units[3]);
	}

	[Fact]
	public void A_faithful_game_keeps_no_shot()
	{
		CGameState state = Game(recorded: false);
		state.Rules.CopyFrom(new CRules());
		state.Playthrough.Start(state);
		CCombat battle = SeaBattle(state);
		FireAndSettle(state, battle);
		state.Playthrough.BattleEnded(state, battle);
		Assert.Equal(0, state.Playthrough.Rows);
	}

	[Fact]
	public void A_land_battles_shots_are_told_at_its_units_not_at_their_brigades()
	{
		// A land battle's shot is asked of a unit (CDamageTrace.ShotAtUnit, PlaythroughLandDealtTests); one at a brigade is no
		// land battle's, and tells nothing.
		CGameState state = Game();
		var battle = new CCombat(3, ECombatKind.Land);
		battle.Attacker.Add(U(state, 6));
		battle.Defender.Add(U(state, 5));
		state.Combats.Add(battle);
		CSubUnit brigade = U(state, 5).SubUnits[0];
		CDamageTrace.Shot(state, battle, U(state, 6), brigade, 3000, 1000);
		CDamageTrace.Settled(state, battle, brigade, 3000, 1000, brigade.Strength.Raw + 30, brigade.Organisation.Raw + 10, 1);
		state.Playthrough.BattleEnded(state, battle);
		Assert.All(Units(state).Values, figures => Assert.Equal((0, 0, 0, 0), figures));
	}

	[Fact]
	public void A_battle_at_sea_saved_half_fought_writes_its_whole_damage_at_its_end_after_a_load()
	{
		CGameState straight = Game();
		CCombat battle = SeaBattle(straight);
		FireAndSettle(straight, battle);
		Hour(straight);
		string save = Save(straight);
		Assert.Contains("open_battle_dealt=", save, StringComparison.Ordinal);

		CCombat? again = null;
		CGameState loaded = Load(save, state =>
		{
			again = SeaBattle(state);
			state.AdvanceOneHour();
			state.AdvanceOneHour();
			// The ship as the save left it: what its row in the battle (battle_ship) ends on.
			CSubUnit ship = U(state, 3).SubUnits[0], was = U(straight, 3).SubUnits[0];
			(ship.Strength, ship.Organisation) = (was.Strength, was.Organisation);
		});
		Assert.Equal(save, Save(loaded));
		foreach ((CGameState state, CCombat fought) in new[] { (straight, battle), (loaded, again!) })
		{
			FireAndSettle(state, fought);
			state.Playthrough.BattleEnded(state, fought);
		}

		Assert.Equal((1500, 0, 100, 0), Units(straight)[1]);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void Bombs_are_summed_by_unit_and_target_and_written_as_the_unit_leaves_with_what_it_dealt()
	{
		CGameState state = Game();
		var bombing = new CCombat(3, ECombatKind.LandBombing);
		CUnit bombers = U(state, 4);
		bombing.Attacker.Add(bombers);
		bombing.Defender.Add(U(state, 5));
		state.Combats.Add(bombing);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Building, "industry", 1500);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Stockpile, "supplies", 700);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Building, "industry", 1500);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Building, "infra", 0);
		CSubUnit brigade = U(state, 5).SubUnits[0];
		CDamageTrace.Shot(state, bombing, bombers, brigade, 40000, 8000);
		CDamageTrace.Settled(state, bombing, brigade, 40000, 8000, brigade.Strength.Raw + 400, brigade.Organisation.Raw + 80, 1);

		bombing.Attacker.Remove(state, bombers);

		CPlaythroughTable rows = state.Playthrough.TableNamed("bombing")!;
		Assert.Equal(new[] { "unit", "owner", "province", "battle", "target", "kind", "damage" }, rows.Columns);
		var told = Enumerable.Range(0, rows.Count).Select(row => (rows[row, 0], state.Playthrough.Texts.Text(rows[row, 1]), rows[row, 2],
			state.Playthrough.Texts.Text(rows[row, 4]), (EBombingDamage)rows[row, 5], rows[row, 6])).ToList();
		Assert.Equal(new[] { (4, "GER", 3, "industry", EBombingDamage.Building, 3000), (4, "GER", 3, "supplies", EBombingDamage.Stockpile, 700) }, told);
		Assert.Equal((400, 0, 80, 0), Units(state)[4]);
	}

	[Fact]
	public void A_bombing_saved_half_done_writes_its_whole_at_its_end_after_a_load()
	{
		CCombat Bombing(CGameState state)
		{
			var bombing = new CCombat(3, ECombatKind.GroundBombing);
			bombing.Attacker.Add(U(state, 4));
			state.Combats.Add(bombing);
			return bombing;
		}
		CGameState straight = Game();
		CCombat bombing = Bombing(straight);
		straight.Playthrough.Bombed(straight, bombing, U(straight, 4), EBombingDamage.Production, "energy", 250);
		Hour(straight);
		string save = Save(straight);
		Assert.Contains("open_bombing=", save, StringComparison.Ordinal);

		CCombat? again = null;
		CGameState loaded = Load(save, state =>
		{
			again = Bombing(state);
			state.AdvanceOneHour();
			state.AdvanceOneHour();
		});
		Assert.Equal(save, Save(loaded));
		foreach ((CGameState state, CCombat fought) in new[] { (straight, bombing), (loaded, again!) })
		{
			state.Playthrough.Bombed(state, fought, U(state, 4), EBombingDamage.Production, "energy", 250);
			state.Playthrough.BattleEnded(state, fought);
		}

		CPlaythroughTable rows = straight.Playthrough.TableNamed("bombing")!;
		Assert.Equal(500, rows[Assert.Single(Enumerable.Range(0, rows.Count)), rows.ColumnOf("damage")]);
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void An_air_units_and_a_fleets_orders_are_told_as_they_change_and_a_land_units_are_not()
	{
		CGameState state = Game();
		U(state, 4).Order = EUnitOrder.StrategicBombing;
		U(state, 4).OrderProvince = 3;
		U(state, 6).Order = EUnitOrder.Move;
		U(state, 6).OrderProvince = 3;
		Hour(state);
		U(state, 4).Order = EUnitOrder.None;
		U(state, 4).OrderProvince = 0;
		U(state, 1).Order = EUnitOrder.Patrol;
		U(state, 1).OrderProvince = 2;
		Hour(state);
		Hour(state);

		CPlaythroughTable missions = state.Playthrough.TableNamed("unit_mission")!;
		var told = Enumerable.Range(0, missions.Count).Select(row => ((long)missions.Hours[row], missions[row, 0], (EUnitOrder)missions[row, 1], missions[row, 2])).ToList();
		long first = state.TotalHours - 2;
		Assert.Equal(new[] { (first, 4, EUnitOrder.StrategicBombing, 3), (first + 1, 1, EUnitOrder.Patrol, 2), (first + 1, 4, EUnitOrder.None, 0) },
			told.OrderBy(t => t.Item1).ThenBy(t => t.Item2));
	}

	[Fact]
	public void An_order_given_between_hours_and_saved_is_told_at_the_next_hour_after_a_load_as_without_one()
	{
		static void Between(CGameState state)
		{
			U(state, 4).Order = EUnitOrder.PortStrike;
			U(state, 4).OrderProvince = 3;
		}
		CGameState straight = Game();
		Between(straight);
		string save = Save(straight);
		Assert.Contains("missions=", save, StringComparison.Ordinal);
		CGameState loaded = Load(save, state =>
		{
			state.AdvanceOneHour();
			Between(state);
		});
		Assert.Equal(save, Save(loaded));

		Hour(straight);
		Hour(loaded);

		Assert.Contains(Rows(straight), row => row.StartsWith($"unit_mission {straight.TotalHours}: 4,{(int)EUnitOrder.PortStrike},3", StringComparison.Ordinal));
		Assert.Equal(Rows(straight), Rows(loaded));
	}

	[Fact]
	public void A_land_unit_carried_is_told_boarding_and_getting_off_and_landing_on_an_enemys_ground()
	{
		CGameState state = Game();
		CUnit division = U(state, 6), fleet = U(state, 1), planes = U(state, 4);
		state.Playthrough.Carried(state, division, fleet, boarded: true, 1);
		state.Playthrough.Carried(state, division, fleet, boarded: false, 3);
		state.Playthrough.Carried(state, division, fleet, boarded: false, 1);
		state.Playthrough.Carried(state, division, planes, boarded: false, 3);
		state.Playthrough.Carried(state, division, planes, boarded: false, 3, paradropped: true);

		CPlaythroughTable carried = state.Playthrough.TableNamed("unit_carried")!;
		Assert.Equal(new[] { "unit", "carrier", "boarded", "province", "landing" }, carried.Columns);
		var told = Enumerable.Range(0, carried.Count).Select(row => string.Join(",", Enumerable.Range(0, 5).Select(c => carried[row, c]))).ToList();
		// Ashore in London from the sea is a landing on England's ground; in Berlin, at home, not; a plane's passenger lands
		// only dropped.
		Assert.Equal(new[] { "6,1,1,1,0", "6,1,0,3,1", "6,1,0,1,0", "6,4,0,3,0", "6,4,0,3,1" }, told);
	}

	[Fact]
	public void A_units_month_keeps_its_organisation_and_experience_at_the_tables_end()
	{
		CGameState state = Game(date: new CDate(1940, 6, 30));
		CUnit fleet = U(state, 3);
		fleet.SubUnits[0].Organisation = new CFixedPoint(20000);
		fleet.SubUnits[1].Organisation = new CFixedPoint(40000);
		fleet.SubUnits[0].Experience = new CFixedPoint(10000);
		fleet.SubUnits[1].Experience = new CFixedPoint(20000);
		while (state.Date.Month == 6)
		{
			Hour(state);
		}

		CPlaythroughTable months = state.Playthrough.TableNamed("unit_month")!;
		Assert.Equal(new[] { "organisation", "experience" }, months.Columns[^2..]);
		int row = months.Where(months.ColumnOf("unit"), 3).Single();
		Assert.Equal(30000, months[row, months.ColumnOf("organisation")]);
		Assert.Equal(15000, months[row, months.ColumnOf("experience")]);
	}
}
