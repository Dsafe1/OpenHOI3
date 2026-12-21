using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The axes of the look (<c>docs/mechanics/uilanguage.md</c>, sections 8.3 and 18): theme and density, two instances of
/// one mechanism. A third - larger text, less motion - is a row here.
/// </summary>
public static class CUiAxes
{
	public static IReadOnlyList<CUiAxis> All { get; } = new[]
	{
		new CUiAxis("theme", "ui_theme", "") { HasParents = true, Doc = "a theme: the look's colours, faces and figures" },
		new CUiAxis("density", "ui_density", "default") { Doc = "a density: token overrides laid over whatever theme is chosen" },
	};
}
