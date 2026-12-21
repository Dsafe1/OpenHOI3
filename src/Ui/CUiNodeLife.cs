using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Motion;

namespace OpenHOI3.Ui;

/// <summary>
/// What a node of a declared window holds between frames (<c>docs/mechanics/uilanguage.md</c>, sections 9.3 and 14.1): the
/// states it is in, its face easing between them, and the change its value is showing. A node at rest holds the first
/// alone and is in no list.
/// </summary>
public sealed class CUiNodeLife
{
	public HashSet<string> States { get; set; } = new(StringComparer.OrdinalIgnoreCase);

	public CUiStyleTween? Tween { get; set; }

	public CUiValueChange? Change { get; set; }
}
