using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Text;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A moment's overlays as an SVG laid over a saved page's painted map (<c>docs/mechanics/wiki.md</c>, sections 5 and 5a):
/// arrows as the window draws them (<see cref="CWikiMapShapes"/>), each counter a plate in its side's shade - the page
/// carries no counter sprite - fanned in its stack with the stack's words under it, and the labels, white edged dark, their
/// capitals their height in map pixels. Paths a line each. The same picture's pixels as the painted map, which it is
/// stretched over.
/// </summary>
public static class CWikiMapSvg
{
	/// <summary>
	/// The most a counter's height is in a picture of a saved page, in its width: a sixteenth, some 20 pixels in the
	/// infobox; the least half that, as stacks close together leave room for (<see cref="CWikiMapShapes.CounterHeight"/>).
	/// </summary>
	public const int CounterShare = 16;

	/// <summary>A counter's width over its height: the base game's far counter's plate.</summary>
	public const float CounterAspect = 1.5f;

	/// <summary>The overlays of a moment over a picture of its scene's view so large, or an empty text where it has none.</summary>
	public static string Overlay(CWikiMapScene scene, CWikiMapMoment moment, int width, int height)
	{
		CWikiMapView view = scene.View;
		if (view.Width <= 0 || view.Height <= 0)
		{
			return "";
		}
		float perX = (float)width / view.Width, perY = (float)height / view.Height;
		Vector2 Place(CWikiMapPoint point) =>
			new((point.X - view.X + 0.5f) * perX, (view.Y + view.Height - 1 - point.Y + 0.5f) * perY);
		var under = new StringBuilder();
		var counters = new StringBuilder();
		var over = new StringBuilder();
		List<CWikiMapLayer> layers = scene.LayersOf(moment).ToList();
		List<Vector2> stacks = layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).Select(m => Place(m.At)).Distinct().ToList();
		float counter = CWikiMapShapes.CounterHeight(stacks, perX, (float)width / CounterShare / 2, (float)width / CounterShare);
		foreach (CWikiMapLayer layer in layers)
		{
			switch (layer)
			{
				case CWikiMapItems<CWikiMapPath> paths:
					foreach (CWikiMapPath path in paths.Items.Where(p => p.Points.Count > 1))
					{
						under.Append("<polyline fill=\"none\" stroke-linejoin=\"round\" stroke=\"").Append(Hex(path.Shade)).Append(F($"\" stroke-width=\"{counter * 0.12f:0.#}\""))
							.Append(path.Faint ? " stroke-opacity=\"0.45\"" : "").Append(" points=\"").Append(Points(path.Points.Select(Place))).Append("\"/>");
					}
					break;
				case CWikiMapItems<CWikiMapArrow> arrows:
					foreach (CWikiMapArrow arrow in arrows.Items)
					{
						foreach (Vector2[] shape in CWikiMapShapes.Arrow(Place(arrow.From), Place(arrow.To), arrow.Style, counter))
						{
							under.Append("<polygon fill=\"").Append(Hex(arrow.Shade)).Append(F($"\" stroke=\"#111\" stroke-width=\"{Math.Max(1f, counter * 0.06f):0.#}\" stroke-linejoin=\"round\" points=\""))
								.Append(Points(shape)).Append("\"/>");
						}
					}
					break;
				case CWikiMapItems<CWikiMapMarker> markers:
					foreach (var stack in markers.Items.GroupBy(m => (m.At.X, m.At.Y, m.Shade)))
					{
						List<CWikiMapMarker> all = stack.ToList();
						int drawn = Math.Min(all.Count, CWikiMapShapes.MostFanned);
						Vector2 place = Place(all[0].At);
						Vector2[] middles = CWikiMapShapes.Fan(place, drawn, counter);
						float w = counter * CounterAspect;
						foreach (Vector2 middle in middles)
						{
							counters.Append(F($"<rect x=\"{middle.X - w / 2:0.#}\" y=\"{middle.Y - counter / 2:0.#}\" width=\"{w:0.#}\" height=\"{counter:0.#}\" fill=\"{Hex(all[0].Shade)}\" stroke=\"#111\" stroke-width=\"1\"/>"));
						}
						if (all[^1].Label.Length > 0)
						{
							float size = counter * 0.62f, top = middles[0].Y + counter / 2 + 1;
							over.Append(F($"<text x=\"{place.X:0.#}\" y=\"{top + size * 0.92f:0.#}\" font-size=\"{size:0.#}\" text-anchor=\"middle\" font-weight=\"bold\" fill=\"#fff\" stroke=\"#111\" stroke-width=\"{size * 0.25f:0.#}\" paint-order=\"stroke\">"))
								.Append(CWikiHtml.Escape(all[^1].Label)).Append("</text>");
						}
					}
					break;
				case CWikiMapItems<CWikiMapLabel> labels:
					foreach (CWikiMapLabel label in labels.Items.Where(l => l.Text.Length > 0 && l.Height > 0))
					{
						Vector2 at = Place(label.At);
						// A capital some seven tenths of the font's size; the line's foot half a capital under the middle.
						float size = label.Height * perY / 0.7f;
						over.Append(F($"<text x=\"{at.X:0.#}\" y=\"{at.Y + size * 0.35f:0.#}\" font-size=\"{size:0.#}\" text-anchor=\"middle\" font-weight=\"bold\" fill=\"#fff\" stroke=\"#111\" stroke-width=\"{size * 0.16f:0.#}\" paint-order=\"stroke\" stroke-linejoin=\"round\""))
							.Append(label.Angle != 0 ? F($" transform=\"rotate({-label.Angle} {at.X:0.#} {at.Y:0.#})\"") : "").Append('>')
							.Append(CWikiHtml.Escape(label.Text)).Append("</text>");
					}
					break;
			}
		}
		if (under.Length + counters.Length + over.Length == 0)
		{
			return "";
		}
		return F($"<svg viewBox=\"0 0 {width} {height}\" preserveAspectRatio=\"none\" font-family=\"Liberation Sans, Arial, sans-serif\" aria-hidden=\"true\">")
			+ under + counters + over + "</svg>";
	}

	private static string F(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

	private static string Hex(CWikiMapShade shade)
	{
		(byte r, byte g, byte b) = CWikiMapPainter.Colour(shade);
		return $"#{r:x2}{g:x2}{b:x2}";
	}

	private static string Points(IEnumerable<Vector2> points) =>
		string.Join(" ", points.Select(p => F($"{p.X:0.#},{p.Y:0.#}")));
}
