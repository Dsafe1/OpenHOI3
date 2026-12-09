using System;
using System.Globalization;
using System.Text;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A laid-out chart written as SVG for the saved page (<c>wiki.md</c>, section 5b), in the page's colours
/// (<see cref="CWikiHtmlColours"/>) - the light encyclopedia's on white where none are given: each shape as an element,
/// its tip as the element's title, which a browser shows on hover. A link is not followed: the saved page is one page,
/// and its other links are words too.
/// </summary>
public static class CWikiChartSvg
{
	/// <summary>The sides' colours on white: the window's red, blue, green and amber, darker.</summary>
	public static readonly string[] Sides = CWikiHtmlColours.SidesOnLight;

	/// <summary>A calendar's steps on white, from nothing to most: grey, then blues.</summary>
	public static readonly string[] Levels = CWikiHtmlColours.LevelsOnLight;

	public static string Write(CWikiChartDrawing d, string label, CWikiHtmlColours? colours = null)
	{
		CWikiHtmlColours k = colours ?? CWikiHtmlColours.Encyclopedia;
		var c = CultureInfo.InvariantCulture;
		var svg = new StringBuilder();
		svg.Append(string.Create(c, $"<svg class=\"chart\" viewBox=\"0 0 {d.Width:0.#} {d.Height:0.#}\" role=\"img\" aria-label=\"{CWikiHtml.Escape(label)}\">\n"));
		foreach (CWikiShape s in d.Shapes)
		{
			string title = s.Tip is { } tip ? "<title>" + CWikiHtml.Escape(tip) + "</title>" : "";
			switch (s.Kind)
			{
				case EWikiShapeKind.Line:
					svg.Append("<polyline fill=\"none\" stroke-linejoin=\"round\" stroke=\"").Append(Colour(s, k)).Append('"')
						.Append(string.Create(c, $" stroke-width=\"{s.Stroke:0.##}\""))
						.Append(Opacity(s, k, "stroke-opacity"))
						.Append(s.Dashed ? " stroke-dasharray=\"3 3\"" : "")
						.Append(" points=\"").Append(Points(s.Points)).Append("\">").Append(title).Append("</polyline>\n");
					break;
				case EWikiShapeKind.Polygon:
				case EWikiShapeKind.Hit:
					svg.Append("<polygon fill=\"").Append(s.Kind == EWikiShapeKind.Hit ? "transparent" : Colour(s, k)).Append('"')
						.Append(s.Kind == EWikiShapeKind.Hit ? "" : Opacity(s, k, "fill-opacity"))
						.Append(" points=\"").Append(Points(s.Points)).Append("\">").Append(title).Append("</polygon>\n");
					break;
				case EWikiShapeKind.Rect:
					svg.Append(string.Create(c, $"<rect x=\"{s.Points[0]:0.##}\" y=\"{s.Points[1]:0.##}\" width=\"{s.Points[2]:0.##}\" height=\"{s.Points[3]:0.##}\" fill=\""))
						.Append(Colour(s, k)).Append('"').Append(Opacity(s, k, "fill-opacity")).Append('>').Append(title).Append("</rect>\n");
					break;
				case EWikiShapeKind.Text:
					string anchor = s.Anchor switch { EWikiAnchor.Middle => " text-anchor=\"middle\"", EWikiAnchor.End => " text-anchor=\"end\"", _ => "" };
					string @class = s.Ink switch { EWikiInk.Axis => "axis", EWikiInk.Ink => "unit", EWikiInk.Rgb => "name", _ => "label" };
					svg.Append(string.Create(c, $"<text class=\"{@class}\" x=\"{s.Points[0]:0.#}\" y=\"{s.Points[1]:0.#}\"")).Append(anchor)
						// The axis's words and the unit coloured by the style; every other its ink's, so that it reads on a dark page.
						.Append(s.Ink is EWikiInk.Axis or EWikiInk.Ink ? "" : " fill=\"" + Colour(s, k) + "\"")
						.Append(s.Bold ? " font-weight=\"bold\"" : "")
						.Append('>').Append(CWikiHtml.Escape(s.Text ?? "")).Append(title).Append("</text>\n");
					break;
			}
		}
		svg.Append("</svg>\n");
		return svg.ToString();
	}

	/// <summary>A shape's colour on the saved page, in its colours.</summary>
	public static string Colour(CWikiShape s, CWikiHtmlColours k) => s.Ink switch
	{
		EWikiInk.Grid => k.Grid,
		EWikiInk.Base => k.Base,
		EWikiInk.Axis => k.Quiet,
		EWikiInk.Ink => k.Text,
		EWikiInk.Side => k.Sides[Math.Abs(s.Colour) % k.Sides.Length],
		EWikiInk.Rgb => "#" + (s.Colour & 0xFFFFFF).ToString("x6", CultureInfo.InvariantCulture),
		EWikiInk.Shade => k.Shade,
		EWikiInk.Level => k.Levels[Math.Clamp(s.Colour, 0, k.Levels.Length - 1)],
		EWikiInk.Heading => k.Heading,
		EWikiInk.Link => k.Link,
		EWikiInk.Ground => k.BoxGround,
		EWikiInk.Tint => k.Tints[Math.Clamp(s.Colour - 1, 0, k.Tints.Length - 1)],
		_ => k.Text,
	};

	/// <summary>How opaque a shape is drawn: a shade a light wash, its strength times its alpha; another its alpha.</summary>
	public static double Opacity(CWikiShape s, CWikiHtmlColours k) => s.Ink == EWikiInk.Shade ? Math.Min(1, k.ShadeStrength * s.Alpha) : s.Alpha;

	private static string Opacity(CWikiShape s, CWikiHtmlColours k, string attribute) =>
		Opacity(s, k) is var a && a < 1 ? string.Create(CultureInfo.InvariantCulture, $" {attribute}=\"{a:0.##}\"") : "";

	private static string Points(double[] points)
	{
		var text = new StringBuilder();
		for (int i = 0; i + 1 < points.Length; i += 2)
		{
			text.Append(string.Create(CultureInfo.InvariantCulture, $"{points[i]:0.#},{points[i + 1]:0.#} "));
		}
		return text.ToString().TrimEnd();
	}
}
