using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.Tests.Content;

/// <summary>The map check and a province's sheet (<c>docs/mapinspector.md</c>), on <see cref="MapCheckFixture"/>'s six provinces.</summary>
public sealed class MapCheckTests : MapCheckFixture
{
	private static CMapFinding Only(CMapCheckReport report, EMapCheck check) => Assert.Single(report.New, one => one.Check == check);

	[Fact]
	public void TheBaseGamesMapAndAModThatChangesNothingHaveNothingToLookAt()
	{
		Assert.Empty(CMapCheckReport.Make(Game()).All);
		Assert.Empty(CMapCheckReport.Make(Modded()).All);
	}

	[Fact]
	public void ASwampPaintedAsArcticForestIsFoundWithTheEntryThatPaintsIt()
	{
		CDirectorySettings modded = Modded();
		PaintTheSwamp();
		CMapCheckReport report = CMapCheckReport.Make(modded);
		CMapFinding found = Assert.Single(report.New);
		Assert.Equal((EMapCheck.PaintedTemperature, 2), (found.Check, found.Province));
		Assert.Equal("Its paint makes it 20 degrees colder than its neighbours: it is painted arctic_forest (arctic_forest 60, marsh 40 pixels), " +
			"while its history file says marsh. The weather goes by the paint.", found.Text);
		Assert.Equal("map/terrain.txt, line 11", report.Facts.Say(found.Place));
		Assert.Equal((-18.5, 1.5, 1.5), (report.Facts.Base(2), report.Facts.BaseByHistory(2), report.Facts.NeighbourBase(2)));
	}

	[Fact]
	public void ColdTerrainThatTheHistoryFileMeansIsNoFault()
	{
		// Painted as its history says: cold, and meant so.
		CDirectorySettings modded = Modded();
		PaintTheSwamp();
		Write(ModFolder, "history/provinces/2 - Place2.txt", "owner = GER\nterrain = arctic_forest\n");
		Assert.Empty(CMapCheckReport.Make(modded).New);
	}

	[Fact]
	public void WhatTheBaseGameHasTooIsPutAsideAndWhatTheModMeansIsSilenced()
	{
		CDirectorySettings modded = Modded();
		PaintTheSwamp();
		// The base game's own fault, in the mod too: 5 in no region.
		Write(GameFolder, "map/region.txt", "south = { 1 2 3 }\nnorth = { 4 }\n");
		CMapCheckReport report = CMapCheckReport.Make(modded);
		Assert.Equal(EMapCheck.PaintedTemperature, Assert.Single(report.New).Check);
		Assert.Equal(EMapCheck.NoRegion, Assert.Single(report.Old).Check);
		// The same without a mod is the base game's to look at.
		Assert.Equal(EMapCheck.NoRegion, Assert.Single(CMapCheckReport.Make(Game()).New).Check);

		Assert.Equal("painted_temperature = 2", CMapSilence.LineFor(report.New[0]));
		Write(ModFolder, CMapSilence.RelativePath, "painted_temperature = 2   # a glacier\nno_history = 4\nsome_check = 1\n");
		report = CMapCheckReport.Make(modded);
		Assert.Empty(report.New);
		Assert.Single(report.Silenced);
		Assert.Equal(new[] { "no_history = 4" }, report.Silence.Idle(report.All));
		Assert.Contains("'some_check' is no check", Assert.Single(report.Silence.Problems));
	}

	[Fact]
	public void PointsAndPixelsOutOfPlaceAreFoundWithTheirLineOrPixel()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "map/positions.txt", "1 = {\n\tunit = { x=15.0 y=5.0 }\n\tbuilding_position = {\n\t\tair_base = { x=4.0 y=4.0 }\n\t\tcoastal_fort = { x=29.0 y=4.0 }\n\t}\n}\n" +
			"3 = {\n\ttext_position = { x=2.0 y=15.0 }\n}\n");
		// A pixel of 4 in the middle of 2, and one of a colour nobody has in 5.
		Picture(ModFolder, "map/provinces.bmp", (x, y) => (x, y) == (13, 3) ? ColourOf(4) : (x, y) == (14, 12) ? ((byte)1, (byte)2, (byte)3) : ColourOf(Province(x, y)));
		CMapCheckReport report = CMapCheckReport.Make(modded);

		CMapFinding fort = Only(report, EMapCheck.BuildingFarAway);
		Assert.Equal((1, "Its coastal_fort is drawn 20 pixels away from it."), (fort.Province, fort.Text));
		Assert.Equal("map/positions.txt, line 5", report.Facts.Say(fort.Place));
		CMapFinding units = Only(report, EMapCheck.UnitsOutside);
		Assert.Equal((1, "Its units stand in 2 Place2, not in it.", "map/positions.txt, line 2"), (units.Province, units.Text, report.Facts.Say(units.Place)));
		CMapFinding name = Only(report, EMapCheck.NameOutside);
		Assert.Equal((3, "map/positions.txt, line 9"), (name.Province, report.Facts.Say(name.Place)));
		CMapFinding stray = Only(report, EMapCheck.StrayPixels);
		// As a paint program counts, from the top left: the pictures lie with the south at the top.
		Assert.Equal((4, "1 pixel of its colour lies apart from it.", "map/provinces.bmp, pixel 13, 3"), (stray.Province, stray.Text, report.Facts.Say(stray.Place)));
		CMapFinding nobodys = Only(report, EMapCheck.MapFiles);
		Assert.Equal(("1 pixel of colour 1 2 3 matches no row of 'definition.csv' and belongs to no province.", "map/provinces.bmp, pixel 14, 12"),
			(nobodys.Text, report.Facts.Say(nobodys.Place)));
		Assert.Equal(5, report.New.Count);
	}

	[Fact]
	public void HistoryFilesMissingLeftOutForAnAccentDoubledOrOfNoTerrainAreFound()
	{
		CDirectorySettings modded = Modded();
		File.Delete(Path.Combine(GameFolder, "history", "provinces", "1 - Place1.txt"));
		File.Delete(Path.Combine(GameFolder, "history", "provinces", "3 - Place3.txt"));
		Write(ModFolder, "history/provinces/3 - Placé.txt", "owner = GER\n");
		Write(ModFolder, "history/provinces/4 - Other.txt", "owner = FRA\n");
		Write(ModFolder, "history/provinces/5 - Place5.txt", "owner = GER\nterrain = bog\n");
		CMapCheckReport report = CMapCheckReport.Make(modded);
		// The base game has no file for 1 either; nor for 3, which the mod's file was to mend.
		List<CMapFinding> none = report.All.Where(one => one.Check == EMapCheck.NoHistory).ToList();
		Assert.Equal(new[] { 1, 3 }, none.Select(one => one.Province));
		Assert.StartsWith("The game does not read its file '3 - Placé.txt'", none[1].Text);
		Assert.Equal((4, "The game reads more than one file for it: history/provinces/4 - Other.txt, history/provinces/4 - Place4.txt."),
			(Only(report, EMapCheck.SeveralHistories).Province, Only(report, EMapCheck.SeveralHistories).Text));
		Assert.Equal((5, "history/provinces/5 - Place5.txt, line 2"),
			(Only(report, EMapCheck.UnknownTerrain).Province, report.Facts.Say(Only(report, EMapCheck.UnknownTerrain).Place)));
	}

	[Fact]
	public void ASheetSaysWhatTheFilesDoAndWhere()
	{
		CDirectorySettings modded = Modded();
		PaintTheSwamp();
		CMapCheckReport report = CMapCheckReport.Make(modded);
		CProvinceSheet sheet = CProvinceSheet.Of(report, 2);
		Assert.Equal("2 Place2", sheet.Title);
		string[] Rows(string part) => sheet.Parts.Single(one => one.Title == part).Rows
			.Select(row => $"{(row.Amiss ? "!" : "")}{row.Label.Trim()}: {row.Value}{(row.Place is { } place ? $" [{report.Facts.Say(place)}]" : "")}").ToArray();
		Assert.Equal(new[]
		{
			"In the game: marsh",
			"By its history file: marsh [history/provinces/2 - Place2.txt, line 3]",
			"!By its paint: arctic_forest",
			": arctic_forest: 60 pixels, mostly colour 9 (arcticforest1) [map/terrain.txt, line 11]",
			": marsh: 40 pixels, mostly colour 8 (marsh1) [map/terrain.txt, line 10]",
		}, Rows("Terrain"));
		Assert.Equal(new[]
		{
			"Base: -18.5°",
			"from the climate: 1.5°, colour 110 where its units stand [map/climate.bmp, pixel 15, 5]",
			"from its paint: -20.0°, arctic_forest [map/terrain.txt, line 6]",
			"!Its neighbours: 1.5°",
			"Were it painted marsh: 1.5°",
		}, Rows("Temperature"));
		Assert.Equal(new[] { "Continent: land [map/continent.txt, line 2]", "Region: south [map/region.txt, line 1]", "Region: everything [map/region.txt, line 6]" },
			Rows("Belongs to"));
		Assert.Equal(new[] { "1: Place1", "3: Place3", "5: Place5" }, Rows("Neighbours"));
		Assert.Equal("Painted too cold or too warm", Assert.Single(sheet.Parts[0].Rows).Label);

		sheet = CProvinceSheet.Of(report, 1);
		Assert.Contains("3: Place3, crossing through 6 Row6 [map/adjacencies.csv, line 2]", Rows("Neighbours"));
		Assert.Contains("air_base: 4, 4 [map/positions.txt, line 3]", Rows("Places"));
		Assert.Contains("Units: 5, 5, the middle of its box: positions.txt gives none", Rows("Places"));
	}

	[Fact]
	public void EveryCheckIsNamedAsItIsWrittenInTheSilencingFile()
	{
		Assert.Equal("sea_painted_as_land", CMapChecks.Name(EMapCheck.SeaPaintedAsLand));
		Assert.All(Enum.GetValues<EMapCheck>(), check => Assert.Equal(check, CMapChecks.Named(CMapChecks.Name(check).ToUpperInvariant())));
		Assert.Null(CMapChecks.Named("painted"));
	}
}
