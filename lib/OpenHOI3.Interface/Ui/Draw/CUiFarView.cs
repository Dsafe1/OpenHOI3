using System;
using System.Linq;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// Where a part of a marker stands in the marker's second view, the one from far off (<c>docs/mechanics/uilanguage.md</c>,
/// section 11.7), beside the place it is laid out at, which is the near one's. **Between the two nothing is laid out or painted
/// again**: the part stands in a group of the renderer's that is moved, scaled and faded, and a plate - fills, lines, shadows and
/// glows alone - is narrowed by its renderer about its middle, its corners' cuts and its lines staying as wide as they are.
/// </summary>
/// <param name="Middle">The part's middle in the near view.</param>
/// <param name="Move">How far its middle goes for the far one.</param>
/// <param name="Narrow">For a plate, how much nearer its middle each of its sides is there.</param>
/// <param name="Scale">For anything else, how large it is there beside the near view.</param>
/// <param name="Seen">From which of the views it is seen.</param>
/// <param name="Opacity">How clear it is in the far one.</param>
public sealed record CUiFarView((double X, double Y) Middle, (double X, double Y) Move, (double X, double Y) Narrow, double Scale,
	EUiSeenFrom Seen, double Opacity)
{
	/// <summary>
	/// By which share of the way open what is seen from close by has come, and from which it begins to; and by which what is seen from
	/// far off is gone: the one is nearly away before the other shows, so that the two never lie on each other half clear.
	/// </summary>
	private const double NearFrom = 0.25, FarUntil = 0.55;

	/// <summary>Whether its sides are drawn nearer its middle.</summary>
	public bool Narrows => Narrow.X != 0 || Narrow.Y != 0;

	/// <summary>How it stands, nought being the far view and one the near.</summary>
	public CUiFarPose At(double open)
	{
		double shut = 1 - open;
		double alpha = Seen switch
		{
			EUiSeenFrom.Near => Smooth((open - NearFrom) / (1 - NearFrom)),
			EUiSeenFrom.Far => Opacity * (1 - Smooth(open / FarUntil)),
			_ => Opacity + (1 - Opacity) * open,
		};
		return new CUiFarPose(Move.X * shut, Move.Y * shut, 1 + (Scale - 1) * shut, Narrow.X * shut, Narrow.Y * shut, Math.Clamp(alpha, 0, 1));
	}

	private static double Smooth(double share)
	{
		double at = Math.Clamp(share, 0, 1);
		return at * at * (3 - 2 * at);
	}

	/// <summary>A node's, by its <c>far</c> and its <c>seen_from</c>; null for one that has neither.</summary>
	/// <param name="rect">Where the node is laid out.</param>
	/// <param name="holder">Where what it stands in is, whose upper left corner its <c>far</c>'s <c>at</c> is from.</param>
	public static CUiFarView? Of(CUiTreeNode node, CUiProps props, CUiComputedStyle style, CUiRect rect, CUiRect holder, CUiLook look)
	{
		CUiProps? far = props.Get("far")?.Block;
		EUiSeenFrom seen = props.Text("seen_from") switch { "near" => EUiSeenFrom.Near, "far" => EUiSeenFrom.Far, _ => EUiSeenFrom.Both };
		if (far is null && seen == EUiSeenFrom.Both)
		{
			return null;
		}
		(double w, double h) = Pair(far?.Get("size"), look) ?? (rect.W, rect.H);
		(double x, double y) = Pair(far?.Get("at"), look) is ({ } left, { } top)
			? (holder.X + left + w / 2, holder.Y + top + h / 2) : (rect.CentreX, rect.CentreY);
		bool plate = IsPlate(node, style);
		double scale = plate || rect.W <= 0 || rect.H <= 0 ? 1 : Math.Min(w / rect.W, h / rect.H);
		return new CUiFarView((rect.CentreX, rect.CentreY), (x - rect.CentreX, y - rect.CentreY),
			plate ? ((rect.W - w) / 2, (rect.H - h) / 2) : (0, 0), scale, seen, far?.Get("opacity") is { } opacity ? look.NumberOf(opacity) : 1);
	}

	/// <summary>Whether it draws a shape's fills, lines, shadows and glows and nothing else: what can be narrowed without being squashed.</summary>
	private static bool IsPlate(CUiTreeNode node, CUiComputedStyle style) => node.Kind.Name == "spacer" && node.Children.Count == 0
		&& style.Layers.All(layer => layer.Kind is "fill" or "line" or "shadow" or "glow" or "bar" or "none" && layer.Material.Length == 0);

	private static (double, double)? Pair(CUiValue? value, CUiLook look) =>
		value is { Items.Count: 2 } pair ? (look.NumberOf(pair.Items[0]), look.NumberOf(pair.Items[1])) : null;
}
