using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>button</c>: a <c>guiButtonType</c> a screen finds by name (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiButtonKind
{
	public static readonly CUiKind Kind = CUiElements.Make("button", "CGuiButton", new[] { "guibuttontype" },
		"a button of the .gui files", CUiSharedKeys.TextKeys, CUiElements.ButtonFit, new[]
		{
			CUiKeys.Text("text") with { Doc = "the mod's words in place of its own: a localisation key, or a quoted text with bindings" },
		});
}
