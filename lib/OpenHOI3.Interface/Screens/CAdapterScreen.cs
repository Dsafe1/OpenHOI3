namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The screen the settings' <c>graphics</c> <c>adapter</c> puts the game on (<c>docs/mechanics/settings.md</c>, section 1).
/// The original makes its Direct3D 9 device on that adapter - one for each display, the first the primary - and makes
/// one not below the number of adapters the first, with the line <see cref="Invalid"/> in its log [exe].
/// </summary>
public static class CAdapterScreen
{
	/// <summary>The original's line for an adapter it has not got, written as it sets the adapter to the first.</summary>
	public const string Invalid = "Error in settings.txt. \"adapter\" has an invalid value. Setting it to 0.";

	/// <summary>
	/// The engine's screen for an adapter: the first adapter is the primary screen, and the rest the other screens in the
	/// engine's own order - the original's order of the others is Windows' list of its displays, *inferred* to be the
	/// same. An adapter the screens do not reach, or one below nought, is the first, and <paramref name="invalid"/> says so.
	/// </summary>
	public static int Screen(int adapter, int screens, int primary, out bool invalid)
	{
		invalid = adapter < 0 || adapter >= screens;
		if (invalid || adapter == 0)
		{
			return primary;
		}
		// The others in order, the primary left out.
		int other = 0;
		for (int screen = 0; screen < screens; screen++)
		{
			if (screen == primary)
			{
				continue;
			}
			if (++other == adapter)
			{
				return screen;
			}
		}
		return primary;
	}
}
