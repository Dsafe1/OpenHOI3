using System;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A division's move from one province to the next, as a video draws it (<c>docs/mechanics/video.md</c>, section 4,
/// <i>Moving</i>): from <see cref="From"/>, where it arrived at <see cref="Since"/>, to <see cref="To"/>, setting out at <see cref="SetOut"/> and arriving at
/// <see cref="Arrival"/> (<c>unit_moved</c>'s hour); how it goes (<see cref="Kind"/>); whether its setting out is the
/// record's (<c>unit_set_out</c>, or its arrival in <see cref="From"/> where it marched straight on) or estimated; and
/// whether it starts from a stand and ends in one, so that a march going straight on through a province does not stop there.
/// </summary>
public readonly record struct CWikiVideoLeg(int From, int To, long Since, long SetOut, long Arrival, EWikiVideoLeg Kind, bool SetOutRecorded)
{
	/// <summary>Whether the counter starts from a stand - not going straight on from the leg before - and so is eased into its move.</summary>
	public bool EaseIn { get; init; } = true;

	/// <summary>Whether the counter comes to a stand at its end - not going straight on into the leg after - and so is eased out of its move.</summary>
	public bool EaseOut { get; init; } = true;

	/// <summary>Whether it is on its way at an hour: set out at or before it and not yet arrived, gliding.</summary>
	public bool MovingAt(double hour) => Kind == EWikiVideoLeg.Glide && hour >= SetOut && hour < Arrival;

	/// <summary>
	/// How far along the way the counter is at an hour of its move, from 0 at its setting out to 1 at its arrival: eased
	/// (<see cref="Eased"/>) where it starts or ends in a stand, else straight, so that a march going on through a province
	/// keeps its pace.
	/// </summary>
	public double Share(double hour)
	{
		double u = Arrival > SetOut ? Math.Clamp((hour - SetOut) / (Arrival - SetOut), 0, 1) : 1;
		return Eased(u, EaseIn, EaseOut);
	}

	/// <summary>
	/// A share of the time turned into a share of the way, its pace nought at an end eased and one - the straight pace - at an
	/// end not: both, the smoothstep <c>3u² − 2u³</c>; the start alone, <c>2u² − u³</c>; the end alone, its mirror; neither, <c>u</c>.
	/// </summary>
	public static double Eased(double u, bool easeIn, bool easeOut)
	{
		if (easeIn && easeOut)
		{
			return u * u * (3 - 2 * u);
		}
		if (easeIn)
		{
			return u * u * (2 - u);
		}
		if (easeOut)
		{
			double v = 1 - u;
			return 1 - v * v * (2 - v);
		}
		return u;
	}
}
