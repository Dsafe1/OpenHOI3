using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// Where <c>load_oob_openhoi</c> puts its file's units, against <c>docs/mechanics/units.md</c>, "load_oob_openhoi". Germany
/// holds 1 to 4 and England 5; 6 is sea. 1 is sieged for nine days, 2 encircled for two, 4 alone has an air base.
/// </summary>
public class OobPlacesTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Eng = new("ENG");
	private static readonly CBuilding AirBase = new(0, CTheatreFigures.AirBaseKey, 10, "", CFixedPoint.Zero);

	private const string CutOff = "trigger = { OR = { openhoi_days_sieged = 1 openhoi_days_encircled = 1 } }";

	private static CGameState State(bool enhanced = true)
	{
		static CProvince Land(int id, CCountryTag holder) => new(id, $"P{id}", isSea: false) { Owner = holder, Controller = holder };
		static CCountry Country(CCountryTag tag, int capital) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "", Capital = capital };
		var state = new CGameState(new CDate(1942, 12, 1),
			new[] { new CProvince(0, "", isSea: false), Land(1, Ger), Land(2, Ger), Land(3, Ger), Land(4, Ger), Land(5, Eng), new CProvince(6, "Sea", isSea: true) },
			new[] { Country(Ger, 3), Country(Eng, 5) }, new[] { AirBase });
		state.Province(1).DaysSieged = 9;
		state.Province(2).DaysEncircled = 2;
		state.Province(4).SetBuildingLevel(AirBase, CFixedPoint.One);
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(System.Array.Empty<EFix>()));
		}
		return state;
	}

	private static CEffect Effect(string blocks)
	{
		CScriptContext context = ScriptFixture.Context();
		var effects = new List<CEffect>();
		CEffectReader.ReadInto(effects, ScriptFixture.Parse($"load_oob_openhoi = {{ file = AnschlussOOB.txt {blocks} }}", context), context);
		Assert.Equal(0, context.Problems.Count);
		return effects.Single();
	}

	private static int Place(CGameState state, string blocks, int province, EUnitKind kind = EUnitKind.Division) =>
		new COobPlaces(state, state.Country(Ger)!, Effect(blocks), CEventScope.Start(Ger)).Of(kind, province);

	[Fact]
	public void Any_moves_what_the_file_puts_in_a_province_whose_trigger_holds()
	{
		CGameState state = State();
		string blocks = $"relocate = {{ from = any {CutOff} to = 3 }}";

		Assert.Equal(3, Place(state, blocks, 1));
		Assert.Equal(3, Place(state, blocks, 2, EUnitKind.Corps));
		Assert.Equal(4, Place(state, blocks, 4));
		Assert.Equal(1, Place(state, blocks, 1, EUnitKind.Navy));
		Assert.Equal(6, Place(state, blocks, 6));
	}

	[Fact]
	public void Any_takes_an_enemys_province_too_and_the_trigger_says_whether()
	{
		CGameState state = State();
		const string lost = "trigger = { OR = { openhoi_days_sieged = 1 controller = { not = { tag = this } } } }";

		// 5 is England's and not cut off: moved where the trigger asks who holds it, left where it asks for a siege alone.
		Assert.Equal(5, Place(state, $"relocate = {{ from = any {CutOff} to = 3 }}", 5));
		Assert.Equal(3, Place(state, $"relocate = {{ from = any {lost} to = 3 }}", 5));
		Assert.Equal(3, Place(state, $"relocate = {{ from = any {lost} to = 3 }}", 1));
		Assert.Equal(4, Place(state, $"relocate = {{ from = any {lost} to = 3 }}", 4));
		Assert.Equal(3, Place(state, "relocate = { from = 5 to = 3 }", 5));
	}

	[Fact]
	public void The_first_fallback_that_is_held_and_not_cut_off_is_taken_and_none_leaves_the_file_s()
	{
		CGameState state = State();

		// 5 is England's and 2 encircled.
		Assert.Equal(4, Place(state, $"relocate = {{ from = 1 {CutOff} to = 5 to = 2 to = 4 to = 3 }}", 1));
		Assert.Equal(1, Place(state, $"relocate = {{ from = 1 {CutOff} to = 5 to = 2 }}", 1));
	}

	[Fact]
	public void A_fallback_s_own_trigger_is_asked_of_it_in_place_of_the_check()
	{
		CGameState state = State();

		Assert.Equal(5, Place(state, "relocate = { from = 1 to = { province = 5 trigger = { controller = { tag = ENG } } } to = 3 }", 1));
		Assert.Equal(3, Place(state, "relocate = { from = 1 to = { province = 5 trigger = { controller = { tag = GER } } } to = 3 }", 1));
		// A block without one is checked as a number is.
		Assert.Equal(3, Place(state, "relocate = { from = 1 to = { province = 5 } to = 3 }", 1));
	}

	[Fact]
	public void An_air_unit_passes_over_a_fallback_with_no_air_base()
	{
		CGameState state = State();
		const string blocks = "relocate = { from = 1 to = 3 to = 4 }";

		Assert.Equal(4, Place(state, blocks, 1, EUnitKind.Air));
		Assert.Equal(3, Place(state, blocks, 1));
	}

	[Fact]
	public void The_first_block_that_takes_a_province_settles_it_and_no_trigger_always_holds()
	{
		CGameState state = State();

		Assert.Equal(4, Place(state, $"relocate = {{ from = 1 to = 4 }} relocate = {{ from = any {CutOff} to = 3 }}", 1));
		Assert.Equal(3, Place(state, $"relocate = {{ from = 1 to = 4 }} relocate = {{ from = any {CutOff} to = 3 }}", 2));
		// Its fallback is no use, and the second block is not asked.
		Assert.Equal(1, Place(state, "relocate = { from = 1 to = 5 } relocate = { from = any to = 3 }", 1));
	}

	[Fact]
	public void The_effect_asks_for_its_file_in_an_enhanced_game_alone()
	{
		foreach (bool enhanced in new[] { true, false })
		{
			CGameState state = State(enhanced);
			var asked = new List<(string File, int Place)>();
			state.LoadOrderOfBattle = (_, file, places) => asked.Add((file, places!.Of(EUnitKind.Division, 1)));

			CEffects.Run(state, new[] { Effect($"relocate = {{ from = any {CutOff} to = 3 }}") }, CEventScope.Start(Ger));

			Assert.Equal(enhanced ? new[] { ("AnschlussOOB.txt", 3) } : System.Array.Empty<(string, int)>(), asked);
		}
	}
}
