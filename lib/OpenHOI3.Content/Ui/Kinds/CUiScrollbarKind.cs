namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>scrollbar</c>: a <c>scrollbarType</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiScrollbarKind
{
	public static readonly CUiKind Kind = CUiElements.Make("scrollbar", "CGuiScrollbar", new[] { "scrollbartype" },
		"a scrollbar of the .gui files");
}
