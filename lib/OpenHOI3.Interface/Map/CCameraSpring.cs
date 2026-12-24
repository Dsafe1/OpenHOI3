namespace OpenHOI3.Interface.Map;

/// <summary>
/// Ours, for a mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the camera brought to where it is wanted by a
/// critically damped spring - its speed built up from nought and let down to it, never past a place that stays, the same at
/// any frame rate - in place of the original's fixed share of the gap a frame, which jumps to full speed at once. A step of
/// the closed form's usual approximation, exact to a few parts in a thousand for steps under the spring's time.
/// </summary>
public static class CCameraSpring
{
	/// <summary>How long the camera takes to come most of the way to where it is scrolled or pulled, in seconds.</summary>
	public const float PanSeconds = 0.18f;

	/// <summary>
	/// The same for the height a turn of the wheel or a zoom key wants, after <see cref="LeadSeconds"/>: the two together come
	/// half the way as soon as a spring of 0.18 seconds alone, and the rest of it sooner.
	/// </summary>
	public const float ZoomSeconds = 0.14f;

	/// <summary>
	/// How long the height the spring goes to takes to come to the one wanted (<see cref="Lead"/>): a notch of the wheel is
	/// a jump of what is wanted, and the spring alone answers each with a jump of its pull, felt as a knock a notch.
	/// </summary>
	public const float LeadSeconds = 0.035f;

	/// <summary>What the spring goes to brought a step of <paramref name="seconds"/> nearer to what is wanted.</summary>
	public static float Lead(float at, float wanted, float seconds)
	{
		return wanted + (at - wanted) * System.MathF.Exp(-seconds / LeadSeconds);
	}

	/// <summary>
	/// One step of <paramref name="seconds"/>: the value moved towards <paramref name="target"/> and its speed, per
	/// second, carried in <paramref name="speed"/>, with the spring taking about <paramref name="time"/> to close the gap. A
	/// place moved the other way on the way there is passed by as much as the speed asks and come back to: stopped on it, as
	/// it was, the camera jerked each time the wheel turned round.
	/// </summary>
	public static float Step(float current, float target, ref float speed, float time, float seconds)
	{
		time = System.MathF.Max(0.0001f, time);
		float omega = 2f / time;
		float x = omega * seconds;
		float decay = 1f / (1f + x + 0.48f * x * x + 0.235f * x * x * x);
		float gap = current - target;
		float pull = (speed + omega * gap) * seconds;
		speed = (speed - omega * pull) * decay;
		return target + (gap + pull) * decay;
	}

	/// <summary>Whether the spring has come to rest: within <paramref name="near"/> of the place, and all but still.</summary>
	public static bool Settled(float current, float target, float speed, float near)
	{
		return System.MathF.Abs(current - target) <= near && System.MathF.Abs(speed) <= near * 4f;
	}
}
