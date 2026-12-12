using System;
using OpenHOI3.Sim;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// Paints a built-in element's picture: a rectangle in a style, as rows of red, green, blue and alpha bytes from the
/// top left. See <c>docs/mechanics/builtin.md</c>, section 4.
/// </summary>
public static class CBuiltInPainter
{
	/// <summary>How much darker than its fill an element's border is where the element gave its own colour.</summary>
	public const float OwnBorderShade = 0.45f;

	/// <summary>
	/// A raised border's shadow, from the outermost pixel in: black at these alphas - the original's leader trait filter
	/// (<c>leader_trait_filter_bg</c>) read pixel by pixel. Where the shadow turns a corner, the two alphas multiply.
	/// </summary>
	private static readonly byte[] ShadowAlpha = { 24, 72, 145 };

	/// <summary>
	/// Its rim inside the shadow, four pixels, each the fill at that row times so much: on the top and the left a light
	/// line and then dark ones, on the bottom and the right a dark line, a light one and a dark one - read off the same
	/// picture, whose lines are these shares of its fill beside them.
	/// </summary>
	private static readonly float[] RimTopLeft = { 1.5f, 0.55f, 0.5f, 0.8f };
	private static readonly float[] RimBottomRight = { 0.4f, 1.5f, 0.5f, 0.8f };

	/// <summary>How far in from each side a raised border reaches: the shadow and the rim.</summary>
	public static int RaisedWidth => ShadowAlpha.Length + RimTopLeft.Length;

	/// <summary>
	/// The picture, four bytes a pixel. An element's own colour is the fill in place of the style's, and where the style
	/// has a border and is not hollow, the border is that colour darkened; a hollow style's border is the colour itself.
	/// A raised element has the raised border in place of its style's border and bevel.
	/// </summary>
	public static byte[] Paint(CBuiltInStyle style, int width, int height, CColor? colour = null, bool raised = false)
	{
		if (raised)
		{
			return PaintRaised(style, width, height, colour ?? style.Fill);
		}
		CColor fill = colour ?? style.Fill;
		CColor border = colour is { } own
			? style.Hollow ? own : new CColor(own.R * OwnBorderShade, own.G * OwnBorderShade, own.B * OwnBorderShade, own.A)
			: style.Border;
		// A border never wider than half the shorter side: a thin element is all border.
		int edge = Math.Min(style.BorderWidth, (Math.Min(width, height) + 1) / 2);
		var pixels = new byte[width * height * 4];
		for (int y = 0; y < height; y++)
		{
			// Lighter by half the gradient at the top, darker by half at the foot.
			float along = height > 1 ? (float)y / (height - 1) : 0.5f;
			float shade = 1f + style.Gradient * (0.5f - along);
			for (int x = 0; x < width; x++)
			{
				CColor pixel;
				if (x < edge || y < edge || x >= width - edge || y >= height - edge)
				{
					pixel = border;
				}
				else if (style.Hollow)
				{
					continue;
				}
				else
				{
					float lit = shade;
					// The bevel: the first row and column inside the border one way, the last the other.
					if (style.Bevel != 0f)
					{
						if (y == edge || x == edge)
						{
							lit += style.Bevel;
						}
						else if (y == height - edge - 1 || x == width - edge - 1)
						{
							lit -= style.Bevel;
						}
					}
					pixel = new CColor(fill.R * lit, fill.G * lit, fill.B * lit, fill.A);
				}
				int at = (y * width + x) * 4;
				pixels[at] = Byte(pixel.R);
				pixels[at + 1] = Byte(pixel.G);
				pixels[at + 2] = Byte(pixel.B);
				pixels[at + 3] = Byte(pixel.A);
			}
		}
		return pixels;
	}

	/// <summary>
	/// A raised element: the shadow on its outermost pixels, the rim inside it, and the fill with the style's gradient,
	/// which the rim follows - each rim pixel is the fill of its row times its share. A hollow style paints the border
	/// alone. A pixel as far from two sides takes the top's or the bottom's line, so the corners are the rows'.
	/// </summary>
	private static byte[] PaintRaised(CBuiltInStyle style, int width, int height, CColor fill)
	{
		int shadow = ShadowAlpha.Length;
		var pixels = new byte[width * height * 4];
		for (int y = 0; y < height; y++)
		{
			float along = height > 1 ? (float)y / (height - 1) : 0.5f;
			float shade = 1f + style.Gradient * (0.5f - along);
			int top = y, bottom = height - 1 - y;
			for (int x = 0; x < width; x++)
			{
				int left = x, right = width - 1 - x;
				int depth = Math.Min(Math.Min(top, bottom), Math.Min(left, right));
				CColor pixel;
				if (depth < shadow)
				{
					int across = Math.Min(left, right), down = Math.Min(top, bottom);
					float alpha = Alpha(across) * Alpha(down);
					pixel = new CColor(0f, 0f, 0f, alpha);
				}
				else if (depth < RaisedWidth)
				{
					int ring = depth - shadow;
					bool lit = top == depth || (bottom != depth && left == depth);
					float share = (lit ? RimTopLeft : RimBottomRight)[ring] * shade;
					pixel = new CColor(fill.R * share, fill.G * share, fill.B * share, fill.A);
				}
				else if (style.Hollow)
				{
					continue;
				}
				else
				{
					pixel = new CColor(fill.R * shade, fill.G * shade, fill.B * shade, fill.A);
				}
				int at = (y * width + x) * 4;
				pixels[at] = Byte(pixel.R);
				pixels[at + 1] = Byte(pixel.G);
				pixels[at + 2] = Byte(pixel.B);
				pixels[at + 3] = Byte(pixel.A);
			}
		}
		return pixels;
	}

	/// <summary>The shadow's alpha at so many pixels from a side, nought to one; solid past the shadow.</summary>
	private static float Alpha(int fromSide) => fromSide < ShadowAlpha.Length ? ShadowAlpha[fromSide] / 255f : 1f;

	private static byte Byte(float part) => (byte)Math.Clamp((int)MathF.Round(part * 255f), 0, 255);
}
