namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// One character's place in a <c>roll</c> (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the new character and the
/// old in one cell, and how far the wheel has turned, nought to one - the old out and the new in, upwards for a figure
/// going up and downwards for one going down. A character that did not change has none turned and stands still.
/// </summary>
public readonly record struct CUiRollChar(CUiTextUnit New, CUiTextUnit Old, double Turned, bool Changed)
{
	/// <summary>The old character's offset in lines: up out of the cell for a rise, down for a fall.</summary>
	public double OldOffset(EUiDirection direction) => direction == EUiDirection.Down ? Turned : -Turned;

	/// <summary>The new character's offset in lines, coming in from below for a rise, from above for a fall.</summary>
	public double NewOffset(EUiDirection direction) => direction == EUiDirection.Down ? Turned - 1 : 1 - Turned;
}
