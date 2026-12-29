using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Content;

/// <summary>A province's name from <c>change_province_name</c> in a save, as <c>docs/mechanics/savegame.md</c>, section 33, has it.</summary>
public class SaveProvinceNameTests
{
	private static CGameState State(params EFix[] without)
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Abrene", isSea: false), new CProvince(2, "Riga", isSea: false) },
			Array.Empty<CCountry>());
		state.Rules.CopyFrom(new CRules(without));
		return state;
	}

	private static void Rename(CGameState state, string name)
	{
		CEffects.Run(state, ScriptWorld.Effects($"1 = {{ change_province_name = \"{name}\" }}"), CEventScope.Start(null));
	}

	/// <summary>The province after a save written and its block read into a game made afresh.</summary>
	private static CProvince Loaded(CGameState state, int id)
	{
		CProvince fresh = State().Province(id);
		CSaveProvinceName.Read(fresh, ClausewitzParser.Parse(CSaveWriter.Write(state)).Get(id.ToString())!);
		return fresh;
	}

	[Theory]
	[InlineData("Pytalovo")]
	[InlineData("Ab # = { } \u008A")]
	[InlineData("The \\\"New\\\" Town")]
	public void A_name_a_script_gave_comes_back_from_the_save(string name)
	{
		CGameState state = State();
		Rename(state, name);
		string given = state.Province(1).Name;
		Assert.NotEqual("Abrene", given);

		Assert.Equal(given, Loaded(state, 1).Name);
		Assert.True(Loaded(state, 1).IsRenamed);

		// One nothing renamed is left to the localisation.
		Assert.Equal("Riga", Loaded(state, 2).Name);
		Assert.False(Loaded(state, 2).IsRenamed);
	}

	[Fact]
	public void Without_the_fix_the_save_and_the_hash_know_nothing_of_it()
	{
		CGameState state = State(EFix.SavedProvinceNames);
		Rename(state, "Pytalovo");
		Assert.Equal("Pytalovo", state.Province(1).Name);
		Assert.DoesNotContain("Pytalovo", CSaveWriter.Write(state));
		Assert.DoesNotContain(CStateHash.ProvinceFields(state), field => field.Key.EndsWith("name"));

		state = State();
		Rename(state, "Pytalovo");
		Assert.Single(CStateHash.ProvinceFields(state).Where(field => field.Key.EndsWith("name")));
	}
}
