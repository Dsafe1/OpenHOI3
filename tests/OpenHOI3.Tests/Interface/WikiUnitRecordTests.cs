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
/// A unit's page's sections from what the record keeps beyond land battles (<c>docs/mechanics/wiki.md</c>, section 4;
/// 2026-12-03): the damage an air unit dealt in the air and on the ground, its missions, what its bombs destroyed, the
/// passages of a division carried and landed and the fleet that carried it, and a unit's organisation and experience a
/// month - each from the record's own rows, made by driving the record as the game does.
/// </summary>
public class WikiUnitRecordTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"ENG" => "United Kingdom",
		"ENG_ADJ" => "British",
		"supplies" => "Supplies",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CUnit Unit(CGameState state, CCountryTag owner, EUnitKind kind, int id, int location, string type, EUnitBranch branch, int parts)
	{
		var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
		for (int i = 0; i < parts; i++)
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10 + i, Unit = unit, Name = $"Part {id * 10 + i}",
				Strength = new CFixedPoint(300000), Organisation = new CFixedPoint(30000), Experience = new CFixedPoint(5000) });
		}
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	/// <summary>An hour, or the clock moved on to an hour, and the record's look at its end.</summary>
	private static void To(CGameState state, long hour)
	{
		CDate before = state.Date;
		state.SetClock(hour);
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// Germany at war with England from 31 May 1940: a German bomber group fighting an English fighter group over London,
	/// then bombing an English division and London's industry and supplies there; its orders - air superiority over
	/// London, none, ground attack there; a German division carried from Berlin by a German fleet and landed at London;
	/// and the months of June and July turned, the bombers' organisation down to 20 and their experience up to 10.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var state = new CGameState(new CDate(1940, 5, 31),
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
		CUnit bombers = Unit(state, Ger, EUnitKind.Air, 4, 1, "tactical_bomber", EUnitBranch.Air, 2);
		CUnit fighters = Unit(state, Eng, EUnitKind.Air, 7, 3, "interceptor", EUnitBranch.Air, 2);
		CUnit fleet = Unit(state, Ger, EUnitKind.Navy, 1, 2, "transport_ship", EUnitBranch.Naval, 1);
		CUnit division = Unit(state, Ger, EUnitKind.Division, 6, 1, "infantry_brigade", EUnitBranch.Land, 1);
		CUnit defenders = Unit(state, Eng, EUnitKind.Division, 5, 3, "infantry_brigade", EUnitBranch.Land, 1);
		new CStartWarCommand(Ger, Eng).Execute(state);
		state.Playthrough.Start(state);
		long hour = state.TotalHours;
		To(state, ++hour);

		bombers.Order = EUnitOrder.AirSuperiority;
		bombers.OrderProvince = 3;
		To(state, ++hour);
		// Over London: the bombers' shots ask 40,000 of an English wing and settling takes 212,400 thousandths of a point -
		// some of it from notes no shot told of.
		var air = new CCombat(3, ECombatKind.Air);
		air.Attacker.Add(bombers);
		air.Defender.Add(fighters);
		state.Combats.Add(air);
		CSubUnit wing = fighters.SubUnits[0];
		CDamageTrace.Shot(state, air, bombers, wing, 40000, 1000);
		wing.Strength = new CFixedPoint(wing.Strength.Raw - 212400);
		CDamageTrace.Settled(state, air, wing, 40000, 1000, wing.Strength.Raw + 212400, wing.Organisation.Raw, 2);
		state.Playthrough.BattleEnded(state, air);
		state.Combats.Remove(air);
		bombers.Order = EUnitOrder.None;
		bombers.OrderProvince = 0;
		To(state, hour += 24);

		bombers.Order = EUnitOrder.GroundAttack;
		bombers.OrderProvince = 3;
		To(state, ++hour);
		var bombing = new CCombat(3, ECombatKind.LandBombing);
		bombing.Attacker.Add(bombers);
		bombing.Defender.Add(defenders);
		state.Combats.Add(bombing);
		CSubUnit brigade = defenders.SubUnits[0];
		CDamageTrace.Shot(state, bombing, bombers, brigade, 50000, 2000);
		brigade.Strength = new CFixedPoint(brigade.Strength.Raw - 43000);
		CDamageTrace.Settled(state, bombing, brigade, 50000, 2000, brigade.Strength.Raw + 43000, brigade.Organisation.Raw, 1);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Building, "industry", 1500);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Building, "industry", 1500);
		state.Playthrough.Bombed(state, bombing, bombers, EBombingDamage.Stockpile, "supplies", 2_000_000);
		state.Playthrough.BattleEnded(state, bombing);
		state.Combats.Remove(bombing);
		To(state, ++hour);

		state.Playthrough.Carried(state, division, fleet, boarded: true, 1);
		To(state, hour += 24);
		state.Playthrough.Carried(state, division, fleet, boarded: false, 3);
		division.Location = 3;
		To(state, ++hour);

		foreach (CSubUnit part in bombers.SubUnits)
		{
			part.Organisation = new CFixedPoint(20000);
			part.Experience = new CFixedPoint(10000);
		}
		To(state, new CDate(1940, 7, 1).DayNumber * (long)CGameState.HoursPerDay);
		return (state, new CWiki(Localise));
	}

	private static CWikiSection Section(CWikiPage page, string heading) => page.Sections.Single(s => s.Heading == heading);

	private static List<string> Cells(CWikiTable table, int row) => table.Rows[row].Cells.Select(Says).ToList();

	[Fact]
	public void An_air_units_page_tells_what_it_shot_down_and_what_its_bombs_cost_the_enemys_troops()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "4"))!;

		Assert.Equal("212.4 air strength", Says(page.Infobox.Single(row => row.Label == "Shot down").Value!));
		CWikiSection dealt = Section(page, "Damage dealt");
		Assert.Equal("Its fire shot down 212.4 air strength in one fight and cost the enemy's troops 4,300 men in one attack.", Says(dealt.Blocks[0].Paragraph!));
		CWikiTable table = dealt.Blocks[1].Table!;
		Assert.Equal(new[] { "Air battles", "1", "212.4", "–" }, Cells(table, 0));
		Assert.Equal(new[] { "Attacks on troops", "1", "4,300", "–" }, Cells(table, 1));
	}

	[Fact]
	public void The_unit_whose_fire_dealt_nothing_beyond_land_has_no_such_section()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "7"))!;
		Assert.DoesNotContain(page.Sections, s => s.Heading == "Damage dealt");
		Assert.DoesNotContain(page.Infobox, row => row.Label == "Shot down");
	}

	[Fact]
	public void An_air_units_missions_are_told_with_where_and_for_how_long_the_latest_first()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiSection missions = Section(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "4"))!, "Missions");

		Assert.Equal("It was sent on two missions, most often air superiority (1) and ground attack (1).", Says(missions.Blocks[0].Paragraph!));
		CWikiTable table = missions.Blocks[1].Table!;
		Assert.Equal(2, table.Rows.Count);
		Assert.Equal(new[] { "Ground attack", "London", "1 Jun 1940", "present", "30" }, Cells(table, 0));
		Assert.Equal(new[] { "Air superiority", "London", "31 May 1940", "1 Jun 1940", "1" }, Cells(table, 1));
	}

	[Fact]
	public void What_its_bombs_destroyed_is_told_by_target_and_province()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiSection bombing = Section(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "4"))!, "Strategic bombing");

		Assert.Equal("Its bombs struck one province in one raid.", Says(bombing.Blocks[0].Paragraph!));
		CWikiTable targets = bombing.Blocks[1].Table!;
		Assert.Equal(new[] { "Industry", "3.0 levels" }, Cells(targets, 0));
		Assert.Equal(new[] { "Supplies stockpiled", "2,000" }, Cells(targets, 1));
		Assert.Equal("London", Cells(bombing.Blocks[3].Table!, 0)[0]);
	}

	[Fact]
	public void A_division_carried_and_landed_and_the_fleet_that_carried_it_each_tell_the_passage()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiSection carried = Section(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "6"))!, "Carried by sea and air");
		Assert.Equal("It was carried once, landing on an enemy's ground once, at London on 2 June 1940.", Says(carried.Blocks[0].Paragraph!));
		Assert.Equal(new[] { "Unit 1", "1 Jun 1940", "2 Jun 1940", "London", "Yes" }, Cells(carried.Blocks[1].Table!, 0));

		CWikiSection passengers = Section(wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "1"))!, "Units carried");
		Assert.Equal("It carried one unit on one passage, landing on an enemy's ground once, at London on 2 June 1940.", Says(passengers.Blocks[0].Paragraph!));
		Assert.Equal("Unit 6", Cells(passengers.Blocks[1].Table!, 0)[0]);
	}

	[Fact]
	public void A_units_organisation_and_experience_are_charted_a_month_in_its_statistics()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Unit, "4"))!;
		CWikiChart chart = page.Statistics.Single(s => s.Heading == "Organisation and experience").Blocks[0].Chart!;
		Assert.Equal(new[] { "Organisation", "Experience" }, chart.Lines.Select(l => l.Label));
		Assert.Equal(new[] { new long[] { 30, 5 }, new long[] { 20, 10 } }, chart.Points.Select(p => p.Values));
	}
}
