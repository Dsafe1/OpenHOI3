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
	public static CUiRect Rect(CUiProps? place, CUiLook look, IUiAnchors anchors, CUiRect host, (double W, double H) laid)
	{
		CUiRect screen = anchors.TryGet("screen", out CUiRect canvas) ? canvas : new CUiRect(0, 0, 1920, 1080);
		(double x, double w) = Axis(place, look, anchors, "left", "right", "width", host.X, laid.W, screen.W, screen.CentreX, 0);
		(double y, double h) = Axis(place, look, anchors, "top", "bottom", "height", host.Y, laid.H, screen.H, screen.CentreY, 1);
		return new CUiRect(x, y, w, h);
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
			return (look.NumberOf(pair.Items[item]) - length / 2, length);
		}
		if (centre?.IsTrue == true)
		{
			return (middle - length / 2, length);
		}
		return (hostStart, length);
	}
}
