
using System.Linq;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Tests.Sim;

public class CountryTagTests
{
	[Theory]
	[InlineData("GER")]
	[InlineData("SOV")]
	[InlineData("U01")]
	public void AcceptsRealTags(string text)
	{
		Assert.True(CCountryTag.TryParse(text, out CCountryTag tag));
		Assert.Equal(text, tag.ToString());
	}

	[Theory]
	[InlineData("")]
	[InlineData(null)]
	[InlineData("GE")]
	[InlineData("GERM")]
	[InlineData("ger")]            // the files are consistently upper case
	[InlineData("G R")]
	public void RejectsAnythingElse(string? text)
	{
		Assert.False(CCountryTag.TryParse(text, out _));
	}

	[Fact]
	public void A_game_finds_a_country_by_its_tag_as_written_and_in_any_case()
	{
		// The first of two tags alike but for their case is the country; the second is no country of the game.
		var countries = new[] { "GER", "ger", "SOV" }
			.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" }).ToArray();
		var state = new OpenHOI3.Sim.CGameState(new OpenHOI3.Sim.CDate(1936, 1, 1),
			new[] { new OpenHOI3.Sim.Provinces.CProvince(0, "", isSea: false) }, countries);
		Assert.Equal(2, state.Countries.Count);
		Assert.Same(countries[0], state.Country(new CCountryTag("GER")));
		Assert.Same(countries[0], state.Country(new CCountryTag("ger")));
		Assert.Same(countries[0], state.Country(new CCountryTag("Ger")));
		Assert.Same(countries[2], state.Country(new CCountryTag("sov")));
		Assert.Null(state.Country(new CCountryTag("ITA")));
		Assert.Null(state.Country(null));
	}
}
