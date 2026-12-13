using System;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Wars;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Who is at war with whom from the table of the wars' sides (<c>CWarPairs</c>; <c>docs/performance.md</c>, section 22):
/// every pair's answer the walk's, in every shape of war and after every change a side or the list of wars can take - a
/// change made through the sides themselves, which tell the game, and never behind its back.
/// </summary>
public sealed class WarPairsTests
{
	private static readonly string[] Tags = { "GER", "ENG", "FRA", "ITA", "USA" };

	private static CGameState World(params CWar[] wars)
	{
		var countries = Tags.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" }).ToArray();
		var state = new CGameState(new CDate(1940, 1, 1), new[] { new CProvince(0, "", isSea: false) }, countries, wars: wars);
		return state;
	}

	private static CWar War(string attackers, string defenders)
	{
		var war = new CWar("war");
		war.Attackers.AddRange(attackers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => new CCountryTag(t)));
		war.Defenders.AddRange(defenders.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(t => new CCountryTag(t)));
		return war;
	}

	/// <summary>Every question of every pair, the asked tags the game's and some it has not got, set beside the walk.</summary>
	private static void SameAsTheWalk(CGameState state)
	{
		var asked = Tags.Concat(new[] { "XXX", "ger", "REB" }).Select(t => new CCountryTag(t)).ToArray();
		foreach (CCountryTag one in asked)
		{
			Assert.Equal(state.IsAtWarWalked(one), state.IsAtWar(one));
			foreach (CCountryTag other in asked)
			{
				Assert.Equal(CCountryLists.AtWarWalked(state, one, other), CCountryLists.AtWar(state, one, other));
				bool together = one != other && CCountryLists.FightingTogetherWalked(state, one, other);
				Assert.Equal(together, CCountryLists.FightingTogether(state, one, other));
			}
		}
	}

	public static TheoryData<string> Shapes => new()
	{
		"",
		"GER|ENG",
		"GER ITA|ENG FRA",
		"GER ENG|ENG FRA",
		"GER|XXX ger",
		"XXX|GER",
		"GER|",
		"|ENG",
		"GER|ENG;ITA|ENG USA;FRA|GER",
		"USA|ITA;GER|USA",
	};

	[Theory]
	[MemberData(nameof(Shapes))]
	public void Every_pair_answers_as_the_walk_does(string shape)
	{
		CWar[] wars = shape.Split(';', StringSplitOptions.RemoveEmptyEntries)
			.Select(w => w.Split('|')).Select(sides => War(sides[0], sides[1])).ToArray();
		SameAsTheWalk(World(wars));
	}

	[Fact]
	public void A_side_changed_is_seen_at_the_next_ask()
	{
		CGameState state = World(War("GER", "ENG"));
		var ger = new CCountryTag("GER");
		var fra = new CCountryTag("FRA");
		var ita = new CCountryTag("ITA");
		Assert.False(CCountryLists.AtWar(state, ger, fra));

		state.Wars[0].Defenders.Add(fra);
		Assert.True(CCountryLists.AtWar(state, ger, fra));
		Assert.True(CMovementRules.IsEnemy(state, fra, ger));
		SameAsTheWalk(state);

		state.Wars[0].Attackers.Insert(0, ita);
		Assert.True(CCountryLists.FightingTogether(state, ita, ger));
		SameAsTheWalk(state);

		state.Wars[0].Defenders.Remove(fra);
		Assert.False(CCountryLists.AtWar(state, ger, fra));
		SameAsTheWalk(state);

		state.Wars[0].Defenders.Clear();
		Assert.False(state.IsAtWar(ger));
		SameAsTheWalk(state);
	}

	[Fact]
	public void A_war_put_in_or_the_list_emptied_is_seen_at_the_next_ask()
	{
		CGameState state = World();
		var usa = new CCountryTag("USA");
		var ita = new CCountryTag("ITA");
		Assert.False(state.IsAtWar(usa));

		state.Wars.Add(War("USA", "ITA"));
		Assert.True(state.IsAtWar(usa));
		Assert.True(CCountryLists.AtWar(state, ita, usa));
		SameAsTheWalk(state);

		// A war put in the list and changed after: its side tells the game it is in.
		CWar later = War("GER", "");
		state.Wars.Add(later);
		Assert.False(state.IsAtWar(new CCountryTag("GER")));
		later.Defenders.Add(new CCountryTag("FRA"));
		Assert.True(state.IsAtWar(new CCountryTag("GER")));
		SameAsTheWalk(state);

		state.Wars.Clear();
		Assert.False(state.IsAtWar(usa));
		SameAsTheWalk(state);
	}

	[Fact]
	public void Joining_and_leaving_through_the_rules_move_the_count()
	{
		CGameState state = World(War("GER", "ENG"));
		int before = state.WarSidesVersion;
		CWarSides.Join(state, state.Wars[0], new CCountryTag("FRA"), attacking: false);
		Assert.NotEqual(before, state.WarSidesVersion);
		Assert.True(CCountryLists.AtWar(state, new CCountryTag("FRA"), new CCountryTag("GER")));
		SameAsTheWalk(state);

		before = state.WarSidesVersion;
		CWarSides.Leave(state, state.Wars[0], new CCountryTag("FRA"));
		Assert.NotEqual(before, state.WarSidesVersion);
		Assert.False(CCountryLists.AtWar(state, new CCountryTag("FRA"), new CCountryTag("GER")));
		SameAsTheWalk(state);
	}

	[Fact]
	public void The_table_is_kept_while_nothing_changes_and_checked_beside_the_walk()
	{
		CGameState state = World(War("GER ITA", "ENG FRA"));
		state.CheckKept = true;
		CWarPairs first = CWarPairs.Of(state);
		Assert.Same(first, CWarPairs.Of(state));
		SameAsTheWalk(state);
		Assert.Same(first, CWarPairs.Of(state));

		// Something taken off a side that is not on it changes nothing, and the table stays.
		state.Wars[0].Attackers.Remove(new CCountryTag("USA"));
		Assert.Same(first, CWarPairs.Of(state));

		state.Wars[0].Attackers.Add(new CCountryTag("USA"));
		Assert.NotSame(first, CWarPairs.Of(state));
		SameAsTheWalk(state);
	}

	[Fact]
	public void A_war_in_no_game_tells_nobody_and_is_read_when_put_in_one()
	{
		CWar war = War("GER", "ENG");
		war.Defenders.Add(new CCountryTag("FRA"));
		CGameState state = World(war);
		Assert.True(CCountryLists.AtWar(state, new CCountryTag("FRA"), new CCountryTag("GER")));
		SameAsTheWalk(state);
	}
}
