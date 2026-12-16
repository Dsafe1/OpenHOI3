using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;

namespace OpenHOI3.Tests.Content;

/// <summary>The map editor (<c>docs/mapeditor.md</c>), on <see cref="MapCheckFixture"/>'s six provinces, most of 2 painted as arctic forest.</summary>
public sealed class MapEditorTests : MapCheckFixture
{
	private const int Wide = 3 * Side, Swamp = 2;

	private string Backups => Path.Combine(GameFolder, "backups");

	private CMapEditor Editor()
	{
		CDirectorySettings modded = Modded();
		PaintTheSwamp();
		Assert.Null(CMapEditor.Refusal(modded, ModFolder));
		return new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
	}

	private static int At(int x, int y) => y * Wide + x;

	private byte[] Mod(string relative) => File.ReadAllBytes(Path.Combine(ModFolder, "map", relative));

	private string ModText(string relative) => Encoding.Latin1.GetString(Mod(relative));

	private CMapCheckReport ReadAgain() => CMapCheckReport.Make(Game().WithMod("Mine")!);

	[Fact]
	public void AStrokeIsOneChangeTheFindingsFollowAndIsUndone()
	{
		CMapEditor editor = Editor();
		Assert.Single(editor.Report.New);
		editor.BeginStroke(EMapPicture.Terrain);
		// 60 of its 100 are arctic forest: 11 fewer, and marsh is the most.
		Assert.NotNull(editor.Paint(Enumerable.Range(0, 6).Select(x => At(10 + x, 0)), Marsh));
		Assert.NotNull(editor.Paint(Enumerable.Range(0, 5).Select(x => At(10 + x, 1)), Marsh));
		// The province follows the brush, its findings wait for the end.
		Assert.Equal("marsh", editor.Facts.Terrain(Swamp)!.Name);
		Assert.Null(editor.CanUndo);
		CMapTouched touched = editor.EndStroke()!;
		Assert.Equal(11, touched.Pixels.Count);
		Assert.Contains(Swamp, touched.Provinces);
		Assert.Empty(editor.Report.New);
		Assert.Equal("paint 11 pixels", editor.CanUndo!.Title);

		editor.Undo();
		Assert.Single(editor.Report.New);
		Assert.Equal(("arctic_forest", Arctic), (editor.Facts.Terrain(Swamp)!.Name, editor.NumberAt(EMapPicture.Terrain, 10, 0)));
		Assert.False(editor.IsUnsaved);
		editor.Redo();
		Assert.Empty(editor.Report.New);
		Assert.True(editor.IsUnsaved);
		Assert.Null(editor.CanRedo);
	}

	[Fact]
	public void NoBrushMakesLandOfWaterOrPaintsWhatTerrainTxtHasNot()
	{
		CMapEditor editor = Editor();
		editor.BeginStroke(EMapPicture.Terrain);
		Assert.Null(editor.Paint(new[] { At(25, 15) }, Marsh));       // 6 is sea
		Assert.Null(editor.Paint(new[] { At(5, 5) }, Water));
		Assert.Null(editor.Paint(new[] { At(5, 5) }, 100));
		Assert.Null(editor.Paint(new[] { -1, 2 * Side * Wide }, Marsh));
		Assert.Null(editor.EndStroke());
		Assert.False(editor.IsUnsaved);
	}

	[Fact]
	public void SavingChangesThePaintedPixelsAndNothingElseAndKeepsTheFileAsItWas()
	{
		CMapEditor editor = Editor();
		byte[] before = Mod("terrain.bmp");
		editor.BeginStroke(EMapPicture.Terrain);
		editor.Paint(new[] { At(10, 0), At(11, 3) }, Marsh);
		CSaveResult saved = editor.Save(Backups);
		Assert.Null(saved.Problem);
		Assert.Equal(Path.Combine(ModFolder, "map", "terrain.bmp"), Assert.Single(saved.Files));
		byte[] after = Mod("terrain.bmp");
		int[] changed = Enumerable.Range(0, before.Length).Where(i => before[i] != after[i]).ToArray();
		Assert.Equal(2, changed.Length);
		Assert.All(changed, i => Assert.Equal((Arctic, Marsh), (before[i], after[i])));
		Assert.Equal(before, File.ReadAllBytes(Assert.Single(Directory.GetFiles(Backups, "terrain.bmp", SearchOption.AllDirectories))));
		Assert.False(editor.IsUnsaved);
		// Read anew, it is what was painted.
		Assert.Equal(Marsh, new CMapEditor(ReadAgain(), ModFolder).NumberAt(EMapPicture.Terrain, 11, 3));
		// Undone past the save there is something to save again.
		editor.Undo();
		Assert.True(editor.IsUnsaved);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal(before, Mod("terrain.bmp"));
	}

	[Fact]
	public void AFileChangedByAnotherProgramIsNotWrittenOver()
	{
		CMapEditor editor = Editor();
		editor.BeginStroke(EMapPicture.Terrain);
		editor.Paint(new[] { At(10, 0) }, Marsh);
		editor.MovePoint(1, EMapPoint.Units, 0, 3, 4);
		byte[] others = Mod("terrain.bmp");
		others[^1] ^= 1;
		File.WriteAllBytes(Path.Combine(ModFolder, "map", "terrain.bmp"), others);
		CSaveResult saved = editor.Save(Backups);
		Assert.Contains("changed by another program", saved.Problem);
		Assert.Empty(saved.Files);
		Assert.Equal(others, Mod("terrain.bmp"));
		Assert.False(File.Exists(Path.Combine(ModFolder, "map", "positions.txt")));
		Assert.True(editor.IsUnsaved);
	}

	[Fact]
	public void AMapFileTheModHasNotIsWrittenIntoItAndTheGamesOwnIsLeft()
	{
		CMapEditor editor = Editor();
		string game = Path.Combine(GameFolder, "map", "positions.txt");
		byte[] before = File.ReadAllBytes(game);
		Assert.Equal((4.0, 4.0), editor.Point(1, EMapPoint.Building).At);
		editor.MovePoint(1, EMapPoint.Building, 0, 6.5, 2.25);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal(before, File.ReadAllBytes(game));
		Assert.Equal(Encoding.Latin1.GetString(before).Replace("x=4.0 y=4.0", "x=6.500000 y=2.250000"), ModText("positions.txt"));
	}

	[Fact]
	public void APointIsMovedWhereItStandsPutInWhereItIsNotAndTakenOutByUndoing()
	{
		const string Text = "#Place1\r\n1 = \r\n{\r\nbuilding_position = \r\n\t{\r\nair_base=\r\n\t\t{\r\n\t\t\tx=4.062500\r\n\t\t\ty=4.125000\r\n\t\t}\r\n\r\n\t}\r\n" +
			"building_nudge = \r\n\t{\r\nair_base=\r\n\t\t{\r\n\t\t\tx=1.0\r\n\t\t\ty=1.0\r\n\t\t}\r\n\t}\r\n}\r\n2 = { unit = { x=14.5 y=5.5 } }\r\n";
		CDirectorySettings modded = Modded();
		Write(ModFolder, "map/positions.txt", Text);
		var editor = new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
		editor.MovePoint(1, EMapPoint.Building, 0, 5, 6);
		editor.MovePoint(1, EMapPoint.Units, 0, 3, 4);
		editor.MovePoint(2, EMapPoint.Units, 0, 12, 7);
		editor.MovePoint(4, EMapPoint.Name, 0, 2, 15);
		Assert.Null(editor.Save(Backups).Problem);
		Assert.Equal(Text.Replace("x=4.062500", "x=5.000000").Replace("y=4.125000", "y=6.000000").Replace("x=14.5 y=5.5", "x=12.000000 y=7.000000")
			.Replace("1 = \r\n{\r\n", "1 = \r\n{\r\nunit = \r\n\t{\r\n\t\tx=3.000000\r\n\t\ty=4.000000\r\n\t}\r\n") +
			"4 = \r\n{\r\ntext_position = \r\n\t{\r\n\t\tx=2.000000\r\n\t\ty=15.000000\r\n\t}\r\n}\r\n", ModText("positions.txt"));
		CMapFacts read = ReadAgain().Facts;
		Assert.Equal((3, 4, 5f, 2), (read.Unit(1).X, read.Unit(1).Y, read.Buildings(1)[0].X, read.Text(4).X));

		// Undone to the first and saved: the fraction is back, and what was put in is out again.
		while (editor.Undo() is not null)
		{
		}
		Assert.Null(editor.Save(Backups).Problem);
		string undone = ModText("positions.txt");
		Assert.DoesNotContain("unit = \r\n", undone);
		Assert.Contains("x=4.062500\r\n\t\t\ty=4.125000", undone);
		Assert.Equal((editor.Facts.Map.Positions[1], 14), (ReadAgain().Facts.Unit(1), ReadAgain().Facts.Unit(2).X));
	}

	[Fact]
	public void AMovedNameTakesItsTerrainAndAMovedUnitItsClimateAlong()
	{
		CMapEditor editor = Editor();
		// The square about the name reaches ten pixels: from here only the marsh of its east.
		editor.MovePoint(Swamp, EMapPoint.Name, 0, 29, 5);
		Assert.Equal("marsh", editor.Facts.Terrain(Swamp)!.Name);
		editor.Undo();
		Assert.Equal("arctic_forest", editor.Facts.Terrain(Swamp)!.Name);

		editor.BeginStroke(EMapPicture.Climate);
		editor.Paint(new[] { At(1, 1) }, 170);
		editor.EndStroke();
		Assert.Equal(110, editor.Facts.Climate(1));
		editor.MovePoint(1, EMapPoint.Units, 0, 1, 1);
		Assert.Equal((170, 10.5), (editor.Facts.Climate(1), editor.Facts.Base(1)));
	}

	[Fact]
	public void ASavedClimateChangesTerrainTxtTooForTheOriginalToReadIt()
	{
		CMapEditor editor = Editor();
		editor.BeginStroke(EMapPicture.Climate);
		editor.Paint(new[] { At(1, 1) }, 170);
		Assert.Equal(new[] { "climate.bmp", "terrain.txt" }, editor.Save(Backups).Files.Select(Path.GetFileName));
		string first = ModText("terrain.txt");
		Assert.StartsWith(File.ReadAllText(Path.Combine(GameFolder, "map", "terrain.txt")), first);
		Assert.Matches("# climate.bmp as of [0-9a-f]{8}: [^\n]*\n$", first);
		editor.BeginStroke(EMapPicture.Climate);
		editor.Paint(new[] { At(1, 2) }, 170);
		editor.Save(Backups);
		// One line of it, the last one's.
		Assert.NotEqual(first, ModText("terrain.txt"));
		Assert.Equal(first.Length, ModText("terrain.txt").Length);
		Assert.Empty(ReadAgain().Facts.Problems);
	}

	/// <summary>terrain.txt with a spare colour, a cold hill and a warm terrain no colour paints.</summary>
	private CMapEditor WarmHills()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "map/terrain.txt", "terrain = 256\ncategories = {\n\tocean = { is_water = yes }\n\tplains = { movement_cost = 1.0 }\n\thills = { temperature = -15 }\n" +
			"\thills_jungle = { temperature = 2 }\n}\nocean1 = { type = ocean color = { 254 } }\nplains1 = { type = plains color = { 7 } priority = 7 }\n" +
			"hills1 = { type = hills color = { 8 } priority = 8 }\nhills2 = { type = hills color = { 9 } priority = 9 }\n" +
			"spare1 = {\n\ttype = plains\n\tcolor = {\n\t\t36\n\t}\n\tpriority = 36\n}\n");
		Indexed(ModFolder, "map/terrain.bmp", (x, y) => Province(x, y) switch { 6 => Water, 2 => x < 13 ? Plains : y < 6 ? Arctic : Marsh, _ => Plains });
		Write(ModFolder, "history/provinces/2 - Place2.txt", "owner = GER\nterrain = hills_jungle\n");
		return new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
	}

	[Fact]
	public void MendPaintsTheFewestPixelsAndGrowsOnePatch()
	{
		CMapEditor editor = WarmHills();
		CMendKind kind = Assert.Single(CMender.Kinds(editor.Report));
		// Drawn best as what is painted most of it there: hills2 in 42 pixels, hills1 in 28.
		Assert.Equal(("hills_jungle", false, (byte?)36, Arctic), (kind.Wanted.Name, kind.HasColour, kind.Spare, kind.Look));
		CMendPlan plan = CMender.Plan(editor.Report, kind);
		// 30 of plains to 70 of hills: plains are declared first, so 50 to 50 is enough.
		CMendedProvince one = Assert.Single(plan.Provinces);
		Assert.Equal((Swamp, "plains", 20, -15.0, 0.0), (one.Province, one.Terrain!.Name, one.Pixels, one.Off, one.OffThen));
		Assert.Equal(20, plan.Pixels.Count);
		Assert.All(plan.Pixels, pixel => Assert.Equal((Plains, true), (pixel.Now, pixel.Was is Arctic or Marsh)));
		// Beside what was there: no pixel of it stands alone.
		HashSet<int> plains = plan.Pixels.Select(pixel => pixel.At).Concat(Enumerable.Range(0, 10).SelectMany(y => Enumerable.Range(10, 3).Select(x => At(x, y)))).ToHashSet();
		Assert.All(plan.Pixels, pixel => Assert.Contains(new[] { -1, 1, -Wide, Wide }, step => plains.Contains(pixel.At + step)));
		// Nothing is painted by asking, and a province left out gives none.
		Assert.False(editor.IsUnsaved);
		Assert.Empty(CMender.Plan(editor.Report, kind, new HashSet<int> { Swamp }).Pixels);

		editor.Do(new CPaintChange("mend", EMapPicture.Terrain, plan.Pixels));
		Assert.Empty(editor.Report.New);
		Assert.Empty(CMender.Kinds(editor.Report));
	}

	[Fact]
	public void ASpareColourGivenToATerrainIsWrittenAndMendsWithTheLookKept()
	{
		CMapEditor editor = WarmHills();
		CMendKind kind = Assert.Single(CMender.Kinds(editor.Report));
		int warm = Array.FindIndex(editor.Facts.Definition.Categories, category => category.Name == "hills_jungle");
		Assert.Null(editor.MayRecolour(36));
		editor.Recolour(kind.Spare!.Value, warm, editor.Facts.Definition.PriorityOfIndex![kind.Look]);
		kind = Assert.Single(CMender.Kinds(editor.Report));
		Assert.True(kind.HasColour);
		CMendPlan plan = CMender.Plan(editor.Report, kind);
		Assert.All(plan.Pixels, pixel => Assert.Equal(36, pixel.Now));
		Assert.Equal("hills_jungle", plan.Provinces[0].Terrain!.Name);
		editor.Do(new CPaintChange("mend", EMapPicture.Terrain, plan.Pixels));
		Assert.Empty(editor.Report.New);

		Assert.Equal(new[] { "terrain.bmp", "terrain.txt" }, editor.Save(Backups).Files.Select(Path.GetFileName));
		Assert.Contains("spare1 = {\n\ttype = hills_jungle # was plains\n\tcolor = {\n\t\t36\n\t}\n\tpriority = 9\n}\n", ModText("terrain.txt"));
		CMapCheckReport read = ReadAgain();
		Assert.Empty(read.New);
		Assert.Equal(("hills_jungle", 9), (read.Facts.Terrain(Swamp)!.Name, read.Facts.Definition.PriorityOfIndex![36]));
	}

	[Fact]
	public void TheOverviewHasEveryNumberWithItsTerrainLookAndPixels()
	{
		CMapEditor editor = WarmHills();
		List<CMapColour> colours = CMapColours.Of(editor.Report);
		Assert.Equal(256, colours.Count);
		Assert.Equal(("hills2", "hills", 9, 42), (colours[9].Entry, colours[9].Terrain!.Name, colours[9].Priority, colours[9].Pixels));
		Assert.Equal(new[] { 36 }, colours.Where(colour => colour.IsSpare).Select(colour => (int)colour.Index));
		Assert.Equal(("", (object?)null), (colours[200].Entry, colours[200].Terrain));
	}

	[Fact]
	public void TheGameAndAFolderWithoutAMapAreRefused()
	{
		CDirectorySettings modded = Modded();
		Assert.NotNull(CMapEditor.Refusal(Game(), ModFolder));
		Assert.Contains("base game", CMapEditor.Refusal(modded, GameFolder));
		Assert.Contains("base game", CMapEditor.Refusal(modded, Path.Combine(GameFolder, "tfh")));
		Assert.Contains("no 'map' folder", CMapEditor.Refusal(modded, ModFolder));
		Assert.Contains("no folder", CMapEditor.Refusal(modded, Path.Combine(ModFolder, "nowhere")));
	}

	[Fact]
	public void TheGroundOfATileIsMadeAnewWithThePaint()
	{
		CMapEditor editor = WarmHills();
		var ground = new CGroundPictures(editor.Facts);
		editor.BeginStroke(EMapPicture.Terrain);
		CMapTouched touched = editor.Paint(new[] { At(5, 5) }, Arctic)!;
		int tile = Assert.Single(ground.Touched(touched));
		using var file = new MemoryStream();
		ground.Build(tile).Write(file);
		// The picture begins two west and south of the land; a pixel's own number is the first of its four.
		int width = BitConverter.ToInt32(file.GetBuffer(), 16);
		byte Own(int x, int y) => file.GetBuffer()[128 + ((y + 2) * width + x + 2) * 4];
		Assert.Equal((9, 7, 9), (Own(5, 5), Own(4, 5), Own(14, 2)));
	}

	[Fact]
	public void TheFolderOfEachModIsRemembered()
	{
		Assert.Null(CMapEditorFolders.Of(Backups, "Mine"));
		CMapEditorFolders.Remember(Backups, "Mine", @"C:\Work\My map");
		CMapEditorFolders.Remember(Backups, "Other one", "D:/x");
		CMapEditorFolders.Remember(Backups, "Mine", @"C:\Work\B");
		Assert.Equal(("C:/Work/B", "D:/x"), (CMapEditorFolders.Of(Backups, "Mine"), CMapEditorFolders.Of(Backups, "Other one")));
	}

	[Fact]
	public void APointIsBroughtIntoItsProvinceAndAPortToItsWater()
	{
		CDirectorySettings modded = Modded();
		Write(ModFolder, "map/positions.txt", "5 = {\n\tbuilding_position = {\n\t\tnaval_base = { x=1.0 y=1.0 }\n\t\tair_base = { x=1.0 y=1.0 }\n\t}\n}\n");
		var editor = new CMapEditor(CMapCheckReport.Make(modded), ModFolder);
		// 5 lies from 10 to 19 and 6, the sea, east of it.
		(double x, double y) = editor.PlaceFor(5, EMapPoint.Building, 0);
		Assert.Equal((20.0, 6), (x, editor.Facts.Map.ProvinceAt((int)x, (int)y)));
		(x, y) = editor.PlaceFor(5, EMapPoint.Building, 1);
		Assert.Equal(5, editor.Facts.Map.ProvinceAt((int)x, (int)y));
	}

	[Fact]
	public void TheBrushIsRoundAndADragSkipsNothing()
	{
		Assert.Equal(new[] { (3, 4) }, CBrush.Pixels(3.7, 4.2, 1));
		Assert.Equal(new[] { (3, 4), (4, 4), (3, 5), (4, 5) }, CBrush.Pixels(4.1, 4.9, 2));
		Assert.Equal(9 - 0, CBrush.Pixels(5, 5, 3).Count());
		List<(int X, int Y)> seven = CBrush.Pixels(10.5, 10.5, 7).ToList();
		Assert.DoesNotContain((7, 7), seven);
		Assert.Contains((7, 10), seven);
		var reached = new HashSet<(int, int)>();
		foreach ((double x, double y) in CBrush.Between((0.5, 0.5), (9.5, 4.5)))
		{
			reached.UnionWith(CBrush.Pixels(x, y, 1));
		}
		Assert.Equal(Enumerable.Range(1, 9), reached.Where(one => one.Item1 > 0).Select(one => one.Item1).Distinct().OrderBy(x => x));
	}
}
