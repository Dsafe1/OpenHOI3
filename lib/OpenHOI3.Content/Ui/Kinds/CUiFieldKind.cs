using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>field</c>: a whole figure of the mod's own, typed in (<c>docs/mechanics/uilanguage.md</c>, section 10.2): its <c>value</c> its
/// page's or a fact's, what was typed the fact of its <c>name</c> as it is taken over, and its <c>press</c> done then.
/// </summary>
public static class CUiFieldKind
{
	public static readonly CUiKind Kind = new("field", EUiKindFamily.Part, CUiSharedKeys.Of("field", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.TextKeys, new[]
		{
			CUiKeys.Text("value") with { Bindable = true, Doc = "the figure that stands in it" },
			CUiKeys.Number("least") with { Bindable = true, Default = "0", Doc = "a smaller one typed becomes this" },
			CUiKeys.Number("most") with { Bindable = true, Doc = "a larger one typed becomes this; none where not given, or nothing is there" },
			CUiKeys.Integer("digits", least: 1) with { Default = "6", Doc = "how many may be typed" },
			CUiSharedKeys.Press("press", done: true) with { Doc = "done as what was typed is taken over: `{ act = share value = \"[fact.<its name>]\" }`" },
			CUiKeys.Block("typing", _ => CUiActions.Facts) with { Doc = "facts that hold while it is typed into, nothing once it is left" },
			CUiKeys.Text("tooltip") with { Doc = "words of the mod's for the engine's tooltip" },
			CUiKeys.Text("hint") with { Since = CUiVersion.Later },
		}))
	{
		Doc = "a whole figure of the mod's own, typed in",
	};
}
