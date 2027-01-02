using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;
using Xunit;

namespace OpenHOI3.Tests.Content;

/// <summary>An enhanced game's kinds of river (<c>docs/mechanics/movement.md</c>, section 2a), on <see cref="MapCheckFixture"/>'s provinces.</summary>
public sealed class RiverKindsTests : MapCheckFixture
{
	private const string Kinds = "stream = { widths = { 2 3 } crossing_penalty = -0.3 }\nmajor_river = { widths = { 10 11 } crossing_penalty = -1.1 movement = -0.4 }\n";

	private readonly List<string> _warnings = new();

	private CMap Load(bool enhanced = true, string? kinds = Kinds, string rows = "")
	{
		if (enhanced)
		{
			Write(ModFolder, "common/openhoi_enhanced.txt", "");
		}
		if (kinds is not null)
		{
			Write(ModFolder, CRiverKindReader.FileName, kinds);
		}
		Write(ModFolder, "map/adjacencies.csv", "From;To;Type;Through;Comment\n" + rows + "-1;-1;;-1;-1\n");
		return CMap.Load(Modded(), _warnings.Add);
	}

	/// <summary>A river up the border of 1 and 2 of one width, with a stretch of another.</summary>
	private void Paint(byte width, byte? also = null) => Indexed(ModFolder, "map/rivers.bmp", (x, y) => x == Side ? width : also is { } other && x == Side + 2 ? other : (byte)255);

	private static (EProvinceEdgeKind, string?) Way(CMap map, int from, int to)
	{
		CProvinceEdge edge = map.Edges[from].Single(one => one.To == to);
		return (edge.Kind, edge.RiverKind?.Name);
	}

	[Fact]
	public void TheWidestShadeEitherWalkMeetsIsTheKindBothWays()
	{
		Paint(3, also: 10);
		CMap map = Load();
		Assert.Equal((EProvinceEdgeKind.River, "major_river"), Way(map, 1, 2));
		Assert.Equal((EProvinceEdgeKind.River, "major_river"), Way(map, 2, 1));
		Assert.DoesNotContain(_warnings, said => said.Contains("openhoi_rivers") && !said.Contains("lists width"));
	}

	[Fact]
	public void AWidthNoKindListsIsTheNextNarrowerOnesAndReported()
	{
		Paint(6);
		Assert.Equal((EProvinceEdgeKind.River, "stream"), Way(Load(), 1, 2));
		Assert.Contains(_warnings, said => said.Contains("lists width 6; it counts as stream"));

		CRiverKinds wide = CRiverKindReader.Read(ClausewitzParser.Parse("wide = { widths = { 10 } crossing_penalty = -1 }"), _ => { });
		Assert.Equal("wide", wide.OfWidth(2)?.Name);
		Assert.Null(CRiverKinds.None.OfWidth(2));
		Assert.Empty(CRiverKinds.None.Unlisted);
	}

	[Fact]
	public void ARowNamesAKindOrMakesOpenLandWhateverIsPainted()
	{
		Paint(3);
		CMap map = Load(rows: "1;2;land;;x\n1;4;major_river;;x\n2;5;river;;x\n");
		Assert.Equal((EProvinceEdgeKind.Plain, null), Way(map, 1, 2));
		Assert.Equal((EProvinceEdgeKind.Plain, null), Way(map, 2, 1));
		Assert.Equal((EProvinceEdgeKind.River, "major_river"), Way(map, 1, 4));
		Assert.Equal((EProvinceEdgeKind.River, "major_river"), Way(map, 4, 1));
		Assert.Equal((EProvinceEdgeKind.River, "stream"), Way(map, 2, 5));     // no kind is called river: the narrowest
		Assert.DoesNotContain(_warnings, said => said.Contains("no type of a way"));
	}

	[Fact]
	public void AFaithfulGameReadsNoneOfItAndReportsTheRows()
	{
		Paint(3);
		CMap map = Load(enhanced: false, rows: "1;2;land;;x\n");
		Assert.Null(map.RiverKinds);
		Assert.Equal((EProvinceEdgeKind.River, null), Way(map, 1, 2));
		Assert.Contains(_warnings, said => said.Contains("'land' is no type of a way"));
	}

	[Fact]
	public void WithNoKindsDeclaredOnlyLandDoesAnything()
	{
		Paint(3);
		Assert.Equal((EProvinceEdgeKind.River, null), Way(Load(kinds: null), 1, 2));
		Assert.Equal((EProvinceEdgeKind.Plain, null), Way(Load(kinds: null, rows: "1;2;land;;x\n"), 1, 2));
	}

	[Fact]
	public void TheMapEditorHasEveryWayAsTheGameHasItAndOffersTheKinds()
	{
		Paint(3, also: 10);
		Load(rows: "1;4;major_river;;x\n2;5;land;;x\n");
		var editor = new CMapEditor(CMapCheckReport.Make(Modded()), ModFolder);
		Agree(editor.Facts, CMap.Load(Modded(), _ => { }));

		Assert.Equal(new[] { "stream", "major_river", "land" }, editor.MoreWayTypes);
		editor.SetWay(1, 2, "land");
		Assert.False(editor.Facts.Way(1, 2).IsRiver);
		editor.SetWay(1, 2, "stream");
		Assert.Equal("stream", editor.Facts.Way(2, 1).River?.Name);
		Assert.NotNull(editor.MaySetWay(3, 6, "stream", 0));
		Assert.NotNull(editor.MaySetWay(1, 2, "brook", 0));
	}

	private static void Agree(CMapFacts facts, CMap map)
	{
		for (int id = 1; id < map.Edges.Count; id++)
		{
			foreach (CProvinceEdge edge in map.Edges[id])
			{
				CProvinceWay way = facts.Way(id, edge.To);
				Assert.Equal((edge.Kind, edge.RiverKind?.Name), (way.Kind, way.River?.Name));
			}
		}
	}

	[Fact]
	public void WhatTheFileHasWrongIsReportedAndTheRestKept()
	{
		CRiverKinds kinds = CRiverKindReader.Read(ClausewitzParser.Parse(
			"a = { widths = { 2 12 } crossing_penalty = 0.5 movement = -1 depth = 3 }\nb = { widths = { 2 4 } crossing_penalty = -0.5 }\nland = { }\nA = { }\nc = 5"), _warnings.Add);
		Assert.Equal(new[] { "a", "b" }, kinds.All.Select(kind => kind.Name));
		Assert.Equal(new CRiverKind("a", CFixedPoint.Zero, CFixedPoint.Zero), kinds.OfWidth(2));
		Assert.Equal(new CRiverKind("b", CFixedPoint.Parse("-0.5"), CFixedPoint.Zero), kinds.OfWidth(4));
		Assert.Contains(_warnings, said => said.Contains("a has no crossing_penalty"));
		Assert.Equal(17, _warnings.Count);     // eight in the blocks, a's missing penalty, and the eight widths 3 and 5 to 11
	}

	[Theory]
	[InlineData(0, 2)]
	[InlineData(1, 2)]
	[InlineData(11, 11)]
	[InlineData(12, 2)]
	[InlineData(21, 11)]
	[InlineData(200, 2)]
	public void ASourceAndAJunctionCountAsTheNarrowest(byte number, int width) => Assert.Equal(width, CRiverKinds.WidthOf(number));
}
