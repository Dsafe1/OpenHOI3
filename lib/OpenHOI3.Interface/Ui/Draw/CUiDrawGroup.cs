using OpenHOI3.Interface.Ui.Groups;

namespace OpenHOI3.Interface.Ui.Draw;

/// <summary>
/// A group begun or ended (<c>docs/mechanics/uilanguage.md</c>, section 15.3): what follows drawn together into a buffer
/// and composited through an effect - <c>fade</c>'s one opacity for the whole, <c>tilt</c>, <c>lean</c>, <c>sway</c> - with
/// a blend. A buffer of the renderer's, counted by the check.
/// </summary>
public sealed record CUiDrawGroup(int Node, bool Push, string Effect) : CUiDrawCommand(Node)
{
	public double Opacity { get; init; } = 1;

	/// <summary>A <c>lean</c>'s mapping; null for any other effect.</summary>
	public CUiLean? Lean { get; init; }

	/// <summary>What the renderer's group swells and ebbs by; null for any other group.</summary>
	public Motion.CUiPulse? Pulse { get; init; }

	/// <summary>Where what the group holds stands in its marker's far view; null for any other group.</summary>
	public CUiFarView? Far { get; init; }
}
