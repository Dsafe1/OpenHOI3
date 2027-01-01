using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Gui;

namespace OpenHOI3.Audio;

/// <summary>
/// The windows a mod hushes the music behind (a <c>window_hush</c> of <c>interface/openhoi/windows.txt</c>), and which of
/// them is on screen: the music asks each frame (<c>docs/mechanics/frontendlook.md</c>, section 8.4). Presentation only.
/// </summary>
public static class CMusicHush
{
	private static readonly List<(CGuiWindow Window, CWindowHushLook Look)> Windows = new();

	public static void Attach(CGuiWindow window, CWindowHushLook look)
	{
		Windows.Add((window, look));
	}

	/// <summary>The hush of a window on screen that has one, not one on its way out; null where none is shown. Windows let go are forgotten.</summary>
	public static CWindowHushLook? Shown()
	{
		CWindowHushLook? shown = null;
		for (int i = Windows.Count - 1; i >= 0; i--)
		{
			(CGuiWindow window, CWindowHushLook look) = Windows[i];
			if (!GodotObject.IsInstanceValid(window) || window.IsQueuedForDeletion())
			{
				Windows.RemoveAt(i);
				continue;
			}
			if (shown is null && window.IsInsideTree() && window.IsVisibleInTree() && window.IsUp && !Ui.CUiUnseenView.Holds(window))
			{
				shown = look;
			}
		}
		return shown;
	}
}
