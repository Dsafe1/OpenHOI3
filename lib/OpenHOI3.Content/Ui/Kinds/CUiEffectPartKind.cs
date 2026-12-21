using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>effect</c>, the part: an effect of the atmosphere filling its rectangle, given by its <c>kind</c> and its keys or
/// by <c>use</c> of a named <c>effect</c> (<c>docs/mechanics/uilanguage.md</c>, sections 10.2 and 15.1).
/// </summary>
public static class CUiEffectPartKind
{
	public static readonly CUiKind Kind = new("effect", EUiKindFamily.Part, new CUiSchema("effect",
		CUiSharedKeys.Of("effect", false, CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys).Keys)
	{
		Kinded = EUiKinded.Effect,
	}.With(CUiKeys.Name("kind"), CUiKeys.Name("use") with { Doc = "a named effect" }))
	{
		Doc = "an effect filling its rectangle",
		Since = CUiVersion.Later,
	};
}
