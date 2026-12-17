using System.Numerics;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Dark glass a mod lays behind a button (<c>docs/mechanics/frontendlook.md</c>, section 6): how far what is drawn behind is
/// blurred - a level of the screen's halvings, nought sharp and each step twice as soft - how much of it is darkened to the
/// tint, the tint itself, its channels nought to one, how much grain the glass has, and whether it is shaped by the
/// button's picture under the mouse and comes in with it - glass only behind the button the mouse is over - rather than
/// by its own picture, there always.
/// </summary>
public sealed record CGlassLook(float Blur, float Darken, Vector3 Tint, float Grain, bool WithOver = false)
{
	public const float DefaultBlur = 3.5f;
	public const float DefaultDarken = 0.45f;
	public const float DefaultGrain = 0.025f;
	public static readonly Vector3 DefaultTint = new(0.03f, 0.04f, 0.055f);
}
