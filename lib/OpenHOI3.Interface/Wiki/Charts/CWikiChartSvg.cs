using System;
using System.Globalization;
using System.Text;

namespace OpenHOI3.Interface.Wiki.Charts;

/// <summary>
/// A laid-out chart written as SVG for the saved page (<c>wiki.md</c>, section 5b), in the page's colours on white: each
/// shape as an element, its tip as the element's title, which a browser shows on hover. A link is not followed: the saved
/// page is one page, and its other links are words too.
/// </summary>
public static class CWikiChartSvg
{
	/// <summary>The sides' colours on white: the window's red, blue, green and amber, darker.</summary>
	public static readonly string[] Sides = { "#d33a2c", "#3366cc", "#2f9e44", "#d99b0b" };

	/// <summary>A calendar's steps on white, from nothing to most: grey, then blues.</summary>
	public static readonly string[] Levels = { "#eaecf0", "#c5d3ee", "#8aa6dc", "#4a6fbf", "#203f8a" };

	public static string Write(CWikiChartDrawing d, string label)
	{
		var c = CultureInfo.InvariantCulture;
		var svg = new StringBuilder();
		svg.Append(string.Create(c, $"<svg class=\"chart\" viewBox=\"0 0 {d.Width:0.#} {d.Height:0.#}\" role=\"img\" aria-label=\"{CWikiHtml.Escape(label)}\">\n"));
		foreach (CWikiShape s in d.Shapes)
		{
			string title = s.Tip is { } tip ? "<title>" + CWikiHtml.Escape(tip) + "</title>" : "";
			switch (s.Kind)
			{
				case EWikiShapeKind.Line:
					svg.Append("<polyline fill=\"none\" stroke-linejoin=\"round\" stroke=\"").Append(Colour(s)).Append('"')
						.Append(string.Create(c, $" stroke-width=\"{s.Stroke:0.##}\""))
						.Append(Opacity(s, "stroke-opacity"))
						.Append(s.Dashed ? " stroke-dasharray=\"3 3\"" : "")
						.Append(" points=\"").Append(Points(s.Points)).Append("\">").Append(title).Append("</polyline>\n");
					break;
				case EWikiShapeKind.Polygon:
				case EWikiShapeKind.Hit:
					svg.Append("<polygon fill=\"").Append(s.Kind == EWikiShapeKind.Hit ? "transparent" : Colour(s)).Append('"')
						.Append(s.Kind == EWikiShapeKind.Hit ? "" : Opacity(s, "fill-opacity"))
						.Append(" points=\"").Append(Points(s.Points)).Append("\">").Append(title).Append("</polygon>\n");
					break;
				case EWikiShapeKind.Rect:
					svg.Append(string.Create(c, $"<rect x=\"{s.Points[0]:0.##}\" y=\"{s.Points[1]:0.##}\" width=\"{s.Points[2]:0.##}\" height=\"{s.Points[3]:0.##}\" fill=\""))
						.Append(Colour(s)).Append('"').Append(Opacity(s, "fill-opacity")).Append('>').Append(title).Append("</rect>\n");
					break;
				case EWikiShapeKind.Text:
					string anchor = s.Anchor switch { EWikiAnchor.Middle => " text-anchor=\"middle\"", EWikiAnchor.End => " text-anchor=\"end\"", _ => "" };
					string @class = s.Ink switch { EWikiInk.Axis => "axis", EWikiInk.Ink => "unit", EWikiInk.Rgb => "name", _ => "label" };
					svg.Append(string.Create(c, $"<text class=\"{@class}\" x=\"{s.Points[0]:0.#}\" y=\"{s.Points[1]:0.#}\"")).Append(anchor)
						.Append(s.Ink is EWikiInk.Side or EWikiInk.Rgb or EWikiInk.Link ? " fill=\"" + Colour(s) + "\"" : "")
						.Append(s.Bold ? " font-weight=\"bold\"" : "")
						.Append('>').Append(CWikiHtml.Escape(s.Text ?? "")).Append(title).Append("</text>\n");
					break;
			}
		}
		svg.Append("</svg>\n");
		return svg.ToString();
	}

	/// <summary>A shape's colour on the saved page's white.</summary>
	public static string Colour(CWikiShape s) => s.Ink switch
	{
		EWikiInk.Grid => "#e2e4e8",
		EWikiInk.Base => "#54595d",
		EWikiInk.Axis => "#72777d",
		EWikiInk.Ink => "#202122",
		EWikiInk.Side => Sides[Math.Abs(s.Colour) % Sides.Length],
		EWikiInk.Rgb => "#" + (s.Colour & 0xFFFFFF).ToString("x6", CultureInfo.InvariantCulture),
		EWikiInk.Shade => "#a2a9b1",
		EWikiInk.Level => Levels[Math.Clamp(s.Colour, 0, Levels.Length - 1)],
		EWikiInk.Heading => "#54595d",
		EWikiInk.Link => "#3366cc",
		EWikiInk.Ground => "#f8f9fa",
		_ => "#202122",
	};

	/// <summary>How opaque a shape is drawn: a shade a light wash, its strength times its alpha; another its alpha.</summary>
	public static double Opacity(CWikiShape s) => s.Ink == EWikiInk.Shade ? Math.Min(1, 0.14 * s.Alpha) : s.Alpha;

	private static string Opacity(CWikiShape s, string attribute) =>
		Opacity(s) is var a && a < 1 ? string.Create(CultureInfo.InvariantCulture, $" {attribute}=\"{a:0.##}\"") : "";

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
