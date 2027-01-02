using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>checkbox</c>: a <c>checkboxType</c> a screen finds by name (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiCheckboxKind
{
	public static readonly CUiKind Kind = CUiElements.Make("checkbox", "CGuiButton", new[] { "checkboxtype" },
		"a checkbox of the .gui files", CUiSharedKeys.TextKeys, CUiElements.ButtonFit, new[]
		{
			CUiKeys.Text("text") with { Doc = "the mod's words in place of its own: a localisation key, or a quoted text with bindings" },
		});
}
