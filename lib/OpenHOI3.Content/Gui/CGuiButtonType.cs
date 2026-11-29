namespace OpenHOI3.Content.Gui;

/// <summary>
/// A <c>guiButtonType</c> or a <c>checkboxType</c>: a sprite that can be clicked, with a
/// caption over it when the file gives one. The two keywords are one kind of
/// declaration in the original and two kinds of thing on screen.
/// </summary>
public sealed class CGuiButtonType : CGuiType
{
	/// <summary>
	/// The sprite's name in the <c>.gfx</c> files: <c>quadTextureSprite</c> or <c>spriteType</c>, one field to the
	/// original, the later of the two standing; where the file gives none, its <see cref="Parent"/>'s, once the container
	/// is read (<c>docs/mechanics/interface.md</c>, section 2).
	/// </summary>
	public string Sprite { get; set; } = "";

	/// <summary>
	/// <c>parent</c>: a sibling in the same window or scrollbar whose sprite and tooltip texts this one takes where it
	/// has none, and that one's parent after it (<c>reversing/findings/FINDINGS-guikeys.md</c>, section 1).
	/// </summary>
	public string Parent { get; init; } = "";

	/// <summary>A localisation key, or text to show as it is when no table has it.</summary>
	public string Text { get; init; } = "";

	/// <summary>
	/// <c>tooltip</c>: the name of a top-level <c>textBoxType</c> the button shows its own words in while the mouse is
	/// over it - none where empty or <see cref="NoTooltip"/> (<c>docs/mechanics/tooltips.md</c>, section 9). As written,
	/// not localised.
	/// </summary>
	public string Tooltip { get; init; } = "";

	/// <summary>
	/// <c>tooltipText</c>: the localisation key that box shows from half a second over the button; where empty, its
	/// <see cref="Parent"/>'s, as the sprite is, or <see cref="NoTextPlaceholder"/> at the chain's end.
	/// </summary>
	public string TooltipText { get; set; } = "";

	/// <summary><c>delayedTooltipText</c>: what the box shows from two seconds, inherited as <see cref="TooltipText"/>.</summary>
	public string DelayedTooltipText { get; set; } = "";

	/// <summary>The <c>tooltip</c> that asks for no box, as the original compares it: with case.</summary>
	public const string NoTooltip = "NOTOOLTIP";

	/// <summary>The <c>tooltipText</c> a button with a parent is given where its whole chain has none.</summary>
	public const string NoTextPlaceholder = "Please add Text";

	/// <summary>The <c>delayedTooltipText</c> likewise.</summary>
	public const string NoDelayedTextPlaceholder = "Please add Text To the delayTooltip";

	/// <summary>Whether the button has a box of its own for its words: a <see cref="Tooltip"/> that is neither empty nor <see cref="NoTooltip"/>.</summary>
	public bool HasTooltipBox => Tooltip.Length > 0 && Tooltip != NoTooltip;

	public string Font { get; init; } = "";

	/// <summary>The key that presses it, as the file names it: <c>F1</c>, <c>ESCAPE</c>.</summary>
	public string Shortcut { get; init; } = "";

	/// <summary>
	/// The sound a click makes, and a checkbox's when ticked; empty for its sprite's or the default's
	/// (<c>docs/mechanics/sound.md</c>).
	/// </summary>
	public string ClickSound { get; init; } = "";

	/// <summary><c>upsound</c>: a checkbox's sound when unticked; a button's when shown up, which no vanilla button sets.</summary>
	public string UpSound { get; init; } = "";

	/// <summary><c>downsound</c> and <c>oversound</c>: read as the original reads them; no vanilla button sets either.</summary>
	public string DownSound { get; init; } = "";

	public string OverSound { get; init; } = "";

	/// <summary>In radians.</summary>
	public float Rotation { get; init; }

	/// <summary>Declared with <c>checkboxType</c>.</summary>
	public bool IsCheckbox { get; init; }

	/// <summary>
	/// Its size where it has no sprite to take one from - the message log's rows are such buttons.
	/// That the original sizes a button by it was not read; the log's rows would be nothing without.
	/// </summary>
	public CGuiPoint Size { get; init; }

	/// <summary>
	/// Where its caption stands on a button with no sprite: in the middle unless the file says otherwise. A sprite's caption
	/// is centred whatever it says (<c>docs/mechanics/interface.md</c>, section 6). Which way the original's default goes
	/// was not read.
	/// </summary>
	public EGuiTextFormat Format { get; init; } = EGuiTextFormat.Centre;

	/// <summary>
	/// The border its caption is laid out inside on a sprite, as a <c>textBoxType</c>'s <c>borderSize</c>. No button of the
	/// base game or of BlackICE gives one.
	/// </summary>
	public CGuiPoint BorderSize { get; init; }
}
