using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The states a node is in (<c>docs/mechanics/uilanguage.md</c>, section 9.3), each a block a style may give, which
/// changes keys while the node is in it. <c>disabled</c> stands before all.
/// </summary>
public static class CUiStates
{
	public static IReadOnlyList<CUiEntry> All { get; } = new[]
	{
		new CUiEntry("hover") { Doc = "the pointer is over the node's hit area" },
		new CUiEntry("held") { Doc = "a button of the mouse is held on it" },
		new CUiEntry("disabled") { Doc = "the element is greyed: the screen's doing" },
		new CUiEntry("chosen") { Doc = "the screen marked the element chosen" },
		new CUiEntry("checked") { Doc = "a checkbox is ticked" },
		// Raised by nothing yet: no screen says a declared element is urgent, no keyboard walk, no action opens a part (src/Ui).
		new CUiEntry("urgent") { Doc = "the screen says it needs the player", Since = CUiVersion.Later },
		new CUiEntry("focus") { Doc = "the keyboard's choice is on it", Since = CUiVersion.Later },
		new CUiEntry("empty") { Doc = "a text with no words, a list with no rows" },
		new CUiEntry("open") { Doc = "a part a controller or an action opened", Since = CUiVersion.Later },
	};
}
