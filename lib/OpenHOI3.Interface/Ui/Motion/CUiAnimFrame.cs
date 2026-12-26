using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// What an animation does to a node or a window at one moment (<c>docs/mechanics/uilanguage.md</c>, section 14): an
/// opacity multiplied in, an offset in canvas units, a scale and a turn about its middle, how much of it is uncovered and
/// from which side, how far its rules are drawn out, a colour laid over it and how strongly, and a key's value between two
/// for a pulse. <see cref="Ended"/> once it has played.
/// </summary>
public sealed record CUiAnimFrame
{
	public static readonly CUiAnimFrame Rest = new() { Ended = true };

	public double Opacity { get; init; } = 1;

	public double Dx { get; init; }

	public double Dy { get; init; }

	public double Scale { get; init; } = 1;

	/// <summary>Degrees, clockwise.</summary>
	public double Turn { get; init; }

	/// <summary>Degrees a <c>lean</c> group leans further.</summary>
	public double Lean { get; init; }

	/// <summary>How much is uncovered, nought to one, from <see cref="RevealFrom"/>.</summary>
	public double Reveal { get; init; } = 1;

	public string RevealFrom { get; init; } = "top";

	/// <summary>How far every rule with <c>sweep = yes</c> is drawn out, nought to one.</summary>
	public double Sweep { get; init; } = 1;

	/// <summary>The line of a node's own style a sweep draws out; empty for a window's rules.</summary>
	public string SweepOf { get; init; } = "";

	/// <summary>What lies over what a reveal uncovers, thinning as it ends; clear where not given.</summary>
	public CUiRgba RevealColour { get; init; } = CUiRgba.Clear;

	/// <summary>How much darker it is drawn, nought to one.</summary>
	public double Shade { get; init; }

	/// <summary>The level it closes on or grows about: a node's name or a state's; its middle where empty.</summary>
	public string About { get; init; } = "";

	/// <summary>How far it is shut into a line across it, nought to one.</summary>
	public double Shut { get; init; }

	/// <summary>How far that line has drawn together to a point in its middle, nought to one.</summary>
	public double ShutPoint { get; init; }

	/// <summary>That line, and the light round it: how high each is drawn on the screen, and its colour.</summary>
	public (double Width, CUiRgba Colour, double Glow, CUiRgba Light) ShutLine { get; init; }

	public CUiRgba? Flash { get; init; }

	public double FlashStrength { get; init; }

	/// <summary>The layer of a node's style a <c>fade</c> is of, and the alpha it gives it; empty for the whole.</summary>
	public string LayerOf { get; init; } = "";

	public double LayerAlpha { get; init; } = 1;

	/// <summary>What a pulse is of - a layer, or the opacity - and its share between its two values.</summary>
	public string PulseKey { get; init; } = "";

	public double Pulse { get; init; }

	public bool Ended { get; init; }
}
