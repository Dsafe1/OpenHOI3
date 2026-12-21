using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The sources a binding may name (<c>docs/mechanics/uilanguage.md</c>, section 13.3), written <c>[source:path]</c> or
/// <c>[source.path]</c>. None reads the game: each is what the engine wrote, gathered or published.
/// </summary>
public static class CUiSources
{
	public static IReadOnlyList<CUiSource> All { get; } = new[]
	{
		new CUiSource("element")
		{
			Fields = new[] { "text", "plain", "value", "frame", "rows", "country" },
			Doc = "what the engine wrote into a named element of this window",
		},
		// Handed to a declared window by nothing yet - no page, no `each`, no fact published (src/Ui).
		new CUiSource("data") { Doc = "what the window's page gathered", Since = CUiVersion.Later },
		new CUiSource("item") { Doc = "inside an `each`, the row at hand", Since = CUiVersion.Later },
		new CUiSource("fact") { Doc = "a fact a screen or a controller published", Since = CUiVersion.Later },
		new CUiSource("loc") { Doc = "the mod's words for a key built from other bindings" },
		new CUiSource("setting") { Fields = new[] { "theme", "density", "scale" }, Doc = "the player's interface settings" },
	};
}
