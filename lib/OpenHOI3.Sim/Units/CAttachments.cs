namespace OpenHOI3.Sim.Units;

/// <summary>
/// The brigades the AI looks past when it sizes a unit up: those whose type an enhanced game's unit file marks
/// <c>openhoi_attachment = yes</c> - a division's staff, a commander, whatever rides along and is no part of what the
/// division is. They are left out of what the AI takes over a unit's brigades as a mean: its garrison rating, its
/// rating for an invasion, and the softness, speed and width its role is read from. A unit of attachments and nothing
/// else is sized up by them all, as the original sizes up every unit. No file of the original's has the key, and with
/// none marked every brigade counts. See <c>docs/mechanics/units.md</c>, section 10.1.
/// </summary>
public static class CAttachments
{
	/// <summary>The key in a unit's file.</summary>
	public const string Key = "openhoi_attachment";

	/// <summary>
	/// How many of a unit's brigades the AI sizes it up by, and whether the attachments among them are to be passed
	/// over - which they are where the unit has any other brigade.
	/// </summary>
	public static int Counted(CUnit unit, out bool skipping)
	{
		int attached = 0;
		foreach (CSubUnit brigade in unit.SubUnits)
		{
			if (brigade.Type.IsAttachment)
			{
				attached++;
			}
		}
		skipping = attached > 0 && attached < unit.SubUnits.Count;
		return skipping ? unit.SubUnits.Count - attached : unit.SubUnits.Count;
	}
}
