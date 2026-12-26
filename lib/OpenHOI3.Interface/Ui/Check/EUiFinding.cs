namespace OpenHOI3.Interface.Ui.Check;

/// <summary>What the check reports (<c>docs/mechanics/uilanguage.md</c>, section 20.2).</summary>
public enum EUiFinding
{
	/// <summary>A name placed that the window's type lacks.</summary>
	Missing,

	/// <summary>A name of the type's neither placed nor omitted.</summary>
	LeftOut,

	/// <summary>A text wider or taller than its room after its fit; a child that overflows its container; a fill with nothing to take.</summary>
	DoesNotFit,

	/// <summary>A text within two units of its room: the check's widths may differ from the client's by that.</summary>
	Close,

	/// <summary>A text cut by its ellipsis or its clip, or held to the least size and wrapped; a node outside its window's clip or the screen.</summary>
	CutOff,

	/// <summary>A text under the least size in the screen's pixels; a hit area smaller than <c>least_hit</c>.</summary>
	TooSmall,

	/// <summary>Two siblings' rectangles in a <c>free</c>, or two siblings' hit areas, overlapping.</summary>
	Overlap,

	/// <summary>What reads the screen - a <c>glass</c>, a veil, a material that says <c>reads screen</c> - inside a tilt, lean or fade.</summary>
	BlurInGroup,

	/// <summary>Where an element takes the pointer is not where it is drawn.</summary>
	HitNotDrawn,

	/// <summary>A colour or a bare length written in a window, not a token.</summary>
	NotThemeable,

	/// <summary>Words only a running game knows, for which nothing says a sample, where a guess at them does not fit: a note.</summary>
	NoSample,

	/// <summary>Words that hardly stand out from what lies under them (<see cref="CUiContrast"/>); asked for with <c>contrast=</c>, and a note.</summary>
	HardToRead,
}
