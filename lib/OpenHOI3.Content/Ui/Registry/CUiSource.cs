using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// A source a binding names (<c>docs/mechanics/uilanguage.md</c>, section 13.3): <c>[element:name.plain]</c>,
/// <c>[data.focus.days]</c>. For <c>element</c>, the fields an element gives; for the others any path, which is the
/// data's or the fact's own.
/// </summary>
public sealed record CUiSource(string Name) : CUiEntry(Name)
{
	/// <summary>The last part of a path, where only these may be: an element's <c>text</c>, <c>plain</c>...</summary>
	public IReadOnlyList<string> Fields { get; init; } = Array.Empty<string>();
}
