namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the game options window's controls stand at when Apply is pressed, for what the window keeps in no field of its
/// own: the sliders' positions and the box it reads as it is. See <c>docs/mechanics/gameoptions.md</c>, section 2.
/// The counters' box was the second until 2026-11-28; it is greyed since, or put away for the interface's scale.
/// </summary>
public sealed record CGameOptionsSliders(
	float Gamma,
	float MasterVolume,
	float EffectVolume,
	float MusicVolume,
	float ScrollSpeed,
	float ZoomSpeed,
	bool LegacyCameraTicked);
