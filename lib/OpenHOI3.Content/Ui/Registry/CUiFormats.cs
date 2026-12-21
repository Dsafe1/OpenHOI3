using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>The formats a binding's value may follow a bar with (<c>docs/mechanics/uilanguage.md</c>, section 13.3).</summary>
public static class CUiFormats
{
	public static IReadOnlyList<CUiFormat> All { get; } = new[]
	{
		new CUiFormat("signed") { Doc = "a sign before a figure above nought" },
		new CUiFormat("percent") { Doc = "a share as a percentage" },
		new CUiFormat("whole") { Doc = "a figure rounded to a whole number" },
		new CUiFormat("upper") { Doc = "written in capitals" },
		new CUiFormat("ramp") { TakesName = true, Doc = "a number made a colour by a theme's ramp: `ramp:threat`" },
	};
}
