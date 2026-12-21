using System;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A declared window against the older means a mod has for the same window (<c>docs/mechanics/uilanguage.md</c>, sections
/// 6, 14 and 20.1): a scene in <c>scenes.txt</c> - reported, the declaration taken - and a <c>window_motion</c> of
/// <c>windows.txt</c>, which is not applied to a declared window and is reported. Both stay for <c>.gui</c> windows.
/// </summary>
public static class CUiOlderMeans
{
	public static void Check(CUiSet set, CWindowScenes scenes, CWindowMotions motions, Action<string> problem)
	{
		foreach (CUiWindow window in set.Windows.Values)
		{
			if (window.Failed)
			{
				continue;
			}
			CWindowScene? scene = window.Within.Length > 0 ? scenes.Find(window.Within, window.Window) : scenes.Find(window.Window);
			if (scene is not null)
			{
				problem(CDiagnostics.Located(window.File, window.Line,
					$"window {window.Name} has a scene in {CWindowSceneReader.FileName} too; the declaration is taken"));
			}
			if (motions.Find(window.Window) is not null)
			{
				problem(CDiagnostics.Located(window.File, window.Line,
					$"window {window.Name} has a window_motion too, which is not applied to a declared window: its enter and leave are"));
			}
		}
	}
}
