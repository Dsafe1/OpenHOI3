using System;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The record's politics (<c>docs/mechanics/playthrough.md</c>, section 3): a minister's taking of a post and a law's
/// adoption keep what they replaced, and a unit delivered by production is told with each of its brigades.
/// </summary>
public class PlaythroughPoliticsTests
{
	private static readonly CCountryTag Ger = new("GER");

	private static CGameState State()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger } },
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		CCountry germany = state.Country(Ger)!;
		germany.Ministers[1] = new CMinister(1, "Hjalmar Schacht");
		germany.Ministers[2] = new CMinister(2, "Franz Seldte");
		germany.Government["armament_minister"] = germany.Ministers[1];
		germany.Laws["economic_law"] = new CLaw("economic_law", new CModifier("basic_mobilisation"));
		return state;
	}

	private static void Day(CGameState state)
	{
		CDate day = state.Date;
		while (state.Date.Day == day.Day)
		{
			CDate before = state.Date;
			state.AdvanceOneHour();
			state.Playthrough.RunHour(state, before);
		}
	}

	[Fact]
	public void A_post_taken_and_a_law_adopted_keep_what_they_replaced()
	{
		CGameState state = State();
		state.Playthrough.Start(state);
		CCountry germany = state.Country(Ger)!;
		germany.Government["armament_minister"] = germany.Ministers[2];
		germany.Laws["economic_law"] = new CLaw("economic_law", new CModifier("war_economy"));
		Day(state);

		CPlaythrough record = state.Playthrough;
		CPlaythroughTable ministers = record.TableNamed("minister")!, laws = record.TableNamed("law")!;
		Assert.Equal(new[] { "country", "post", "minister", "from" }, ministers.Columns);
		Assert.Equal(1, ministers.Count);
		Assert.Equal(2, ministers[0, ministers.ColumnOf("minister")]);
		Assert.Equal(1, ministers[0, ministers.ColumnOf("from")]);
		Assert.Equal(1, laws.Count);
		Assert.Equal("war_economy", record.Texts.Text(laws[0, laws.ColumnOf("law")]));
		Assert.Equal("basic_mobilisation", record.Texts.Text(laws[0, laws.ColumnOf("from")]));
	}

	[Fact]
	public void A_unit_delivered_by_production_is_told_a_row_for_each_of_its_brigades()
	{
		CGameState state = State();
		state.Playthrough.Start(state);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		var artillery = new CSubUnitType("artillery_brigade", EUnitBranch.Land);
		var unit = new CUnit(EUnitKind.Division, Ger) { Id = 40 };
		unit.SubUnits.Add(new CSubUnit(infantry) { Id = 401, Unit = unit });
		unit.SubUnits.Add(new CSubUnit(artillery) { Id = 402, Unit = unit });

		state.Playthrough.Produced(state, state.Country(Ger)!, unit);

		CPlaythroughTable produced = state.Playthrough.TableNamed("produced")!;
		Assert.Equal(2, produced.Count);
		Assert.Equal("GER", state.Playthrough.Texts.Text(produced[0, produced.ColumnOf("country")]));
		Assert.Equal("infantry_brigade", state.Playthrough.Texts.Text(produced[0, produced.ColumnOf("type")]));
		Assert.Equal("artillery_brigade", state.Playthrough.Texts.Text(produced[1, produced.ColumnOf("type")]));
		Assert.Equal(40, produced[1, produced.ColumnOf("unit")]);
		Assert.Equal(402, produced[1, produced.ColumnOf("brigade")]);
	}
}
