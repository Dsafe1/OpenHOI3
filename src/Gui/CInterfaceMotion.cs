namespace OpenHOI3.Gui;

/// <summary>
/// The player's choices of how the interface and the camera move, as the settings file and the options' Apply leave them
/// (<see cref="Content.Settings.CEnhancedSettings.InterfaceSway"/>, <see cref="Content.Settings.CEnhancedSettings.CameraLean"/>):
/// the client's, read by the declared windows' surfaces and by the map's camera
/// (<c>docs/mechanics/gameoptions.md</c>, section 3). Not the game's: nothing of a game is held here.
/// </summary>
public static class CInterfaceMotion
{
	/// <summary>
	/// Whether anything of a mod's interface moves by itself (<c>docs/mechanics/uilanguage.md</c>, section 14.2). Off, every look is
	/// resolved still (<see cref="Interface.Ui.Tokens.CUiLook.Still"/>), and what the engine moves of its own accord - the main
	/// menu's scene, a loading screen's pictures, a game's opening, the camera sent somewhere - is where it goes at once.
	/// </summary>
	public static bool Animations { get; private set; } = true;

	/// <summary>How much a mod's interface sways with the camera, 0 to 1: none of it where nothing moves.</summary>
	public static float Sway => Animations ? ChosenSway : 0f;

	/// <summary>The sway the player has chosen, whether or not anything moves.</summary>
	public static float ChosenSway { get; private set; } = Content.Settings.CEnhancedSettings.DefaultInterfaceSway;

	/// <summary>How much the map's camera sways as it moves, 0 to 1 (<see cref="Interface.Map.CCameraSway"/>): the player's, whether or not the interface moves.</summary>
	public static float CameraSway { get; private set; } = Content.Settings.CEnhancedSettings.DefaultCameraSway;

	public static void SetCameraSway(float sway) =>
		CameraSway = float.IsFinite(sway) ? System.Math.Clamp(sway, 0f, 1f) : Content.Settings.CEnhancedSettings.DefaultCameraSway;

	/// <summary>Whether the map's camera leans as it comes down, where the mod's map look asks.</summary>
	public static bool Lean { get; private set; } = true;

	/// <summary>Whether the unit counters travel on the map, where the mod's map look asks (mapunits.md, section 13).</summary>
	public static bool Units { get; private set; } = true;

	/// <summary>Whether the battles show on the map as fire, smoke and aircraft, where the mod's map look asks (mapbattles.md).</summary>
	public static bool Battles { get; private set; } = true;

	/// <summary>Whether the battles of the player's allies show on the map too, where the mod asks (combatview.md, section 8; mapbattles.md).</summary>
	public static bool Allies { get; private set; } = true;

	/// <summary>Whether anything moves, from now on; what is drawn already is told by its client (<see cref="Ui.CUiClient.TakeMotion"/>).</summary>
	public static void SetAnimations(bool moves)
	{
		if (moves == Animations)
		{
			return;
		}
		Animations = moves;
		Ui.Materials.CUiShadeCompiler.TellClock();
	}

	public static void Set(float sway, bool lean, bool units, bool battles, bool allies)
	{
		Allies = allies;
		Battles = battles;
		Units = units;
		ChosenSway = float.IsFinite(sway) ? System.Math.Clamp(sway, 0f, 1f) : Content.Settings.CEnhancedSettings.DefaultInterfaceSway;
		Lean = lean;
	}
}
