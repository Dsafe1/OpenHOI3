using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary><c>with_scene</c>, a group effect: moved and drawn larger with the front end's scene as that creeps in, so that what it holds stays on the picture (<c>docs/mechanics/uilanguage.md</c>, section 15.3).</summary>
public static class CUiWithSceneEffectKind
{
	public static readonly CUiEffectKind Kind = CUiEffectKeys.Group("with_scene",
		"moved and drawn larger with the front end's scene as that creeps in: what it holds stays on the picture", hasBuffer: false)
		with { Capability = "group_with_scene" };
}
