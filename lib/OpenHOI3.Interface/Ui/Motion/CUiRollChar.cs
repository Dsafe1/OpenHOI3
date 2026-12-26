namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// One character's place in a <c>roll</c> (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the new character and the
/// old in one cell, and how far the wheel has turned, nought to one - the old out and the new in, upwards for a figure
/// going up and downwards for one going down. A character that did not change has none turned and stands still.
/// </summary>
public readonly record struct CUiRollChar(CUiTextUnit New, CUiTextUnit Old, double Turned, bool Changed)
{
	/// <summary>How far a character goes as it leaves or arrives, in lines: less than a whole one, fading, so that a wheel never shows over the line above.</summary>
	public const double Travel = 0.6;

	/// <summary>The old character's offset in lines: up out of the cell for a rise, down for a fall.</summary>
	public double OldOffset(EUiDirection direction) => Travel * (direction == EUiDirection.Down ? Turned : -Turned);

	/// <summary>How strongly it is lit as it lands, nought to one: quickly up as the wheel begins to turn, gone as it stops.</summary>
	public double Lit => Changed ? (1 - Turned) * System.Math.Min(1, 4 * Turned) : 0;

	/// <summary>The new character's offset in lines, coming in from below for a rise, from above for a fall.</summary>
	public double NewOffset(EUiDirection direction) => Travel * (direction == EUiDirection.Down ? Turned - 1 : 1 - Turned);
}
