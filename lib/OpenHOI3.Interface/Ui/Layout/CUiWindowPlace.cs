using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// Where a declared window stands (<c>docs/mechanics/uilanguage.md</c>, sections 11.2 and 11.3): its <c>place</c>'s
/// <c>left</c>, <c>right</c>, <c>top</c>, <c>bottom</c>, <c>width</c>, <c>height</c> and <c>centre</c> - lengths, anchors
/// and expressions, a share being of the screen - and where it gives none on an axis, its <c>host</c> rectangle's edge:
/// where the <c>.gui</c> file and the screen put it. **Its size is what it declares, never the size its file gave it**: on
/// an axis its place does not size, the window is as large as layout makes it. Two edges stretch it between them; an edge
/// and a size, or a size and <c>centre</c>, place it so.
/// </summary>
public static class CUiWindowPlace
{
	/// <param name="laid">The window's own size as layout makes it, where its place does not say.</param>
	/// <param name="moved">How far from its place it was dragged.</param>
	/// <param name="above">Room kept over it, inside its <c>keep</c>: a deck's strips.</param>
	public static CUiRect Rect(CUiProps? place, CUiLook look, IUiAnchors anchors, CUiRect host, (double W, double H) laid,
		(double X, double Y) moved = default, double above = 0)
	{
		CUiRect rect = Unkept(place, look, anchors, host, laid);
		rect = rect with { X = rect.X + moved.X, Y = rect.Y + moved.Y };
		CUiRect screen = anchors.TryGet("screen", out CUiRect canvas) ? canvas : new CUiRect(0, 0, 1920, 1080);
		return CUiKeep.Of(place, look) is { } edges ? CUiKeep.Held(rect, screen, edges, above) : rect;
	}

	/// <summary>Where its place alone puts it, wherever on the screen that is.</summary>
	public static CUiRect Unkept(CUiProps? place, CUiLook look, IUiAnchors anchors, CUiRect host, (double W, double H) laid)
	{
		CUiRect screen = anchors.TryGet("screen", out CUiRect canvas) ? canvas : new CUiRect(0, 0, 1920, 1080);
		(double x, double w) = Axis(place, look, anchors, "left", "right", "width", host.X, laid.W, screen.W, screen.CentreX, 0);
		(double y, double h) = Axis(place, look, anchors, "top", "bottom", "height", host.Y, laid.H, screen.H, screen.CentreY, 1);
		return new CUiRect(x, y, w, h);
	}

	/// <summary>Whether its place says how high the window is, whatever it holds.</summary>
	public static bool SizesHeight(CUiProps? place) => place is not null && (place.Has("height") || (place.Has("top") && place.Has("bottom")));

	/// <summary>
	/// Lays a window out where its place puts it: at its own size, then at the size the place gives - **its width first**, and
	/// where the place does not size its height, that taken again from what it holds at that width: a text in a card 600 wide
	/// is as high as it wraps to there. Answers where it stands.
	/// </summary>
	/// <param name="where">Where the window stands, its root as last laid out.</param>
	/// <param name="sized">Whether that says its height whatever it holds.</param>
	/// <param name="lost">What the rounding to pixels took of the width it was given (<see cref="CUiLayout.Run"/>).</param>
	public static CUiRect Lay(CUiBox root, CUiLayoutOptions options, CUiRect screen, bool sized, System.Func<CUiRect> where, double lost = 0)
	{
		CUiLayout.Run(root, options, screen.W, screen.H, lost: lost);
		CUiRect placed = where();
		if (!sized && System.Math.Abs(placed.W - root.W) > 1e-6)
		{
			root.Width = CUiLength.Units(placed.W);
			CUiLayout.Run(root, options, placed.W, screen.H, lost: lost);
			placed = where();
		}
		if (System.Math.Abs(placed.W - root.W) > 1e-6 || System.Math.Abs(placed.H - root.H) > 1e-6)
		{
			root.Width = CUiLength.Units(placed.W);
			root.Height = CUiLength.Units(placed.H);
			CUiLayout.Run(root, options, placed.W, placed.H, lost: lost);
		}
		return placed;
	}

	private static (double Start, double Size) Axis(CUiProps? place, CUiLook look, IUiAnchors anchors, string startKey, string endKey,
		string sizeKey, double hostStart, double laid, double screen, double middle, int item)
	{
		double? Figure(string key) => place?.Get(key) is { } value ? look.LengthOf(value, anchors).Of(screen) : null;
		double? start = Figure(startKey), end = Figure(endKey), size = Figure(sizeKey);
		if (start is { } s && end is { } e)
		{
			return (s, e - s);
		}
		double length = size ?? laid;
		if (start is { } first)
		{
			return (first, length);
		}
		if (end is { } last)
		{
			return (last - length, length);
		}
		CUiValue? centre = place?.Get("centre");
		if (centre is { Form: EUiValueForm.List, Items.Count: 2 } pair)
		{
			return (About(look.NumberOf(pair.Items[item]), length), length);
		}
		if (centre?.IsTrue == true)
		{
			return (About(middle, length), length);
		}
		return (hostStart, length);
	}

	/// <summary>
	/// Where a window so long begins about a middle. One an odd number of units long falls halfway between two pixels, and which of them it was drawn on
	/// hung on the last bits of its motion's end: one opening of it stood a pixel over the next. Such a one goes to the
	/// lower, or the right, as every edge does (section 10.1: a half goes up).
	/// </summary>
	private static double About(double middle, double length)
	{
		double start = middle - length / 2, whole = System.Math.Floor(start);
		return System.Math.Abs(start - whole - 0.5) < 1e-3 ? whole + 1 : start;
	}
}
