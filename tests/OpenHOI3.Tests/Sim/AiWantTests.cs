using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Units;
using Xunit;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The chain of types each of a plan's wants may be written on, against <c>docs/mechanics/units.md</c>, section 10.2:
/// the original's by its named types where no file says, and an enhanced game's files' preferences.
/// </summary>
public class AiWantTests
{
	private static CSubUnitType Type(string key, EUnitBranch branch = EUnitBranch.Land, params (EAiWant Want, int Preference)[] declared)
	{
		var type = new CSubUnitType(key, branch);
		foreach ((EAiWant want, int preference) in declared)
		{
			(type.AiPreferences ??= new Dictionary<EAiWant, int>())[want] = preference;
		}
		return type;
	}

	private static CGameState State(params CSubUnitType[] types)
	{
		int index = 0;
		foreach (CSubUnitType type in types)
		{
			type.DatabaseIndex = ++index;
		}
		return new CGameState(new CDate(1936, 1, 1), new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) },
			Array.Empty<OpenHOI3.Sim.Countries.CCountry>())
		{
			SubUnitTypes = types.ToDictionary(type => type.Key, StringComparer.OrdinalIgnoreCase),
		};
	}

	private static string[] Keys(CGameState state, EAiWant want) => CAiWants.Chain(state, want).Select(type => type.Key).ToArray();

	[Fact]
	public void Every_want_has_a_name_and_a_chain_of_its_own_arm()
	{
		EAiWant[] all = Enum.GetValues<EAiWant>();
		Assert.Equal(CAiWants.Count, all.Length);
		Assert.Equal(all.Length, all.Select(CAiWants.Name).Distinct().Count());
		foreach (EAiWant want in all)
		{
			Assert.Equal(want, CAiWants.OfKey(CAiWants.KeyPrefix + CAiWants.Name(want)));
			Assert.NotEmpty(CAiWants.Original(want));
			Assert.All(CAiWants.Original(want), named => Assert.Equal(CAiWants.Branch(want), CNamedTypes.Branch(named)));
		}
		Assert.Null(CAiWants.OfKey("openhoi_ai_nothing"));
		Assert.Null(CAiWants.OfKey("armour"));
	}

	[Fact]
	public void With_nothing_declared_the_chains_are_the_originals()
	{
		// Given in another order than the chains': the order is the chain's, not the files'.
		CGameState state = State(Type("infantry_brigade"), Type("motorized_brigade"), Type("cavalry_brigade"), Type("armor_brigade"),
			Type("mechanized_brigade"), Type("light_armor_brigade"), Type("engineer_brigade"),
			Type("cas", EUnitBranch.Air), Type("tactical_bomber", EUnitBranch.Air),
			Type("submarine", EUnitBranch.Naval), Type("nuclear_submarine", EUnitBranch.Naval));
		Assert.Equal(new[] { "armor_brigade", "light_armor_brigade", "mechanized_brigade", "motorized_brigade", "infantry_brigade" },
			Keys(state, EAiWant.Armour));
		Assert.Equal(new[] { "mechanized_brigade", "motorized_brigade", "cavalry_brigade", "infantry_brigade" }, Keys(state, EAiWant.Fast));
		Assert.Equal(new[] { "mechanized_brigade", "motorized_brigade", "infantry_brigade" }, Keys(state, EAiWant.Mechanised));
		Assert.Equal(new[] { "infantry_brigade" }, Keys(state, EAiWant.Mountain));
		Assert.Equal(new[] { "tactical_bomber", "cas" }, Keys(state, EAiWant.TacticalBomber));
		Assert.Equal(new[] { "nuclear_submarine", "submarine" }, Keys(state, EAiWant.Submarine));
		Assert.Empty(Keys(state, EAiWant.Carrier));
	}

	[Fact]
	public void A_declared_preference_puts_a_type_in_a_chain_moves_it_or_takes_it_out()
	{
		CGameState state = State(
			Type("infantry_brigade"),
			Type("armor_brigade", EUnitBranch.Land, (EAiWant.Armour, 50)),
			Type("light_armor_brigade", EUnitBranch.Land, (EAiWant.Armour, 0)),
			Type("panther_brigade", EUnitBranch.Land, (EAiWant.Armour, 150)),
			Type("tiger_brigade", EUnitBranch.Land, (EAiWant.Armour, 150)));
		// The two at 150 in the database's order, then the declared 50 over infantry's own 20; light armour is out.
		Assert.Equal(new[] { "panther_brigade", "tiger_brigade", "armor_brigade", "infantry_brigade" }, Keys(state, EAiWant.Armour));
		// What a type says of one want says nothing of another.
		Assert.Equal(new[] { "infantry_brigade" }, Keys(state, EAiWant.Fast));
	}

	[Fact]
	public void The_first_a_country_may_use_is_taken_and_the_last_where_the_want_is_written_all_the_same()
	{
		CGameState state = State(Type("infantry_brigade"), Type("armor_brigade"), Type("light_armor_brigade"));
		Assert.Equal("light_armor_brigade", CAiWants.FirstThat(state, EAiWant.Armour, type => type.Key != "armor_brigade")!.Key);
		Assert.Null(CAiWants.FirstThat(state, EAiWant.Armour, _ => false));
		Assert.Equal("infantry_brigade", CAiWants.FirstOrLast(state, EAiWant.Armour, _ => false)!.Key);
		Assert.Null(CAiWants.FirstOrLast(state, EAiWant.Carrier, _ => true));
	}
}
