using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Interface.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// What a Wiki map scene draws over its land, on ImGui's draw list over the picture of its fills and borders
/// (<c>docs/mechanics/wiki.md</c>, section 5a): paths as lines, arrows as lines with heads, markers as the game's counter
/// sprites stacked at their point, labels as words - sized in map pixels, so that they grow with the block - every layer of
/// those kinds in order, and nothing for a layer of a kind it does not know. Sharp at any size; clipped to the block.
/// </summary>
public static class CWikiMapOverlay
{
	/// <summary>
	/// Draws a moment's overlays over its picture at <paramref name="at"/>, <paramref name="size"/> on the screen, of which
	/// <paramref name="visible"/> is the part of the scene's view in sight, in its texels from its north-western corner. A
	/// marker's counter is found by <paramref name="picture"/> (<c>GFX_counter_</c> and its unit type); a sprite not found is
	/// a plain mark.
	/// </summary>
	public static void Draw(ImDrawListPtr draw, CWikiMapScene scene, CWikiMapMoment moment, Vec2 at, Vec2 size, Rect2 visible, float em,
		Func<string, Texture2D?> picture)
	{
		CWikiMapView view = scene.View;
		Vec2 Screen(CWikiMapPoint point)
		{
			// The point's map pixel's centre, y counting north, as the view's texels count from its north-western corner.
			float x = point.X - view.X + 0.5f, y = view.Y + view.Height - 1 - point.Y + 0.5f;
			return at + new Vec2((x - visible.Position.X) / visible.Size.X * size.X, (y - visible.Position.Y) / visible.Size.Y * size.Y);
		}
		float pixelsPerMap = size.X / Math.Max(visible.Size.X, 1e-3f);
		draw.PushClipRect(at, at + size, true);
		var stacks = new Dictionary<(int, int), int>();
		foreach (CWikiMapLayer layer in scene.LayersOf(moment))
		{
			switch (layer)
			{
				case CWikiMapItems<CWikiMapPath> paths:
					foreach (CWikiMapPath path in paths.Items.Where(p => p.Points.Count > 1))
					{
						uint colour = Colour(path.Shade, path.Faint ? 0.45f : 0.95f);
						Vec2[] points = path.Points.Select(Screen).ToArray();
						draw.AddPolyline(ref points[0], points.Length, colour, ImDrawFlags.None, 2.5f * em);
					}
					break;
				case CWikiMapItems<CWikiMapArrow> arrows:
					foreach (CWikiMapArrow arrow in arrows.Items)
					{
						Arrow(draw, Screen(arrow.From), Screen(arrow.To), arrow.Style, Colour(arrow.Shade, 0.95f), em);
					}
					break;
				case CWikiMapItems<CWikiMapMarker> markers:
					foreach (CWikiMapMarker marker in markers.Items)
					{
						var key = (marker.At.X, marker.At.Y);
						int below = stacks.TryGetValue(key, out int n) ? n : 0;
						stacks[key] = below + 1;
						Marker(draw, Screen(marker.At) - new Vec2(0, 3 * em * below), marker, em, picture);
					}
					break;
				case CWikiMapItems<CWikiMapLabel> labels:
					foreach (CWikiMapLabel label in labels.Items.Where(l => l.Text.Length > 0))
					{
						Label(draw, Screen(label.At), label, pixelsPerMap);
					}
					break;
			}
		}
		draw.PopClipRect();
	}

	private static uint Colour(CWikiMapShade shade, float alpha)
	{
		(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
		return ImGui.GetColorU32(new Vec4(r / 255f, g / 255f, b / 255f, alpha));
	}

	private static readonly uint Ink = 0xFF101010;

	/// <summary>An advance a broad line, a retreat a broken one, an attack a short sharp one; each with a head at its end.</summary>
	private static void Arrow(ImDrawListPtr draw, Vec2 from, Vec2 to, EWikiMapArrowStyle style, uint colour, float em)
	{
		Vec2 along = to - from;
		float length = along.Length();
		if (length < 1)
		{
			return;
		}
		Vec2 unit = along / length, across = new(-unit.Y, unit.X);
		float thick = (style == EWikiMapArrowStyle.Advance ? 4f : 2.5f) * em, head = (style == EWikiMapArrowStyle.Attack ? 8f : 11f) * em;
		Vec2 neck = to - unit * Math.Min(head, length);
		if (style == EWikiMapArrowStyle.Retreat)
		{
			float dash = 6 * em;
			for (float s = 0; s < length - head; s += dash * 2)
			{
				draw.AddLine(from + unit * s, from + unit * Math.Min(s + dash, length - head), colour, thick);
			}
		}
		else
		{
			draw.AddLine(from, neck, colour, thick);
		}
		draw.AddTriangleFilled(to, neck + across * head * 0.55f, neck - across * head * 0.55f, colour);
		draw.AddTriangle(to, neck + across * head * 0.55f, neck - across * head * 0.55f, Ink, 1f);
	}

	/// <summary>A counter: a plate in its side's shade with the unit type's sprite on it, or a dot for a plain mark; its words under it.</summary>
	private static void Marker(ImDrawListPtr draw, Vec2 centre, CWikiMapMarker marker, float em, Func<string, Texture2D?> picture)
	{
		uint shade = Colour(marker.Shade, 1f);
		Vec2 bottom = centre;
		if (marker.Type.Length > 0 && picture(CCounterText.ListSprite + marker.Type) is { } sprite)
		{
			float height = 16 * em, width = height * sprite.GetWidth() / Math.Max(1, sprite.GetHeight());
			Vec2 min = centre - new Vec2(width, height) / 2, max = centre + new Vec2(width, height) / 2;
			draw.AddRectFilled(min, max, shade);
			draw.AddImage(ImGuiGodot.ImGuiGD.BindTexture(sprite), min, max);
			draw.AddRect(min, max, Ink);
			bottom = new Vec2(centre.X, max.Y);
		}
		else
		{
			float radius = 4 * em;
			draw.AddCircleFilled(centre, radius, shade);
			draw.AddCircle(centre, radius, Ink);
			bottom = centre + new Vec2(0, radius);
		}
		if (marker.Label.Length > 0)
		{
			Vec2 wide = ImGui.CalcTextSize(marker.Label);
			Vec2 corner = bottom + new Vec2(-wide.X / 2, 1);
			draw.AddRectFilled(corner - new Vec2(2, 0), corner + wide + new Vec2(2, 0), 0xC0101010);
			draw.AddText(corner, 0xFFFFFFFF, marker.Label);
		}
	}

	/// <summary>Words centred on their point, a capital letter <see cref="CWikiMapLabel.Height"/> map pixels high - the window's text at 0 - level, edged dark.</summary>
	private static void Label(ImDrawListPtr draw, Vec2 centre, CWikiMapLabel label, float pixelsPerMap)
	{
		ImFontPtr font = ImGui.GetFont();
		// A capital stands about seven tenths of the font's size.
		float fontSize = label.Height > 0 ? label.Height * pixelsPerMap / 0.7f : ImGui.GetFontSize();
		Vec2 wide = font.CalcTextSizeA(fontSize, float.MaxValue, 0, label.Text);
		Vec2 corner = centre - wide / 2;
		foreach (Vec2 by in new[] { new Vec2(-1, 0), new Vec2(1, 0), new Vec2(0, -1), new Vec2(0, 1) })
		{
			draw.AddText(font, fontSize, corner + by, 0xE0101010, label.Text);
		}
		draw.AddText(font, fontSize, corner, 0xFFFFFFFF, label.Text);
	}
}
