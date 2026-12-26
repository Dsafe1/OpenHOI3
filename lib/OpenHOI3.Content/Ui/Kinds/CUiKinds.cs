using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// Every kind of node there is (<c>docs/mechanics/uilanguage.md</c>, section 10): the containers, the parts, the
/// elements, and a template's hole. A new kind is a class of its own here and a row of this list (section 21.1).
/// </summary>
public static class CUiKinds
{
	public static IReadOnlyList<CUiKind> All { get; } = new[]
	{
		CUiRowKind.Kind, CUiColumnKind.Kind, CUiGridKind.Kind, CUiFlowKind.Kind, CUiStackKind.Kind, CUiFreeKind.Kind,
		CUiScrollKind.Kind, CUiViewKind.Kind, CUiGroupKind.Kind,
		CUiLabelKind.Kind, CUiRuleKind.Kind, CUiPictureKind.Kind, CUiSpacerKind.Kind, CUiKeyKind.Kind, CUiFieldKind.Kind,
		CUiMeterKind.Kind, CUiTableKind.Kind, CUiSliderKind.Kind, CUiCanvasKind.Kind, CUiEffectPartKind.Kind, CUiUseKind.Kind,
		CUiButtonKind.Kind, CUiCheckboxKind.Kind, CUiIconKind.Kind, CUiTextKind.Kind, CUiEditKind.Kind, CUiListKind.Kind,
		CUiBoxKind.Kind, CUiScrollbarKind.Kind, CUiShieldKind.Kind, CUiWindowKind.Kind, CUiPlaceKind.Kind,
		CUiBlockKind.Kind,
	};
}
