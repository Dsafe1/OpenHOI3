using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;

namespace OpenHOI3.Gui;

/// <summary>
/// A built-in style drawn straight onto a canvas item at any size, by the rules <see cref="CBuiltInPainter"/> paints a
/// picture by: the border all round, never more than half the shorter side; inside it nothing for a hollow style, else
/// the fill, lighter by half the gradient at the top and darker by half at the foot; and the bevel on the first and last
/// row and column inside the border. For what is sized as it is drawn - a tooltip's table - where a picture painted for
/// one size would be scaled, border and all (<c>docs/mechanics/builtin.md</c>, sections 4 and 8).
/// </summary>
public static class CBuiltInDraw
{
	public static void Draw(CanvasItem item, Rect2 rect, CBuiltInStyle style)
	{
		if (rect.Size.X <= 0f || rect.Size.Y <= 0f)
		{
			return;
		}
		float edge = Mathf.Min(style.BorderWidth, Mathf.Floor((Mathf.Min(rect.Size.X, rect.Size.Y) + 1f) / 2f));
		Rect2 inner = rect.Grow(-edge);
		Color fill = style.Fill.ToGodot();
		if (!style.Hollow && fill.A > 0f && inner.Size.X > 0f && inner.Size.Y > 0f)
		{
			Color top = Shade(fill, 1f + style.Gradient * 0.5f);
			Color foot = Shade(fill, 1f - style.Gradient * 0.5f);
			if (style.Gradient == 0f)
			{
				item.DrawRect(inner, fill);
			}
			else
			{
				item.DrawPolygon(
					new[] { inner.Position, new Vector2(inner.End.X, inner.Position.Y), inner.End, new Vector2(inner.Position.X, inner.End.Y) },
					new[] { top, top, foot, foot });
			}
			if (style.Bevel != 0f && inner.Size.X >= 2f && inner.Size.Y >= 2f)
			{
				Color light = Shade(fill, 1f + style.Gradient * 0.5f + style.Bevel);
				Color dark = Shade(fill, 1f - style.Gradient * 0.5f - style.Bevel);
				item.DrawRect(new Rect2(inner.Position, new Vector2(inner.Size.X, 1f)), light);
				item.DrawRect(new Rect2(inner.Position, new Vector2(1f, inner.Size.Y)), light);
				item.DrawRect(new Rect2(inner.Position.X, inner.End.Y - 1f, inner.Size.X, 1f), dark);
				item.DrawRect(new Rect2(inner.End.X - 1f, inner.Position.Y, 1f, inner.Size.Y), dark);
			}
		}
		Color border = style.Border.ToGodot();
		if (edge > 0f && border.A > 0f)
		{
			item.DrawRect(new Rect2(rect.Position, new Vector2(rect.Size.X, edge)), border);
			item.DrawRect(new Rect2(rect.Position.X, rect.End.Y - edge, rect.Size.X, edge), border);
			item.DrawRect(new Rect2(rect.Position.X, rect.Position.Y + edge, edge, rect.Size.Y - 2f * edge), border);
			item.DrawRect(new Rect2(rect.End.X - edge, rect.Position.Y + edge, edge, rect.Size.Y - 2f * edge), border);
		}
	}

	private static Color Shade(Color colour, float by)
	{
		return new Color(Mathf.Clamp(colour.R * by, 0f, 1f), Mathf.Clamp(colour.G * by, 0f, 1f), Mathf.Clamp(colour.B * by, 0f, 1f), colour.A);
	}
}
