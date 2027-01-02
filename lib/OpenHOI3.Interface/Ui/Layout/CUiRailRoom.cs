using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// A rail as its declaration has it (<c>docs/mechanics/uilanguage.md</c>, section 16): the track's and the thumb's styles, how
/// wide it is and the room between it and what it moves - each its own key, or the theme's <c>size.rail_width</c> and
/// <c>size.rail_gap</c>, so that every rail of a look stands alike, or 8 and 4.
/// </summary>
public readonly record struct CUiRailRoom(string Track, string Thumb, double Width, double Gap)
{
	public const string WidthToken = "rail_width";
	public const string GapToken = "rail_gap";

	/// <summary>The room it takes beside what it moves, while that is longer than it shows.</summary>
	public double Strip => Width + Gap;

	public static CUiRailRoom Of(CUiValue rail, CUiLook look)
	{
		CUiProps keys = rail.Block ?? CUiProps.Empty;
		return new CUiRailRoom(keys.Text("style"), rail.Block is null ? rail.Text : keys.Text("thumb"),
			Figure("width", WidthToken, 8), Figure("gap", GapToken, 4));

		double Figure(string key, string token, double otherwise) => keys.Get(key) is { } given ? look.NumberOf(given)
			: look.Has("size", token) ? look.Size(token) : otherwise;
	}
}
