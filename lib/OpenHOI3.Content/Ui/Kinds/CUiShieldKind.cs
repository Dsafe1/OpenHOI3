namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>shield</c>: a <c>shieldtype</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiShieldKind
{
	public static readonly CUiKind Kind = CUiElements.Make("shield", "", new[] { "shieldtype" },
		"a shield of the .gui files");
}
