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
/// A unit's damage to ships told as ships (<c>docs/mechanics/wiki.md</c>, section 4; 2026-12-04): the infobox's "Ships hit"
/// beside "Ships sunk", a fleet's lead "hitting two ships, sinking one", a wing's "Its fire hit two ships and sank one",
/// the points in the damage table alone; and a record from before ships hit were kept telling its sunk alone, never "hit
/// no ships".
/// </summary>
public class WikiShipsHitTests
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

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>
	/// Japan at war with China: a Japanese fleet (1) fights a Chinese fleet of three ships (3) at sea, hitting two and
	/// sinking one; then Japanese naval bombers (4) strike a second Chinese fleet (5) in Xiamen's port, hitting two of its
	/// ships and sinking one.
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
			},
			new[]
			{
				new CCountry { Tag = Jap, Name = "Japan", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Chi, Name = "China", DefinitionFile = "", Capital = 3 },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		void Unit(CCountryTag owner, EUnitKind kind, int id, int location, string type, EUnitBranch branch, int parts)
		{
			var unit = new CUnit(kind, owner) { Id = id, Location = location, Name = $"Unit {id}" };
			for (int i = 0; i < parts; i++)
			{
				unit.SubUnits.Add(new CSubUnit(new CSubUnitType(type, branch)) { Id = id * 10 + i, Unit = unit, Name = $"Ship {id * 10 + i}", Strength = new CFixedPoint(100000) });
			}
			state.Country(owner)!.Units.Add(unit);
		}
		Unit(Jap, EUnitKind.Navy, 1, 2, "heavy_cruiser", EUnitBranch.Naval, 1);
		Unit(Jap, EUnitKind.Air, 4, 1, "naval_bomber", EUnitBranch.Air, 1);
		Unit(Chi, EUnitKind.Navy, 3, 2, "light_cruiser", EUnitBranch.Naval, 3);
		Unit(Chi, EUnitKind.Navy, 5, 3, "destroyer", EUnitBranch.Naval, 3);
		new CStartWarCommand(Jap, Chi).Execute(state);
		state.Playthrough.Start(state);
		Hour(state);

		Fight(state, new CCombat(2, ECombatKind.Naval), 1, 3);
		Fight(state, new CCombat(3, ECombatKind.GroundBombing), 4, 5);
		return state;
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>The firing unit hits two of the target fleet's ships, 20 points each, and sinks the first.</summary>
	private static void Fight(CGameState state, CCombat fight, int firing, int fleet)
	{
		fight.Attacker.Add(U(state, firing));
		fight.Defender.Add(U(state, fleet));
		state.Combats.Add(fight);
		foreach (CSubUnit ship in U(state, fleet).SubUnits.Take(2).ToList())
		{
			CDamageTrace.Shot(state, fight, U(state, firing), ship, 200000, 1000);
			ship.Strength = new CFixedPoint(ship.Strength.Raw - 20000);
			CDamageTrace.Settled(state, fight, ship, 200000, 1000, ship.Strength.Raw + 20000, ship.Organisation.Raw, 3);
			CStrengthTrace.Lost(state, ship, 20000, ELossCause.Combat, fight);
		}
		CSubUnit sunk = U(state, fleet).SubUnits[0];
		sunk.SunkById = U(state, firing).SubUnits[0].Id;
		U(state, fleet).SubUnits.Remove(sunk);
		CSunkShips.Add(state, Chi, sunk);
		Hour(state);
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		Hour(state);
	}

	private static CWikiPage Page(CGameState state, int unit) => new CWiki(Localise).Page(state, new CWikiAddress(EWikiKind.Unit, unit.ToString()))!;

	private static string Info(CWikiPage page, string label) => Says(page.Infobox.Single(row => row.Label == label).Value!);

	[Fact]
	public void A_fleets_page_tells_the_ships_it_hit_beside_those_it_sank()
	{
		CWikiPage page = Page(Game(), 1);
		Assert.Equal("2", Info(page, "Ships hit"));
		Assert.Equal("1", Info(page, "Ships sunk"));
		Assert.Contains("It fought in one battle, hitting two ships and sinking one. ", Says(page.Lead));
		CWikiSection dealt = page.Sections.Single(s => s.Heading == "Damage dealt");
		Assert.Equal("Its fire hit two ships in one fight.", Says(dealt.Blocks[0].Paragraph!));
		CWikiTable table = dealt.Blocks[1].Table!;
		Assert.Equal(new[] { "Fight", "Battles", "Ships hit", "Damage", "Strength lost" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "Naval battles", "1", "2", "40.0" }, table.Rows[0].Cells.Take(4).Select(Says));
		Assert.DoesNotContain("points", Says(page.Lead) + string.Concat(page.Infobox.Select(row => Says(row.Value!))));
	}

	[Fact]
	public void A_ship_hit_in_two_battles_is_one_ship_hit()
	{
		CGameState state = Game();
		// A second fight with the same Chinese fleet: its first ship sunk, the next two hit - one of them hit before.
		Fight(state, new CCombat(2, ECombatKind.Naval), 1, 3);

		CWikiPage page = Page(state, 1);
		// Ships 31 and 32 now, 30 and 31 before: three ships, not four.
		Assert.Equal("3", Info(page, "Ships hit"));
		Assert.Contains("hitting three ships", Says(page.Lead));
		Assert.Equal("3", Says(page.Sections.Single(s => s.Heading == "Damage dealt").Blocks[1].Table!.Rows[0].Cells[2]));
	}

	[Fact]
	public void A_wings_lead_tells_the_ships_its_fire_hit_and_sank()
	{
		CWikiPage page = Page(Game(), 4);
		Assert.Equal("2", Info(page, "Ships hit"));
		Assert.Contains("Its fire hit two ships and sank one, Ship 50, on 1 July 1937. ", Says(page.Lead));
	}

	[Fact]
	public void A_record_from_before_ships_hit_were_kept_tells_the_sunk_alone()
	{
		CGameState state = Game();
		// A record from before ship_hit was kept: none of its rows.
		state.Playthrough.TableNamed("ship_hit")!.Clear();

		CWikiPage fleet = Page(state, 1), wing = Page(state, 4);
		Assert.DoesNotContain(fleet.Infobox, row => row.Label == "Ships hit");
		Assert.Contains("It fought in one battle, sinking one ship. ", Says(fleet.Lead));
		CWikiSection dealt = fleet.Sections.Single(s => s.Heading == "Damage dealt");
		// No paragraph that would say nought ships: the table alone, with its points.
		Assert.Null(dealt.Blocks[0].Paragraph);
		Assert.Equal(new[] { "Naval battles", "1", "40.0" }, dealt.Blocks[0].Table!.Rows[0].Cells.Take(3).Select(Says));
		Assert.DoesNotContain("hit", Says(wing.Lead));
		Assert.Contains("It sank one ship, Ship 50, on ", Says(wing.Lead));
	}
}
