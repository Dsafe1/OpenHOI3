namespace OpenHOI3.Content.Ui.Schema;

/// <summary>Which of the registry's tables a block's <c>kind</c> names, whose row adds the keys of that kind.</summary>
public enum EUiKinded
{
	None,

	/// <summary>A style's layer (section 9.2): <c>CUiLayerKinds</c>.</summary>
	Layer,

	/// <summary>An animation (section 14): <c>CUiAnimations</c>.</summary>
	Animation,

	/// <summary>A value's change (section 14.1): <c>CUiChangeKinds</c>.</summary>
	Change,

	/// <summary>An effect of the atmosphere (section 15.1): <c>CUiEffects</c>.</summary>
	Effect,
}
