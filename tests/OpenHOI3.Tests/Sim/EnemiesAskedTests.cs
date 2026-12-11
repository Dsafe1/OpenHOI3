using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The enemies asked of the wars with no list made (<c>CCountryLists.AnyEnemy</c>, <c>HasEnemy</c>; <c>docs/performance.md</c>,
/// section 15): the same answer as <c>Enemies</c> gives, in every shape of war - none, one, a country on both sides of one,
/// a side naming a tag the game has not got or has under another case, a country met in two wars.
/// </summary>
public sealed class EnemiesAskedTests
{
	private static readonly string[] Tags = { "GER", "ENG", "FRA", "ITA", "USA" };

	private static CGameState World(params CWar[] wars)
	{
		var countries = Tags.Select((tag, i) => new CCountry
		{
			Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "", Faction = i % 2 == 0 ? "axis" : i == 1 ? "allies" : "",
		}).ToArray();
		var state = new CGameState(new CDate(1940, 1, 1), new[] { new CProvince(0, "", isSea: false) }, countries);
		state.Wars.AddRange(wars);
		return state;
	}

	private static CWar War(string attackers, string defenders)
	{
		var war = new CWar("war");
		war.Attackers.AddRange(attackers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => new CCountryTag(t)));
		war.Defenders.AddRange(defenders.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => new CCountryTag(t)));
		return war;
	}

	public static TheoryData<string> Shapes => new()
	{
		"",
		"GER|ENG",
		"GER ITA|ENG FRA",
		"GER ENG|ENG FRA",
		"GER|XXX ger",
		"GER|ENG;ITA|ENG USA;FRA|GER",
		"USA|ITA;GER|USA",
	};

	[Theory]
	[MemberData(nameof(Shapes))]
	public void Every_question_answers_as_the_list_does(string shape)
	{
		CWar[] wars = shape.Split(';', StringSplitOptions.RemoveEmptyEntries)
			.Select(w => w.Split('|')).Select(sides => War(sides[0], sides[1])).ToArray();
		CGameState state = World(wars);
		Func<CCountry, bool>[] tests =
		{
			_ => true,
			enemy => enemy.Faction.Length > 0,
			enemy => enemy.Faction == "allies",
			enemy => enemy.Faction == "axis",
			enemy => enemy.Tag.Value == "USA",
		};
		foreach (CCountry country in state.Countries)
		{
			var listed = CCountryLists.Enemies(state, country);
			Assert.Equal(listed.Count > 0, CCountryLists.HasEnemy(state, country));
			foreach (Func<CCountry, bool> test in tests)
			{
				Assert.Equal(listed.Exists(enemy => test(enemy)), CCountryLists.AnyEnemy(state, country, test));
			}
		}
	}

	[Fact]
	public void A_country_on_both_sides_of_a_war_is_its_own_enemy_in_both()
	{
		CGameState state = World(War("GER ENG", "ENG FRA"));
		CCountry britain = state.Country(new CCountryTag("ENG"))!;

		Assert.Contains(britain, CCountryLists.Enemies(state, britain));
		Assert.True(CCountryLists.AnyEnemy(state, britain, enemy => enemy == britain));
	}
}
