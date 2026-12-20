using System;
using OpenHOI3.Content.Settings;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the settings' <c>graphics</c> <c>size</c> and <c>fullScreen</c> make of the window as a run starts
/// (<c>docs/mechanics/gameoptions.md</c>, section 3, <i>The resolution</i>). The original makes its device at that size,
/// changing the screen's mode for a full screen and opening a window of it otherwise [exe]. Here a window is made that
/// size; a full screen stays at the screen's own mode, which the engine cannot change, and draws the map at the
/// settings' size, stretched to it.
/// </summary>
public static class CScreenResolution
{
	/// <summary>The least the map is drawn at against the screen: the engine's own bound.</summary>
	public const float LeastMapScale = 0.25f;

	/// <summary>The most: twice the screen each way, the engine's own bound.</summary>
	public const float MostMapScale = 2f;

	/// <summary>
	/// The mode a run opens in: the one the player chose on the Video tab, and with none chosen the settings'
	/// <c>fullScreen</c> - yes the screen for the game alone, no a framed window - as the original starts.
	/// </summary>
	public static EWindowMode StartMode(EWindowMode? chosen, bool fullScreen) =>
		chosen ?? (fullScreen ? EWindowMode.Fullscreen : EWindowMode.Windowed);

	/// <summary>
	/// How large the map is drawn against what the window shows, as a share of its height: in a window 1, the window
	/// being the settings' size itself; in either full screen the settings' height over the screen's, so that 900 on a
	/// screen 1440 high draws it at 0.625 and stretches that up. Held to <see cref="LeastMapScale"/> and
	/// <see cref="MostMapScale"/>; 1 where either height is nought. The width goes with the height: the canvas is measured
	/// by its height, and a size of another shape than the screen is not stretched out of it.
	/// </summary>
	public static float MapScale(EWindowMode mode, int height, int shownHeight)
	{
		if (mode == EWindowMode.Windowed || height <= 0 || shownHeight <= 0)
		{
			return 1f;
		}
		return Math.Clamp((float)height / shownHeight, LeastMapScale, MostMapScale);
	}
}
