using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A window kept on the screen (<c>docs/mechanics/uilanguage.md</c>, section 11.3, <c>place</c>'s <c>keep</c>): moved in as
/// far as it crosses the screen less these edges, and where it is larger than what is left, as large as that and no larger -
/// it is laid out again so, what scrolls or shrinks in it giving way.
/// </summary>
public static class CUiKeep
{
	/// <param name="above">More room kept at the top: a deck's strips over its top card.</param>
	public static CUiRect Held(CUiRect rect, CUiRect screen, CUiEdges edges, double above = 0)
	{
		(double x, double w) = Axis(rect.X, rect.W, screen.X + edges.Left, screen.Right - edges.Right);
		(double y, double h) = Axis(rect.Y, rect.H, screen.Y + edges.Top + above, screen.Bottom - edges.Bottom);
		return new CUiRect(x, y, w, h);
	}

	/// <summary>The edges a place's <c>keep</c> gives; null where it gives none.</summary>
	public static CUiEdges? Of(CUiProps? place, CUiLook look)
	{
		return place?.Get("keep")?.Edges() is { } four
			? new CUiEdges(look.NumberOf(four[0]), look.NumberOf(four[1]), look.NumberOf(four[2]), look.NumberOf(four[3])) : null;
	}

	/// <summary>The far edge is brought in first and the near one last: where both are crossed the near one shows.</summary>
	private static (double Start, double Size) Axis(double start, double size, double least, double most)
	{
		double held = System.Math.Min(size, System.Math.Max(0, most - least));
		return (System.Math.Max(least, System.Math.Min(start, most - held)), held);
	}
}
