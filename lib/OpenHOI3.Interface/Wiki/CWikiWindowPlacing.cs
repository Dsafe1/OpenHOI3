using System;
using System.Numerics;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Where the Wiki's window first stands and how large it is (<c>docs/mechanics/wiki.md</c>, section 5): as the player
/// last left it, held to the screen; or, with no place kept, 16:9 at <see cref="DefaultWidth"/>, smaller where the screen
/// leaves less than that with <see cref="ScreenMargin"/> at each side, centred. In the drawing library's pixels.
/// </summary>
public static class CWikiWindowPlacing
{
	/// <summary>
	/// How wide the page has to be, at the normal text size, for the main page's boxes to stand in two columns rather than
	/// one under another; it grows with the text's size.
	/// </summary>
	public const float FrontTwoColumns = 820;

	/// <summary>
	/// What the window takes off its width before the main page's: the page's own 12, the window's padding at each side
	/// (8) and the page's scrollbar (14 at most).
	/// </summary>
	public const float FrontChrome = 12 + 2 * 8 + 14;

	/// <summary>
	/// The window's width with no place kept: 1280, so 720 high - over the 862 at which the main page stands in two columns
	/// at the normal text size, and the 1016 at the large one.
	/// </summary>
	public const float DefaultWidth = 1280;

	/// <summary>What a window with no place kept leaves of the screen at each side, where the screen is too small for it.</summary>
	public const float ScreenMargin = 40;

	/// <summary>The window's width from which the main page stands in two columns, at a text size against the normal one.</summary>
	public static float TwoColumnsFrom(float em) => FrontTwoColumns * em + FrontChrome;

	/// <summary>The window's first place on a screen of that size, as the class says; a screen of no size taken as 1920 by 1080.</summary>
	public static (Vector2 At, Vector2 Size) First(CWindowPlace? kept, Vector2 screen)
	{
		if (screen.X <= 0 || screen.Y <= 0)
		{
			screen = new Vector2(1920, 1080);
		}
		if (kept is not null)
		{
			return OnScreen(new Vector2(kept.X, kept.Y), new Vector2(kept.Width, kept.Height), screen);
		}
		float width = Math.Min(DefaultWidth, Math.Min(screen.X - 2 * ScreenMargin, (screen.Y - 2 * ScreenMargin) * 16f / 9f));
		width = MathF.Floor(Math.Max(width, CEnhancedSettings.LeastWikiWidth));
		var size = new Vector2(width, MathF.Floor(width * 9f / 16f));
		return (new Vector2(MathF.Floor(Math.Max(0, (screen.X - size.X) / 2)), MathF.Floor(Math.Max(0, (screen.Y - size.Y) / 2))), size);
	}

	/// <summary>A window's place held to the screen: no larger than it, and wholly on it.</summary>
	public static (Vector2 At, Vector2 Size) OnScreen(Vector2 at, Vector2 size, Vector2 screen)
	{
		var fitted = new Vector2(Math.Min(size.X, screen.X), Math.Min(size.Y, screen.Y));
		var placed = new Vector2(Math.Clamp(at.X, 0, Math.Max(0, screen.X - fitted.X)), Math.Clamp(at.Y, 0, Math.Max(0, screen.Y - fitted.Y)));
		return (placed, fitted);
	}
}
