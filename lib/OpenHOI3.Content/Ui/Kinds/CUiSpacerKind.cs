namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>spacer</c>: room (<c>docs/mechanics/uilanguage.md</c>, section 10.2).</summary>
public static class CUiSpacerKind
{
	public static readonly CUiKind Kind = new("spacer", EUiKindFamily.Part, CUiSharedKeys.Of("spacer", false,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys))
	{
		Doc = "room",
	};
}
