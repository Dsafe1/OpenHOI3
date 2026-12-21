using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>group</c>: its children drawn together through a group effect of the registry's - <c>tilt</c>, <c>lean</c>,
/// <c>sway</c>, <c>fade</c> (<c>docs/mechanics/uilanguage.md</c>, sections 10.1 and 15.3).
/// </summary>
public static class CUiGroupKind
{
	public static readonly CUiKind Kind = new("group", EUiKindFamily.Container, CUiSharedKeys.Of("group", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, new[]
		{
			new CUiKey("effect")
			{
				Types = new[] { Registry.CUiValueTypes.Word },
				WordsFrom = r => r.Effects.Values.Where(effect => effect.IsGroup).Select(effect => effect.Name),
				WordSince = Effects.CUiEffects.All.Where(effect => effect.IsGroup).ToDictionary(effect => effect.Name, effect => effect.Since),
				Doc = "a group effect",
			},
		}, Effects.CUiLeanEffectKind.Own))
	{
		Doc = "its children drawn together through an effect",
	};
}
