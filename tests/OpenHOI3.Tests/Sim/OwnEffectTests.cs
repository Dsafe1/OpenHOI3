using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// What an enhanced game's own effects do to a country, its provinces and its leaders, against
/// <c>docs/mechanics/effects.md</c>, section 10, on <see cref="ScriptWorld"/>'s strip of ground; those on units are in
/// <see cref="OwnUnitEffectTests"/>.
/// </summary>
public class OwnEffectTests
{
	private static readonly CCountryTag Ger = ScriptWorld.Ger;

	private static void Run(CGameState state, string text, int province = 0)
	{
		CEffects.Run(state, ScriptWorld.Effects(text, enhanced: true), CEventScope.Start(Ger, province));
	}

	private static CFixedPoint Variable(CGameState state, string name) => state.Country(Ger)!.Variables[name];

	[Fact]
	public void An_if_does_its_effects_where_its_limit_holds_and_its_elses_where_not()
	{
		CGameState state = ScriptWorld.State();
		Run(state, """
			if = { limit = { tag = GER } set_country_flag = yes_one else = { set_country_flag = no_one } }
			if = { limit = { tag = POL } set_country_flag = yes_two else = { set_country_flag = no_two } }
			if = { limit = { tag = POL } set_country_flag = yes_three }
			""");

		CCountry germany = state.Country(Ger)!;
		Assert.True(germany.Flags.IsSet("yes_one"));
		Assert.True(germany.Flags.IsSet("no_two"));
		Assert.False(germany.Flags.IsSet("no_one") || germany.Flags.IsSet("yes_two") || germany.Flags.IsSet("yes_three"));
	}

	[Fact]
	public void An_ifs_limit_sees_what_the_effect_before_it_did()
	{
		CGameState state = ScriptWorld.State();
		Run(state, "set_country_flag = a if = { limit = { has_country_flag = a } set_country_flag = b }");
		Assert.True(state.Country(Ger)!.Flags.IsSet("b"));
	}

	[Fact]
	public void Variables_are_reckoned_with_numbers_and_with_one_another()
	{
		CGameState state = ScriptWorld.State();
		Run(state, """
			set_variable = { which = a value = 4 }
			set_variable = { which = b value = a }
			change_variable = { which = b value = a }
			multiply_variable = { which = b value = 1.5 }
			set_variable = { which = c value = b }
			cap_variable = { which = c max = a }
			set_variable = { which = d value = -3 }
			cap_variable = { which = d min = 0 max = 10 }
			multiply_variable = { which = unset value = 5 }
			""");

		Assert.Equal(CFixedPoint.FromInt(12), Variable(state, "b"));
		Assert.Equal(CFixedPoint.FromInt(4), Variable(state, "c"));
		Assert.Equal(CFixedPoint.Zero, Variable(state, "d"));
		Assert.Equal(CFixedPoint.Zero, Variable(state, "unset"));
	}

	[Fact]
	public void Buildings_are_counted_by_what_is_built_in_the_controlled_provinces_the_limit_lets_through()
	{
		CGameState state = ScriptWorld.State();
		CProvince border = state.Province(2);                                                          // three built
		border.SetBuildingCurrentLevel(ScriptWorld.Industry, CFixedPoint.One);                         // two of them bombed
		state.Province(3).SetBuildingLevel(ScriptWorld.Industry, CFixedPoint.Parse("2.5"));            // half a level is none
		state.Province(4).SetBuildingLevel(ScriptWorld.Industry, CFixedPoint.FromInt(9));              // Poland's

		Run(state, """
			count_buildings = { which = every building = industry }
			count_buildings = { which = posen building = industry limit = { province_id = 3 } }
			""");

		Assert.Equal(CFixedPoint.FromInt(5), Variable(state, "every"));
		Assert.Equal(CFixedPoint.FromInt(2), Variable(state, "posen"));
	}

	[Fact]
	public void A_building_is_damaged_by_levels_or_a_share_and_stays_built()
	{
		CGameState state = ScriptWorld.State();
		CProvince border = state.Province(2);

		Run(state, "damage_building = { building = industry damage = 1 }", province: 2);
		Assert.Equal(CFixedPoint.FromInt(2), border.BuildingLevel(ScriptWorld.Industry));
		Run(state, "damage_building = { building = industry share = 0.5 }", province: 2);
		Assert.Equal(CFixedPoint.Parse("0.5"), border.BuildingLevel(ScriptWorld.Industry));
		Run(state, "damage_building = { building = industry damage = 5 }", province: 2);
		Assert.Equal(CFixedPoint.Zero, border.BuildingLevel(ScriptWorld.Industry));
		Assert.Equal(CFixedPoint.FromInt(3), border.BuildingMaxLevel(ScriptWorld.Industry));
		// A country's effect has no province to hit.
		Run(state, "damage_building = { building = all damage = 5 }");
	}

	[Fact]
	public void The_stockpile_loses_a_share_of_one_good_or_of_all_and_never_falls_below_nothing()
	{
		CGameState state = ScriptWorld.State();
		CGoodsPool pool = state.Stockpile(state.Country(Ger)!)!;
		pool[EGoods.Metal] = CFixedPoint.FromInt(100);
		pool[EGoods.Energy] = CFixedPoint.FromInt(40);

		Run(state, "damage_stockpile = { resource = metal share = 0.25 }");
		Assert.Equal((75000L, 40000L), (pool[EGoods.Metal].Raw, pool[EGoods.Energy].Raw));
		Run(state, "damage_stockpile = { resource = all share = 0.5 }");
		Assert.Equal((37500L, 20000L), (pool[EGoods.Metal].Raw, pool[EGoods.Energy].Raw));
		Run(state, "damage_stockpile = { resource = all share = 7 }");
		Assert.Equal((0L, 0L), (pool[EGoods.Metal].Raw, pool[EGoods.Energy].Raw));
	}

	private static CGameState World(out CCountry germany)
	{
		CGameState plain = ScriptWorld.State();
		germany = plain.Country(Ger)!;
		var rifles = new CTechnology("rifles", 4, new CModifier("rifles"));
		var press = new CLawGroup("press_laws", 0);
		press.Laws.Add(new CLaw("press_laws", new CModifier("censored_press")));
		press.Laws.Add(new CLaw("press_laws", new CModifier("free_press")));
		var state = new CGameState(plain.Date, plain.Provinces, new[] { germany }, technologies: new[] { rifles })
		{
			Traits = new[] { new CTrait("old_guard"), new CTrait("engineer") },
			LawGroups = new[] { press },
		};
		return state;
	}

	private static void RunHere(CGameState state, params CEffect[] effects)
	{
		CEffects.Run(state, effects, CEventScope.Start(Ger));
	}

	private static CEffect Block(string keyword, params (string Key, CScriptArgument Value)[] fields)
	{
		var effect = new CEffect(EEffectKind.Keyword, keyword, CScriptArgument.None);
		effect.Fields.AddRange(fields.Select(field => new CScriptField(field.Key, field.Value)));
		return effect;
	}

	private static CScriptArgument Text(string text) => new(text, false);

	private static CScriptArgument Number(int number) => new(number.ToString(), false) { Amount = CFixedPoint.FromInt(number) };

	[Fact]
	public void A_technology_goes_to_the_level_named_up_or_down_and_no_further_than_its_highest()
	{
		CGameState state = World(out CCountry germany);
		CEffect To(int level) => Block("set_technology", ("name", Text("rifles")), ("level", Number(level)));

		germany.ResearchQueue.Add("rifles");
		germany.ResearchProgress["rifles"] = CFixed15.One;
		RunHere(state, To(2));
		Assert.Equal(2, germany.TechnologyLevels["rifles"]);
		Assert.Equal(CFixed15.Zero, germany.ResearchProgress["rifles"]);
		Assert.Contains("rifles", germany.ResearchQueue);
		RunHere(state, To(9));
		Assert.Equal(4, germany.TechnologyLevels["rifles"]);
		Assert.DoesNotContain("rifles", germany.ResearchQueue);
		RunHere(state, To(1));
		Assert.Equal(1, germany.TechnologyLevels["rifles"]);

		germany.Variables["wanted"] = CFixedPoint.FromInt(3);
		RunHere(state, Block("set_technology", ("name", Text("rifles")), ("level", new CScriptArgument("wanted", false) { Variable = "wanted" })));
		Assert.Equal(3, germany.TechnologyLevels["rifles"]);
	}

	[Fact]
	public void A_law_is_put_in_force_nukes_and_convoys_are_given_and_taken_to_nothing()
	{
		CGameState state = World(out CCountry germany);
		RunHere(state, new CEffect(EEffectKind.Keyword, "change_law", Text("censored_press")),
			new CEffect(EEffectKind.Keyword, "add_nukes", Number(2)),
			Block("add_convoys", ("transports", Number(7)), ("escorts", Number(3))));

		Assert.Equal("censored_press", germany.Laws["press_laws"].Name);
		Assert.Equal(CFixedPoint.FromInt(2), germany.Nukes);
		Assert.Equal((7, 3), (germany.Transports, germany.Escorts));

		RunHere(state, new CEffect(EEffectKind.Keyword, "add_nukes", Number(-5)), Block("add_convoys", ("transports", Number(-9))));
		Assert.Equal(CFixedPoint.Zero, germany.Nukes);
		Assert.Equal((0, 3), (germany.Transports, germany.Escorts));
	}

	[Fact]
	public void A_leader_in_service_gains_and_loses_traits_and_skill()
	{
		CGameState state = World(out CCountry germany);
		var leader = new CLeader(5) { Skill = 3, StartingSkill = 3, Experience = CLeaders.Floor(3) };
		germany.ActiveLeaders.Add(leader);
		CEffect Trait(string keyword) => Block(keyword, ("leader", Number(5)), ("trait", Text("old_guard")));
		CEffect Skill(int by) => Block("change_leader_skill", ("leader", Number(5)), ("value", Number(by)));

		RunHere(state, Trait("add_leader_trait"), Trait("add_leader_trait"));
		Assert.Equal("old_guard", Assert.Single(leader.Traits).Key);
		RunHere(state, Trait("remove_leader_trait"));
		Assert.Empty(leader.Traits);
		Assert.Single(leader.TraitsTaken);

		RunHere(state, Skill(2));
		Assert.Equal((5, CLeaders.Floor(5)), (leader.Skill, leader.Experience));
		RunHere(state, Skill(-9));
		Assert.Equal((0, CLeaders.Floor(0)), (leader.Skill, leader.Experience));
		// One in nobody's service is not looked for.
		RunHere(state, Block("change_leader_skill", ("leader", Number(6)), ("value", Number(1))));
	}

	[Theory]
	[InlineData(null, 3)]
	[InlineData("no", 3)]
	[InlineData("yes", 5)]
	public void A_leader_not_in_service_is_reached_only_where_the_effect_says_so(string? include, int skill)
	{
		CGameState state = World(out CCountry germany);
		var leader = new CLeader(6) { Skill = 3, StartingSkill = 3, Experience = CLeaders.Floor(3) };
		germany.Leaders.Add(leader);
		var fields = new System.Collections.Generic.List<(string, CScriptArgument)> { ("leader", Number(6)), ("value", Number(2)) };
		if (include is not null)
		{
			fields.Add(("include_inactive", Text(include)));
		}

		RunHere(state, Block("change_leader_skill", fields.ToArray()));

		Assert.Equal((skill, skill != 3), (leader.Skill, leader.ChangedWhileInactive));
		Assert.Empty(germany.ActiveLeaders);
	}

	[Theory]
	[InlineData(false)]
	[InlineData(true)]
	public void All_is_every_leader_in_service_and_those_who_are_not_where_the_effect_says_so(bool inactive)
	{
		CGameState state = World(out CCountry germany);
		CLeader Made(int id, int skill) => new(id) { Skill = skill, StartingSkill = skill, Experience = CLeaders.Floor(skill) };
		CLeader first = Made(5, 3), best = Made(6, CLeaders.MostSkill), waiting = Made(7, 1), waitingBest = Made(8, CLeaders.MostSkill);
		germany.Leaders.AddRange(new[] { first, best, waiting, waitingBest });
		germany.ActiveLeaders.AddRange(new[] { first, best });
		var fields = new List<(string, CScriptArgument)> { ("leader", Text("all")), ("value", Number(2)) };
		if (inactive)
		{
			fields.Add(("include_inactive", Text("yes")));
		}

		RunHere(state, Block("change_leader_skill", fields.ToArray()));

		Assert.Equal(new[] { 5, CLeaders.MostSkill, inactive ? 3 : 1, CLeaders.MostSkill }, germany.Leaders.Select(each => each.Skill));
		// Only one it changed has to be named in a save.
		Assert.Equal(new[] { false, false, inactive, false }, germany.Leaders.Select(each => each.ChangedWhileInactive));
		Assert.Equal(2, germany.ActiveLeaders.Count);
	}

	[Fact]
	public void A_trait_given_to_all_goes_to_the_kinds_of_leader_it_is_for_and_is_taken_from_all_who_have_it()
	{
		CGameState state = World(out CCountry germany);
		CTrait trait = state.Traits.First(each => each.Key == "old_guard");
		trait.AllowedSea = false;
		var general = new CLeader(5) { Type = ELeaderType.Land };
		var admiral = new CLeader(6) { Type = ELeaderType.Sea };
		germany.ActiveLeaders.AddRange(new[] { general, admiral });
		CEffect Trait(string keyword, CScriptArgument leader) => Block(keyword, ("leader", leader), ("trait", Text("old_guard")));

		RunHere(state, Trait("add_leader_trait", Text("all")));
		Assert.Equal((1, 0), (general.Traits.Count, admiral.Traits.Count));
		// Named by his number he is given it whatever he is.
		RunHere(state, Trait("add_leader_trait", Number(6)));
		Assert.Single(admiral.Traits);

		RunHere(state, Trait("remove_leader_trait", Text("all")));
		Assert.Equal((0, 0), (general.Traits.Count, admiral.Traits.Count));
		Assert.Equal((1, 1), (general.TraitsTaken.Count, admiral.TraitsTaken.Count));
	}

	[Fact]
	public void A_province_and_a_country_may_be_repaired_faster_in_an_enhanced_game_alone()
	{
		CGameState state = ScriptWorld.State();
		CProvince border = state.Province(2);
		long usual = CProvinceRepair.Rate(state, border);
		border.Modifier.Set(CProvinceRepair.LocalRepairSpeed, CFixedPoint.Parse("0.5"));
		state.Country(Ger)!.Modifier.Set(CProvinceRepair.RepairRate, CFixedPoint.Parse("0.5"));
		Assert.Equal(usual, CProvinceRepair.Rate(state, border));

		state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		Assert.Equal(usual * 2, CProvinceRepair.Rate(state, border));
		border.Modifier.Set(CProvinceRepair.LocalRepairSpeed, CFixedPoint.FromInt(-9));
		Assert.Equal(0, CProvinceRepair.Rate(state, border));
	}

	// ---- an event for a later day (events.md, section 14)

	private static CEvent Answered(string trigger)
	{
		var made = new CEvent(isProvinceEvent: false, "events/test.txt", 8) { Id = 8, IsTriggeredOnly = true };
		made.Trigger.Children.AddRange(ScriptWorld.Condition(trigger).Children);
		var option = new CEventOption { Name = "EVT_8_OPTION" };
		made.Options.Add(option);
		made.Immediate.Effects.AddRange(ScriptWorld.Effects("set_country_flag = came"));
		return made;
	}

	private static void Hours(CGameState state, int hours)
	{
		for (int hour = 0; hour < hours; hour++)
		{
			state.AdvanceOneHour();
			CDelayedEvents.RunHourly(state);
		}
	}

	[Fact]
	public void An_event_with_days_fires_that_many_days_on_to_the_hour()
	{
		CGameState state = ScriptWorld.State();
		state.Events = new[] { Answered("") };
		Run(state, "country_event = { id = 8 days = 3 }");

		Hours(state, 71);
		Assert.False(state.Country(Ger)!.Flags.IsSet("came"));
		Assert.Single(state.DelayedEvents);
		Hours(state, 1);
		Assert.True(state.Country(Ger)!.Flags.IsSet("came"));
		Assert.Empty(state.DelayedEvents);
	}

	[Fact]
	public void Its_trigger_is_asked_on_the_day_it_is_due()
	{
		CGameState state = ScriptWorld.State();
		state.Events = new[] { Answered("has_country_flag = ready") };
		Run(state, "country_event = { id = 8 days = 1 }");
		Assert.Single(state.DelayedEvents);                    // not so when ordered, and ordered all the same
		Run(state, "set_country_flag = ready");
		Hours(state, 24);
		Assert.True(state.Country(Ger)!.Flags.IsSet("came"));

		CGameState never = ScriptWorld.State();
		never.Events = new[] { Answered("has_country_flag = ready") };
		Run(never, "country_event = { id = 8 days = 1 }");
		Hours(never, 24);
		Assert.False(never.Country(Ger)!.Flags.IsSet("came"));
		Assert.Empty(never.DelayedEvents);
	}
}
