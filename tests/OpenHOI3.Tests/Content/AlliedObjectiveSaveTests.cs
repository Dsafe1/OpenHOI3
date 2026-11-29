using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Content;

/// <summary>The allied objectives in a save, as <c>docs/mechanics/savegame.md</c>, section 25, has them.</summary>
public class AlliedObjectiveSaveTests
{
	private static readonly CCountryTag Nor = new("NOR");
	private static readonly CCountryTag Swe = new("SWE");
	private static readonly CCountryTag Den = new("DEN");

	private static CGameState State()
	{
		CCountry Country(CCountryTag tag) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "" };
		var provinces = new[]
		{
			new CProvince(0, "", isSea: false), new CProvince(1, "Oslo", isSea: false), new CProvince(2, "Bergen", isSea: false),
			new CProvince(3, "Malmo", isSea: false),
		};
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { Country(Nor), Country(Swe), Country(Den) });
	}

	[Fact]
	public void They_are_written_from_the_asked_side_after_the_graph_histories_three_numbers_to_an_asking()
	{
		CGameState state = State();
		// Denmark asks Sweden for Oslo, then Norway asks Sweden for Malmo and Denmark asks Norway for Bergen.
		state.AlliedObjectives.Set(Swe, Den, 1, active: true);
		state.AlliedObjectives.Set(Swe, Nor, 3, active: true);
		state.AlliedObjectives.Set(Nor, Den, 2, active: true);
		state.AlliedObjectives.Set(Swe, Nor, 1, active: true);

		string text = CSaveWriter.Write(state);

		// Norway (1) first: Bergen asked by Denmark (3); then Sweden (2): Oslo by Denmark and Norway, Malmo by Norway.
		Assert.Contains("inflation_statistics=\r\n{\r\n}\r\nallied_objectives=\r\n{\r\n2 3 1 1 3 2 1 1 2 3 1 2 }\r\n", text);
	}

	[Fact]
	public void None_writes_no_key_and_an_emptied_record_none_either()
	{
		CGameState state = State();
		Assert.DoesNotContain("allied_objectives", CSaveWriter.Write(state));
		state.AlliedObjectives.Set(Swe, Den, 1, active: true);
		state.AlliedObjectives.Set(Swe, Den, 1, active: false);
		Assert.Single(state.AlliedObjectives.RecordsAskedOf(Swe));
		Assert.DoesNotContain("allied_objectives", CSaveWriter.Write(state));
	}

	[Fact]
	public void Read_back_both_sides_are_made_again_in_the_saves_order()
	{
		CGameState state = State();
		state.AlliedObjectives.Set(Swe, Den, 3, active: true);
		state.AlliedObjectives.Set(Nor, Den, 2, active: true);
		state.AlliedObjectives.Set(Swe, Nor, 3, active: true);
		ClausewitzNode node = ClausewitzParser.Parse(CSaveWriter.Write(state)).Get(CSaveAlliedObjectives.Key)!;

		CGameState loaded = State();
		var report = new CSaveReport();
		Assert.True(CSaveTop.Read(loaded, node, report));

		Assert.Equal(state.AlliedObjectives.AskedOf(Swe), loaded.AlliedObjectives.AskedOf(Swe));
		Assert.Equal(state.AlliedObjectives.AskedOf(Nor), loaded.AlliedObjectives.AskedOf(Nor));
		Assert.Equal(new[] { Swe }, loaded.AlliedObjectives.AskedBy(Nor, 3));
		// Denmark asked Sweden first and Norway after; the save gives Norway's first, the countries' order.
		Assert.Equal(new[] { (2, Nor), (3, Swe) }, loaded.AlliedObjectives.Asking(Den));
	}

	[Fact]
	public void An_asking_of_no_country_known_is_reported_and_left_out()
	{
		CGameState loaded = State();
		var report = new CSaveReport();
		ClausewitzNode node = ClausewitzParser.Parse("allied_objectives=\r\n{\r\n1 9 2 2 3 1 }\r\n").Get(CSaveAlliedObjectives.Key)!;
		Assert.True(CSaveTop.Read(loaded, node, report));
		Assert.Equal(new[] { (2, Den) }, loaded.AlliedObjectives.AskedOf(Nor));
		Assert.Empty(loaded.AlliedObjectives.AskedOf(Swe));
	}
}
