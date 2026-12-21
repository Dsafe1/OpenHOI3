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

	/// <summary>How much is uncovered, nought to one, from <see cref="RevealFrom"/>.</summary>
	public double Reveal { get; init; } = 1;

	public string RevealFrom { get; init; } = "top";

	/// <summary>How far every rule with <c>sweep = yes</c> is drawn out, nought to one.</summary>
	public double Sweep { get; init; } = 1;

	public CUiRgba? Flash { get; init; }

	public double FlashStrength { get; init; }

	/// <summary>A pulse's key and its share between its two values.</summary>
	public string PulseKey { get; init; } = "";

	public double Pulse { get; init; }

	public bool Ended { get; init; }
}
