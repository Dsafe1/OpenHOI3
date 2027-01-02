using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The actions a <c>press</c> block may hold, run in the order written (<c>docs/mechanics/uilanguage.md</c>, section
/// 13.5); one that would read the game is kept while the interface is held and done as it is let go.
/// </summary>
public static class CUiActions
{
	public static readonly CUiSchema Facts = new("a fact set", Enumerable.Empty<CUiKey>()) { Open = true };

	/// <summary>
	/// The actions the client does (<c>src/Ui</c>, a key's and a veil's press); the rest wait at a later version. Before
	/// <see cref="All"/>, which reads it as the class is made.
	/// </summary>
	private static readonly HashSet<string> Done = new() { "press", "sound", "deck", "open_screen", "toggle_screen", "toggle_page", "set", "act", "value", "close", "widen" };

	public static IReadOnlyList<CUiKey> All { get; } = new[]
	{
		CUiKeys.Name("press") with { Repeats = true, Doc = "presses an element of the engine's, as a click of it" },
		CUiKeys.Name("open_screen") with { Repeats = true, Doc = "a country screen, by the names a page's host takes" },
		CUiKeys.Name("toggle_screen") with { Repeats = true, Doc = "a country screen, by the names a page's host takes" },
		CUiKeys.Text("toggle_page") with { Repeats = true, Doc = "a native page's window" },
		CUiKeys.Block("set", _ => Facts) with { Repeats = true, Doc = "publishes a fact" },
		CUiKeys.Text("act") with { Repeats = true, Doc = "asks the window's page to act" },
		CUiKeys.Text("value") with { Capability = "act", Doc = "what `act` hands the page" },
		CUiKeys.Name("call") with { Repeats = true, Doc = "calls the controller's handler of that name" },
		CUiKeys.Word("deck", "front", "back", "out", "in", "close") with { Doc = "puts the window at the front of its deck or at its back, takes it out to stand beside it, puts it in again, or asks whether the whole deck is to close",
			WordCapabilities = new Dictionary<string, string> { ["close"] = "deck_close" } },
		CUiKeys.Bool("close") with { Doc = "shuts the window, as its own close does" },
		CUiKeys.Name("widen") with { Doc = "makes the panel of that name as large as its room, or puts it back; `none` puts back whichever is wide", Capability = "widens" },
		CUiKeys.Sound("sound") with { Repeats = true, Doc = "plays it" },
	}.Select(action => Done.Contains(action.Name) ? action : action with { Since = CUiVersion.Later }).ToList();
}
