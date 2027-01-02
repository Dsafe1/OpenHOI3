namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>free</c>: the <c>.gui</c> model - each child where it says, by <c>at</c> and <c>from</c>, by its edges, or, saying
/// none, where its <c>.gui</c> declaration puts it (<c>docs/mechanics/uilanguage.md</c>, section 10.1).
/// </summary>
public static class CUiFreeKind
{
	public static readonly CUiKind Kind = new("free", EUiKindFamily.Container, CUiSharedKeys.Of("free", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys))
	{
		Doc = "each child where it says",
	};
}
