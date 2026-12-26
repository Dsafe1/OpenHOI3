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
		new CUiFormat("sentence") { Doc = "a caption whose every word begins with a capital, as a sentence has them: the first letter of a line alone, abbreviations left", Capability = "format_sentence" },
		new CUiFormat("tidy") { Doc = "gaps of several spaces made one, and none left before a full stop or a comma: a sentence the game puts together of parts", Capability = "format_tidy" },
		new CUiFormat("letters") { Doc = "its letters one under another, a line each: a name down a badge's side" },
		new CUiFormat("range") { TakesName = true, Doc = "a figure as its share of the way from one to another, nought to one: `range:-200:200`" },
		new CUiFormat("before") { TakesName = true, Doc = "a text up to the first of a sign in it, all of it where it has none: `before:(`" },
		new CUiFormat("word") { TakesName = true, Doc = "one of a text's words, counted from one, nothing where it has not so many: `word:2`" },
		new CUiFormat("from") { TakesName = true, Doc = "a text from the first of a sign in it on, nothing where it has none: `from:(`" },
		new CUiFormat("after") { TakesName = true, Doc = "a text past the first of a sign in it, nothing where it has none: `after::` a value behind its name", Capability = "format_parts" },
		new CUiFormat("change") { Doc = "the figure in a text's brackets, with a minus where it has no sign: a stock's loss, which the game writes by its colour alone", Capability = "format_parts" },
		new CUiFormat("trim") { TakesName = true, Doc = "a text without the signs named, and the spaces, at its end: `trim:,` a list written with a comma after its last", Capability = "format_parts" },
		new CUiFormat("first") { TakesName = true, Doc = "a text's first letters, so many: `first:3` a month in a narrow column", Capability = "format_parts" },
		new CUiFormat("places") { TakesName = true, Doc = "a figure with so many places after its point, rounded: `places:2`", Capability = "format_parts" },
		new CUiFormat("mix") { TakesName = true, Doc = "a colour with so much of a theme's colour mixed into it: `mix:white:0.45`" },
		new CUiFormat("lift") { TakesName = true, Doc = "a colour too dark to be seen mixed towards a theme's, as far as it is under that lightness: `lift:unseen:0.16`" },
		new CUiFormat("ramp") { TakesName = true, Doc = "a number made a colour by a theme's ramp: `ramp:threat`" },
	};
}
