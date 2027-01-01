using System.Collections.Generic;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>window</c>: a window inside a window (<c>docs/mechanics/uilanguage.md</c>, sections 10.3 and 11.2), placed like any
/// element; what is inside it is its own declaration, or its <c>.gui</c> children. Its keys, and a declared window's at
/// the top level, are section 11.3's.
/// </summary>
public static class CUiWindowKind
{
	public static readonly CUiSchema Place = new("a window's place", new[]
	{
		CUiKeys.Length("left"), CUiKeys.Length("right"), CUiKeys.Length("top"), CUiKeys.Length("bottom"),
		CUiKeys.Length("width"), CUiKeys.Length("height"),
		CUiKeys.Either(CUiKeys.Bool("centre"), CUiKeys.Pair("centre")),
		CUiKeys.Edges("keep") with { Doc = "kept on the screen, this far in from its edges: moved in, and no larger than that leaves" },
	});

	/// <summary>The deck a window is a card of (section 11.8).</summary>
	public static readonly CUiSchema Deck = new("a window's deck", new[]
	{
		CUiKeys.Name("name") with { Doc = "every window up that names it is a card of the one deck" },
		CUiKeys.Integer("shown", least: 0) with { Default = "3", Doc = "how many cards show under the top one" },
		CUiKeys.Length("step") with { Default = "28", Doc = "how much of each shows over the one before it" },
		CUiKeys.Length("narrow") with { Default = "8", Doc = "how much further in at either side" },
		CUiKeys.Number("shade", 0, 1) with { Default = "0.18", Doc = "how much darker" },
		CUiKeys.Length("aside") with { Default = "24", Doc = "how far beside the deck a card taken out of it stands" },
		CUiKeys.Motion("move") with { Doc = "how a card moves to its new place in it" },
		Animation("raise") with { Doc = "as it becomes the top card" },
		Animation("back") with { Doc = "before it is put at the back" },
		Animation("clear") with { Doc = "how a card under others goes as the whole deck is closed, in place of its window's `leave`; at once without it", Capability = "deck_close" },
	});

	public static readonly CUiSchema Veil = new("a veil", new[]
	{
		CUiKeys.Name("covers") with { Doc = "`screen`, `host`, `view`, `under_bar` for all but the top bar, or a window's name" },
		CUiKeys.Number("dark", 0, 1),
		CUiKeys.Length("blur"),
		CUiSharedKeys.Press("press", done: true),
		CUiSharedKeys.Press("press_right", done: true) with { Doc = "the same for a click of the right button", Capability = "press_right" },
	});

	/// <summary>A window's own keys (section 11.3).</summary>
	public static IReadOnlyList<CUiKey> WindowKeys { get; } = new[]
	{
		CUiKeys.Name("theme") with { Doc = "the window as this theme alone has it, whole, in place of the one declared for all", Capability = "theme_window" },
		CUiKeys.Block("place", _ => Place) with { Doc = "where it stands; where not given, its host rectangle" },
		CUiKeys.Word("layer", "as_made", "top") with { Default = "as_made", Doc = "`top`: over all else in what holds it, from when it is shown" },
		CUiKeys.Block("facts", _ => CUiActions.Facts) with { Doc = "facts it begins with: which of its tabs is shown before one is pressed" },
		CUiKeys.List("omit", CUiValueTypes.Name) with { Doc = "names of the type's left out on purpose" },
		// Computed (CUiAnimationPlay) and played by the window's surface as it is shown and as it goes (src/Ui); a window's
		// change - as its screen shows other things in it - is not yet played.
		Animation("enter"),
		Animation("leave"),
		Animation("change") with { Since = CUiVersion.Later },
		CUiKeys.Motion("move") with { Doc = "how it goes to another place while it is up; there at once where not given" },
		CUiKeys.Name("known_as") with { Doc = "a name others may measure it by, `window:<name>`, that several windows share: the one last up" },
		CUiKeys.Block("veil", _ => Veil),
		CUiKeys.Name("grip") with { Doc = "the named part a moveable window is dragged by" },
		CUiKeys.Name("remember") with { Doc = "a name under which where it was dragged to is kept: the next window that names it comes up there" },
		CUiKeys.Block("deck", _ => Deck) with { Doc = "the deck of windows it is a card of" },
		CUiKeys.Word("tilt", "with_hud", "none") with { Default = "none", Doc = "it leans with the in-game interface's plane, which `interface/openhoi/hud.txt` turns on" },
		CUiKeys.Word("tooltips", "at_pointer", "aside", "beside") with { Default = "at_pointer",
			Doc = "where the tooltips of what is in it stand: at the element, over the minimap's corner, or a choice's beside the window",
			WordCapabilities = new Dictionary<string, string> { ["beside"] = "tooltips_beside" } },
		CUiKeys.Word("top_bar", "as_made", "over") with { Default = "as_made", Capability = "top_bar_over",
			Doc = "whether the top bar stands over an event's, a report's or a page's window while it is up, clear of what a theme darkens about it" },
		CUiKeys.Word("prepare", "at_load", "when_opened", "never") with { Default = "when_opened" },
		CUiKeys.Number("sample_width", least: 1) with { Doc = "how wide the check lays out a row, or a window put in another" },
		CUiKeys.Name("controller") with { Since = CUiVersion.Later },
	};

	/// <summary>An animation, or a named one's name (section 14).</summary>
	public static CUiKey Animation(string name) => CUiKeys.Either(
		CUiKeys.Block(name, r => r.AnimationSchema),
		CUiKeys.Name(name));

	public static readonly CUiKind Kind = CUiElements.Make("window", "CGuiWindow", new[] { "windowtype", "eu3dialogtype" },
		"a window of the .gui files, inside this one", WindowKeys);
}
