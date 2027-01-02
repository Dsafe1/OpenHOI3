using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui.Values;

/// <summary>
/// One binding of a text, <c>[source:path|format]</c> or <c>[source.path|format]</c>
/// (<c>docs/mechanics/uilanguage.md</c>, section 13.3): the source, the path as written - which may hold bindings of
/// its own, <c>[loc:OPENHOI_FOCUS_[item.key]]</c> - and the formats after its bars, each with the name after its colon.
/// </summary>
public sealed record CUiBinding(string Source, string Path, IReadOnlyList<(string Format, string Name)> Formats)
{
	public static readonly IReadOnlyList<(string, string)> NoFormats = Array.Empty<(string, string)>();
}
