using System;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// An enhanced game's boxes for the player's note on a unit he orders (<c>docs/mechanics/buildqueue.md</c>, section 10):
/// windows the mod declares and the engine puts into the original's - one for each of the four a unit is ordered from,
/// one for the production screen and one for the deploy menu. Each holds one box, <see cref="TextName"/>. Where a
/// window is not declared, its screen is the original's.
/// </summary>
public static class CProductionNoteText
{
	/// <summary>Put into <c>division_designer</c>.</summary>
	public const string DivisionWindowName = "openhoi_division_note";

	/// <summary>Put into <c>brigade_builder_window</c>.</summary>
	public const string BrigadeWindowName = "openhoi_brigade_note";

	/// <summary>Put into <c>air_builder_window</c>.</summary>
	public const string AirWindowName = "openhoi_air_note";

	/// <summary>Put into <c>ship_builder_window</c>.</summary>
	public const string ShipWindowName = "openhoi_ship_note";

	/// <summary>Put into <c>country_production</c>: the note of the line the mouse was last over.</summary>
	public const string QueueWindowName = "openhoi_queue_note";

	/// <summary>Put into <c>sidebar_deploy</c>: the note of the unit the mouse was last over, which cannot be typed in.</summary>
	public const string DeployWindowName = "openhoi_deploy_note";

	/// <summary>The box in each: an <c>editBoxType</c>, or in the deploy menu a text box.</summary>
	public const string TextName = "note_text";

	/// <summary>What the box of a window a unit is ordered from says of itself, in the mod's words.</summary>
	public const string OrderTipKey = "OPENHOI_NOTE_ORDER";

	/// <summary>What the production screen's says.</summary>
	public const string QueueTipKey = "OPENHOI_NOTE_QUEUE";

	/// <summary>What the deploy menu's says.</summary>
	public const string DeployTipKey = "OPENHOI_NOTE_DEPLOY";

	/// <summary>A box's tooltip: the whole note where the box is too narrow for it, else what the box is for.</summary>
	public static CTooltip Box(Func<string, string> localise, string tipKey, string note, bool fits)
	{
		return new CTooltip { Text = fits ? localise(tipKey) : note };
	}

	/// <summary>
	/// A unit's line in the deploy menu: what it says without a note, and under it the note where the box is too narrow
	/// for it, so that it is read without leaving the line.
	/// </summary>
	public static CTooltip DeployLine(CTooltip line, string note, bool fits)
	{
		if (fits || note.Length == 0)
		{
			return line;
		}
		return line with { Text = line.Text.Length == 0 ? note : line.Text + "\n\n" + note };
	}
}
