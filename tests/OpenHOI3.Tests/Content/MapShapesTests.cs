using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;

namespace OpenHOI3.Tests.Content;

/// <summary>Provinces' shapes edited (<c>docs/mapshapes.md</c>), on <see cref="MapCheckFixture"/>'s six provinces, 6 of them sea.</summary>
public sealed class MapShapesTests : MapCheckFixture
{
	private const int Wide = 3 * Side;

	private string Backups => Path.Combine(GameFolder, "backups");

	private CMapEditor Editor() => new(CMapCheckReport.Make(Modded()), ModFolder);

	private static int At(int x, int y) => y * Wide + x;

	private static IEnumerable<int> Box(int x, int y, int wide, int high) => Enumerable.Range(y, high).SelectMany(row => Enumerable.Range(x, wide).Select(column => At(column, row)));

	private string ModText(string relative) => Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(ModFolder, relative)));

	private string GameText(string relative) => Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(GameFolder, relative)));

	private CMapCheckReport ReadAgain() => CMapCheckReport.Make(Game().WithMod("Mine")!);

	[Fact]
	public void ABorderMovedChangesWhoseThePixelsAreAndNothingElse()
	{
		CMapEditor editor = Editor();
		Assert.Equal((4, 15), (editor.Facts.Shape(1).CentreX - 1, editor.Facts.Shape(4).CentreY));
		editor.BeginShaping(1, coast: false);
		CMapTouched touched = editor.Shape(Box(10, 0, 3, 10))!;
		Assert.True(touched.Shapes);
		editor.EndStroke();
		Assert.Equal((1, 130, 70), (editor.Facts.ProvinceAt(12, 5), editor.Facts.Shape(1).PixelCount, editor.Facts.Shape(2).PixelCount));
		// The points positions.txt does not give stand in the middle of the new boxes.
		Assert.Equal((6, 16), (editor.Facts.Unit(1).X, editor.Facts.Unit(2).X));
		Assert.Equal("give 30 pixels to 1", editor.CanUndo!.Title);

		CSaveResult saved = editor.Save(Backups);
		Assert.Equal((null, false), (saved.Problem, saved.Reads));
		Assert.Equal("provinces.bmp", Path.GetFileName(Assert.Single(saved.Files)));
		CMapFacts read = ReadAgain().Facts;
		Assert.True(read.Raster.SequenceEqual(editor.Facts.Raster));
		Assert.Equal(read.Map.Positions[2], editor.Facts.Unit(2));
		Assert.Equal(Enumerable.Range(1, 6).Select(read.Neighbours), Enumerable.Range(1, 6).Select(editor.Facts.Neighbours));

		Assert.Equal(new[] { 1, 2 }, editor.Reshaped.Order());
		editor.Undo();
		Assert.Empty(editor.Reshaped);
		Assert.Equal((2, 100, 15), (editor.Facts.ProvinceAt(12, 5), editor.Facts.Shape(2).PixelCount, editor.Facts.Unit(2).X));
		editor.Save(Backups);
		Assert.Equal(File.ReadAllBytes(Path.Combine(GameFolder, "map", "provinces.bmp")), File.ReadAllBytes(Path.Combine(ModFolder, "map", "provinces.bmp")));
	}

	[Fact]
	public void NeighboursFollowABorderAndAWayAcrossStays()
	{
		CMapEditor editor = Editor();
		Assert.Equal(new[] { 2, 3, 4 }, editor.Facts.Neighbours(1));      // 3 by the strait of adjacencies.csv and by the map's edge
		editor.BeginShaping(1, coast: false);
		editor.Shape(Box(10, 9, 10, 1));
		editor.EndStroke();
		Assert.Equal(new[] { 2, 3, 4, 5 }, editor.Facts.Neighbours(1));
		Assert.DoesNotContain(2, editor.Facts.Neighbours(5));
		editor.Undo();
		Assert.Equal(new[] { 2, 3, 4 }, editor.Facts.Neighbours(1));
		Assert.Contains(2, editor.Facts.Neighbours(5));
	}

	[Fact]
	public void LandIsGivenToLandAloneAndNoProvinceLosesItsLastPixel()
	{
		CMapEditor editor = Editor();
		editor.BeginShaping(5, coast: false);
		Assert.Null(editor.Shape(Box(20, 10, 10, 10)));                // 6 is sea
		Assert.NotNull(editor.Shape(Box(10, 0, 10, 10)));
		editor.EndStroke();
		Assert.Equal((1, 199), (editor.Facts.Shape(2).PixelCount, editor.Facts.Shape(5).PixelCount));
		// What is left of it is one piece, and what was cut off another would be told.
		editor.BeginShaping(1, coast: false);
		editor.Shape(new[] { At(15, 15) });
		editor.EndStroke();
		Assert.Equal(2, editor.Facts.Pieces(1).Count);
		Assert.Contains(editor.Report.New, one => one.Check == EMapCheck.StrayPixels && one.Province == 1);
	}

	[Fact]
	public void TheCoastIsMovedInBothPictures()
	{
		CMapEditor editor = Editor();
		editor.BeginShaping(5, coast: true);
		editor.Shape(Box(20, 12, 2, 3));
		editor.EndStroke();
		Assert.Equal((5, Plains), (editor.Facts.ProvinceAt(21, 13), editor.NumberAt(EMapPicture.Terrain, 21, 13)));
		editor.BeginShaping(6, coast: true);
		editor.Shape(Box(23, 9, 3, 1));
		editor.EndStroke();
		Assert.Equal((6, Water), (editor.Facts.ProvinceAt(24, 9), editor.NumberAt(EMapPicture.Terrain, 24, 9)));
		Assert.Equal(new[] { "provinces.bmp", "terrain.bmp" }, editor.Save(Backups).Files.Select(Path.GetFileName).Order());
		CMapFacts read = ReadAgain().Facts;
		Assert.Equal((5, 6, 106, 97), (read.ProvinceAt(21, 13), read.ProvinceAt(24, 9), read.Shape(5).PixelCount, read.Shape(3).PixelCount));
		editor.Undo();
		editor.Undo();
		Assert.Equal((6, Water, Plains), (editor.Facts.ProvinceAt(21, 13), editor.NumberAt(EMapPicture.Terrain, 21, 13), editor.NumberAt(EMapPicture.Terrain, 24, 9)));
	}

	/// <summary>What a mod has of the provinces: their names, and 1's history with more in it than a new one gets.</summary>
	private CMapEditor Named()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "localisation/names.csv", "PROV1;One;;;x\r\nPROV2;Two;;;x");
		Write(ModFolder, "history/provinces/1 - Place1.txt", "owner = GER\ncontroller = GER\nadd_core = GER\nterrain = marsh\ninfra = 4\nindustry = 7\npoints = 10\nmanpower = 1.5\n" +
			"1938.1.1 = { owner = FRA controller = FRA air_base = 3 }\n1939.1.1 = { industry = 9 }\n");
		Write(ModFolder, "map/positions.txt", "#Place1\n1 = {\n\tunit = { x=2.0 y=2.0 }\n\ttext_position = { x=3.0 y=3.0 }\n\tbuilding_position = {\n\t\tair_base = { x=8.0 y=8.0 }\n\t\tfortress = { x=2.0 y=8.0 }\n\t\tcoastal_fort = { x=1.0 y=1.0 }\n\t}\n}\n" +
			"#Place2\n2 = {\n\tunit = { x=15.0 y=5.0 }\n}\n");
		return new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
	}

	[Fact]
	public void ASplitWritesEveryFileANewProvinceNeeds()
	{
		CMapEditor editor = Named();
		Assert.Contains("whole", editor.MaySplit(1, Box(0, 0, 10, 10).ToList(), "New"));
		Assert.Contains("name", editor.MaySplit(1, Box(6, 0, 4, 10).ToList(), " "));
		Assert.Contains("letter", editor.MaySplit(1, Box(6, 0, 4, 10).ToList(), "a;b"));
		editor.Split(1, Box(6, 0, 4, 10).ToList(), "Sönderborg");
		Assert.Equal((8, 7, "Sönderborg", 40, 60), (editor.Facts.Count, editor.Facts.ProvinceAt(7, 5), editor.Facts.Defined(7).Name, editor.Facts.Shape(7).PixelCount, editor.Facts.Shape(1).PixelCount));
		Assert.Equal(new[] { 1, 2, 4 }, editor.Facts.Neighbours(7));
		Assert.Equal("marsh", editor.Facts.HistoryTerrain(7)!.Name);
		// The old one's air base lay in the new part and is back in its own; the new one has a place for each building but the one by the sea.
		Assert.Equal(1, editor.Facts.ProvinceAt((int)editor.Facts.Buildings(1)[0].X, (int)editor.Facts.Buildings(1)[0].Y));
		Assert.Equal(new[] { "air_base", "fortress" }, editor.Facts.Buildings(7).Select(one => one.Building));
		Assert.All(editor.Facts.Buildings(7), one => Assert.Equal(7, editor.Facts.ProvinceAt((int)one.X, (int)one.Y)));

		CSaveResult saved = editor.Save(Backups);
		Assert.Equal((null, true), (saved.Problem, saved.Reads));
		Assert.Equal(GameText("map/definition.csv") + "7;10;0;1;Sönderborg;x\n", ModText("map/definition.csv"));
		Assert.Equal(GameText("map/default.map").Replace("max_provinces = 7", "max_provinces = 8"), ModText("map/default.map"));
		Assert.Equal(GameText("map/continent.txt").Replace("1 2 3", "1 7 2 3"), ModText("map/continent.txt"));
		Assert.Equal("south = { 1 7 2 3 }\nnorth = {\n\t4\n\t5\n}\neverything = { 1 7 2 3 4 5 }\n", ModText("map/region.txt"));
		Assert.Equal("PROV1;One;;;x\r\nPROV2;Two;;;x\r\nPROV7;Sönderborg;;;x", ModText("localisation/names.csv"));
		Assert.Equal("owner = GER\ncontroller = GER\nadd_core = GER\nterrain = marsh\ninfra = 4\n1938.1.1 = {\n\towner = FRA\n\tcontroller = FRA\n}\n", ModText("history/provinces/7 - Sonderborg.txt"));
		CMapCheckReport read = ReadAgain();
		Assert.Empty(read.Facts.Problems);
		Assert.Equal((8, 7, "land"), (read.Facts.Count, read.Facts.ProvinceAt(7, 5), read.Facts.Map.Continents[7]));
		Assert.Equal(editor.Facts.Buildings(7), read.Facts.Buildings(7));
		Assert.Equal((editor.Facts.Text(7), editor.Facts.Buildings(1)[0]), (read.Facts.Text(7), read.Facts.Buildings(1)[0]));
	}

	[Fact]
	public void ASplitIsUndoneAsOneAndLeavesNothingToSave()
	{
		CMapEditor editor = Named();
		(CMapPosition unit, CBuildingPosition air) = (editor.Facts.Unit(1), editor.Facts.Buildings(1)[0]);
		editor.Split(1, Box(6, 0, 4, 10).ToList(), "New");
		editor.Split(7, Box(8, 0, 2, 10).ToList(), "Newer");
		Assert.Equal((9, 8), (editor.Facts.Count, editor.Facts.ProvinceAt(9, 0)));
		editor.Undo();
		editor.Undo();
		Assert.Equal((7, 100, unit, air), (editor.Facts.Count, editor.Facts.Shape(1).PixelCount, editor.Facts.Unit(1), editor.Facts.Buildings(1)[0]));
		Assert.False(editor.IsUnsaved);
		Assert.False(editor.ChangesProvinces);
		Assert.Empty(editor.Save(Backups).Files);
		editor.Redo();
		Assert.Equal(("New", 7), (editor.Facts.Name(7), editor.Facts.ProvinceAt(7, 0)));
	}

	[Fact]
	public void ASplitOfTheSeaIsSeaAndOneOffASplitTakesItsPlace()
	{
		CMapEditor editor = Editor();
		editor.Split(6, Box(25, 10, 5, 10).ToList(), "Bay");
		editor.Split(5, Box(10, 10, 5, 10).ToList(), "West");
		editor.Split(8, Box(10, 10, 5, 3).ToList(), "Southwest");
		Assert.True(editor.Facts.IsSea(7));
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Contains("sea_starts = { 6 7 }", ModText("map/default.map"));
		Assert.Contains("north = {\n\t4\n\t5 8 9\n}", ModText("map/region.txt"));
		CMapFacts read = ReadAgain().Facts;
		Assert.Equal((10, true, false), (read.Count, read.IsSea(7), read.IsSea(9)));
		Assert.Equal("Southwest", read.Defined(9).Name);
	}

	[Fact]
	public void AMergeTakesAProvinceOutOfEveryFileAndTheNextSplitTakesItsNumber()
	{
		CMapEditor editor = Named();
		Assert.Contains("sea", editor.MayMerge(6, 5));
		Assert.Contains("touch", editor.MayMerge(1, 5));
		Assert.Null(editor.MayMerge(2, 1));
		editor.Merge(2, 1);
		Assert.Equal((200, false), (editor.Facts.Shape(1).PixelCount, editor.Facts.OnMap(2)));
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal("south = { 1 3 }\nnorth = {\n\t4\n\t5\n}\neverything = { 1 3 4 5 }\n", ModText("map/region.txt"));
		Assert.DoesNotContain("Place2", ModText("map/positions.txt"));
		Assert.Contains("#Place1\n1 = {", ModText("map/positions.txt"));
		// Its row stays, without a pixel.
		Assert.False(File.Exists(Path.Combine(ModFolder, "map", "definition.csv")));
		CMapCheckReport read = ReadAgain();
		Assert.False(read.Facts.OnMap(2));

		// The game's own history file is not the mod's to take away: the number is free once there is none.
		File.Delete(Path.Combine(GameFolder, "history", "provinces", "2 - Place2.txt"));
		editor = new CMapEditor(ReadAgain(), ModFolder);
		editor.Split(1, Box(12, 0, 8, 10).ToList(), "Again");
		Assert.Equal((2, 7), (editor.Facts.ProvinceAt(15, 5), editor.Facts.Count));
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Contains("2;20;0;0;Again;x", ModText("map/definition.csv"));
		Assert.Equal("PROV1;One;;;x\r\nPROV2;Again;;;x", ModText("localisation/names.csv"));
		Assert.Equal("Again", ReadAgain().Facts.Defined(2).Name);
	}

	[Fact]
	public void TheLastProvinceMergedLeavesNoNumberBehind()
	{
		CMapEditor editor = Named();
		editor.Split(1, Box(6, 0, 4, 10).ToList(), "New");
		Assert.Null(editor.Save(Backups).Problem);
		editor = new CMapEditor(ReadAgain(), ModFolder);
		Assert.Equal(new[] { 1, 2, 4 }, editor.Takers(7));          // ten sides to 1 and to 2, four to 4
		editor.Merge(7, 1);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal(GameText("map/definition.csv"), ModText("map/definition.csv"));
		Assert.Equal(GameText("map/default.map"), ModText("map/default.map"));
		Assert.Equal(GameText("map/region.txt"), ModText("map/region.txt"));
		Assert.Equal("PROV1;One;;;x\r\nPROV2;Two;;;x", ModText("localisation/names.csv"));
		Assert.False(File.Exists(Path.Combine(ModFolder, "history", "provinces", "7 - New.txt")));
		Assert.Equal((7, true), (ReadAgain().Facts.Count, ReadAgain().Facts.Raster.SequenceEqual(CMapFacts.Read(Game()).Raster)));
	}

	[Fact]
	public void AListLeftEmptyByAMergeKeepsTheOneThatTookIt()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "map/region.txt", "both = { 1 2 }\nalone = {\n\t2\n}\n");
		var editor = new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
		editor.Merge(2, 1);
		editor.Undo();
		Assert.Equal((100, "Place2", "plains"), (editor.Facts.Shape(2).PixelCount, editor.Facts.Name(2), editor.Facts.HistoryTerrain(2)!.Name));
		editor.Redo();
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal("both = { 1 }\nalone = {\n\t1\n}\n", ModText("map/region.txt"));
	}

	[Fact]
	public void AProvinceIsFoundWhereItIsNamedAndNotWhereItsNumberMeansAnother()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "events/a.txt", "country_event = {\n\tid = 1\n\ttrigger = { controls = 1 owns = 12 }   # controls = 1\n\toption = {\n\t\t1 = { secede_province = FRA }\n\t\tmoney = 1\n\t\tinfantry_brigade = 1\n\t}\n}\n");
		Write(ModFolder, "units/infantry_brigade.txt", "x = 1\n");
		Write(ModFolder, "common/countries/Germany.txt", "ministers = {\n\t1 = { name = \"A\" }\n}\n");
		Write(ModFolder, "history/units/g.txt", "division = {\n\tlocation = 1\n\tleader = 1\n}\n");
		Write(ModFolder, "script/s.lua", "local p = CCurrentGameState.GetProvince( 1 ) -- GetProvince(1)\nlocal n = 1\n");
		Write(ModFolder, "history/units/d.txt", "1936.1.1 = { leader = 1 }\n");
		List<CProvinceMention> found = CProvinceMentions.Find(modded, new HashSet<int> { 1 })[1];
		Assert.Equal(new[] { "a.txt:3 controls = 1", "a.txt:5 1 =", "a.txt:7 infantry_brigade = 1", "adjacencies.csv:2 1;3;sea;6;a strait", "g.txt:2 location = 1", "s.lua:1 GetProvince( 1 )" },
			found.Select(one => $"{Path.GetFileName(one.Place.Path)}:{one.Place.Line} {one.Text}").Order(StringComparer.Ordinal));
	}

	[Fact]
	public void AHistoryFileThatIsThereIsNotWrittenOver()
	{
		CMapEditor editor = Named();
		editor.Split(1, Box(6, 0, 4, 10).ToList(), "New");
		Write(ModFolder, "history/provinces/7 - New.txt", "owner = ITA\n");
		CSaveResult saved = editor.Save(Backups);
		Assert.Contains("there already", saved.Problem);
		Assert.Empty(saved.Files);
		Assert.False(File.Exists(Path.Combine(ModFolder, "map", "provinces.bmp")));
	}
}
