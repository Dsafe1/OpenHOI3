using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A map scene (<c>docs/mechanics/wiki.md</c>, section 5a): its layers, an encirclement's moments built on it, a strip
/// made of it, and the painter drawing a moment to the very bytes the strip of roles alone was painted to before.
/// </summary>
public class WikiMapSceneTests
{
	/// <summary>
	/// A raster twelve pixels wide and eight high, north at the top: 7 sea, 0 no province, 8 a province no frame names;
	/// 1 and 2 the pocket, 3 and 5 the encircler's side under two holders, 4 the trapped side, 6 a neutral's.
	/// </summary>
	private static readonly string[] Grid =
	{
		"777777777777",
		"771122233777",
		"711122233377",
		"711442233377",
		"714445556677",
		"744455566607",
		"744485566677",
		"777777777777",
	};

	private static int At(int x, int y) => x < 0 || x >= 12 || y < 0 || y >= 8 ? 0 : Grid[7 - y][x] - '0';

	private static readonly Dictionary<int, EWikiMapRole> Roles = new()
	{
		[1] = EWikiMapRole.Encircled,
		[2] = EWikiMapRole.Encircled,
		[3] = EWikiMapRole.EncirclerSide,
		[4] = EWikiMapRole.TrappedSide,
		[5] = EWikiMapRole.EncirclerSide,
		[6] = EWikiMapRole.Other,
	};

	private static readonly Dictionary<int, string> Holders = new() { [1] = "SOV", [2] = "SOV", [3] = "GER", [4] = "SOV", [5] = "HUN", [6] = "" };

	private static readonly int[] InView = { 1, 2, 3, 4, 5, 6, 7 };

	private static bool IsSea(int id) => id == 7;

	/// <summary>A frame of roles as the pocket's strip was built before it had a scene: a sea its role, a land province its holder and role.</summary>
	private static CWikiMapFrame OldFrame()
	{
		var frame = new CWikiMapFrame { Caption = "As it formed", Hour = 100 };
		foreach (int province in InView)
		{
			if (IsSea(province))
			{
				frame.Roles[province] = EWikiMapRole.Sea;
				continue;
			}
			frame.Controllers[province] = Holders[province];
			frame.Roles[province] = Roles[province];
		}
		return frame;
	}

	private static CWikiMapMoment PocketMoment() =>
		CWikiPocketMap.Moment("As it formed", 100, InView, IsSea, province => Holders[province], (province, _) => Roles[province]);

	/// <summary>The painter as it stood before the scene, word for word: what a pocket's frame was painted to.</summary>
	private static byte[] OldPaint(Func<int, int, int> provinceAt, CWikiMapFrame frame, CWikiMapView view, int width, int height)
	{
		var pixels = new byte[width * height * 4];
		if (width <= 0 || height <= 0 || view.Width <= 0 || view.Height <= 0)
		{
			return pixels;
		}
		var columns = new int[width];
		for (int x = 0; x < width; x++)
		{
			columns[x] = view.X + (int)((x + 0.5) * view.Width / width);
		}
		var ids = new int[width * height];
		for (int y = 0; y < height; y++)
		{
			int row = view.Y + view.Height - 1 - (int)((y + 0.5) * view.Height / height);
			for (int x = 0; x < width; x++)
			{
				ids[y * width + x] = provinceAt(columns[x], row);
			}
		}
		EWikiMapRole Role(int id) => frame.Roles.TryGetValue(id, out EWikiMapRole role) ? role : id == 0 ? EWikiMapRole.Sea : EWikiMapRole.Other;
		string Holder(int id) => frame.Controllers.TryGetValue(id, out string? tag) ? tag : "";
		int Line(int a, int b)
		{
			if (a == b)
			{
				return 0;
			}
			EWikiMapRole ra = Role(a), rb = Role(b);
			if (ra == EWikiMapRole.Sea && rb == EWikiMapRole.Sea)
			{
				return 0;
			}
			return ra != rb || Holder(a) != Holder(b) ? 2 : 1;
		}
		for (int y = 0; y < height; y++)
		{
			for (int x = 0; x < width; x++)
			{
				int at = y * width + x;
				int id = ids[at];
				int line = Math.Max(x + 1 < width ? Line(id, ids[at + 1]) : 0, y + 1 < height ? Line(id, ids[at + width]) : 0);
				(byte r, byte g, byte b) = CWikiMapPainter.Colour(Role(id));
				double keep = line == 2 ? CWikiMapPainter.StrongLine : line == 1 ? CWikiMapPainter.ThinLine : 1;
				pixels[at * 4] = (byte)(r * keep);
				pixels[at * 4 + 1] = (byte)(g * keep);
				pixels[at * 4 + 2] = (byte)(b * keep);
				pixels[at * 4 + 3] = 255;
			}
		}
		return pixels;
	}

	public static IEnumerable<object[]> Sizes() => new[]
	{
		new object[] { 0, 0, 12, 8, 12, 8 },
		new object[] { 0, 0, 12, 8, 24, 16 },
		new object[] { 0, 0, 12, 8, 7, 5 },
		new object[] { 0, 0, 12, 8, 30, 13 },
		new object[] { 2, 1, 8, 6, 16, 12 },
		new object[] { 3, 2, 5, 4, 960, 640 },
	};

	[Theory]
	[MemberData(nameof(Sizes))]
	public void A_pockets_moment_paints_the_same_bytes_as_its_frame_of_roles_did_before(int x, int y, int w, int h, int width, int height)
	{
		var view = new CWikiMapView(x, y, w, h);
		byte[] before = OldPaint(At, OldFrame(), view, width, height);

		// The frame of roles alone, now painted through the layers it stands for.
		Assert.Equal(before, CWikiMapPainter.Paint(At, OldFrame(), view, width, height));

		// The pocket's moment of a scene, as its page now builds it.
		var scene = new CWikiMapScene { View = view };
		scene.Moments.Add(PocketMoment());
		Assert.Equal(before, CWikiMapPainter.Paint(At, scene, scene.Moments[0], width, height));
	}

	[Fact]
	public void A_pockets_moment_shades_each_province_in_view_and_gives_the_borders_each_land_provinces_holder()
	{
		CWikiMapMoment moment = PocketMoment();
		Assert.Equal(100, moment.Hour);
		Assert.Equal("As it formed", moment.Caption);
		var fills = Assert.IsType<CWikiMapFills>(moment.Layers[0]);
		var borders = Assert.IsType<CWikiMapBorders>(moment.Layers[1]);
		Assert.Equal(CWikiMapShade.Of(EWikiMapRole.Sea), fills.Shades[7]);
		Assert.Equal(CWikiMapShade.Of(EWikiMapRole.Encircled), fills.Shades[2]);
		Assert.Equal(CWikiMapShade.Of(EWikiMapRole.EncirclerSide), fills.Shades[5]);
		Assert.Equal(7, fills.Shades.Count);
		// The sea has no holder; a province held by nobody holds the empty tag.
		Assert.False(borders.Holders.ContainsKey(7));
		Assert.Equal("HUN", borders.Holders[5]);
		Assert.Equal("", borders.Holders[6]);
		Assert.True(borders.ProvinceLines);
		Assert.Empty(borders.Stressed);
	}

	[Fact]
	public void A_strip_of_a_scene_is_a_frame_a_moment_and_the_legend_of_its_roles()
	{
		var scene = new CWikiMapScene { View = new CWikiMapView(1, 2, 165, 110) };
		scene.Moments.Add(new CWikiMapMoment { Caption = "As it formed, 13 Sep 1939", Hour = 10 });
		scene.Moments.Add(new CWikiMapMoment { Caption = "Its last land, 20 Sep 1939", Hour = 20 });
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Encircled), "Encircled"));
		scene.Legend.Add((CWikiMapShade.Colour(200, 0, 0), "Soviet Union"));
		scene.Legend.Add((CWikiMapShade.Of(EWikiMapRole.Other), "Others"));

		CWikiMapStrip strip = CWikiMapStrip.Of(scene);
		Assert.Same(scene, strip.Scene);
		Assert.Equal(scene.View, strip.View);
		Assert.Equal(new[] { "As it formed, 13 Sep 1939", "Its last land, 20 Sep 1939" }, strip.Frames.Select(f => f.Caption));
		Assert.Equal(new long[] { 10, 20 }, strip.Frames.Select(f => f.Hour));
		Assert.Same(scene.Moments[1], strip.Frames[1].Moment);
		// The frames hold no roles of their own: the moment is what is painted.
		Assert.Empty(strip.Frames[0].Roles);
		// A colour of the page's own has no role to stand for it in the strip's legend.
		Assert.Equal(new[] { (EWikiMapRole.Encircled, "Encircled"), (EWikiMapRole.Other, "Others") }, strip.Legend);
	}

	private sealed class CUnknownLayer : CWikiMapLayer
	{
	}

	[Fact]
	public void The_painter_skips_a_layer_it_does_not_know_and_draws_the_scenes_layers_under_the_moments()
	{
		var view = new CWikiMapView(0, 0, 12, 8);
		byte[] before = OldPaint(At, OldFrame(), view, 24, 16);

		// The fills and borders under every moment, the moment's own shades over them, and layers the painter leaves to
		// another renderer: the picture is the same.
		var scene = new CWikiMapScene { View = view };
		var under = new CWikiMapFills();
		under.Shades[1] = CWikiMapShade.Of(EWikiMapRole.Other);
		under.Shades[4] = CWikiMapShade.Of(EWikiMapRole.TrappedSide);
		scene.Layers.Add(under);
		scene.Layers.Add(new CUnknownLayer());
		CWikiMapMoment moment = PocketMoment();
		var arrows = new CWikiMapItems<CWikiMapArrow>();
		arrows.Items.Add(new CWikiMapArrow { From = CWikiMapPoint.At(1, 1), To = CWikiMapPoint.At(5, 5), Style = EWikiMapArrowStyle.Attack });
		moment.Layers.Add(arrows);
		var labels = new CWikiMapItems<CWikiMapLabel>();
		labels.Items.Add(new CWikiMapLabel { At = CWikiMapPoint.At(6, 4), Text = "3,137,624", Height = 12, Angle = 30 });
		moment.Layers.Add(labels);
		scene.Moments.Add(moment);

		Assert.Equal(new[] { typeof(CWikiMapFills), typeof(CUnknownLayer), typeof(CWikiMapFills), typeof(CWikiMapBorders),
			typeof(CWikiMapItems<CWikiMapArrow>), typeof(CWikiMapItems<CWikiMapLabel>) }, scene.LayersOf(moment).Select(l => l.GetType()));
		Assert.Equal(before, CWikiMapPainter.Paint(At, scene, moment, 24, 16));
	}

	/// <summary>Two provinces side by side, both one holder's and of one shade: 1 1 2 2.</summary>
	private static int Pair(int x, int y) => y == 0 && x >= 0 && x < 4 ? (x < 2 ? 1 : 2) : 0;

	private static byte[] PaintPair(params CWikiMapLayer[] layers) => CWikiMapPainter.Paint(Pair, new CWikiMapView(0, 0, 4, 1), layers, 4, 1);

	private static CWikiMapFills Grey()
	{
		var fills = new CWikiMapFills();
		fills.Shades[1] = CWikiMapShade.Of(EWikiMapRole.EncirclerSide);
		fills.Shades[2] = CWikiMapShade.Of(EWikiMapRole.EncirclerSide);
		return fills;
	}

	[Fact]
	public void Borders_draw_a_thin_line_a_strong_one_where_stressed_and_none_without_a_layer_of_them()
	{
		(byte R, byte G, byte B) grey = CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide);
		byte Red(byte[] pixels, int x) => pixels[x * 4];

		// No borders: no line between the two.
		Assert.Equal(grey.R, Red(PaintPair(Grey()), 1));
		// A thin line on the western province's last pixel.
		var thin = new CWikiMapBorders();
		Assert.Equal((byte)(grey.R * CWikiMapPainter.ThinLine), Red(PaintPair(Grey(), thin), 1));
		Assert.Equal(grey.R, Red(PaintPair(Grey(), thin), 0));
		// None between provinces of one shade and holder where province lines are off.
		Assert.Equal(grey.R, Red(PaintPair(Grey(), new CWikiMapBorders { ProvinceLines = false }), 1));
		// A front stressed, named either way round: strong, lines off or not.
		var front = new CWikiMapBorders { ProvinceLines = false };
		front.Stress(2, 1);
		Assert.True(front.IsStressed(1, 2));
		Assert.Equal((byte)(grey.R * CWikiMapPainter.StrongLine), Red(PaintPair(Grey(), front), 1));
		// Holders that differ: strong.
		var held = new CWikiMapBorders();
		held.Holders[1] = "GER";
		held.Holders[2] = "ITA";
		Assert.Equal((byte)(grey.R * CWikiMapPainter.StrongLine), Red(PaintPair(Grey(), held), 1));
	}

	[Fact]
	public void A_later_fill_stands_over_an_earlier_one_and_a_colour_of_the_pages_own_is_painted_as_given()
	{
		var over = new CWikiMapFills();
		over.Shades[2] = CWikiMapShade.Colour(10, 20, 30);
		byte[] pixels = PaintPair(Grey(), over);
		Assert.Equal(new byte[] { 10, 20, 30, 255 }, pixels[12..16]);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.EncirclerSide).R, pixels[0]);

		// Shades are the same where one role's, or one colour; a colour is never the sea.
		Assert.Equal(CWikiMapShade.Of(EWikiMapRole.Sea), CWikiMapShade.Of(EWikiMapRole.Sea));
		Assert.NotEqual(CWikiMapShade.Of(EWikiMapRole.Other), CWikiMapShade.Colour(206, 206, 206));
		Assert.True(CWikiMapShade.Of(EWikiMapRole.Sea).IsSea);
		Assert.False(CWikiMapShade.Colour(30, 34, 42).IsSea);
		Assert.Equal((byte)10, CWikiMapPainter.Colour(CWikiMapShade.Colour(10, 20, 30)).R);
		Assert.Equal(CWikiMapPainter.Colour(EWikiMapRole.Encircled), CWikiMapPainter.Colour(CWikiMapShade.Of(EWikiMapRole.Encircled)));
	}

	[Fact]
	public void A_frame_of_roles_alone_stands_for_its_roles_as_fills_and_its_holders_as_borders()
	{
		List<CWikiMapLayer> layers = CWikiMapPainter.Layers(OldFrame());
		var fills = Assert.IsType<CWikiMapFills>(layers[0]);
		var borders = Assert.IsType<CWikiMapBorders>(layers[1]);
		Assert.Equal(CWikiMapShade.Of(EWikiMapRole.TrappedSide), fills.Shades[4]);
		Assert.Equal("GER", borders.Holders[3]);
		Assert.True(borders.ProvinceLines);
	}
}
