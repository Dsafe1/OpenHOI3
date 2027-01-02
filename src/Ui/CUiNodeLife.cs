using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui;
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

	/// <summary>What <see cref="Play"/> does to it at the moment last asked for, which one frame asks for many times over: of its own node, of all that stands in it.</summary>
	public (CUiAnimationPlay.Spec? Spec, double Since, double Now, CUiRect Place, CUiAnimFrame? Frame) Posed { get; set; }

	/// <summary>Its animations that are played out and back (<c>back = yes</c>), each where it is; null for a node that has none.</summary>
	public IReadOnlyList<CUiHeldPlay>? Held { get; set; }

	/// <summary>Whether an animation of its own does something to it now.</summary>
	public bool IsPosed(double now)
	{
		if (Play is not null)
		{
			return true;
		}
		foreach (CUiHeldPlay held in Held ?? Array.Empty<CUiHeldPlay>())
		{
			if (held.IsPosed(now))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether one of those is out or on its way there: the node is going, or gone.</summary>
	public bool IsAway
	{
		get
		{
			foreach (CUiHeldPlay held in Held ?? Array.Empty<CUiHeldPlay>())
			{
				if (held.Clock.Out)
				{
					return true;
				}
			}
			return false;
		}
	}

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
