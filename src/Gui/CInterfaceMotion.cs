namespace OpenHOI3.Gui;

/// <summary>
/// The player's choices of how the interface and the camera move, as the settings file and the options' Apply leave them
/// (<see cref="Content.Settings.CEnhancedSettings.InterfaceSway"/>, <see cref="Content.Settings.CEnhancedSettings.CameraLean"/>):
/// the client's, read by every scene through <see cref="CGuiWindow.InterfaceSway"/> and by the map's camera
/// (<c>docs/mechanics/gameoptions.md</c>, section 3). Not the game's: nothing of a game is held here.
/// </summary>
public static class CInterfaceMotion
{
	/// <summary>How much a mod's interface scenes sway with the camera, 0 to 1.</summary>
	public static float Sway { get; private set; } = 1f;

	/// <summary>Whether the map's camera leans as it comes down, where the mod's map look asks.</summary>
	public static bool Lean { get; private set; } = true;

	/// <summary>Whether the unit counters travel on the map, where the mod's map look asks (mapunits.md, section 13).</summary>
	public static bool Units { get; private set; } = true;

	/// <summary>Whether the battles show on the map as fire, smoke and aircraft, where the mod's map look asks (mapbattles.md).</summary>
	public static bool Battles { get; private set; } = true;

	/// <summary>Whether the battles of the player's allies show on the map too, where the mod asks (combatview.md, section 8; mapbattles.md).</summary>
	public static bool Allies { get; private set; } = true;

	public static void Set(float sway, bool lean, bool units, bool battles, bool allies)
	{
		Allies = allies;
		Battles = battles;
		Units = units;
		Sway = float.IsFinite(sway) ? System.Math.Clamp(sway, 0f, 1f) : 1f;
		Lean = lean;
	}
}
