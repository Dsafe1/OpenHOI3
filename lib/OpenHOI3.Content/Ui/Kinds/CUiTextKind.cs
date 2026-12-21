namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>text</c>: an <c>instantTextBoxType</c> or a <c>textBoxType</c> a screen finds by name and writes
/// (<c>docs/mechanics/uilanguage.md</c>, sections 9.4, 10.3 and 14.1).
/// </summary>
public static class CUiTextKind
{
	public static readonly CUiKind Kind = CUiElements.Make("text", "CGuiTextBox",
		new[] { "instanttextboxtype", "textboxtype" }, "a text box of the .gui files", CUiSharedKeys.TextKeys);
}
