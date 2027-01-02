using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Shapes;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Check;

/// <summary>
/// How well words stand out from what lies under them (<c>docs/uicheck.md</c>, section 5), read off a display list: at the start
/// and the middle of each text's box every plate, material and gradient painted before it is laid over the next, on the
/// theme's <c>page</c> where nothing covers all, and the two set beside each other by WCAG's contrast ratio - 21 for black on
/// white, 1 for none. A guide and a note, no more: a picture's own light is not known here, a material is taken for its
/// layer's colour, and a row is laid out by itself, on the page.
/// </summary>
public static class CUiContrast
{
	public static List<CUiFinding> Read(CUiTree tree, CUiDrawList list, CUiLook look, double least, string state = "")
	{
		var findings = new List<CUiFinding>();
		var under = new List<CUiDrawCommand>();
		CUiRgba page = look.Has("colour", "page") ? look.Colour("page") with { A = 1 } : CUiRgba.Black;
		foreach (CUiDrawCommand command in list.Commands)
		{
			switch (command)
			{
				case CUiDrawPolygon { Blend: "mix" } or CUiDrawMaterial { Blend: "mix" }:
					under.Add(command);
					break;
				case CUiDrawText text when text.Text.Trim().Length > 0 && text.Colour.A > 0.05:
				{
					CUiTreeNode node = tree.Nodes[text.Node];
					double worst = double.MaxValue;
					string on = "";
					foreach (double share in new[] { 0.08, 0.5 })
					{
						double x = text.Box.Left + text.Box.W * share, y = text.Box.CentreY;
						CUiRgba ground = page;
						foreach (CUiDrawCommand painted in under)
						{
							ground = Over(ground, At(painted, x, y));
						}
						double ratio = Ratio(Over(ground, text.Colour), ground);
						if (ratio < worst)
						{
							(worst, on) = (ratio, ground.ToString());
						}
					}
					if (worst < least)
					{
						string called = node.Name.Length > 0 ? node.Name : $"'{(text.Text.Length > 24 ? text.Text[..24] : text.Text)}'";
						findings.Add(new CUiFinding(EUiFinding.HardToRead, tree.Window, node.Name,
							$"{called} in {text.Colour} on {on}{(node.Ground.Length > 0 ? $" ({node.Ground})" : "")}{(state.Length > 0 ? $", {state}" : "")}: a contrast of "
							+ worst.ToString("0.0", CultureInfo.InvariantCulture)) { File = node.File, Line = node.Line });
					}
					break;
				}
			}
		}
		return findings;
	}

	/// <summary>The colour a command paints at a point; clear where it does not reach.</summary>
	private static CUiRgba At(CUiDrawCommand painted, double x, double y)
	{
		switch (painted)
		{
			case CUiDrawMaterial material:
				return material.Sprite.Length == 0 && CUiPolygon.Contains(material.Shape.Outline(material.Rect), x, y) ? material.Base.TimesAlpha(material.Alpha) : CUiRgba.Clear;
			case CUiDrawPolygon polygon when CUiPolygon.Contains(polygon.Points, x, y):
				if (polygon.GradientFrom is not { } from || polygon.GradientTo is not { } to)
				{
					return polygon.Colour;
				}
				double dx = to.Point.X - from.Point.X, dy = to.Point.Y - from.Point.Y, long_ = dx * dx + dy * dy;
				return CUiRgba.Mix(from.Colour, to.Colour, long_ <= 0 ? 0 : Math.Clamp(((x - from.Point.X) * dx + (y - from.Point.Y) * dy) / long_, 0, 1));
			default:
				return CUiRgba.Clear;
		}
	}

	private static CUiRgba Over(CUiRgba under, CUiRgba over) => new(under.R + (over.R - under.R) * over.A, under.G + (over.G - under.G) * over.A,
		under.B + (over.B - under.B) * over.A, 1);

	/// <summary>WCAG 2's contrast ratio of two opaque colours.</summary>
	public static double Ratio(CUiRgba a, CUiRgba b)
	{
		double first = Luminance(a), second = Luminance(b);
		return (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05);
	}

	private static double Luminance(CUiRgba colour)
	{
		static double Linear(double part) => part <= 0.04045 ? part / 12.92 : Math.Pow((part + 0.055) / 1.055, 2.4);
		return 0.2126 * Linear(colour.R) + 0.7152 * Linear(colour.G) + 0.0722 * Linear(colour.B);
	}
}
