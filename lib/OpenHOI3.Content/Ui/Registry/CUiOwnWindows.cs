using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>The engine's own windows a mod may declare (<c>docs/mechanics/uilanguage.md</c>, section 11.9).</summary>
public static class CUiOwnWindows
{
	/// <summary>The loading screen's, over its pictures and under the black it fades to.</summary>
	public const string Loading = "openhoi_loading";

	public static IReadOnlyList<CUiOwnWindow> All { get; } = new[]
	{
		new CUiOwnWindow(Loading)
		{
			Facts = new[] { "number", "line", "share", "percent", "finished", "picture" },
			Doc = "the loading screen, over its slideshow: the step's number, two figures, its line in words without the points it ends in, the share of the "
				+ "load's lines passed, nought to one, and as a percentage; whether the load is over; and how many pictures have come",
		},
	};
}
