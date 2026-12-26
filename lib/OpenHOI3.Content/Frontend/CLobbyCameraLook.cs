using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Where the lobby's camera comes up from, <c>camera</c> of <c>lobby</c>: leant back by <see cref="Tilt"/> radians, at
/// <see cref="Height"/> of the camera's units over the map, its view's middle <see cref="From"/> map pixels off the
/// lobby's (south and east positive) - and when it starts and how long it takes to come to the lobby's own view. See
/// <c>docs/mechanics/frontendlook.md</c>, section 7.
/// </summary>
public sealed record CLobbyCameraLook
{
	public float Tilt { get; init; } = 0.9f;
	public float Height { get; init; } = 330f;
	public Vector2 From { get; init; } = new(0f, 250f);
	public float Delay { get; init; }
	public float Time { get; init; } = 3f;
}
