using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Where a province lies, read from the map's regions and continents; a page whose title others have too, and its
/// hatnote; the disambiguation page telling apart two provinces of one name and one owner; and the province's picture as
/// the game's province window chooses it (<c>docs/mechanics/wiki.md</c>, section 4).
/// </summary>
public class WikiPlacesTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Usa = new("USA");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"USA" => "America",
		"germany_berlin" => "Berlin",
		"east_germany_region" => "East Germany",
		"new_hampshire_region" => "New Hampshire",
		// A mod's region of the continent's own name, which is left out under the continent.
		"europe_region" => "Europe",
		"europe" => "europe",
		"north_america" => "North America",
		"REGION_NAME" => "$NAME$ Region",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	/// <summary>
	/// Two provinces named Berlin, both held by America: one in the state of Berlin within East Germany, in Europe; one in
	/// New Hampshire, in North America. Potsdam beside the first, and Concord in a region no localisation names.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Berlins()
	{
		var provinces = new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "Berlin", isSea: false) { Owner = Usa, Controller = Usa, Continent = "europe" },
			new CProvince(2, "Berlin", isSea: false) { Owner = Usa, Controller = Usa, Continent = "north_america" },
			new CProvince(3, "Potsdam", isSea: false) { Owner = Ger, Controller = Ger, Continent = "europe" },
			new CProvince(4, "Concord", isSea: false) { Owner = Usa, Controller = Usa, Continent = "north_america" },
			new CProvince(5, "Leipzig", isSea: false) { Owner = Ger, Controller = Ger, Continent = "europe" },
		};
		var regions = new[]
		{
			// The file's order is not the order of size: the largest first.
			new CRegion("europe_region", new[] { 1, 3, 5 }, false),
			new CRegion("east_germany_region", new[] { 1, 3 }, false),
			new CRegion("germany_berlin", new[] { 1 }, false),
			new CRegion("new_hampshire_region", new[] { 2 }, false),
			new CRegion("USA_4", new[] { 4 }, false),
		};
		var state = new CGameState(new CDate(1950, 1, 1), provinces,
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" },
				new CCountry { Tag = Usa, Name = "America", DefinitionFile = "" },
			})
		{
			Regions = regions,
		};
		for (int i = 0; i < regions.Length; i++)
		{
			foreach (int province in regions[i].Provinces)
			{
				state.Province(province).Regions.Add(i);
			}
		}
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		return (state, new CWiki(Localise));
	}

	private static string? Row(CWikiPage page, string label) => page.Infobox.FirstOrDefault(i => i.Label == label) is { } row ? Says(row.Value!) : null;

	[Fact]
	public void A_province_lies_in_a_state_a_region_and_a_continent()
	{
		(CGameState state, CWiki wiki) = Berlins();
		CWikiPage berlin = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		Assert.Equal("America", Row(berlin, "Country"));
		Assert.Null(Row(berlin, "Owner"));
		// The smallest region its state; the smallest that holds the whole state its region; the mod's region named as the
		// continent left out under it, the continent with a capital letter.
		Assert.Equal(("Berlin", "East Germany", "Europe"), (Row(berlin, "State"), Row(berlin, "Region"), Row(berlin, "Continent")));
		Assert.Equal(("Berlin", "East Germany", "Europe"), CWikiProvinceRegions.Of(new CWikiRecord(state, wiki.Words), 1));
		// One region alone is its region, with no state.
		CWikiPage other = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "2"))!;
		Assert.Equal(((string?)null, "New Hampshire", "North America"), (Row(other, "State"), Row(other, "Region"), Row(other, "Continent")));
		// Potsdam's state, East Germany, lies in the mod's Europe, named as the continent: left out, and East Germany its
		// region, as it is where nothing lies above it.
		CWikiPage potsdam = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!;
		Assert.Equal(((string?)null, "East Germany", "Europe"), (Row(potsdam, "State"), Row(potsdam, "Region"), Row(potsdam, "Continent")));
		// A region no localisation names is named as the region map mode names it, after its first province.
		CWikiPage concord = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "4"))!;
		Assert.Equal("Concord Region", Row(concord, "Region"));
		// The rows come after its country, in that order.
		Assert.Equal(new[] { "Country", "State", "Region", "Continent" }, berlin.Infobox.Select(i => i.Label).Take(4));
	}

	[Fact]
	public void A_province_shows_the_picture_of_the_game_s_province_window()
	{
		(CGameState state, CWiki wiki) = Berlins();
		state.Province(1).Terrain = new CTerrain("urban", false, default);
		CWikiPage berlin = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		// Its own picture where the files have one, else its terrain's - each found as the window finds any.
		Assert.Equal("gfx/interface/prov_pictures/provimg_1.dds", berlin.Picture);
		Assert.Equal("GFX_terrainimg_urban", berlin.PictureOr);
		Assert.Null(wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!.PictureOr);
	}

	[Fact]
	public void A_page_whose_title_others_have_sends_the_reader_to_them()
	{
		(CGameState state, CWiki wiki) = Berlins();
		CWikiPage berlin = wiki.Page(state, new CWikiAddress(EWikiKind.Province, "1"))!;
		List<CWikiRun> note = berlin.Hatnotes.First();
		Assert.Equal("For other uses, see Berlin (disambiguation).", Says(note));
		Assert.Equal(new CWikiAddress(EWikiKind.Disambiguation, "Berlin"), note.Single(r => r.Link is not null).Link);
		Assert.Single(berlin.Hatnotes, h => Says(h).StartsWith("For other uses", StringComparison.Ordinal));
		// A name of its own has none.
		Assert.DoesNotContain(wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!.Hatnotes, h => Says(h).StartsWith("For other uses", StringComparison.Ordinal));
	}

	[Fact]
	public void A_page_asks_the_names_as_last_made_and_never_makes_them_again_itself()
	{
		(CGameState state, CWiki wiki) = Berlins();
		static bool OtherUses(CWikiPage page) => page.Hatnotes.Any(h => Says(h).StartsWith("For other uses", StringComparison.Ordinal));
		Assert.False(OtherUses(wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!));
		// A war named as Potsdam begins: the page, made again as the clock runs, does not make the names again for it.
		state.Wars.Add(new OpenHOI3.Sim.Wars.CWar("Potsdam"));
		Assert.False(OtherUses(wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!));
		// A search makes them again, and the page then says so.
		wiki.Search(state, "potsdam");
		Assert.True(OtherUses(wiki.Page(state, new CWikiAddress(EWikiKind.Province, "3"))!));
	}

	[Fact]
	public void Two_provinces_of_one_name_and_one_owner_are_told_apart_by_their_region()
	{
		(CGameState state, CWiki wiki) = Berlins();
		CWikiPage page = wiki.Page(state, new CWikiAddress(EWikiKind.Disambiguation, "Berlin"))!;
		var items = page.Sections[0].Blocks.Select(b => b.List).OfType<CWikiList>().Single().Items.Select(Says).ToList();
		Assert.Equal(new[] { "Berlin, a province of America, in East Germany", "Berlin, a province of America, in New Hampshire" }, items);
	}
}
