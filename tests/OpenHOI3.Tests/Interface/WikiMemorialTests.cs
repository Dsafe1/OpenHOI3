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
/// The memorial (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): a country's roll of honour and a war's wall
/// listing every division and ship lost with its place, cause and last commander - a battle named only where the record
/// ties the loss to it, an event's removal no loss; a last stand told only where its rule holds; a division lost aboard
/// the fleet carrying it, on the list of divisions lost at sea and the sunk ship's page; the month's list of shipwrecks;
/// the sea zones by ships sunk; and the second ship of a name told so in its hatnote.
/// </summary>
public class WikiMemorialTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"transport_ship" => "Transport Ship",
		"destroyer" => "Destroyer",
		"infantry_brigade" => "Infantry",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static CUnit Unit(CGameState state, CCountryTag owner, EUnitKind kind, int id, int location, string type, EUnitBranch branch, params string[] parts)
	{
		var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
		for (int i = 0; i < Math.Max(1, parts.Length); i++)
		{
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10 + i, Unit = unit, Name = parts.Length > i ? parts[i] : $"Part {id * 10 + i}",
				Strength = new CFixedPoint(100000), Organisation = new CFixedPoint(30000) });
		}
		state.Country(owner)!.Units.Add(unit);
		return unit;
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>An hour of the game: the clock moved on, what happens in it, then the record's look at its end, as the tick runs them.</summary>
	private static void Hour(CGameState state, Action? during = null)
	{
		CDate before = state.Date;
		state.SetClock(state.TotalHours + 1);
		during?.Invoke();
		state.Playthrough.RunHour(state, before);
	}

	private static void Gone(CGameState state, CUnit unit, EUnitRemoval reason)
	{
		state.Playthrough.UnitRemoved(state, unit, reason);
		state.Country(unit.Owner)!.Units.Remove(unit);
	}

	/// <summary>
	/// Germany at war with Poland from 1 September 1939. A Polish division (11) holds Warszawa through two engagements and is
	/// destroyed there with no way to retreat; another (12) is taken away by an event; a German fleet (20) sinks both ships
	/// of a Polish fleet (21) in the Baltic Sea - ORP Burza and ORP Wicher - with a Polish division (13) aboard; a second
	/// Polish fleet (22) raised later holds a second ORP Burza.
	/// </summary>
	private static CGameState Game()
	{
		var state = new CGameState(new CDate(1939, 9, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Pol, Controller = Pol },
				new CProvince(3, "Baltic Sea", isSea: true),
				new CProvince(4, "Gdynia", isSea: false) { Owner = Pol, Controller = Pol },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "", Capital = 2 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Unit(state, Ger, EUnitKind.Division, 10, 1, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Ger, EUnitKind.Navy, 20, 3, "destroyer", EUnitBranch.Naval, "Z 1");
		Unit(state, Pol, EUnitKind.Division, 11, 2, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Pol, EUnitKind.Division, 12, 2, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Pol, EUnitKind.Division, 13, 4, "infantry_brigade", EUnitBranch.Land);
		Unit(state, Pol, EUnitKind.Navy, 21, 3, "transport_ship", EUnitBranch.Naval, "ORP Burza", "ORP Wicher");
		new CStartWarCommand(Ger, Pol).Execute(state);
		state.Playthrough.Start(state);
		Hour(state);
		for (int i = 0; i < 48; i++)
		{
			Hour(state);
		}
		Unit(state, Pol, EUnitKind.Navy, 22, 4, "destroyer", EUnitBranch.Naval, "ORP Burza");
		Hour(state);

		// Warszawa: two engagements a day apart, the Polish division defending in both and destroyed in the second.
		var first = new CCombat(2, ECombatKind.Land);
		first.Attacker.Add(U(state, 10));
		first.Defender.Add(U(state, 11));
		state.Combats.Add(first);
		Hour(state);
		Hour(state, () => End(state, first));
		for (int i = 0; i < 24; i++)
		{
			Hour(state);
		}
		var second = new CCombat(2, ECombatKind.Land);
		second.Attacker.Add(U(state, 10));
		second.Defender.Add(U(state, 11));
		state.Combats.Add(second);
		Hour(state);
		Hour(state, () =>
		{
			CUnit division = U(state, 11);
			second.Defender.Remove(state, division);
			Gone(state, division, EUnitRemoval.NoRetreat);
		});
		Hour(state, () => End(state, second));
		Hour(state, () => Gone(state, U(state, 12), EUnitRemoval.Script));

		// The Baltic Sea: the division boards, and the fleet carrying it is sunk with it.
		state.Playthrough.Carried(state, U(state, 13), U(state, 21), boarded: true, 4);
		Hour(state);
		var sea = new CCombat(3, ECombatKind.Naval);
		sea.Attacker.Add(U(state, 20));
		sea.Defender.Add(U(state, 21));
		state.Combats.Add(sea);
		Hour(state);
		Hour(state, () =>
		{
			CUnit fleet = U(state, 21);
			foreach (CSubUnit ship in fleet.SubUnits.ToList())
			{
				ship.SunkById = 200;
				CStrengthTrace.Lost(state, ship, ship.Strength.Raw, ELossCause.Combat, sea);
				fleet.SubUnits.Remove(ship);
				CSunkShips.Add(state, Pol, ship);
			}
			Gone(state, fleet, EUnitRemoval.Sunk);
			Gone(state, U(state, 13), EUnitRemoval.PassengerLost);
		});
		Hour(state, () => End(state, sea));
		Hour(state);
		return state;
	}

	private static void End(CGameState state, CCombat fight)
	{
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
	}

	private static CWikiPage Page(CGameState state, EWikiKind kind, string id) => new CWiki(Localise).Page(state, new CWikiAddress(kind, id))!;

	private static List<string> Column(CWikiTable table, int column) => table.Rows.Select(row => Says(row.Cells[column])).ToList();

	[Fact]
	public void A_countrys_roll_of_honour_lists_its_divisions_and_ships_with_how_each_was_lost()
	{
		CWikiPage page = Page(Game(), EWikiKind.Memorial, "POL");
		Assert.Equal("Roll of honour of Poland", page.Title);
		Assert.Contains("in the order they fell: two divisions and two ships.", Says(page.Lead));
		CWikiTable table = page.Sections[0].Blocks.First(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Unit 11", "Unit 13", "ORP Burza", "ORP Wicher" }, Column(table, 1));
		// The event's removal is no loss; a battle is named only where the unit left it in the hour it was lost.
		Assert.Equal("Destroyed with no way to retreat in the Battle of Warszawa", Column(table, 4)[0]);
		Assert.Equal("Lost with the Unit 21, which was carrying it", Column(table, 4)[1]);
		Assert.Equal("Sunk in the Battle of the Baltic Sea", Column(table, 4)[2]);
		Assert.Equal(new[] { "Warszawa", "Gdynia", "Baltic Sea", "Baltic Sea" }, Column(table, 3));
		Assert.Equal("4 lost", Says(Page(Game(), EWikiKind.Country, "POL").Infobox.Single(row => row.Label == "Roll of honour").Value!));
	}

	[Fact]
	public void A_wars_wall_lists_both_sides_losses_in_the_order_they_fell()
	{
		CWikiPage page = Page(Game(), EWikiKind.Wall, "1");
		Assert.Contains("either side lost in it, in the order they fell: two divisions and two ships.", Says(page.Lead));
		CWikiTable byCountry = page.Sections.Single(s => s.Heading == "By country").Blocks[0].Table!;
		Assert.Equal(new[] { "Poland" }, Column(byCountry, 0));
		Assert.Equal("4", Says(byCountry.Rows[0].Cells[^1]));
	}

	[Fact]
	public void A_last_stand_is_told_with_its_rule_where_the_record_proves_it()
	{
		CWikiSection stand = Page(Game(), EWikiKind.Unit, "11").Sections.Single(s => s.Heading == "Last stand");
		string said = Says(stand.Blocks[0].Paragraph!);
		Assert.Contains("It fell in the Battle of Warszawa, its first battle, which it had joined on", said);
		Assert.Contains("It held Warszawa to the last: it had defended it in two engagements of the battle before it was destroyed there with no way to retreat.", said);
		Assert.StartsWith("A last stand, as the Wiki counts one:", stand.Hint);
	}

	[Fact]
	public void A_division_lost_with_its_fleet_is_on_the_list_of_divisions_lost_at_sea_and_its_ships_page()
	{
		CGameState state = Game();
		CWikiPage list = Page(state, EWikiKind.List, "divisions-lost-at-sea");
		Assert.StartsWith("One division has gone down with the ships carrying it: the Unit 13 of Poland, on ", Says(list.Lead));
		CWikiTable table = list.Sections[0].Blocks[0].Table!;
		Assert.Equal(new[] { "Unit 21" }, Column(table, 3));
		Assert.Equal(new[] { "Battle of the Baltic Sea" }, Column(table, 5));
		Assert.DoesNotContain("all hands", Says(list.Lead) + list.Sections[0].Blocks[0].Hint);
		// A carrier is named, so no word of a record from before carriers were kept is printed.
		Assert.Null(list.Sections[0].Blocks[0].Note);

		CWikiSection loss = Page(state, EWikiKind.Ship, "210").Sections.Single(s => s.Heading == "Loss");
		Assert.Equal("It went down with one other ship of the Unit 21: ORP Wicher. The Unit 13, which the fleet was carrying, was lost with it.",
			Says(loss.Blocks[0].Paragraph!));
		Assert.Contains("It was being carried by the Unit 21, which was lost in the Battle of the Baltic Sea.",
			Says(Page(state, EWikiKind.Unit, "13").Sections.Single(s => s.Heading == "Loss").Blocks[0].Paragraph!));
	}

	[Fact]
	public void The_months_list_of_shipwrecks_tells_each_ship_by_its_day()
	{
		CWikiPage page = Page(Game(), EWikiKind.Shipwrecks, "1939-09");
		Assert.Equal("List of shipwrecks in September 1939", page.Title);
		Assert.StartsWith("The list of shipwrecks in September 1939 includes the two warships sunk in the playthrough", Says(page.Lead));
		// The month at a glance names its first and last.
		Assert.StartsWith("ORP Burza\n", Says(page.Infobox.Single(row => row.Label == "First sunk").Value!));
		Assert.StartsWith("ORP Wicher\n", Says(page.Infobox.Single(row => row.Label == "Last sunk").Value!));
		Assert.Equal("2", Says(page.Infobox.Single(row => row.Label == "Poland").Value!));
		CWikiTable day = page.Sections.Single().Blocks[0].Table!;
		// The division aboard told once, on the last of the fleet's ships.
		Assert.Equal("The ship of the Unit 21 (Transport Ship) was sunk in the Battle of the Baltic Sea by Z 1.", Column(day, 2)[0]);
		Assert.Equal("The ship of the Unit 21 (Transport Ship) was sunk in the Battle of the Baltic Sea by Z 1. The Unit 13, aboard, was lost with it.", Column(day, 2)[1]);
	}

	[Fact]
	public void A_division_lost_at_sea_is_counted_in_the_battle_its_fleet_was_lost_in_and_no_other()
	{
		CGameState state = Game();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		// Battle 3, the Baltic Sea: the Polish division aboard, on Poland's side, the defenders'.
		CWikiLoss lost = Assert.Single(CWikiCampaignResult.LostAtSea(r, 1, new[] { 3 }, CWikiAccess.Open(r.State, r)));
		Assert.Equal(("POL", 3), (lost.Owner, lost.Engagement));
		Assert.Equal((0, 1), CWikiCampaignResult.DivisionsLost(r, 1, r.Eng(3).Start, new[] { lost }));
		// Of another war's fighting, none: a campaign counts its own war's engagements alone.
		Assert.Empty(CWikiCampaignResult.LostAtSea(r, 2, new[] { 3 }, CWikiAccess.Open(r.State, r)));
		// Warszawa's battles lost none at sea, the division destroyed there being lost on land.
		Assert.Empty(CWikiCampaignResult.LostAtSea(r, 1, new[] { 1, 2 }, CWikiAccess.Open(r.State, r)));
	}

	[Fact]
	public void A_battles_losses_name_the_few_ships_sunk_in_it()
	{
		CGameState state = Game();
		CWikiPage page = Page(state, EWikiKind.Battle, "3");
		// A naval battle that cost no men: its ships alone, under "Losses".
		int band = page.Infobox.FindIndex(row => row.Label == "Losses");
		Assert.Equal("two ships\nORP Burza and ORP Wicher", Says(page.Infobox[band + 1].Right!));
		Assert.Equal(new[] { "210", "211" }, page.Infobox[band + 1].Right!.Where(run => run.Link is not null).Select(run => run.Link!.Value.Id));
	}

	[Fact]
	public void A_ship_gone_with_its_fleet_as_its_country_was_annexed_is_not_called_sunk()
	{
		CGameState state = Game();
		// The second Polish fleet leaves the game with its country, its ship on the list of those gone, as the game lists it.
		Hour(state, () =>
		{
			CUnit fleet = U(state, 22);
			Gone(state, fleet, EUnitRemoval.Annexed);
			foreach (CSubUnit ship in fleet.SubUnits)
			{
				CSunkShips.Add(state, Pol, ship);
			}
		});
		Hour(state);
		CWikiPage ship = Page(state, EWikiKind.Ship, "220");
		Assert.Contains("It left service on ", Says(ship.Lead));
		Assert.EndsWith(", lost when its country was annexed.", Says(ship.Lead).TrimEnd());
		Assert.DoesNotContain("sunk", Says(ship.Lead));
		Assert.StartsWith("Lost when its country was annexed\n", Says(ship.Infobox.Single(row => row.Label == "Fate").Value!));
		// No shipwreck: the month's list and the index count the two sunk in battle alone.
		Assert.StartsWith("The list of shipwrecks in September 1939 includes the two warships sunk", Says(Page(state, EWikiKind.Shipwrecks, "1939-09").Lead));
		Assert.Equal("2", Says(Page(state, EWikiKind.Shipwrecks, "").Infobox.Single(row => row.Label == "Warships sunk").Value!));
		// A sunk ship is still sunk.
		Assert.Contains("It was sunk on ", Says(Page(state, EWikiKind.Ship, "210").Lead));
	}

	[Fact]
	public void A_land_brigade_has_no_ships_page()
	{
		CGameState state = Game();
		// Brigade 100 is the German division's: numbered as the ships are, it is no ship.
		Assert.Null(new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Ship, "100")));
		Assert.NotNull(new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Ship, "200")));
	}

	[Fact]
	public void Sea_zones_are_ranked_by_ships_sunk_and_the_zone_tells_its_own()
	{
		CGameState state = Game();
		CWikiTable zones = Page(state, EWikiKind.List, "sea-zones-by-ships-sunk").Sections[0].Blocks[0].Table!;
		Assert.Equal(new[] { "1", "Baltic Sea", "2", "–", "2", "–", "1" }, zones.Rows[0].Cells.Select(Says));
		CWikiSection sea = Page(state, EWikiKind.Province, "3").Sections.Single(s => s.Heading == "Losses at sea");
		Assert.Equal("Two ships have gone down in this sea zone: two warships. It ranks first among the sea zones by ships sunk.", Says(sea.Blocks[0].Paragraph!));
	}

	[Fact]
	public void The_second_ship_of_a_name_says_so_and_the_disambiguation_lists_them_by_when_raised()
	{
		CGameState state = Game();
		CWikiPage page = Page(state, EWikiKind.Ship, "220");
		Assert.Equal("This article is about the second Polish ship named ORP Burza. For the other, see ORP Burza (disambiguation).", Says(page.Hatnotes.Single()));
		CWikiPage several = Page(state, EWikiKind.Disambiguation, "ORP Burza");
		var items = several.Sections[0].Blocks.First(b => b.List is not null).List!.Items.Select(Says).ToList();
		Assert.Equal(new[] { "ORP Burza, a Polish ship of the type Transport Ship, in service at the start, lost in 1939", "ORP Burza, a Polish ship of the type Destroyer, raised in 1939" }, items);
	}
}
