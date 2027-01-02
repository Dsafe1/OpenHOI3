namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The in-game interface as one plane that leans with the map's camera, as a mod's <c>interface/openhoi/hud.txt</c> tunes it
/// (<c>docs/mechanics/uilanguage.md</c>, section 15.3; <c>topbar.md</c>, section 15): how far it turns and moves at the
/// camera's full speed. The player's <c>interface_sway</c> takes a share of all of it.
/// </summary>
public sealed record CHudPlaneLook
{
	/// <summary>The turn about the screen's horizontal line, in radians, as the camera comes down at full speed.</summary>
	public float Pitch { get; init; }

	/// <summary>The same as the camera moves up or down the map.</summary>
	public float PitchSway { get; init; }

	/// <summary>The turn about its vertical line as the camera moves across.</summary>
	public float YawSway { get; init; }

	/// <summary>How much nearer it comes, a share of its size, as the camera comes down.</summary>
	public float Push { get; init; }

	/// <summary>How far it is moved against the camera, in units.</summary>
	public float Sway { get; init; }
}
