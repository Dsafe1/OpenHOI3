using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Content;

/// <summary>Rivers and ways edited (<c>docs/maprivers.md</c>), on <see cref="MapCheckFixture"/>'s six provinces, 6 of them sea.</summary>
public sealed class MapRiversTests : MapCheckFixture
{
	private const int Wide = 3 * Side;

	private string Backups => Path.Combine(GameFolder, "backups");

	private CMapEditor Editor() => new(CMapCheckReport.Make(Modded()), ModFolder);

	private static int At(int x, int y) => y * Wide + x;

	private static (int X, int Y) Xy(int place) => (place % Wide, place / Wide);

	private string ModText(string relative) => Encoding.Latin1.GetString(File.ReadAllBytes(Path.Combine(ModFolder, relative)));

	private CMapCheckReport ReadAgain() => CMapCheckReport.Make(Game().WithMod("Mine")!);

	/// <summary>A river drawn through some points, the last of which it ends at.</summary>
	private static CMapTouched Draw(CMapEditor editor, bool alongBorders, int from, int to, params (int X, int Y)[] points)
	{
		(CRiverDraft? draft, string? problem) = CRiverDraft.Begin(editor.Facts, At(points[0].X, points[0].Y));
		Assert.Null(problem);
		foreach ((int x, int y) in points.Skip(1))
		{
			CRiverLeg leg = draft!.Reach(At(x, y), alongBorders);
			Assert.Null(leg.Problem);
			draft.Add(leg);
		}
		(CMapTouched? touched, problem) = editor.Draw(draft!, from, to);
		Assert.Null(problem);
		return touched!;
	}

	private static List<CRiverPiece> Traced(CMapFacts facts)
	{
		byte[] raster = facts.RiverBitmap!.NorthRaster();
		return CRiverTracer.Trace(raster, Wide, 2 * Side, CMapBin.BitmapSources(raster, Wide, 2 * Side), (x, y) => facts.IsWaterAt(At(x, y)));
	}

	[Fact]
	public void ARiverIsDrawnAlongABorderWithoutSlantsAndMakesItACrossing()
	{
		CMapEditor editor = Editor();
		Assert.Equal((EProvinceEdgeKind.Plain, ERiverBorder.None), (editor.Facts.Way(1, 2).Kind, editor.Facts.Rivers.Border(2, 1)!.Kind));
		CMapTouched touched = Draw(editor, true, 1, 10, (9, 1), (9, 8));
		Assert.Equal(EMapPicture.Rivers, touched.Picture);
		Assert.Equal(new CCrossingChange(1, 2, ERiverBorder.None, ERiverBorder.River), Assert.Single(touched.Crossings));
		CRiverCourse river = Assert.Single(editor.Facts.Rivers.Courses);
		Assert.Equal((8, ERiverEnd.Land), (river.Places.Count, river.End));
		Assert.All(river.Places.Zip(river.Places.Skip(1)), two => Assert.Equal(1, Math.Abs(Xy(two.First).X - Xy(two.Second).X) + Math.Abs(Xy(two.First).Y - Xy(two.Second).Y)));
		Assert.Equal((0, 11), (editor.Facts.Rivers.At(river.Places[0]), editor.Facts.Rivers.At(river.Places[^1])));
		Assert.Equal((EProvinceEdgeKind.River, EProvinceEdgeKind.River), (editor.Facts.Way(1, 2).Kind, editor.Facts.Way(2, 1).Kind));
		Assert.Empty(editor.Facts.Rivers.Faults);
		Assert.Single(Traced(editor.Facts));

		CMapTouched undone = editor.Undo()!;
		Assert.Equal(new CCrossingChange(1, 2, ERiverBorder.River, ERiverBorder.None), Assert.Single(undone.Crossings));
		Assert.Empty(editor.Facts.Rivers.Courses);
		Assert.False(editor.IsUnsaved);
	}

	[Fact]
	public void ARiverFollowsTheBorderWhereItIsAskedTo()
	{
		CMapEditor editor = Editor();
		(CRiverDraft? draft, _) = CRiverDraft.Begin(editor.Facts, At(2, 9));
		List<(int X, int Y)> along = draft!.Reach(At(9, 2), alongBorders: true).Places.Select(Xy).ToList(), straight = draft.Reach(At(9, 2), alongBorders: false).Places.Select(Xy).ToList();
		// By the corner the three provinces meet at, all of it beside another; or straight across.
		Assert.All(along, at => Assert.True(at.Y is 9 or 10 || at.X is 9 or 10));
		Assert.Contains(straight, at => at is { X: > 3 and < 8, Y: > 3 and < 8 });
		Assert.Equal((14, 14), (along.Count, straight.Count));
	}

	[Fact]
	public void ARiverEndsAtTheWaterAndOnAnotherByAJunction()
	{
		CMapEditor editor = Editor();
		// Into the sea, which is clicked far out: it ends at its first pixel.
		Draw(editor, false, 3, 3, (12, 15), (27, 15));
		CRiverCourse main = Assert.Single(editor.Facts.Rivers.Courses);
		Assert.Equal((ERiverEnd.Water, (20, 15)), (main.End, Xy(main.Places[^1])));

		(CRiverDraft? draft, _) = CRiverDraft.Begin(editor.Facts, At(16, 2));
		CRiverLeg leg = draft!.Reach(At(16, 14), alongBorders: false);      // a pixel beside the river: the river is meant
		Assert.Equal((ERiverGoal.River, (16, 14)), (leg.Goal, Xy(leg.Places[^1])));
		draft.Add(leg);
		Assert.True(draft.Ended);
		Assert.Null(editor.Draw(draft, 1, 2).Problem);
		Assert.Equal(CRiverFacts.Junction, editor.Facts.Rivers.At(16, 14));
		CRiverCourse tributary = editor.Facts.Rivers.Courses.Single(course => course.End == ERiverEnd.Junction);
		Assert.Equal((16, 15), Xy(tributary.Into));
		Assert.Empty(editor.Facts.Rivers.Faults);
		Assert.Equal(2, Traced(editor.Facts).Count);
		Assert.Equal((12, 15), Xy(editor.Facts.Rivers.CourseAt(At(14, 15))!.Places[0]));
	}

	[Fact]
	public void NoRiverIsDrawnBesideAnotherAcrossOneOrIntoItself()
	{
		CMapEditor editor = Editor();
		Draw(editor, false, 3, 3, (2, 5), (27, 5));                           // right across the land, from 1 to 3
		Assert.NotNull(CRiverDraft.Begin(editor.Facts, At(8, 5)).Problem);     // on it
		Assert.NotNull(CRiverDraft.Begin(editor.Facts, At(25, 15)).Problem);   // in the sea
		(CRiverDraft? draft, _) = CRiverDraft.Begin(editor.Facts, At(8, 1));
		// Beyond it only round its ends.
		CRiverLeg round = draft!.Reach(At(8, 8), alongBorders: false);
		Assert.Null(round.Problem);
		Assert.Contains(round.Places, place => Xy(place).X is 0 or 29);
		draft.Add(draft.Reach(At(8, 3), alongBorders: false));
		Assert.NotNull(draft.Reach(At(8, 2), alongBorders: false).Problem);
		Assert.True(draft.Back());
		Assert.False(draft.Back());
		Assert.False(draft.MayFinish);
		Assert.NotNull(editor.Draw(draft, 1, 1).Problem);
		Assert.Single(editor.Facts.Rivers.Courses);
	}

	[Fact]
	public void ARiverThatEndedOnLandIsGoneOnWithAndOneIsLengthenedUpstream()
	{
		CMapEditor editor = Editor();
		Draw(editor, false, 2, 2, (5, 5), (10, 5));
		Draw(editor, false, 2, 2, (10, 5), (16, 5));                          // begun on its end
		Assert.Equal(12, Assert.Single(editor.Facts.Rivers.Courses).Places.Count);
		Draw(editor, false, 2, 2, (1, 5), (5, 5));                            // ended on its source
		CRiverCourse whole = Assert.Single(editor.Facts.Rivers.Courses);
		Assert.Equal((16, (1, 5), (byte)3), (whole.Places.Count, Xy(whole.Places[0]), editor.Facts.Rivers.At(5, 5)));
		Assert.Empty(editor.Facts.Rivers.Faults);
	}

	[Fact]
	public void AStretchIsWidenedAndErased()
	{
		CMapEditor editor = Editor();
		Draw(editor, false, 1, 1, (2, 5), (21, 5));
		CRiverCourse river = editor.Facts.Rivers.Courses[0];
		editor.Widen(river, 0, 4, 1, 5);
		Assert.Equal(new byte[] { 0, 3, 4, 5, 6, 2 }, Enumerable.Range(2, 6).Select(x => editor.Facts.Rivers.At(x, 5)));
		Assert.Null(editor.Widen(river, 5, 8, 1, 1));

		CMapTouched touched = editor.Erase(river, 8, 10);                     // over the border of 1 and 2
		Assert.Equal((255, CRiverFacts.Source), (editor.Facts.Rivers.At(11, 5), editor.Facts.Rivers.At(13, 5)));
		Assert.Equal(new[] { 8, 9 }, editor.Facts.Rivers.Courses.Select(course => course.Places.Count));
		Assert.NotEmpty(touched.Provinces);
		Assert.Empty(editor.Facts.Rivers.Faults);
		// All but a source of the one, and all but the last pixel of the other: both go whole.
		editor.Erase(editor.Facts.Rivers.Courses[0], 1, 3);
		Assert.Equal((255, CRiverFacts.Source), (editor.Facts.Rivers.At(2, 5), editor.Facts.Rivers.At(6, 5)));
		editor.Erase(editor.Facts.Rivers.Courses[1], 0, 7);
		Assert.Equal((255, 1), (editor.Facts.Rivers.At(21, 5), editor.Facts.Rivers.Courses.Count));
		while (editor.Undo() is not null)
		{
		}
		Assert.Empty(editor.Facts.Rivers.Courses);
	}

	[Fact]
	public void ATributaryKeepsItsJunctionWhereItsRiverIsErasedAndIsToldOf()
	{
		CMapEditor editor = Editor();
		Draw(editor, false, 3, 3, (2, 15), (27, 15));
		Draw(editor, false, 1, 1, (8, 2), (8, 15));
		editor.Erase(editor.Facts.Rivers.CourseAt(At(8, 15))!, 4, 8);
		CRiverFault fault = Assert.Single(editor.Facts.Rivers.Faults);
		Assert.Equal((ERiverFault.JunctionToNothing, (8, 14)), (fault.Kind, Xy(fault.At)));
		Assert.Contains(editor.Report.New, one => one.Check == EMapCheck.RiverPaint && one.Province == 4);
		editor.Undo();
		Assert.DoesNotContain(editor.Report.New, one => one.Check == EMapCheck.RiverPaint);
	}

	[Fact]
	public void ItsFilesSayTheRiverAndTheOriginalIsMadeToReadIt()
	{
		CMapEditor editor = Editor();
		Draw(editor, true, 2, 4, (9, 1), (9, 8));
		CSaveResult saved = editor.Save(Backups);
		Assert.Null(saved.Problem);
		Assert.False(saved.Reads);
		Assert.Equal(new[] { "rivers.bmp", "terrain.txt" }, saved.Files.Select(Path.GetFileName).Order());
		Assert.Matches(@"\n# rivers\.bmp as of [0-9a-f]{8}: [^\n]*\n$", ModText("map/terrain.txt"));
		// Nothing of the picture but the river's pixels.
		byte[] before = File.ReadAllBytes(Path.Combine(GameFolder, "map", "rivers.bmp")), after = File.ReadAllBytes(Path.Combine(ModFolder, "map", "rivers.bmp"));
		Assert.Equal(8, before.Zip(after).Count(two => two.First != two.Second));
		CMapFacts read = ReadAgain().Facts;
		Assert.Contains(read.Map.Edges[1], edge => edge.To == 2 && edge.Kind == EProvinceEdgeKind.River);
		// A second river leaves one line, not two.
		Draw(editor, true, 2, 4, (19, 1), (19, 8));
		editor.Save(Backups);
		Assert.Single(ModText("map/terrain.txt").Split('\n'), line => line.Contains("rivers.bmp as of"));
	}

	[Fact]
	public void TheEditorsWaysAreTheOnesTheGameMakes()
	{
		Indexed(ModFolder, "map/rivers.bmp", (x, y) => (x, y) switch { (2, 10) => (byte)0, (> 2 and < 25, 10) => (byte)5, _ => (byte)255 });
		Write(ModFolder, "map/adjacencies.csv", "From;To;Type;Through;Comment\n1;3;sea;6;a strait\n4;5;impassable;;\n5;2;canal;6;\n2;3;river;;x\n-1;-1;;-1;-1\n");
		Write(ModFolder, "map/positions.txt", "5 = {\n\tunit = {\n\t\tx = 14 y = 10\n\t}\n}\n3 = {\n\tbuilding_position = {\n\t\tnaval_base = { x=28.0 y=9.0 }\n\t}\n}\n");
		CMapEditor editor = Editor();
		CMapFacts facts = editor.Facts;
		for (int id = 1; id < facts.Count; id++)
		{
			foreach (CProvinceEdge edge in facts.Map.Edges[id])
			{
				CProvinceWay way = facts.Way(id, edge.To);
				Assert.Equal((id, edge.To, edge.Kind, edge.Through), (id, edge.To, way.Kind, way.Through));
			}
		}
		Assert.True(facts.Rivers.UnitsOnRiver(5));
		Assert.Contains(editor.Report.New, one => one.Check == EMapCheck.UnitsOnRiver && one.Province == 5);
		// Moved off it, the way out is judged anew.
		CMapTouched touched = editor.MovePoint(5, EMapPoint.Units, 0, 14, 16);
		Assert.False(facts.Rivers.UnitsOnRiver(5));
		Assert.DoesNotContain(editor.Report.New, one => one.Check == EMapCheck.UnitsOnRiver);
		Assert.NotNull(touched.Crossings);
	}

	[Fact]
	public void ABorderChangedByHandIsARowOfTheFile()
	{
		CMapEditor editor = Editor();
		Assert.Null(editor.SetWay(1, 2, null));
		CMapTouched touched = editor.SetWay(1, 2, "river")!;
		Assert.Equal(new CCrossingChange(1, 2, ERiverBorder.None, ERiverBorder.River), Assert.Single(touched.Crossings));
		Assert.Equal((EProvinceEdgeKind.River, "river", null), (editor.Facts.Way(2, 1).Kind, editor.Facts.Way(2, 1).Row, editor.Facts.Way(2, 1).Met));
		Assert.Null(editor.SetWay(1, 2, "river"));
		// A strait where there was no way at all, and the one there was taken out.
		Assert.DoesNotContain(5, editor.Facts.Neighbours(1));
		Assert.NotNull(editor.MaySetWay(1, 5, "sea", 0));
		Assert.NotNull(editor.MaySetWay(3, 6, "river", 0));
		editor.SetWay(1, 5, "sea", 6);
		Assert.Contains(1, editor.Facts.Neighbours(5));
		editor.SetWay(3, 1, null);
		// The two still touch, round the back of the map.
		Assert.Equal(new CProvinceWay(EProvinceEdgeKind.Plain, 0, null, null), editor.Facts.Way(1, 3));
		Assert.NotNull(editor.MayMerge(1, 2));

		Assert.Equal("adjacencies.csv", Path.GetFileName(Assert.Single(editor.Save(Backups).Files)));
		Assert.Equal("From;To;Type;Through;Comment\n1;2;river;;Place1-Place2\n1;5;sea;6;Place1-Place5\n-1;-1;;-1;-1\n", ModText("map/adjacencies.csv"));
		Assert.Null(editor.MayMerge(1, 2));
		CMapFacts read = ReadAgain().Facts;
		Assert.Equal((EProvinceEdgeKind.River, EProvinceEdgeKind.Crossing), (read.Map.Edges[2].Single(edge => edge.To == 1).Kind, read.Map.Edges[5].Single(edge => edge.To == 1).Kind));

		// Undone after it was saved, the file is the game's again.
		while (editor.Undo() is not null)
		{
		}
		editor.Save(Backups);
		Assert.Equal("From;To;Type;Through;Comment\n1;3;sea;6;a strait\n-1;-1;;-1;-1\n", ModText("map/adjacencies.csv"));
	}

	[Fact]
	public void ARowIsChangedWhereItStandsAndEveryOtherIsKept()
	{
		const string file = "From;To;Type;Through;Comment\r\n1;3;sea;6;a strait\r\n3;1;sea;6;back\r\n4;5;river\r\n-1;-1;;-1;-1";
		byte[] With(params (int, int, (string, int, string)?)[] ways) => new CAdjacenciesText(Encoding.Latin1.GetBytes(file)).With(ways);
		Assert.Equal(file, Encoding.Latin1.GetString(With()));
		Assert.Equal(file.Replace("sea;6", "impassable;"), Encoding.Latin1.GetString(With((1, 3, ("impassable", 0, "unused")))));
		Assert.Equal(file.Replace("4;5;river\r\n", "4;5;canal;6;\r\n"), Encoding.Latin1.GetString(With((5, 4, ("canal", 6, "")))));
		Assert.Equal(file.Replace("1;3;sea;6;a strait\r\n3;1;sea;6;back\r\n", ""), Encoding.Latin1.GetString(With((1, 3, null))));
		Assert.Equal(file.Replace("\r\n-1", "\r\n2;5;river;;x\r\n-1"), Encoding.Latin1.GetString(With((2, 5, ("river", 0, "x")))));
		Assert.Equal("a\n2;5;river;;x\n", Encoding.Latin1.GetString(new CAdjacenciesText(Encoding.Latin1.GetBytes("a\n")).With(new (int, int, (string, int, string)?)[] { (2, 5, ("river", 0, "x")) })));
	}

	[Fact]
	public void AMapWithRiversPaintedWronglyIsToldOf()
	{
		var painted = new Dictionary<(int, int), byte>
		{
			// A ring, reached from its source; a piece nothing leads to; a source alone; one that stops short of another.
			[(1, 1)] = 0, [(2, 1)] = 4, [(3, 1)] = 4, [(4, 1)] = 4, [(4, 2)] = 4, [(4, 3)] = 4, [(3, 3)] = 4, [(2, 3)] = 4, [(2, 2)] = 4,
			[(15, 2)] = 4, [(16, 2)] = 4, [(25, 2)] = 0,
			[(1, 15)] = 0, [(2, 15)] = 3, [(3, 15)] = 3, [(5, 15)] = 0, [(6, 15)] = 3, [(7, 15)] = 3,
		};
		Indexed(ModFolder, "map/rivers.bmp", (x, y) => painted.GetValueOrDefault((x, y), (byte)255));
		CMapCheckReport report = CMapCheckReport.Make(Modded());
		Assert.Equal(new[] { (ERiverFault.LoneSource, 25, 2, 1), (ERiverFault.NoSource, 15, 2, 2), (ERiverFault.Ring, 0, 0, 1), (ERiverFault.StopsShort, 3, 15, 1) },
			report.Facts.Rivers.Faults.Select(fault => fault.Kind == ERiverFault.Ring ? (fault.Kind, 0, 0, 1) : (fault.Kind, Xy(fault.At).X, Xy(fault.At).Y, fault.Pixels)).OrderBy(one => one.Kind.ToString()));
		Assert.Equal(4, report.New.Count(one => one.Check == EMapCheck.RiverPaint));
	}
}
