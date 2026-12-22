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

	/// <summary>The words it was last painted with while they are typed in (<see cref="CUiValueChange.Standing"/>); null for any other.</summary>
	public string? Standing { get; set; }

	/// <summary>When each of a meter's blocks was lit; null for any other node.</summary>
	public CUiBlockHeat? Heat { get; set; }

	/// <summary>Its own animation playing (<c>animate</c>), and since when; null where none is.</summary>
	public (CUiAnimationPlay.Spec Spec, double Since)? Play { get; set; }

	/// <summary>The lights of it that swell and ebb: the whole of it, or a layer; null for none.</summary>
	public IReadOnlyList<CUiPulse>? Pulses { get; set; }

	/// <summary>The effect of the atmosphere an <c>effect</c> part shows, which goes on through the window being painted again; null for any other.</summary>
	public Effects.CUiLightsPlayer? Effect { get; set; }

	/// <summary>Whether it is there: one that comes back plays its <c>on = shown</c> again.</summary>
	public bool There { get; set; }

	/// <summary>Where a <c>scroll</c>'s content stands in it; null for any other node.</summary>
	public CUiScrollPane? Pane { get; set; }

	/// <summary>Where a <c>view</c>'s content stands in it; null for any other node.</summary>
	public CUiViewPane? View { get; set; }

	/// <summary>The plane a <c>lean</c> group stands on; null for any other node.</summary>
	public CUiLeanPane? Lean { get; set; }
}
