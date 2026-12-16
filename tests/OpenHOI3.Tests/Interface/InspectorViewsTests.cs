using System;
using System.Linq;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Sim;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>The map inspector's views (<c>docs/mapinspector.md</c>, section 4), on <see cref="MapCheckFixture"/>'s six provinces.</summary>
public sealed class InspectorViewsTests : MapCheckFixture
{
	private const int Swamp = 2, Other = 1, Sea = 6;

	private CInspectorViews Views(out CMapFacts facts)
	{
		OpenHOI3.Content.CDirectorySettings modded = Modded();
		PaintTheSwamp();
		CMapCheckReport report = CMapCheckReport.Make(modded);
		facts = report.Facts;
		return new CInspectorViews(report);
	}

	[Fact]
	public void WhatWasFoundIsColouredAndTheRestLeft()
	{
		CInspectorViews views = Views(out _);
		Assert.NotNull(views.Over(EInspectorView.Findings, Swamp));
		Assert.Null(views.Over(EInspectorView.Findings, Other));
		Assert.All(Enumerable.Range(0, 9), id => Assert.Null(views.Over(EInspectorView.Plain, id)));
	}

	[Fact]
	public void WherePaintAndHistoryDifferForTheWeatherIsRedAndTheSeaLeft()
	{
		CInspectorViews views = Views(out _);
		CColor far = views.Legend(EInspectorView.TerrainsDiffer)[2].Colour, same = views.Legend(EInspectorView.TerrainsDiffer)[0].Colour;
		Assert.Equal(far, views.Over(EInspectorView.TerrainsDiffer, Swamp)!.Value.Colour);
		Assert.Equal(same, views.Over(EInspectorView.TerrainsDiffer, Other)!.Value.Colour);
		Assert.Null(views.Over(EInspectorView.TerrainsDiffer, Sea));
	}

	[Fact]
	public void TemperaturesRunFromColdToHotAndTheColdProvinceStandsOut()
	{
		CInspectorViews views = Views(out CMapFacts facts);
		Assert.Equal(CInspectorViews.Heated(facts.Base(Swamp)), views.Over(EInspectorView.Temperature, Swamp)!.Value.Colour);
		// Its climate is its neighbours': what makes it cold is its paint.
		Assert.Equal(views.Over(EInspectorView.Climate, Other), views.Over(EInspectorView.Climate, Swamp));
		Assert.NotEqual(views.Over(EInspectorView.Temperature, Other), views.Over(EInspectorView.Temperature, Swamp));
		CCustomMapShade off = views.Over(EInspectorView.OffNeighbours, Swamp)!.Value;
		Assert.Equal(views.Legend(EInspectorView.OffNeighbours)[0].Colour, off.Colour);
		Assert.Equal(0.85, off.Strength, 3);
		// Beyond both ends the colour stays.
		Assert.Equal(CInspectorViews.Heated(-30), CInspectorViews.Heated(-80));
		Assert.Equal(CInspectorViews.Heated(30), CInspectorViews.Heated(80));
	}

	[Fact]
	public void APictureByPixelHasAColourForEachNumberTerrainTxtKnows()
	{
		CInspectorViews views = Views(out CMapFacts facts);
		CColor?[] palette = views.Palette(EInspectorView.TerrainPixels);
		Assert.Equal(256, palette.Length);
		Assert.Equal(facts.Map.Terrain[Swamp]!.Color, palette[Arctic]);
		Assert.Null(palette[100]);
		Assert.All(views.Palette(EInspectorView.ClimatePixels), colour => Assert.NotNull(colour));
		// Its legend names what is painted, the most first, and nothing that is not.
		Assert.Equal(new[] { "plains", "ocean", "arctic_forest", "marsh" }, views.Legend(EInspectorView.TerrainPixels).Select(one => one.Text));
	}

	[Fact]
	public void ARegionShowsItsProvincesAndOneNobodyHasNone()
	{
		CInspectorViews views = Views(out _);
		Assert.Equal(new[] { "south", "north", "everything" }, views.Regions);
		Assert.Equal(new[] { 1, 2, 3 }, Enumerable.Range(1, 6).Where(id => views.Over(EInspectorView.Region, id, "south") is not null));
		Assert.DoesNotContain(Enumerable.Range(1, 6), id => views.Over(EInspectorView.Region, id, "west") is not null);
	}

	[Fact]
	public void EveryViewHasATitleOfItsOwnAndAWordOnWhatItIs()
	{
		EInspectorView[] all = Enum.GetValues<EInspectorView>();
		Assert.Equal(all.Length, all.Select(CInspectorViews.Title).Distinct().Count());
		Assert.Equal(all.Length, all.Select(CInspectorViews.Explanation).Distinct().Count());
	}

	[Fact]
	public void TheRiversAreShownByTheirWidthAndWhatIsNoneIsClear()
	{
		CInspectorViews views = Views(out _);
		CColor?[] palette = views.Palette(EInspectorView.Rivers);
		Assert.Equal((null, null), (palette[CRiverFacts.Water], palette[CRiverFacts.Land]));
		Assert.All(Enumerable.Range(0, CRiverFacts.Water), number => Assert.NotNull(palette[number]));
		// Darker the wider, and the ten with a mouth as the ten without.
		Assert.All(Enumerable.Range(CRiverFacts.First, 9), number => Assert.True(palette[number]!.Value.G > palette[number + 1]!.Value.G));
		Assert.Equal(palette[CRiverFacts.First], palette[CRiverFacts.First + 10]);
		// Every colour a border is drawn in is in the legend, and no two are alike.
		CColor?[] borders = Enum.GetValues<ERiverBorder>().Select(CInspectorViews.BorderColour).Where(colour => colour is not null).ToArray();
		Assert.Equal(4, borders.Distinct().Count());
		Assert.All(borders, colour => Assert.Contains(views.Legend(EInspectorView.Rivers), one => one.Colour == colour));
	}
}
