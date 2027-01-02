using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>edit</c>: an <c>editBoxType</c> a screen finds by name (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiEditKind
{
	public static readonly CUiKind Kind = CUiElements.Make("edit", "CGuiTextBox", new[] { "editboxtype" },
		"an edit box of the .gui files", CUiSharedKeys.TextKeys, new[]
		{
			CUiKeys.Text("hint") with { Since = CUiVersion.Later },
			CUiKeys.Text("typed_in") with { Doc = "a font of the interface files its line is drawn in, in place of the one its declaration names" },
		});
}
