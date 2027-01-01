using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.MapInspect;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The map editor on a mod with climates and weather regions of its own (<c>docs/mapeditor.md</c>, section 2;
/// <c>docs/mapshapes.md</c>, section 1), on <see cref="MapCheckFixture"/>'s six provinces.
/// </summary>
public sealed class MapClimatesTests : MapCheckFixture
{
	private const string Regions = "# kept\nwarm = {\n\tprovinces = { 1 2 }\t# two\n\tsummer_day = 30 summer_night = 20 winter_day = 10 winter_night = 0\n}\n" +
		"wet = { provinces = { 4 5 } humidity = 2 }\n";

	private string Backups => Path.Combine(GameFolder, "backups");

	/// <summary>Everything painted with climate 110, "mild", a middle of the year of 10 degrees; "cold", 40, is of 20 below nought.</summary>
	private CDirectorySettings Climates(bool enhanced = true, string regions = Regions)
	{
		CDirectorySettings modded = Modded();
		if (enhanced)
		{
			Write(ModFolder, "common/openhoi_enhanced.txt", "");
		}
		Write(ModFolder, "map/openhoi_climates.txt", "mild = { index = 110 summer_day = 25 summer_night = 15 winter_day = 5 winter_night = -5 }\n" +
			"cold = { index = 40 summer_day = 0 summer_night = -10 winter_day = -30 winter_night = -40 }\n");
		Write(ModFolder, "map/openhoi_weather_regions.txt", regions);
		return modded;
	}

	private string RegionsNow => Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(ModFolder, "map", "openhoi_weather_regions.txt")));

	private CMapEditor Editor(bool again = false) => new(CMapCheckReport.Make(again ? Game().WithMod("Mine")! : Climates()), ModFolder);

	private static List<int> Box(int x, int y, int wide, int high) =>
		Enumerable.Range(y, high).SelectMany(row => Enumerable.Range(x, wide).Select(column => row * 3 * Side + column)).ToList();

	[Fact]
	public void AProvincesTemperatureIsItsClimatesAndItsRegionsAndNotItsPaints()
	{
		CDirectorySettings modded = Climates();
		PaintTheSwamp();
		CMapCheckReport report = CMapCheckReport.Make(modded);
		CMapFacts facts = report.Facts;
		Assert.Equal(15, facts.Base(1), 1);
		Assert.Equal(10, facts.Base(3), 1);
		Assert.Equal(facts.Base(3), facts.Base(4), 6);
		// The arctic paint of 2 made it 20 degrees colder by the original's rule, and has no part in a climate.
		Assert.Equal(facts.Base(1), facts.Base(2));
		Assert.DoesNotContain(report.All, one => one.Check == EMapCheck.PaintedTemperature);
		Assert.Equal(("warm", true, "wet", false), (facts.WeatherRegion(2)!.Name, facts.WeatherRegion(2)!.GivesTemperatures, facts.WeatherRegion(5)!.Name, facts.WeatherRegion(5)!.GivesTemperatures));
		Assert.Null(facts.WeatherRegion(3));

		CSheetPart part = CProvinceSheet.Of(report, 2).Parts.Single(one => one.Title == "Temperature");
		Assert.Equal(new[] { "Climate: mild", "  painted with: number 110 where its units stand", "Weather region: warm, with temperatures of its own", "Middle of its year: 15.0°, before the climates about it are blended in", "Its neighbours: 10.0°" },
			part.Rows.Select(row => $"{row.Label}: {row.Value}"));
		Assert.Equal(("map/openhoi_climates.txt, line 1", "map/openhoi_weather_regions.txt, line 2"), (facts.Say(part.Rows[0].Place!.Value), facts.Say(part.Rows[2].Place!.Value)));
	}

	[Fact]
	public void AFaithfulGameHasNoClimatesAndItsNumbersAreDegrees()
	{
		CMapFacts facts = CMapFacts.Read(Climates(enhanced: false));
		Assert.False(facts.HasClimates);
		Assert.Empty(facts.WeatherRegions);
		Assert.Equal(1.5, facts.Base(1), 3);
	}

	[Fact]
	public void AClimatePaintedCountsAtOnceButWhereTheRegionGivesTheTemperatures()
	{
		CMapEditor editor = Editor();
		editor.BeginStroke(EMapPicture.Climate);
		editor.Paint(Box(0, 0, 30, 20), 40);
		editor.EndStroke();
		Assert.Equal(("cold", 15.0), (editor.Facts.ClimateOf(1)!.Name, System.Math.Round(editor.Facts.Base(1), 1)));
		Assert.Equal(-20.1, editor.Facts.Base(3), 1);
		Assert.Equal(-20.1, editor.Facts.Base(5), 1);
	}

	[Fact]
	public void ASplitGoesIntoTheRegionOfTheOneItIsSplitOffAndAMergeTakesOneOut()
	{
		CMapEditor editor = Editor();
		editor.Split(1, Box(6, 0, 4, 10), "New");
		editor.Split(3, Box(26, 0, 4, 10), "Free");
		Assert.Equal(("warm", (string?)null), (editor.Facts.WeatherRegion(7)!.Name, editor.Facts.WeatherRegion(8)?.Name));
		Assert.Equal(editor.Facts.Base(1), editor.Facts.Base(7));
		editor.Merge(5, 4);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal(Regions.Replace("{ 1 2 }", "{ 1 7 2 }").Replace("{ 4 5 }", "{ 4 }"), RegionsNow);
		CMapFacts read = Editor(again: true).Facts;
		Assert.DoesNotContain(read.Problems, problem => problem.Contains("openhoi_"));
		Assert.Equal("warm", read.WeatherRegion(7)!.Name);
	}

	[Fact]
	public void ARegionLeftWithoutAProvinceTakesNoneOfAnothersAndAnUndoneSplitLeavesTheFile()
	{
		var editor = new CMapEditor(CMapCheckReport.Make(Climates(regions: "a = { provinces = { 1 } wind = 5 }\nb = { provinces = { 2 } wind = 9 }\n")), ModFolder);
		editor.Split(3, Box(26, 0, 4, 10), "Undone");
		editor.Undo();
		editor.Merge(2, 1);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal("a = { provinces = { 1 } wind = 5 }\nb = { provinces = { } wind = 9 }\n", RegionsNow);
		Assert.DoesNotContain(Editor(again: true).Facts.Problems, problem => problem.Contains("openhoi_"));
	}

	[Fact]
	public void ANumberUsedAgainIsTakenOutOfTheRegionOfTheOneThatHadIt()
	{
		static string With(string text, params (int, int)[] added) =>
			Encoding.Latin1.GetString(CProvinceLists.WithRegions(Encoding.Latin1.GetBytes(text), added, System.Array.Empty<(int, int)>()));
		Assert.Equal("a = { provinces = { 1 } wind = 2 }\nb = { provinces = { 3 2 } }", With("a = { provinces = { 1 2 } wind = 2 }\nb = { provinces = { 3 } }", (2, 3)));
		Assert.Equal("a = { provinces = { 1 } }", With("a = { provinces = { 1 2 } }", (2, 9)));
		Assert.Equal("a = { provinces = { 3 2 } }", With("a = { provinces = { 2 3 } }", (2, 3)));
	}

	[Fact]
	public void TheViewsNameTheClimatesAndMarkANumberNoneHas()
	{
		var views = new CInspectorViews(CMapCheckReport.Make(Climates()));
		Assert.Equal(("mild, 10.0°", "none of the mod's climates"), (views.ClimateText(110), views.ClimateText(7)));
		Assert.Equal("Winter 5.0° by day, -5.0° by night. Summer 25.0° by day, 15.0° by night.", CInspectorViews.YearText(CMapFacts.Read(Game().WithMod("Mine")!).Climates[110]!));
		Assert.True(views.Offers(EInspectorView.WeatherRegions));
		Assert.Equal(views.Over(EInspectorView.WeatherRegions, 1), views.Over(EInspectorView.WeatherRegions, 2));
		Assert.NotEqual(views.Over(EInspectorView.WeatherRegions, 1), views.Over(EInspectorView.WeatherRegions, 4));
		Assert.Null(views.Over(EInspectorView.WeatherRegions, 3));
		OpenHOI3.Sim.CColor?[] palette = views.Palette(EInspectorView.ClimatePixels);
		Assert.Equal(views.Legend(EInspectorView.ClimatePixels)[^1].Colour, palette[7]);
		Assert.NotEqual(palette[7], palette[110]);
	}
}
