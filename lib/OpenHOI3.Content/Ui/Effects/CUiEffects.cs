using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary>
/// The engine's effects (<c>docs/mechanics/uilanguage.md</c>, section 15): those of the atmosphere an <c>effect</c> part
/// fills its rectangle with, and those a <c>group</c> draws its children through. A new one is a class here, a row of
/// this list, and its drawing in <c>src/Ui/Effects</c> (section 21.3).
/// </summary>
public static class CUiEffects
{
	public static IReadOnlyList<CUiEffectKind> All { get; } = new[]
	{
		CUiEmbersEffectKind.Kind, CUiSearchlightsEffectKind.Kind, CUiFlakEffectKind.Kind, CUiTracersEffectKind.Kind,
		CUiHorizonFlashesEffectKind.Kind, CUiSnowEffectKind.Kind, CUiSmokeEffectKind.Kind, CUiLightningEffectKind.Kind,
		CUiVignetteEffectKind.Kind, CUiScanlinesEffectKind.Kind, CUiGrainEffectKind.Kind,
		CUiTiltEffectKind.Kind, CUiLeanEffectKind.Kind, CUiSwayEffectKind.Kind, CUiWithSceneEffectKind.Kind, CUiFadeEffectKind.Kind,
	}
		// The rest are specified and not drawn.
		.Select(effect => effect.Name is "lean" or "sway" or "with_scene" or "flak" or "tracers" or "horizon_flashes" ? effect : effect with { Since = CUiVersion.Later }).ToList();
}
