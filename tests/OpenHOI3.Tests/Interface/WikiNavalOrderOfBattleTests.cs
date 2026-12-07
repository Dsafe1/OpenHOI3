using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A battle at sea's ships on its page (<c>docs/mechanics/wiki.md</c>, section 4, <i>Battle</i>; 2026-12-07): the opposing
/// forces name each fleet's ships below it, and the order of battle is a ship a row - its type as the game names it, its
/// fleet, what the battle took off its strength and organisation, and its fate as an encyclopedia gives it: sunk and by
/// which ship, damaged or undamaged, retreated or held the field. A battle the record kept no ships of lists them from its
/// fleets with no figure, damaged only where the record saw one hit, and says so.
/// </summary>
public class WikiNavalOrderOfBattleTests
{
	private static readonly CCountryTag Jap = new("JAP");
	private static readonly CCountryTag Chi = new("CHI");

	private static string Localise(string key) => key switch
	{
		"JAP" => "Japan",
		"JAP_ADJ" => "Japanese",
		"CHI" => "China",
		"CHI_ADJ" => "Chinese",
		"heavy_cruiser" => "Heavy Cruiser",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>Japan at war with China: a Japanese fleet of two heavy cruisers (1), a Chinese fleet of three light cruisers (3) and one of a destroyer (5), at sea.</summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1937, 7, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Nagasaki", isSea: false) { Owner = Jap, Controller = Jap },
				new CProvince(2, "East China Sea", isSea: true),
				new CProvince(3, "Xiamen", isSea: false) { Owner = Chi, Controller = Chi },
				new CProvince(4, "Yellow Sea", isSea: true),
			},
			new[]
			{
				new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Chi, Name = "China", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		void Fleet(CCountryTag owner, int id, string type, int ships)
		{
			var unit = new CUnit(EUnitKind.Navy, owner) { Id = id, Location = 2, Name = $"Fleet {id}" };
			for (int i = 0; i < ships; i++)
			{
				unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, EUnitBranch.Naval))
				{
					Id = id * 10 + i, Unit = unit, Name = $"Ship {id * 10 + i}", Strength = new CFixedPoint(100000), Organisation = new CFixedPoint(30000),
				});
			}
			state.Country(owner)!.Units.Add(unit);
		}
		Fleet(Jap, 1, "heavy_cruiser", 2);
		Fleet(Chi, 3, "light_cruiser", 3);
		Fleet(Chi, 5, "destroyer", 1);
		new CStartWarCommand(Jap, Chi).Execute(state);
		state.Playthrough.Start(state);
		Hour(state);
		return state;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// A battle at sea the Chinese lose: Japan's 10 hits 30 twice, sinking it, and 31 once, and 31's fire hits 10; the
	/// destroyer's fleet falls back before the end, and the rest of the Chinese with their side's defeat. Where
	/// <paramref name="unkept"/>, the record keeps none of its ships, as a battle a save from before had open.
	/// </summary>
	private static void Battle(CGameState state, bool unkept = false)
	{
		var battle = new CCombat(2, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Defender.Add(U(state, 3));
		battle.Defender.Add(U(state, 5));
		state.Combats.Add(battle);
		if (unkept)
		{
			Hour(state);
			state.Playthrough.Ships.Reopen(Array.Empty<(int, int, CPlaythroughShipDamage.CShip, string)>(), kept: false);
			state.Playthrough.Ships.SetBack(new Dictionary<CCombat, int> { [battle] = state.Playthrough.EngagementOf(battle) });
		}
		void Round(params (int Firing, int Ship, long Strength, long Organisation)[] hits)
		{
			foreach ((int firing, int id, long strength, long organisation) in hits)
			{
				CSubUnit ship = battle.Attacker.Units.Concat(battle.Defender.Units).SelectMany(u => u.SubUnits).Single(s => s.Id == id);
				ship.PendingStrengthDamage += strength;
				ship.PendingOrganisationDamage += organisation;
				CDamageTrace.Shot(state, battle, U(state, firing), ship, strength, organisation);
				if (ship.Strength.Raw <= strength)
				{
					ship.SunkById = U(state, firing).SubUnits[0].Id;
				}
			}
			CNavalLosses.Settle(state, battle.Attacker);
			CNavalLosses.Settle(state, battle.Defender);
			CNavalLosses.RemoveSunk(state, battle.Attacker);
			CNavalLosses.RemoveSunk(state, battle.Defender);
			Hour(state);
		}
		Round((1, 30, 60000, 9000), (1, 31, 5500, 2000), (3, 10, 1250, 500));
		Round((1, 30, 45000, 0));
		battle.Defender.Remove(state, U(state, 5));
		Round();
		battle.IsConcluded = true;
		battle.AttackerLost = false;
		battle.Defender.Remove(state, U(state, 3));
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		Hour(state);
	}

	/// <summary>A later fight elsewhere, broken off after a round: the first whose ships the record keeps, where the other kept none.</summary>
	private static void Skirmish(CGameState state)
	{
		var battle = new CCombat(4, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Defender.Add(U(state, 5));
		state.Combats.Add(battle);
		Hour(state);
		CNavalLosses.Settle(state, battle.Attacker);
		CNavalLosses.Settle(state, battle.Defender);
		state.Playthrough.BattleEnded(state, battle);
		state.Combats.Remove(battle);
		Hour(state);
	}

	private static CWikiPage Page(CGameState state, int battle = 1) =>
		new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Battle, battle.ToString()))!;

	/// <summary>A camp's order of battle as lines, a row a line, its cells joined by " | ".</summary>
	private static List<string> Order(CWikiPage page, string camp) =>
		page.Statistics.Single(s => s.Heading == "Order of battle").Blocks.Single(b => b.Subheading == camp).Table!.Rows
			.Select(row => string.Join(" | ", row.Cells.Select(Says))).ToList();

	private static List<string> Notes(CWikiPage page) =>
		page.Statistics.Single(s => s.Heading == "Order of battle").Blocks.Where(b => b.Note is not null).Select(b => b.Note!).ToList();

	[Fact]
	public void Each_ship_is_a_row_with_its_damage_and_fate_as_an_encyclopedia_gives_it()
	{
		CGameState state = Game();
		Battle(state);
		CWikiPage page = Page(state);

		Assert.Equal(new[] { "Ship", "Type", "Fleet", "Strength lost", "Organisation lost", "Fate" },
			page.Statistics.Single(s => s.Heading == "Order of battle").Blocks[0].Table!.Columns.Select(c => c.Header));
		Assert.Equal(new[]
		{
			"Ship 10 | Heavy Cruiser | Fleet 1 | 1.3 of 100 | 0.5 of 30 | Damaged; held the field",
			"Ship 11 | Heavy Cruiser | Fleet 1 | – | – | Undamaged; held the field",
		}, Order(page, "Japanese"));
		// The untranslated type keys as they are; the fleet that lost most first, the destroyer's fallen back before the end.
		Assert.Equal(new[]
		{
			"Ship 30 | light_cruiser | Fleet 3 | 100 of 100 | 9 of 30 | Sunk by Ship 10",
			"Ship 31 | light_cruiser | Fleet 3 | 5.5 of 100 | 2 of 30 | Damaged; retreated",
			"Ship 32 | light_cruiser | Fleet 3 | – | – | Undamaged; retreated",
			"Ship 50 | destroyer | Fleet 5 | – | – | Undamaged; retreated",
		}, Order(page, "Chinese"));
		Assert.DoesNotContain(Notes(page), note => note.Contains("not recorded", StringComparison.Ordinal));
	}

	[Fact]
	public void The_opposing_forces_name_each_fleets_ships_below_it()
	{
		CGameState state = Game();
		Battle(state);
		CWikiSection forces = Page(state).Sections.Single(s => s.Heading == "Opposing forces");
		List<List<CWikiRun>> cells = forces.Blocks[0].Table!.Rows[0].Cells;
		Assert.Contains("Fleet 1\n    Ship 10 (Heavy Cruiser), Ship 11 (Heavy Cruiser)", Says(cells[0]), StringComparison.Ordinal);
		Assert.Contains("Fleet 3\n    Ship 30 (light_cruiser), Ship 31 (light_cruiser), Ship 32 (light_cruiser)", Says(cells[1]), StringComparison.Ordinal);
		Assert.Contains("Fleet 5\n    Ship 50 (destroyer)", Says(cells[1]), StringComparison.Ordinal);
		// Each ship a link to its page.
		Assert.Contains(cells[1], run => run.Text == "Ship 31" && run.Link == new CWikiAddress(EWikiKind.Ship, "31"));
	}

	[Fact]
	public void A_battle_still_being_fought_gives_its_ships_so_far_beside_those_whose_fleet_has_left()
	{
		CGameState state = Game();
		var battle = new CCombat(2, ECombatKind.Naval);
		battle.Attacker.Add(U(state, 1));
		battle.Defender.Add(U(state, 3));
		battle.Defender.Add(U(state, 5));
		state.Combats.Add(battle);
		CSubUnit hit = U(state, 3).SubUnits[1];
		hit.PendingStrengthDamage = 5500;
		CNavalLosses.Settle(state, battle.Attacker);
		CNavalLosses.Settle(state, battle.Defender);
		Hour(state);
		battle.Defender.Remove(state, U(state, 5));
		Hour(state);
		CWikiPage page = Page(state);

		Assert.Equal(new[]
		{
			"Ship 30 | light_cruiser | Fleet 3 | – | – | Undamaged; still engaged",
			"Ship 31 | light_cruiser | Fleet 3 | 5.5 of 100 | – | Damaged; still engaged",
			"Ship 32 | light_cruiser | Fleet 3 | – | – | Undamaged; still engaged",
			"Ship 50 | destroyer | Fleet 5 | – | – | Undamaged; retreated",
		}, Order(page, "Chinese"));
	}

	[Fact]
	public void A_battle_the_record_kept_no_ships_of_lists_them_from_its_fleets_with_no_figures_and_says_since_when()
	{
		CGameState state = Game();
		Battle(state, unkept: true);
		// A later fight whose ships the record keeps: the day the note gives.
		state.AdvanceOneHour();
		Skirmish(state);
		CWikiPage page = Page(state);

		Assert.Equal(new[]
		{
			"Ship 10 | Heavy Cruiser | Fleet 1 | Not recorded | Not recorded | Damaged; held the field",
			"Ship 11 | Heavy Cruiser | Fleet 1 | Not recorded | Not recorded | Held the field",
		}, Order(page, "Japanese"));
		Assert.Equal(new[]
		{
			"Ship 30 | light_cruiser | Fleet 3 | Not recorded | Not recorded | Sunk by Ship 10",
			"Ship 31 | light_cruiser | Fleet 3 | Not recorded | Not recorded | Damaged; retreated",
			"Ship 32 | light_cruiser | Fleet 3 | Not recorded | Not recorded | Retreated",
			"Ship 50 | destroyer | Fleet 5 | Not recorded | Not recorded | Retreated",
		}, Order(page, "Chinese"));
		Assert.Contains(Notes(page), note => note.StartsWith("Each ship's damage was not recorded in this battle", StringComparison.Ordinal)
			&& note.EndsWith("The record keeps each ship's damage from " + new CWikiWords(Localise).Date(state.Playthrough.TableNamed("battle_ship")!.Hours[0]) + ".", StringComparison.Ordinal));
	}
}
