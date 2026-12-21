namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>What a measure's width means (<c>docs/mechanics/uilanguage.md</c>, section 10.1): Yoga's three modes.</summary>
public enum EUiMeasureMode
{
	/// <summary>Yoga's <c>Undefined</c>: as wide as it wants, on one line.</summary>
	Unbounded,

	/// <summary>Yoga's <c>AtMost</c>: as wide as it wants up to the width, wrapped within it.</summary>
	AtMost,

	/// <summary>Yoga's <c>Exactly</c>: it has the width, whatever it wants; the width answered is ignored.</summary>
	Exactly,
}
