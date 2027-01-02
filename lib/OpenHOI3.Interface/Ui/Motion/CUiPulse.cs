using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// A node's opacity, or one layer's, swelling and ebbing without end (<c>docs/mechanics/uilanguage.md</c>, section 14's
/// <c>pulse</c>): from one share to another and back each <see cref="Period"/> seconds, a cosine's way. **Nothing is drawn
/// again for it**: what it is of stands in a group of the renderer's, and that group's alpha alone is set as it goes.
/// </summary>
public sealed record CUiPulse(string Layer, double From, double To, double Period, double Since)
{
	/// <summary>Whether it swells at all, or stands.</summary>
	public bool Moves() => Period > 0 && From != To;

	/// <summary>The same for who wants nothing to move (section 14.2): lit, as bright as it ever is.</summary>
	public CUiPulse Stilled() => this with { From = Math.Max(From, To), To = Math.Max(From, To), Period = 0 };

	/// <summary>The alpha at a moment.</summary>
	public double At(double now) => Period <= 0 ? To
		: From + (To - From) * (0.5 - 0.5 * Math.Cos(2 * Math.PI * Math.Max(0, now - Since) / Period));

	/// <summary>The pulses in an animation as read - itself, or parts of it - begun at a time; empty where it has none.</summary>
	public static IReadOnlyList<CUiPulse> Of(CUiAnimationPlay.Spec spec, double since, CUiLook look)
	{
		var found = new List<CUiPulse>();
		Gather(spec, found, since, look);
		return found;
	}

	private static void Gather(CUiAnimationPlay.Spec spec, List<CUiPulse> found, double since, CUiLook look)
	{
		if (spec.Kind == "pulse")
		{
			var pulse = new CUiPulse(spec.Props.Text("layer"), spec.Props.Get("from") is { } from ? look.NumberOf(from) : 0,
				spec.Props.Get("to") is { } to ? look.NumberOf(to) : 1, spec.Motion.Time, since + spec.Motion.Delay);
			found.Add(look.Still ? pulse.Stilled() : pulse);
		}
		foreach (CUiAnimationPlay.Spec part in spec.Parts)
		{
			Gather(part, found, since, look);
		}
	}
}
