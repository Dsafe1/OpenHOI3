using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The lobby's arrival, <c>lobby</c> of <c>frontend.txt</c>: the main menu's scene fading off the map, the camera
/// coming up from low and leant back to the lobby's own view, and the lobby's elements coming in in groups. See
/// <c>docs/mechanics/frontendlook.md</c>, section 7.
/// </summary>
public sealed record CLobbyLook
{
	/// <summary>Seconds the main menu takes to fade off the map.</summary>
	public float Fade { get; init; } = 1.2f;

	/// <summary>The camera's coming up; null where it stands at the lobby's view at once.</summary>
	public CLobbyCameraLook? Camera { get; init; }

	/// <summary>The map coming into focus; null where it is sharp from the first frame.</summary>
	public CLobbyFocusLook? Focus { get; init; }

	/// <summary>
	/// Whether the engine lays the start's major nations' shields over the map, as the original does; false where a mod's
	/// scene shows them itself from the lobby's <c>Majors()</c> (<c>shields = no</c>).
	/// </summary>
	public bool Shields { get; init; } = true;

	/// <summary>The elements' groups, each coming in as the main menu's entrance does; its reveal not read.</summary>
	public IReadOnlyList<CEntranceLook> Groups { get; init; } = new List<CEntranceLook>();
}
