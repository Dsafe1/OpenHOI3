using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ImGuiNET;
using OpenHOI3.Interface.Wiki.Charts;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// A laid-out chart painted on the Wiki window's draw list (<c>wiki.md</c>, section 5b), in the window's colours on its
/// page: each shape scaled from the chart's units to the screen, a band filled a four-sided piece at a time, words at the
/// window's text a little smaller than its body. On a light page (the Light look) the grid, the shades and a calendar's
/// steps are drawn dark where they are light on a dark one; the sides' colours are the same on both. The window answers
/// the mouse with <see cref="CWikiChartDrawing.At"/>.
/// </summary>
public static class CWikiChartPainter
{
	/// <summary>The sides' colours, as the window's charts drew them (ABGR).</summary>
	private static readonly uint[] Sides = { 0xFF6673F2u, 0xFFF2B380u, 0xFF73D98Cu, 0xFF52C2F2u };

	/// <summary>A calendar's steps on a dark page, from nothing to most: a faint square, then blues brightening.</summary>
	private static readonly Vec4[] Levels =
	{
		new(1f, 1f, 1f, 0.07f), new(0.20f, 0.30f, 0.50f, 1f), new(0.26f, 0.42f, 0.72f, 1f), new(0.39f, 0.58f, 0.90f, 1f), new(0.66f, 0.80f, 1f, 1f),
	};

	/// <summary>The same on a light page: a faint grey square, then blues deepening.</summary>
	private static readonly Vec4[] LightLevels =
	{
		new(0f, 0f, 0f, 0.06f), new(0.78f, 0.85f, 0.96f, 1f), new(0.56f, 0.69f, 0.92f, 1f), new(0.33f, 0.50f, 0.84f, 1f), new(0.16f, 0.31f, 0.66f, 1f),
	};

	/// <summary>
	/// The page's own colours a chart may be drawn in (<see cref="EWikiInk.Heading"/>, <see cref="EWikiInk.Link"/>,
	/// <see cref="EWikiInk.Ground"/>): the look's headings, links and boxes' ground - an order of battle's tree.
	/// </summary>
	public readonly record struct PageInks(Vec4 Heading, Vec4 Link, Vec4 Ground);

	/// <summary>The charts' text against the body's: as the saved page's 12 pixels against its 16.</summary>
	public const float TextScale = 0.8f;

	/// <summary>
	/// A drawing's shapes as worked out for a scale and the window's colours: each point scaled to pixels from the chart's
	/// corner, a shape's colour and its line's width. Kept between frames, so that a frame only moves the points to where
	/// the chart stands and hands them to the draw list, making nothing new for the collector.
	/// </summary>
	private sealed class Painted
	{
		public required float Scale { get; init; }
		public required Vec4 Text { get; init; }
		public required Vec4 Muted { get; init; }
		public required bool Light { get; init; }
		public required PageInks? Page { get; init; }
		public required int Shapes { get; init; }

		/// <summary>Every shape's points, one after another, in pixels from the chart's corner.</summary>
		public required Vec2[] Points { get; init; }

		/// <summary>Each shape's first point and how many, its colour and its line's width, in the drawing's order.</summary>
		public required (int From, int Count, uint Colour, float Thick)[] Pieces { get; init; }

		/// <summary>Each shape's corners in pixels from the chart's corner, a text's by a generous guess: what is out of sight is passed over.</summary>
		public required (Vec2 Min, Vec2 Max)[] Bounds { get; init; }
	}

	/// <summary>Each drawing's shapes worked out at the scale and in the colours it was last painted with.</summary>
	private static readonly ConditionalWeakTable<CWikiChartDrawing, Painted> Kept = new();

	/// <summary>The points of the polygon being handed over, moved to the screen: one array, grown as needed.</summary>
	private static Vec2[] _moved = new Vec2[16];

	/// <summary>The shapes worked out at a scale and in the window's colours: the kept ones where nothing has changed.</summary>
	private static Painted Prepared(CWikiChartDrawing d, float scale, Vec4 muted, bool light, PageInks? page)
	{
		Vec4 text = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
		if (Kept.TryGetValue(d, out Painted? kept) && kept.Scale == scale && kept.Text == text && kept.Muted == muted && kept.Light == light
			&& kept.Page == page && kept.Shapes == d.Shapes.Count)
		{
			return kept;
		}
		var points = new List<Vec2>();
		var pieces = new (int, int, uint, float)[d.Shapes.Count];
		var bounds = new (Vec2, Vec2)[d.Shapes.Count];
		for (int k = 0; k < d.Shapes.Count; k++)
		{
			CWikiShape s = d.Shapes[k];
			double[] p = s.Points;
			int from = points.Count;
			if (s.Kind == EWikiShapeKind.Rect)
			{
				points.Add(new Vec2((float)p[0] * scale, (float)p[1] * scale));
				points.Add(new Vec2((float)(p[0] + p[2]) * scale, (float)(p[1] + p[3]) * scale));
			}
			else
			{
				for (int i = 0; i + 1 < p.Length; i += 2)
				{
					points.Add(new Vec2((float)p[i] * scale, (float)p[i + 1] * scale));
				}
			}
			pieces[k] = (from, points.Count - from, Colour(s, muted, light, page), Math.Max(1f, (float)s.Stroke * scale));
			var min = new Vec2(float.MaxValue);
			var max = new Vec2(float.MinValue);
			for (int i = from; i < points.Count; i++)
			{
				min = Vec2.Min(min, points[i]);
				max = Vec2.Max(max, points[i]);
			}
			if (s.Kind == EWikiShapeKind.Text && points.Count > from)
			{
				float reach = (s.Text?.Length ?? 0) * 9f * scale;
				min = new Vec2(min.X - reach, min.Y - 16 * scale);
				max = new Vec2(max.X + reach, max.Y + 6 * scale);
			}
			bounds[k] = (min - new Vec2(2), max + new Vec2(2));
		}
		kept = new Painted { Scale = scale, Text = text, Muted = muted, Light = light, Page = page, Shapes = d.Shapes.Count, Points = points.ToArray(), Pieces = pieces, Bounds = bounds };
		Kept.AddOrUpdate(d, kept);
		return kept;
	}

	/// <summary>
	/// A drawing painted at a point, so scaled, its axes in a muted colour; <paramref name="light"/> on a light page; the
	/// page's own colours where a chart asks for them (<paramref name="page"/>). A shape wholly outside the draw list's
	/// clip is passed over: a tree wider than the page draws only what is in sight.
	/// </summary>
	public static void Paint(CWikiChartDrawing d, Vec2 origin, float scale, Vec4 muted, bool light = false, PageInks? page = null)
	{
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		ImFontPtr font = ImGui.GetFont();
		float size = ImGui.GetFontSize() * TextScale;
		Painted painted = Prepared(d, scale, muted, light, page);
		Vec2[] q = painted.Points;
		Vec2 clipMin = draw.GetClipRectMin() - origin, clipMax = draw.GetClipRectMax() - origin;
		for (int k = 0; k < d.Shapes.Count; k++)
		{
			CWikiShape s = d.Shapes[k];
			(Vec2 low, Vec2 high) = painted.Bounds[k];
			if (high.X < clipMin.X || low.X > clipMax.X || high.Y < clipMin.Y || low.Y > clipMax.Y)
			{
				continue;
			}
			(int from, int count, uint colour, float thick) = painted.Pieces[k];
			switch (s.Kind)
			{
				case EWikiShapeKind.Line:
				{
					for (int i = from; i + 1 < from + count; i++)
					{
						Vec2 a = origin + q[i], b = origin + q[i + 1];
						if (s.Dashed)
						{
							Dashes(draw, a, b, colour, thick, 3 * scale);
						}
						else
						{
							draw.AddLine(a, b, colour, thick);
						}
					}
					break;
				}
				case EWikiShapeKind.Rect:
				{
					Vec2 min = origin + q[from], max = origin + q[from + 1];
					// A bar thinner than a pixel is drawn one wide, so that a day's figure is never lost between pixels.
					if (max.X - min.X < 1)
					{
						max.X = min.X + 1;
					}
					draw.AddRectFilled(min, max, colour);
					break;
				}
				case EWikiShapeKind.Polygon:
				{
					if (s.Strip)
					{
						// Its pieces meet edge to edge: without the library's soft edges, which would leave a faint seam between them.
						ImDrawListFlags flags = draw.Flags;
						draw.Flags = flags & ~ImDrawListFlags.AntiAliasedFill;
						int n = s.Points.Length / 4;
						for (int i = 0; i + 1 < n; i++)
						{
							int j = 2 * n - 1 - i;
							_moved[0] = origin + q[from + i];
							_moved[1] = origin + q[from + i + 1];
							_moved[2] = origin + q[from + j - 1];
							_moved[3] = origin + q[from + j];
							draw.AddConvexPolyFilled(ref _moved[0], 4, colour);
						}
						draw.Flags = flags;
					}
					else if (count > 0)
					{
						if (_moved.Length < count)
						{
							_moved = new Vec2[Math.Max(count, 2 * _moved.Length)];
						}
						for (int i = 0; i < count; i++)
						{
							_moved[i] = origin + q[from + i];
						}
						draw.AddConvexPolyFilled(ref _moved[0], count, colour);
					}
					break;
				}
				case EWikiShapeKind.Text:
				{
					string text = s.Text ?? "";
					ImFontPtr face = s.Bold && CImGuiTypeface.Wiki(EWikiFont.Bold) is { } bold ? bold : font;
					float wide = face.CalcTextSizeA(size, float.MaxValue, 0, text).X;
					Vec2 at = origin + q[from];
					at.X -= s.Anchor switch { EWikiAnchor.Middle => wide / 2, EWikiAnchor.End => wide, _ => 0 };
					// The point is the baseline's; a line's top is some four-fifths of its size above it.
					at.Y -= size * 0.8f;
					draw.AddText(face, size, at, colour, text);
					break;
				}
			}
		}
	}

	/// <summary>A sparkline in a box at a point: its line in the text's colour, a little faint, its last point a red dot.</summary>
	public static void Spark(CWikiSpark spark, Vec2 at, float width, float height)
	{
		double[] p = spark.Points(width, height);
		if (p.Length < 2)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vec4 text = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
		uint line = ImGui.ColorConvertFloat4ToU32(text with { W = 0.75f });
		for (int i = 0; i + 3 < p.Length; i += 2)
		{
			draw.AddLine(at + new Vec2((float)p[i], (float)p[i + 1]), at + new Vec2((float)p[i + 2], (float)p[i + 3]), line, 1.2f);
		}
		draw.AddCircleFilled(at + new Vec2((float)p[^2], (float)p[^1]), 2.2f, ImGui.ColorConvertFloat4ToU32(ImGui.ColorConvertU32ToFloat4(Sides[0])));
	}

	/// <summary>A dashed line, dashes and gaps of one length.</summary>
	private static void Dashes(ImDrawListPtr draw, Vec2 a, Vec2 b, uint colour, float thick, float dash)
	{
		float length = Vec2.Distance(a, b);
		if (length < 0.5f)
		{
			return;
		}
		Vec2 step = (b - a) / length;
		for (float t = 0; t < length; t += 2 * dash)
		{
			draw.AddLine(a + step * t, a + step * Math.Min(length, t + dash), colour, thick);
		}
	}

	/// <summary>A shape's colour on the window's page: the grid's and the shades' white on a dark one, black on a light one.</summary>
	private static uint Colour(CWikiShape s, Vec4 muted, bool light, PageInks? page)
	{
		float alpha = (float)Math.Clamp(s.Alpha, 0, 1);
		Vec4 text = ImGui.GetStyle().Colors[(int)ImGuiCol.Text];
		float ground = light ? 0f : 1f;
		Vec4 colour = s.Ink switch
		{
			EWikiInk.Grid => new Vec4(ground, ground, ground, 0.12f * alpha),
			EWikiInk.Base => new Vec4(text.X, text.Y, text.Z, 0.75f * alpha),
			EWikiInk.Axis => muted with { W = alpha },
			EWikiInk.Ink => text with { W = alpha },
			EWikiInk.Side => ImGui.ColorConvertU32ToFloat4(Sides[Math.Abs(s.Colour) % Sides.Length]) with { W = alpha },
			EWikiInk.Rgb => new Vec4((s.Colour >> 16 & 0xFF) / 255f, (s.Colour >> 8 & 0xFF) / 255f, (s.Colour & 0xFF) / 255f, alpha),
			EWikiInk.Shade => new Vec4(ground, ground, ground, Math.Min(1f, 0.07f * (float)s.Alpha)),
			EWikiInk.Level => (light ? LightLevels : Levels)[Math.Clamp(s.Colour, 0, Levels.Length - 1)],
			EWikiInk.Heading => (page?.Heading ?? text) with { W = (page?.Heading ?? text).W * alpha },
			EWikiInk.Link => (page?.Link ?? ImGui.ColorConvertU32ToFloat4(Sides[1])) with { W = alpha },
			EWikiInk.Ground => page?.Ground ?? new Vec4(ground, ground, ground, 0.06f),
			EWikiInk.Tint => Tint(s.Colour, light),
			_ => text,
		};
		return ImGui.ColorConvertFloat4ToU32(colour);
	}

	/// <summary>
	/// The hues an order of battle's boxes are tinted with by the kind of unit each stands for (<see cref="EWikiUnitTint"/>,
	/// from <see cref="EWikiUnitTint.Headquarters"/>): a warm gold for a headquarters (#c9a03c), green for a land unit
	/// (#609640), blue for a fleet (#3d6fb6), sky for an air wing (#38aac8).
	/// </summary>
	private static readonly Vec4[] TintHues =
	{
		new(0xc9 / 255f, 0xa0 / 255f, 0x3c / 255f, 1f), new(0x60 / 255f, 0x96 / 255f, 0x40 / 255f, 1f), new(0x3d / 255f, 0x6f / 255f, 0xb6 / 255f, 1f), new(0x38 / 255f, 0xaa / 255f, 0xc8 / 255f, 1f),
	};

	/// <summary>
	/// A kind's tint as the window lays it over a box's ground: its hue as a faint wash, a little stronger on a dark page,
	/// where a wash shows less - slight either way, so that the words in the box read as they did. The saved page's too.
	/// </summary>
	public static Vec4 Tint(int tint, bool light) => TintHues[Math.Clamp(tint - 1, 0, TintHues.Length - 1)] with { W = light ? 0.18f : 0.24f };
}
