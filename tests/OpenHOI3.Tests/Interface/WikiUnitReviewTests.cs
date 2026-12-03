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
/// The unit page's sections beyond land battles as the review of 2026-12-03 left them (<c>docs/mechanics/wiki.md</c>,
/// section 4): a raid on a port's ships told as damage to ships, not aircraft shot down; a passenger lost aboard, or
/// handed to another fleet, no longer "aboard" for good; a figure under what is shown left out, not said as nought;
/// raids counted as battles; a fleet's losses by fight shown a battle at a time as its battles' table shows them; and
/// the record's engagements, whose reading threw once, read whole the next time.
/// </summary>
public class WikiUnitReviewTests
{
	private static readonly CCountryTag Jap = new("JAP");
	private static readonly CCountryTag Chi = new("CHI");

	private static string Localise(string key) => key switch
	{
		"JAP" => "Japan",
		"JAP_ADJ" => "Japanese",
		"CHI" => "China",
		"CHI_ADJ" => "Chinese",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CUnit Unit(CGameState state, CCountryTag owner, EUnitKind kind, int id, int location, string type, EUnitBranch branch, int parts = 1)
	{
		var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
		for (int i = 0; i < parts; i++)
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10 + i, Unit = unit, Name = $"Part {id * 10 + i}",
				Strength = new CFixedPoint(300000), Organisation = new CFixedPoint(30000) });
		}
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	private static void To(CGameState state, long hour)
	{
		CDate before = state.Date;
		state.SetClock(hour);
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// Japan at war with China from 1 July 1937: Japanese naval bombers (4), two Japanese fleets (1, 2), a Japanese
	/// division (6) and a second (8), a Chinese fleet (3) in Xiamen's port and Chinese fighters (7) there. The record begun.
	/// </summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1937, 7, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Nagasaki", isSea: false) { Owner = Jap, Controller = Jap },
				new CProvince(2, "East China Sea", isSea: true),
				new CProvince(3, "Xiamen", isSea: false) { Owner = Chi, Controller = Chi },
				new CProvince(4, "Shanghai", isSea: false) { Owner = Chi, Controller = Chi },
			},
			new[]
			{
				new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Chi, Name = "China", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Unit(state, Jap, EUnitKind.Air, 4, 1, "naval_bomber", EUnitBranch.Air, 2);
		Unit(state, Jap, EUnitKind.Navy, 1, 2, "transport_ship", EUnitBranch.Naval);
		Unit(state, Jap, EUnitKind.Navy, 2, 2, "transport_ship", EUnitBranch.Naval);
		Unit(state, Jap, EUnitKind.Division, 6, 1, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Jap, EUnitKind.Division, 8, 1, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Chi, EUnitKind.Navy, 3, 3, "light_cruiser", EUnitBranch.Naval, 2);
		Unit(state, Chi, EUnitKind.Air, 7, 3, "interceptor", EUnitBranch.Air);
		new CStartWarCommand(Jap, Chi).Execute(state);
		state.Playthrough.Start(state);
		To(state, state.TotalHours + 1);
		return state;
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>A shot of the fight's and its target settled with so much strength taken off it.</summary>
	private static void Hit(CGameState state, CCombat fight, CUnit firing, CSubUnit target, long strength)
	{
		CDamageTrace.Shot(state, fight, firing, target, strength * 10, 1000);
		target.Strength = new CFixedPoint(target.Strength.Raw - strength);
		CDamageTrace.Settled(state, fight, target, strength * 10, 1000, target.Strength.Raw + strength, target.Organisation.Raw, target.Unit!.SubUnits.Count);
	}

	/// <summary>A raid on a province's ground by the Japanese bombers, the Chinese fleet and fighters in it its other side.</summary>
	private static CCombat Raid(CGameState state, int province = 3)
	{
		var raid = new CCombat(province, ECombatKind.GroundBombing);
		raid.Attacker.Add(U(state, 4));
		raid.Defender.Add(U(state, 3));
		raid.Defender.Add(U(state, 7));
		state.Combats.Add(raid);
		return raid;
	}

	private static void End(CGameState state, CCombat fight)
	{
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
	}

	private static CWikiPage Page(CGameState state, int unit) => new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Unit, unit.ToString()))!;

	private static List<string> Cells(CWikiTable table, int row) => table.Rows[row].Cells.Select(Says).ToList();

	[Fact]
	public void A_raid_on_ships_in_port_is_told_as_ships_hit_not_aircraft_shot_down()
	{
		CGameState state = Game();
		CCombat raid = Raid(state);
		Hit(state, raid, U(state, 4), U(state, 3).SubUnits[0], 154470);
		End(state, raid);

		CWikiPage page = Page(state, 4);
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Shot down");
		Assert.Equal("1", Says(page.Infobox.Single(row => row.Label == "Ships hit").Value!));
		CWikiSection dealt = page.Sections.Single(s => s.Heading == "Damage dealt");
		Assert.Equal("Its fire hit one ship in one fight.", Says(dealt.Blocks[0].Paragraph!));
		// The points stay in the table, beside the ships.
		// A raid on a province's ground by its kind, not by a share of what it hit (the user, 2026-12-04).
		Assert.Equal(new[] { "Raids on the ground", "1", "1", "154.4" }, Cells(dealt.Blocks[1].Table!, 0).Take(4));
	}

	[Fact]
	public void A_raid_that_hit_ships_and_aircraft_is_told_as_one_total_and_no_air_strength_shot_down()
	{
		CGameState state = Game();
		CCombat raid = Raid(state);
		Hit(state, raid, U(state, 4), U(state, 3).SubUnits[0], 3000);
		Hit(state, raid, U(state, 4), U(state, 7).SubUnits[0], 1000);
		End(state, raid);

		CWikiPage page = Page(state, 4);
		var table = page.Sections.Single(s => s.Heading == "Damage dealt").Blocks[1].Table!;
		Assert.Single(table.Rows);
		Assert.Equal(new[] { "Raids on the ground", "1", "1", "4.0" }, Cells(table, 0).Take(4));
		// Which part was aircraft is not known: nothing is said shot down.
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Shot down");
	}

	[Fact]
	public void What_comes_to_under_a_tenth_is_left_out_not_said_as_nought()
	{
		CGameState state = Game();
		// The Chinese fighters' guns, defending, take a twentieth of a point off a bomber's wing.
		CCombat raid = Raid(state);
		Hit(state, raid, U(state, 7), U(state, 4).SubUnits[0], 50);
		state.Playthrough.Bombed(state, raid, U(state, 4), EBombingDamage.Building, "naval_base", 40);
		state.Playthrough.Bombed(state, raid, U(state, 4), EBombingDamage.Building, "industry", 1500);
		End(state, raid);

		CWikiPage fighters = Page(state, 7);
		Assert.DoesNotContain(fighters.Infobox, row => row.Label == "Shot down");
		Assert.DoesNotContain(fighters.Sections, s => s.Heading == "Damage dealt");
		CWikiTable targets = Page(state, 4).Sections.Single(s => s.Heading == "Strategic bombing").Blocks[1].Table!;
		Assert.Equal(new[] { "Industry", "1.5 levels" }, Cells(targets, 0));
		Assert.Single(targets.Rows);
	}

	[Fact]
	public void Raids_are_counted_as_battles_not_as_each_hours_engagement()
	{
		CGameState state = Game();
		for (int sortie = 0; sortie < 3; sortie++)
		{
			CCombat raid = Raid(state);
			state.Playthrough.Bombed(state, raid, U(state, 4), EBombingDamage.Building, "naval_base", 500);
			To(state, state.TotalHours + 1);
			End(state, raid);
			To(state, state.TotalHours + 6);
		}

		CWikiSection bombing = Page(state, 4).Sections.Single(s => s.Heading == "Strategic bombing");
		Assert.Equal("Its bombs struck one province in one raid.", Says(bombing.Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_fleets_losses_are_rounded_a_row_at_a_time_and_totalled_from_the_exact_figures()
	{
		CGameState state = Game();
		foreach (int province in new[] { 2, 4 })
		{
			var battle = new CCombat(province, ECombatKind.Naval);
			battle.Attacker.Add(U(state, 3));
			battle.Defender.Add(U(state, 1));
			state.Combats.Add(battle);
			Hit(state, battle, U(state, 3), U(state, 1).SubUnits[0], 2000);
			CStrengthTrace.Lost(state, U(state, 3).SubUnits[1], 1500, ELossCause.Combat, battle);
			End(state, battle);
			To(state, state.TotalHours + 24 * 10);
		}

		CWikiPage page = Page(state, 3);
		// 1.5 points a battle: a whole one in each battle's row; three in the battles' total and in the fight's row, each the
		// exact figures added and rounded once (2026-12-04).
		CWikiTable battles = page.Sections.Single(s => s.Heading == "Battles").Blocks[0].Table!;
		Assert.Equal("1", Cells(battles, 0)[^1]);
		Assert.Equal("3", Cells(battles, battles.Rows.Count - 1)[^1]);
		Assert.Equal("3", Cells(page.Sections.Single(s => s.Heading == "Damage dealt").Blocks[1].Table!, 0)[^1]);
	}

	[Fact]
	public void A_passenger_lost_aboard_is_told_lost_and_one_whose_fleet_was_merged_handed_on()
	{
		CGameState state = Game();
		CUnit lost = U(state, 6), handed = U(state, 8);
		state.Playthrough.Carried(state, lost, U(state, 1), boarded: true, 1);
		state.Playthrough.Carried(state, handed, U(state, 2), boarded: true, 1);
		To(state, state.TotalHours + 24);
		// The first fleet sinks with its passenger; the second is merged into the first's place and its passenger gets off
		// from the fleet it was merged into.
		state.Playthrough.UnitRemoved(state, lost, EUnitRemoval.PassengerLost);
		state.Country(Jap)!.Units.Remove(lost);
		To(state, state.TotalHours + 24);
		CUnit merged = U(state, 2);
		state.Playthrough.UnitRemoved(state, merged, EUnitRemoval.Merged);
		state.Country(Jap)!.Units.Remove(merged);
		state.Playthrough.Carried(state, handed, U(state, 1), boarded: false, 4);
		To(state, state.TotalHours + 1);

		CWikiTable first = Page(state, 6).Sections.Single(s => s.Heading == "Carried by sea and air").Blocks[1].Table!;
		Assert.Equal(new[] { "Unit 1", "1 Jul 1937", "Lost aboard 2 Jul 1937", "–", "–" }, Cells(first, 0));
		CWikiSection second = Page(state, 8).Sections.Single(s => s.Heading == "Carried by sea and air");
		Assert.Equal("It was carried once, landing on an enemy's ground once, at Shanghai on 3 July 1937.", Says(second.Blocks[0].Paragraph!));
		Assert.Equal(new[] { "Unit 1", "3 Jul 1937", "3 Jul 1937", "Shanghai", "Yes" }, Cells(second.Blocks[1].Table!, 0));
		Assert.Equal(new[] { "Unit 2", "1 Jul 1937", "To another carrier 3 Jul 1937", "–", "–" }, Cells(second.Blocks[1].Table!, 1));
		// And the fleet's own page has it lost, not aboard.
		Assert.DoesNotContain(Page(state, 1).Sections.Single(s => s.Heading == "Units carried").Blocks[1].Table!.Rows, row => Says(row.Cells[2]) == "aboard");
	}

	[Fact]
	public void A_passenger_told_with_another_carrier_while_the_first_sails_on_is_not_said_handed_over()
	{
		CGameState state = Game();
		CUnit passenger = U(state, 8);
		state.Playthrough.Carried(state, passenger, U(state, 2), boarded: true, 1);
		To(state, state.TotalHours + 48);
		// Put off untold - as a country going into exile has its divisions - and next told getting off another fleet, the
		// first still in the game: not a hand-over, and when it boarded the second is not known (the maintainer's review).
		state.Playthrough.Carried(state, passenger, U(state, 1), boarded: false, 4);
		To(state, state.TotalHours + 1);

		CWikiTable table = Page(state, 8).Sections.Single(s => s.Heading == "Carried by sea and air").Blocks[1].Table!;
		Assert.Equal(new[] { "Unit 1", "–", "3 Jul 1937", "Shanghai", "Yes" }, Cells(table, 0));
		Assert.Equal(new[] { "Unit 2", "1 Jul 1937", "By 3 Jul 1937, not told", "–", "–" }, Cells(table, 1));
	}

	[Fact]
	public void The_battles_read_once_are_read_whole_again_after_a_reading_that_threw()
	{
		CGameState state = Game();
		CCombat raid = Raid(state);
		Hit(state, raid, U(state, 4), U(state, 3).SubUnits[0], 3000);
		End(state, raid);
		int engagement = state.Playthrough.TableNamed("battle_started")![0, 0];
		bool armed = true;
		var record = new CWikiRecord(state, new CWikiWords(key =>
		{
			if (armed)
			{
				armed = false;
				throw new InvalidOperationException("a read that fails once");
			}
			return Localise(key);
		}));

		Assert.Throws<InvalidOperationException>(() => record.IsEngagement(engagement));
		Assert.True(record.IsEngagement(engagement));
		Assert.Equal(engagement, record.BattleOf(engagement));
		Assert.NotEqual("", record.BattleName(engagement));
	}
}
