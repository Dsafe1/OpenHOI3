using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Alerts;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the alerts test and say, against <c>docs/mechanics/alerts.md</c>.</summary>
public class AlertPassTests
{
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CCountryTag Fra = new("FRA");

	private static string Word(string key) => key;

	private static (CGameState State, CCountry England, CCountry France) World()
	{
		var england = new CCountry { Tag = Eng, Name = "England", DefinitionFile = "" };
		var france = new CCountry { Tag = Fra, Name = "France", DefinitionFile = "" };
		var provinces = new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "London", isSea: false) { Owner = Eng, Controller = Eng },
			new CProvince(2, "Paris", isSea: false) { Owner = Fra, Controller = Fra },
		};
		england.Capital = 1;
		england.ActingCapital = 1;
		var state = new CGameState(new CDate(1936, 1, 1), provinces, new[] { england, france });
		state.Defines.Set("diplomacy", "NAP_EXPIRY_ALERT_MONTHS_AHEAD", CFixedPoint.Zero);
		return (state, england, france);
	}

	private static CUnit Unit(CCountry country, int province, int id = 1)
	{
		var type = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var unit = new CUnit(EUnitKind.Army, country.Tag) { Id = id, Location = province, Name = "Unit " + id };
		unit.SubUnits.Add(new CSubUnit(type));
		country.Units.Add(unit);
		return unit;
	}

	private static List<EAlert> Up(CGameState state, CCountry player) => CAlertPass.Run(Word, state, player).Select(alert => alert.Alert).ToList();

	[Fact]
	public void The_decisions_alert_passes_over_the_decisions_the_country_has_taken_out_of_it()
	{
		(CGameState state, CCountry england, _) = World();
		var first = new OpenHOI3.Sim.Script.CDecision("first", OpenHOI3.Sim.Script.EDecisionGroup.Diplomatic, "decisions/test.txt", 1);
		var second = new OpenHOI3.Sim.Script.CDecision("second", OpenHOI3.Sim.Script.EDecisionGroup.Diplomatic, "decisions/test.txt", 2);
		state.Decisions = new[] { first, second };
		string List(string key) => key == "alert_national_decisions_delayed" ? "$LIST$" : key;
		string? Named() => CAlertPass.Run(List, state, england).SingleOrDefault(shown => shown.Alert == EAlert.NationalDecisions)?.Tooltip.Delayed;

		// Both may be taken: the alert is up and names both.
		Assert.Contains("first_title", Named());
		Assert.Contains("second_title", Named());

		// One taken out: the alert names the other alone. It is still offered, and may still be taken.
		england.QuietDecisions.Add("first");
		Assert.DoesNotContain("first_title", Named());
		Assert.Contains("second_title", Named());
		Assert.Equal(2, OpenHOI3.Sim.Events.CDecisions.Offered(state, Eng).Count(offer => offer.MayTake));

		// Both out: no alert at all.
		england.QuietDecisions.Add("second");
		Assert.DoesNotContain(EAlert.NationalDecisions, Up(state, england));
	}

	[Fact]
	public void Mobilised_at_peace_is_up_and_at_war_it_is_not_asked()
	{
		(CGameState state, CCountry england, _) = World();
		england.Mobilised = true;
		Assert.Contains(EAlert.MobilizedInPeace, Up(state, england));
	}

	[Fact]
	public void A_unit_short_of_supplies_is_named_with_its_province()
	{
		(CGameState state, CCountry england, _) = World();
		CUnit unit = Unit(england, 1);
		unit.SuppliesReceived = new CFixedPoint(999);
		CAlertShown alert = CAlertPass.Run(Word, state, england).Single(shown => shown.Alert == EAlert.BadSupply);
		Assert.Equal("alert_bad_supply_instant", alert.Tooltip.Text);
		Assert.Same(unit, CAlertPass.NextUnit(state, england, EAlert.BadSupply, null));
	}

	[Fact]
	public void A_full_unit_raises_no_supply_alert()
	{
		(CGameState state, CCountry england, _) = World();
		Unit(england, 1);
		Assert.DoesNotContain(EAlert.BadSupply, Up(state, england));
	}

	[Fact]
	public void The_click_goes_round_the_units_that_are_short()
	{
		(CGameState state, CCountry england, _) = World();
		CUnit first = Unit(england, 1, 1);
		CUnit second = Unit(england, 1, 2);
		first.SuppliesReceived = CFixedPoint.Zero;
		second.SuppliesReceived = CFixedPoint.Zero;
		Assert.Same(second, CAlertPass.NextUnit(state, england, EAlert.BadSupply, first));
		Assert.Same(first, CAlertPass.NextUnit(state, england, EAlert.BadSupply, second));
	}

	[Fact]
	public void Troops_in_a_neutral_country_are_foreign_and_with_access_are_not()
	{
		(CGameState state, CCountry england, CCountry france) = World();
		Unit(england, 2);
		Assert.Contains(EAlert.TroopsInForeignTerritory, Up(state, england));
		CGameState.Status(england, france).HasMilitaryAccess = true;
		Assert.DoesNotContain(EAlert.TroopsInForeignTerritory, Up(state, england));
	}

	[Fact]
	public void The_last_law_of_the_file_later_than_the_current_is_offered_and_none_earlier()
	{
		(CGameState state, CCountry england, _) = World();
		var group = new CLawGroup("civil_law", 1);
		var early = new CLaw("civil_law", new OpenHOI3.Sim.Modifiers.CModifier("early"));
		var current = new CLaw("civil_law", new OpenHOI3.Sim.Modifiers.CModifier("current"));
		var next = new CLaw("civil_law", new OpenHOI3.Sim.Modifiers.CModifier("next"));
		var best = new CLaw("civil_law", new OpenHOI3.Sim.Modifiers.CModifier("best"));
		group.Laws.AddRange(new[] { early, current, next, best });
		var withGroups = new CGameState(new CDate(1936, 1, 1), state.Provinces.ToArray(), new[] { england }) { LawGroups = new[] { group } };
		withGroups.Defines.Set("diplomacy", "NAP_EXPIRY_ALERT_MONTHS_AHEAD", CFixedPoint.Zero);
		string List(string key) => key switch { "alert_possible_law_delayed" => "$LIST$", "POSSIBLE_LAW" => "$LAW$", _ => key };
		CTooltip? Offered() => CAlertPass.Run(List, withGroups, england).SingleOrDefault(shown => shown.Alert == EAlert.PossibleLaw)?.Tooltip;

		// The walk from the file's end meets the best law first: it is offered, not the nearest one up.
		england.Laws["civil_law"] = current;
		Assert.Equal("alert_possible_law_instant", Offered()!.Text);
		Assert.Equal("best\n", Offered()!.Delayed);

		// Nothing earlier in the file is ever offered: at the last law the alert is down.
		england.Laws["civil_law"] = best;
		Assert.Null(Offered());

		// A group the country holds no law of is walked whole.
		england.Laws.Remove("civil_law");
		Assert.Equal("best\n", Offered()!.Delayed);
	}

	[Fact]
	public void Handing_politics_to_the_ai_stops_the_law_alert()
	{
		(CGameState state, CCountry england, _) = World();
		state.Automation.Flags[(int)EAutomation.Politics] = 1;
		Assert.DoesNotContain(EAlert.PossibleLaw, Up(state, england));
	}

	[Fact]
	public void Production_spare_is_what_it_was_given_less_what_its_queue_asks()
	{
		(CGameState state, CCountry england, _) = World();
		england.TotalIc = 100;
		england.ProductionShares[(int)EProductionCategory.Production] = CFixed15.FromInt(1);
		// The lines' costs added up as the queue stands, whatever the last day's share spent.
		england.ProductionSpent = CFixedPoint.FromInt(5);
		england.Constructions.Add(new OpenHOI3.Sim.Construction.CConstruction(england.Tag) { Cost = CFixedPoint.FromInt(25) });
		england.Constructions.Add(new OpenHOI3.Sim.Construction.CConstruction(england.Tag) { Cost = CFixedPoint.FromInt(15) });
		Assert.Equal(CFixedPoint.FromInt(60), CProduction.SpareIn(state, england, EProductionCategory.Production));
		Assert.Equal(60, CProduction.AvailableIc(state, england));
		Assert.Contains(EAlert.WastedIc, Up(state, england));
	}

	[Theory]
	[InlineData(false, 0, "20.999")]
	[InlineData(false, 1, "33.499")]
	[InlineData(true, 0, "0")]
	[InlineData(true, 1, "12.5")]
	public void A_consumer_goods_need_below_nought_is_taken_off_as_it_stands_but_with_shown_figures(bool enhanced, int eighths, string spare)
	{
		(CGameState state, CCountry england, _) = World();
		if (enhanced)
		{
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		}
		england.TotalIc = 100;
		// A demand of a tenth and a dissent modifier of -0.3: a need of -20 IC, which the slider shows as it is.
		england.Modifier.Set("peace_consumer_goods_demand", CFixedPoint.Parse("0.1"));
		england.Modifier.Set("dissent", CFixedPoint.Parse("-0.3"));
		england.ProductionShares[(int)EProductionCategory.ConsumerGoods] = new CFixed15(CFixed15.Scale * eighths / 8);
		Assert.Equal(CFixedPoint.FromInt(-20), CProduction.Needed(state, england, EProductionCategory.ConsumerGoods));
		// The original takes the need and its twentieth off what the share was given, so 21 IC more than it holds is spare -
		// 20.999, the half added before the division moving a need below nought towards nought.
		CFixedPoint expected = CFixedPoint.Parse(spare);
		Assert.Equal(expected, CProduction.SpareIn(state, england, EProductionCategory.ConsumerGoods));
		Assert.Equal(expected.ToInt(), CProduction.AvailableIc(state, england));
		Assert.Equal(expected.ToInt() > 0, Up(state, england).Contains(EAlert.WastedIc));
	}

	[Theory]
	[InlineData(false, false, true)]
	[InlineData(false, true, true)]
	[InlineData(true, false, true)]
	[InlineData(true, true, false)]
	public void A_puppet_is_named_as_one_to_invite_but_with_invite_alert_puppets(bool enhanced, bool puppet, bool named)
	{
		CGameState state = Sim.FactionTests.World();
		state.Defines.Set("diplomacy", "NAP_EXPIRY_ALERT_MONTHS_AHEAD", CFixedPoint.Zero);
		if (enhanced)
		{
			state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		}
		// Poland, by the axis's corner and in no faction, may be asked in by Germany; as France's puppet it may not.
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		CCountry poland = state.Country(new CCountryTag("POL"))!;
		poland.Overlord = puppet ? Fra : null;
		string List(string key) => key == "alert_can_invite_to_faction_delayed" ? "$LIST$" : key;
		string? list = CAlertPass.Run(List, state, germany).SingleOrDefault(shown => shown.Alert == EAlert.CanInviteToFaction)?.Tooltip.Delayed;
		Assert.Equal(named, list?.Contains("(@POL)") ?? false);
	}

	[Fact]
	public void Supplies_are_never_spare()
	{
		(CGameState state, CCountry england, _) = World();
		england.TotalIc = 100;
		england.ProductionShares[(int)EProductionCategory.Supplies] = CFixed15.FromInt(1);
		Assert.Equal(CFixedPoint.Zero, CProduction.SpareIn(state, england, EProductionCategory.Supplies));
	}
}
