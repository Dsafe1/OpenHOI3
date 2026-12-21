namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>shield</c>: a <c>shieldtype</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3).</summary>
public static class CUiShieldKind
{
	/// <summary>At a later version: no window builds a shield of the files yet, declared or not (src/Ui).</summary>
	public static readonly CUiKind Kind = CUiElements.Make("shield", "", new[] { "shieldtype" },
		"a shield of the .gui files") with { Since = Schema.CUiVersion.Later };
}
