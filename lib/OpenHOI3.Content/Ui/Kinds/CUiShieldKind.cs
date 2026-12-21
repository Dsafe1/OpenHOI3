using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>shield</c>: a <c>shieldtype</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3) - a dialog's frame for a
/// country's flag, which the client builds as an icon showing the flag of the country it is given: placed, sized and drawn
/// <c>own</c> as an icon is, with every element's keys - a fit and a material among them - and none of an icon's own;
/// <c>as = flag</c> shows the country's plain flag filling its box, where the sprite draws a shield at its own size.
/// </summary>
public static class CUiShieldKind
{
	public static readonly CUiKind Kind = CUiElements.Make("shield", "CGuiIcon", new[] { "shieldtype" },
		"a shield of the .gui files: the flag of the country a screen gives it", new[]
		{
			CUiKeys.Word("as", "flag") with { Doc = "the country's plain flag, filling the box layout gives it" },
		});
}
