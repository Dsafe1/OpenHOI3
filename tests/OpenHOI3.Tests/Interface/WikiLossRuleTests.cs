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
/// One rule for what was lost across the Wiki (<c>docs/mechanics/wiki.md</c>, section 4, *The memorial*): an event's
/// removal is no loss on the day page, in a province's worst day or in a country's worst day at sea, and a ship an event
/// took away has not "stayed afloat" in the naval trivia.
/// </summary>
public class WikiLossRuleTests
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

	/// <summary>Every word of a page: its lead, and each section's paragraphs, lists and tables, its trivia's too.</summary>
	private static string All(CWikiPage page) => Says(page.Lead) + string.Concat(page.Sections.Concat(page.Trivia).SelectMany(s => s.Blocks).Select(b =>
		Says(b.Paragraph ?? new List<CWikiRun>()) + string.Concat(b.List?.Items.Select(Says) ?? Enumerable.Empty<string>())
		+ string.Concat(b.Table?.Rows.SelectMany(row => row.Cells).Select(Says) ?? Enumerable.Empty<string>())));

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	private static void Hour(CGameState state, Action? during = null)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		during?.Invoke();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>
	/// Japan at war with China. A Japanese fleet (1) fights a Chinese fleet of three ships (3) in three battles, hitting Ship
	/// 30 each time and Ship 31 in the first two; none is sunk. Then, in one hour, an event takes Ship 30 and Ship 32 out of
	/// the fleet and two Chinese divisions at Xiamen (6 and 7) away, and a third (8) is destroyed there with no way to retreat.
	/// </summary>
	private static (CGameState State, int Day) Game()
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
		Unit(Chi, EUnitKind.Navy, 3, 2, "light_cruiser", EUnitBranch.Naval, 3);
		Unit(Chi, EUnitKind.Division, 6, 3, "infantry_brigade", EUnitBranch.Land, 1);
		Unit(Chi, EUnitKind.Division, 7, 3, "infantry_brigade", EUnitBranch.Land, 1);
		Unit(Chi, EUnitKind.Division, 8, 3, "infantry_brigade", EUnitBranch.Land, 1);
		new CStartWarCommand(Jap, Chi).Execute(state);
		state.Playthrough.Start(state);
		Hour(state);

		// Three battles, each a week and more after the last, so that none is the one before going on.
		foreach (int[] hit in new[] { new[] { 30, 31 }, new[] { 30, 31 }, new[] { 30 } })
		{
			Fight(state, hit);
			for (int i = 0; i < 8 * 24; i++)
			{
				Hour(state);
			}
		}
		Hour(state);
		Hour(state, () =>
		{
			// remove_brigade: the ship off its fleet, which stays, and on the list of ships gone (CRemoveBrigade).
			CUnit fleet = U(state, 3);
			foreach (CSubUnit ship in fleet.SubUnits.Where(s => s.Id is 30 or 32).ToList())
			{
				fleet.SubUnits.Remove(ship);
				CSunkShips.Add(state, Chi, ship);
			}
			foreach (int division in new[] { 6, 7 })
			{
				state.Playthrough.UnitRemoved(state, U(state, division), EUnitRemoval.Script);
				state.Country(Chi)!.Units.Remove(U(state, division));
			}
			state.Playthrough.UnitRemoved(state, U(state, 8), EUnitRemoval.NoRetreat);
			state.Country(Chi)!.Units.Remove(U(state, 8));
		});
		int day = state.Date.DayNumber;
		Hour(state);
		return (state, day);
	}

	/// <summary>A naval battle in which the Japanese fleet hits the Chinese fleet's ships given, 20 points each, sinking none.</summary>
	private static void Fight(CGameState state, params int[] ships)
	{
		var fight = new CCombat(2, ECombatKind.Naval);
		fight.Attacker.Add(U(state, 1));
		fight.Defender.Add(U(state, 3));
		state.Combats.Add(fight);
		foreach (CSubUnit ship in U(state, 3).SubUnits.Where(s => ships.Contains(s.Id)).ToList())
		{
			CDamageTrace.Shot(state, fight, U(state, 1), ship, 200000, 1000);
			ship.Strength = new CFixedPoint(ship.Strength.Raw - 20000);
			CDamageTrace.Settled(state, fight, ship, 200000, 1000, ship.Strength.Raw + 20000, ship.Organisation.Raw, 3);
			CStrengthTrace.Lost(state, ship, 20000, ELossCause.Combat, fight);
		}
		Hour(state);
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		Hour(state);
	}

	private static CWikiPage Page(CGameState state, CWikiAddress address) => new CWiki(Localise).Page(state, address)!;

	[Fact]
	public void The_day_page_lists_as_lost_only_what_the_memorial_counts()
	{
		(CGameState state, int day) = Game();
		CWikiPage page = Page(state, CWikiDayPage.AddressOf(day));
		CWikiTable lost = page.Sections.Single(s => s.Heading == "Units lost").Blocks.Single(b => b.Table is not null).Table!;
		Assert.Equal(new[] { "Unit 8" }, lost.Rows.Select(row => Says(row.Cells[0])));
	}

	[Fact]
	public void A_provinces_worst_day_leaves_out_an_events_removals()
	{
		(CGameState state, _) = Game();
		Assert.DoesNotContain("Its worst day was", All(Page(state, new CWikiAddress(EWikiKind.Province, "3"))), StringComparison.Ordinal);
	}

	[Fact]
	public void A_countrys_worst_day_at_sea_leaves_out_ships_an_event_took_away()
	{
		(CGameState state, _) = Game();
		Assert.DoesNotContain("At sea, its worst day", All(Page(state, new CWikiAddress(EWikiKind.Country, "CHI"))), StringComparison.Ordinal);
	}

	[Fact]
	public void The_ship_hit_most_and_never_sunk_is_one_still_afloat()
	{
		(CGameState state, _) = Game();
		string text = All(Page(state, CWikiAddress.Parse("wiki://shipwrecks")!.Value));
		// Ship 30 was hit in three battles, but an event took it away; Ship 31, hit in two, is still in its fleet.
		Assert.Contains("Ship 31 was hit in two battles and never sunk", text, StringComparison.Ordinal);
		Assert.DoesNotContain("Ship 30 was hit", text, StringComparison.Ordinal);
	}
}
