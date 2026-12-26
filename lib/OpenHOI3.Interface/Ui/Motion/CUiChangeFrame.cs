using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// What a changing text or figure draws at one moment (<c>docs/mechanics/uilanguage.md</c>, section 14.1): the text shown
/// - the new one, or a <c>count</c>'s figure between - with its alpha and offset; the old one still leaving, where a
/// <c>fade</c> or a <c>slide</c> has it; a <c>roll</c>'s characters each in its cell; the node lifted or grown; a colour
/// laid over the words, or over a named layer, and how strongly. Offsets are shares: across of the text's width, down
/// of its line. <see cref="Ended"/> once nothing plays, and the node leaves the animator's list.
/// </summary>
public sealed record CUiChangeFrame(string Shown)
{
	public double ShownAlpha { get; init; } = 1;

	public (double X, double Y) ShownOffset { get; init; }

	public string? Leaving { get; init; }

	public double LeavingAlpha { get; init; }

	public (double X, double Y) LeavingOffset { get; init; }

	/// <summary>A roll's characters, from the text's start; null where no roll plays.</summary>
	public IReadOnlyList<CUiRollChar>? Roll { get; init; }

	/// <summary>What the roll's new characters are lit towards as they land; clear for not at all.</summary>
	public CUiRgba RollLight { get; init; } = CUiRgba.Clear;

	public EUiDirection Direction { get; init; }

	/// <summary>Units the node is raised by: up where above nought.</summary>
	public double Lift { get; init; }

	public double Scale { get; init; } = 1;

	/// <summary><c>words</c> or <c>node</c>: what a pulse or a lift moves.</summary>
	public string ScaleOf { get; init; } = "words";

	/// <summary>The block standing after the words shown while they are typed; clear for none.</summary>
	public CUiRgba Cursor { get; init; } = CUiRgba.Clear;

	public CUiRgba? Flash { get; init; }

	public double FlashStrength { get; init; }

	/// <summary>The layer a flash colours; the words where empty.</summary>
	public string FlashOf { get; init; } = "";

	public bool Ended { get; init; }
}
