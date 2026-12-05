using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A chart or a map of a page saved as a picture of its own (<c>docs/mechanics/wiki.md</c>, section 5, <i>A chart or a map
/// as a picture</i>, <see cref="CWikiPictureName"/>): named after the page and the heading it stands under.
/// </summary>
public class WikiPictureNameTests
{
	[Fact]
	public void A_part_is_named_after_the_nearest_heading_above_it()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany");
		var industry = new CWikiChart();
		var armies = new CWikiChart();
		var folded = new CWikiChart();
		var scene = new CWikiMapScene();
		var strip = CWikiMapStrip.Of(scene);
		var slider = new CWikiMapScene();
		var lost = new CWikiChart();
		var fold = new CWikiFold { Label = "1941" };
		fold.Blocks.Add(new CWikiBlock { Chart = folded });
		var economy = new CWikiSection("Economy");
		economy.Blocks.Add(new CWikiBlock { Chart = industry });
		economy.Blocks.Add(new CWikiBlock { Subheading = "Armies", Chart = armies });
		economy.Blocks.Add(new CWikiBlock { Fold = fold });
		var territory = new CWikiSection("Territory");
		territory.Blocks.Add(new CWikiBlock { MapStrip = strip });
		territory.Blocks.Add(new CWikiBlock { MapSlider = slider });
		page.Sections.Add(economy);
		page.Sections.Add(territory);

		Assert.Equal("Economy", CWikiPictureName.HeadingOf(page, industry));
		Assert.Equal("Armies", CWikiPictureName.HeadingOf(page, armies));
		Assert.Equal("1941", CWikiPictureName.HeadingOf(page, folded));
		Assert.Equal("Territory", CWikiPictureName.HeadingOf(page, strip));
		Assert.Equal("Territory", CWikiPictureName.HeadingOf(page, scene));
		Assert.Equal("Territory", CWikiPictureName.HeadingOf(page, slider));
		Assert.Equal("", CWikiPictureName.HeadingOf(page, lost));
	}

	[Fact]
	public void A_pictures_file_is_the_pages_name_with_its_title_after_made_safe()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany");
		var day = new CDate(1940, 5, 10);
		Assert.Equal("Germany 1940-05-10 country-GER - Territory", CWikiPictureName.Stem(page, day, "Territory"));
		Assert.Equal("Germany 1940-05-10 country-GER - Men_women and machines", CWikiPictureName.Stem(page, day, "Men/women  and machines"));
		Assert.Equal("Germany 1940-05-10 country-GER", CWikiPictureName.Stem(page, day, " .. "));
	}
}
