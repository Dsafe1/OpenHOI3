using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The provinces cut off and their two on_actions, against <c>docs/mechanics/events.md</c>, section 8.2. The ground:
///
///     1 Warsaw - 2 Lodz - 3 Moskva - 4 Tula - 5 Omsk (the Soviet capital)      6 sea, beside 3
///                             |
///                         7 Kaluga
///
/// Germany, whose capital is 1, holds 2, 4 and 7 and is at war with the Soviet Union, which holds 3 and 5.
/// </summary>
public class CutOffProvinceTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Sov = new("SOV");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CBuilding Infra = new(0, "infra", 10, CSupplyFigures.Infrastructure, CFixedPoint.Parse("0.1"));
	private static readonly CBuilding NavalBase = new(1, CSupplyNetworks.NavalBase, 10, "", CFixedPoint.Zero);
	private static readonly CBuilding Industry = new(2, CSupplyNetworks.Industry, 10, "", CFixedPoint.Zero);

	private const int Moskva = 3;

	private static CGameState State(int port = 0, int sovietCapital = 5, bool enhanced = true, bool atWar = true,
		EProvinceEdgeKind toTula = EProvinceEdgeKind.Plain)
	{
		CProvince Land(int id, CCountryTag holder, int naval, params CProvinceEdge[] edges)
		{
			var province = new CProvince(id, $"P{id}", isSea: false) { Owner = holder, Controller = holder, Span = 10, PortSea = naval > 0 ? 6 : 0, Edges = edges };
			province.SetBuildingLevel(Infra, CFixedPoint.FromInt(10));
			province.SetBuildingLevel(NavalBase, CFixedPoint.FromInt(naval));
			province.SetBuildingLevel(Industry, CFixedPoint.FromInt(5));
			province.Modifier.Set(CSupplyFigures.Infrastructure, CFixedPoint.One);
			province.ControllerChanged = false;
			return province;
		}
		CProvinceEdge To(int id, EProvinceEdgeKind kind = EProvinceEdgeKind.Plain) => new(id, kind, 0, CFixedPoint.One);
		CCountry Country(CCountryTag tag, int capital) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital };
		var wars = new List<CWar>();
		if (atWar)
		{
			var war = new CWar("war");
			war.Attackers.Add(Ger);
			war.Defenders.Add(Sov);
			wars.Add(war);
		}
		var state = new CGameState(new CDate(1942, 12, 1),
			new[]
			{
				new CProvince(0, "", isSea: false),
				Land(1, Ger, 0, To(2)), Land(2, Ger, 0, To(1), To(3)), Land(3, Sov, port, To(2), To(4, toTula), To(6), To(7)),
				Land(4, Ger, 0, To(3, toTula), To(5)), Land(5, Sov, 0, To(4)),
				new CProvince(6, "Sea", isSea: true) { Edges = new[] { To(3) } }, Land(7, Ger, 0, To(3)),
			},
			new[] { Country(Ger, 1), Country(Sov, sovietCapital), Country(Eng, 0) }, new[] { Infra, NavalBase, Industry }, wars: wars);
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		return state;
	}

	/// <summary>One event for each on_action, 1 for encircled and 2 for sieged; what fired, in order.</summary>
	private static List<(int Id, CCountryTag? This, CCountryTag? From, int Province)> Listen(CGameState state)
	{
		CEvent Event(int id)
		{
			var made = new CEvent(isProvinceEvent: true, "events/test.txt", id) { Id = id };
			made.Options.Add(new CEventOption { Name = "OK" });
			return made;
		}
		state.Events = new[] { Event(1), Event(2) };
		state.OnActions = new Dictionary<string, IReadOnlyList<int>>
		{
			[CCutOffProvinces.OnEncircled] = new[] { 1 }, [CCutOffProvinces.OnSieged] = new[] { 2 },
		};
		var fired = new List<(int, CCountryTag?, CCountryTag?, int)>();
		// Moskva's alone: the ground is so small that others are surrounded on it too.
		state.EventFired += (shown, scope) =>
		{
			if (scope.Province == Moskva)
			{
				fired.Add((shown.Id, scope.Country, scope.FromCountry, scope.Province));
			}
		};
		return fired;
	}

	private static void Days(CGameState state, int days)
	{
		for (int day = 0; day < days; day++)
		{
			CCutOffProvinces.RunDaily(state);
		}
	}

	[Fact]
	public void Both_fire_on_the_first_day_and_every_seventh_after_for_the_holder_from_the_besieger()
	{
		CGameState state = State();
		var fired = Listen(state);
		var days = new List<int>();
		for (int day = 1; day <= 16; day++)
		{
			int before = fired.Count;
			Days(state, 1);
			if (fired.Count > before)
			{
				days.Add(day);
			}
		}

		Assert.Equal(new[] { 1, 8, 15 }, days);
		Assert.Equal(new[] { 1, 2, 1, 2, 1, 2 }, fired.Select(f => f.Id));
		Assert.All(fired, f => Assert.Equal((Sov, Ger, Moskva), (f.This!.Value, f.From!.Value, f.Province)));
		Assert.Equal(16, state.Province(Moskva).DaysSieged);
		Assert.Equal(16, state.Province(Moskva).DaysEncircled);
	}

	[Fact]
	public void A_port_and_a_capital_with_industry_are_sieged_and_not_encircled()
	{
		foreach (CGameState state in new[] { State(port: 5), State(sovietCapital: Moskva) })
		{
			Days(state, 3);

			Assert.Equal(3, state.Province(Moskva).DaysSieged);
			Assert.Equal(0, state.Province(Moskva).DaysEncircled);
		}
	}

	[Fact]
	public void Land_of_its_holder_or_a_friend_beside_it_ends_the_count_over_a_strait_too()
	{
		foreach (EProvinceEdgeKind kind in new[] { EProvinceEdgeKind.Plain, EProvinceEdgeKind.River, EProvinceEdgeKind.Crossing })
		{
			CGameState state = State(toTula: kind);
			Days(state, 3);
			state.Province(4).Controller = Sov;
			Days(state, 1);
			Assert.Equal(0, state.Province(Moskva).DaysSieged);
		}

		CGameState beside = State();
		beside.Wars[0].Defenders.Add(Eng);
		beside.Province(4).Controller = Eng;
		Assert.False(CCutOffProvinces.IsSieged(beside, beside.Province(Moskva)));
	}

	[Fact]
	public void An_impassable_border_is_no_way_out_and_a_neutrals_land_is_none_either()
	{
		CGameState shut = State(toTula: EProvinceEdgeKind.Impassable);
		shut.Province(4).Controller = Sov;
		Assert.True(CCutOffProvinces.IsSieged(shut, shut.Province(Moskva)));

		CGameState neutral = State();
		neutral.Province(4).Controller = Eng;
		Assert.True(CCutOffProvinces.IsSieged(neutral, neutral.Province(Moskva)));

		CGameState peace = State(atWar: false);
		Assert.False(CCutOffProvinces.IsSieged(peace, peace.Province(Moskva)));
	}

	[Fact]
	public void Access_through_a_neutrals_land_is_a_way_out_and_its_access_through_ours_is_none()
	{
		CGameState ours = State();
		ours.Province(4).Controller = Eng;
		CGameState.Status(ours.Country(Sov)!, ours.Country(Eng)!).HasMilitaryAccess = true;
		Assert.False(CCutOffProvinces.IsSieged(ours, ours.Province(Moskva)));

		CGameState theirs = State();
		theirs.Province(4).Controller = Eng;
		CGameState.Status(theirs.Country(Eng)!, theirs.Country(Sov)!).HasMilitaryAccess = true;
		Assert.True(CCutOffProvinces.IsSieged(theirs, theirs.Province(Moskva)));
	}

	[Fact]
	public void A_province_an_event_of_the_same_day_hands_over_fires_none_for_its_new_holder()
	{
		const int omsk = 5;
		CEvent Made(int id, string trigger)
		{
			var made = new CEvent(isProvinceEvent: true, "events/test.txt", id) { Id = id };
			made.Trigger.Children.AddRange(ScriptWorld.Condition(trigger).Children);
			made.Options.Add(new CEventOption { Name = "OK" });
			return made;
		}
		foreach (bool handsOver in new[] { false, true })
		{
			CGameState state = State();
			CEvent first = Made(1, $"province_id = {Moskva}");
			if (handsOver)
			{
				first.Immediate.Effects.AddRange(ScriptWorld.Effects($"{omsk} = {{ change_controller = GER }}"));
			}
			state.Events = new[] { first, Made(2, $"province_id = {omsk}") };
			state.OnActions = new Dictionary<string, IReadOnlyList<int>> { [CCutOffProvinces.OnSieged] = new[] { 1, 2 } };
			var fired = new List<int>();
			state.EventFired += (shown, _) => fired.Add(shown.Id);

			Days(state, 1);

			Assert.Equal(handsOver ? Ger : Sov, state.Province(omsk).Controller);
			Assert.Equal(handsOver ? new[] { 1 } : new[] { 1, 2 }, fired);
		}
	}

	[Fact]
	public void A_persons_immediate_runs_for_every_province_and_week_though_one_window_opens()
	{
		const int omsk = 5;
		CGameState state = State();
		state.Played.Add(Sov);
		var siege = new CEvent(isProvinceEvent: true, "events/test.txt", 1) { Id = 1 };
		siege.Trigger.Children.AddRange(ScriptWorld.Condition($"or = {{ province_id = {Moskva} province_id = {omsk} }}").Children);
		siege.Options.Add(new CEventOption { Name = "OK" });
		siege.Immediate.Effects.AddRange(ScriptWorld.Effects("industry = -1"));
		state.Events = new[] { siege };
		state.OnActions = new Dictionary<string, IReadOnlyList<int>> { [CCutOffProvinces.OnSieged] = new[] { 1 } };

		Days(state, 8);

		Assert.Equal(Moskva, Assert.Single(state.OpenEvents).Scope.Province);
		Assert.Equal(CFixedPoint.FromInt(3), state.Province(Moskva).BuildingLevel(Industry));
		Assert.Equal(CFixedPoint.FromInt(3), state.Province(omsk).BuildingLevel(Industry));
	}

	[Fact]
	public void A_new_holder_begins_the_counts_again()
	{
		CGameState state = State();
		Days(state, 5);
		CProvince taken = state.Province(Moskva);

		taken.Controller = Ger;
		COutOfSupplyDays.CountChangesOfHands(state);
		Assert.Equal((0, 0), (taken.DaysSieged, taken.DaysEncircled));

		taken.Controller = Sov;
		COutOfSupplyDays.CountChangesOfHands(state);
		Days(state, 1);
		Assert.Equal((1, 1), (taken.DaysSieged, taken.DaysEncircled));
	}

	[Fact]
	public void The_conditions_hold_from_the_day_written()
	{
		CGameState state = State();
		Days(state, 14);
		bool Holds(string text, int province = Moskva) =>
			CConditions.All(state, ScriptWorld.Condition(text), CEventScope.Start(Sov, province), null);

		foreach (string count in new[] { CCutOffProvinces.DaysSieged, CCutOffProvinces.DaysEncircled })
		{
			Assert.True(Holds($"{count} = 14"));
			Assert.False(Holds($"{count} = 15"));
			Assert.False(Holds($"{count} = 1", province: 0));
			Assert.False(Holds($"{count} = 1", province: 2));
		}
	}

	[Fact]
	public void A_faithful_game_counts_nothing_and_a_mod_with_no_events_draws_nothing()
	{
		CGameState faithful = State(enhanced: false);
		var fired = Listen(faithful);
		Days(faithful, 2);
		Assert.Empty(fired);
		Assert.Equal(0, faithful.Province(Moskva).DaysSieged);

		CGameState quiet = State();
		long before = quiet.Random.Draws;
		Days(quiet, 8);
		Assert.Equal(before, quiet.Random.Draws);
		Assert.Equal(8, quiet.Province(Moskva).DaysSieged);
	}

	[Fact]
	public void An_event_of_the_file_wears_down_the_province_it_fires_for()
	{
		CGameState state = State();
		CProvince moskva = state.Province(Moskva);
		var siege = new CEvent(isProvinceEvent: true, "events/test.txt", 1) { Id = 1 };
		siege.Trigger.Children.AddRange(ScriptWorld.Condition($"{CCutOffProvinces.DaysSieged} = 8 has_building = industry province_id = {Moskva}").Children);
		siege.Options.Add(new CEventOption { Name = "OK" });
		siege.Options[0].Effects.AddRange(ScriptWorld.Effects("industry = -1"));
		state.Events = new[] { siege };
		state.OnActions = new Dictionary<string, IReadOnlyList<int>> { [CCutOffProvinces.OnSieged] = new[] { 1 } };

		// Not on the first day; on the eighth and the fifteenth, its holder's AI answering each.
		Days(state, 15);
		Assert.Equal(2, state.Outbox.Count);
		foreach (OpenHOI3.Sim.Commands.CCommand answer in state.Outbox.ToArray())
		{
			answer.Execute(state);
		}

		Assert.Equal(CFixedPoint.FromInt(3), moskva.BuildingLevel(Industry));
	}

	[Fact]
	public void An_enhanced_save_keeps_both_counts_and_a_faithful_one_neither()
	{
		CGameState state = State();
		Days(state, 9);
		string text = OpenHOI3.Content.Saves.CSaveWriter.Write(state);
		Assert.Contains("openhoi_days_encircled=9", text);
		Assert.Contains("openhoi_days_sieged=9", text);

		CGameState faithful = State(enhanced: false);
		faithful.Province(Moskva).DaysSieged = 9;
		Assert.DoesNotContain("openhoi_days", OpenHOI3.Content.Saves.CSaveWriter.Write(faithful));
	}

	[Fact]
	public void The_file_on_disk_is_read_beside_the_originals_on_actions()
	{
		string root = System.IO.Directory.CreateTempSubdirectory("openhoi_cutoff").FullName;
		try
		{
			System.IO.Directory.CreateDirectory(System.IO.Path.Combine(root, "common"));
			System.IO.File.WriteAllText(System.IO.Path.Combine(root, COwnOnActionReader.FileName), "openhoi_on_province_sieged =\n{\n\t10 = 2 # a siege\n}\n");
			CGameState state = State();
			Listen(state);
			state.OnActions = new Dictionary<string, IReadOnlyList<int>> { ["on_battle_won"] = new[] { 1 } };
			CScriptContext context = ScriptFixture.Context();

			COwnOnActionReader.Read(OpenHOI3.Content.CDirectorySettings.At(root), context, state);

			Assert.Equal(new[] { 1 }, state.OnActions["on_battle_won"]);
			Assert.Equal(new[] { 2 }, state.OnActions[CCutOffProvinces.OnSieged]);
			Assert.Empty(context.Problems.All);
		}
		finally
		{
			System.IO.Directory.Delete(root, recursive: true);
		}
	}

	[Fact]
	public void The_file_names_the_two_and_no_other()
	{
		CScriptContext context = ScriptFixture.Context();
		var read = COnActionReader.Read(ScriptFixture.Parse(
			"openhoi_on_province_sieged = { 10 = 5 10 = 6 }\non_battle_won = { 10 = 5 }", context), context,
			new[] { new CEvent(isProvinceEvent: true, "events/test.txt", 5) { Id = 5 }, new CEvent(isProvinceEvent: true, "events/test.txt", 6) { Id = 6 } },
			COwnOnActionReader.Known);

		Assert.Equal(new[] { 5, 6 }, read[CCutOffProvinces.OnSieged]);
		Assert.Single(read);
		Assert.Contains(context.Problems.All, problem => problem.Message.Contains("'on_battle_won' is no on_action of this file's"));
	}
}
