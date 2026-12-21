using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>deck</c>: its children as cards one over another - the events' deck (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiDeckKind
{
	public static readonly CUiKind Kind = new("deck", EUiKindFamily.Container, CUiSharedKeys.Of("deck", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			CUiKeys.Either(CUiKeys.Integer("shown", least: 0), CUiKeys.Bool("shown"))
				with { Bindable = true, Doc = "how many cards show; on a card, whether it does" },
			CUiKeys.Length("step"),
			CUiKeys.Length("narrow"),
		}))
	{
		Doc = "its children as cards one over another",
		Since = CUiVersion.Later,
	};
}
