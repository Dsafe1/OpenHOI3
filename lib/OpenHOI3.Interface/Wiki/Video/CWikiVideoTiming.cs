using System;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// When each frame of a video of the war is (<c>docs/mechanics/video.md</c>, section 4, <i>The frames</i>): the war runs
/// so many days a second and the film so many frames a second, so a frame is <c>24 × days a second / frames a second</c>
/// hours of the war - 6.4 at 8 days and 30 frames - and frame <c>n</c> shows the hour
/// <c>from + (n + 1) × hours a frame − 1</c>, rounded up to a whole hour: the last hour of its share of the war. With as
/// many frames a second as days, a frame is a day and shows the day's last hour, as every video did before the frames a
/// second could be chosen.
/// </summary>
public static class CWikiVideoTiming
{
	/// <summary>How far a label glides toward where it belongs in a day of the war (<see cref="CWikiVideoLabels.Glide"/>).</summary>
	public const double DayGlide = 0.18;

	/// <summary>The hours of the war a frame stands for: <c>24 × days a second / frames a second</c>.</summary>
	public static double HoursPerFrame(int daysPerSecond, int fps) => (double)CGameState.HoursPerDay * daysPerSecond / fps;

	/// <summary>
	/// The frames from the first hour <paramref name="from"/> to the last <paramref name="to"/>: the hours between in shares of
	/// a frame's, the last share whole however little of it there is; 0 where the last comes before the first.
	/// </summary>
	public static int Frames(long from, long to, int daysPerSecond, int fps)
	{
		long hours = to - from + 1, perSecond = (long)CGameState.HoursPerDay * daysPerSecond;
		return hours <= 0 ? 0 : (int)((hours * fps + perSecond - 1) / perSecond);
	}

	/// <summary>
	/// The hour frame <paramref name="frame"/> shows, counted from the first hour <paramref name="from"/>: the last of its
	/// share of the war, <c>from + (frame + 1) × hours a frame − 1</c> rounded up to a whole hour - never before the first,
	/// however short a frame is. Not cut to the video's last hour, which the caller does.
	/// </summary>
	public static long Moment(long from, int frame, int daysPerSecond, int fps) =>
		from + ((frame + 1L) * CGameState.HoursPerDay * daysPerSecond + fps - 1) / fps - 1;

	/// <summary>
	/// The moment frame <paramref name="frame"/> shows with its fraction of an hour kept, <c>from + (frame + 1) × hours a
	/// frame − 1</c>: at or before <see cref="Moment"/>, the whole hour the record is walked to, and less than an hour before
	/// it. What moves between hours - a counter on its way (<see cref="CWikiVideoMotion"/>), a province being swept
	/// (<see cref="CWikiVideoSweeps"/>) - is drawn at it, so that frames
	/// shorter than an hour still move. Not cut to the video's last hour, which the caller does.
	/// </summary>
	public static double ExactMoment(long from, int frame, int daysPerSecond, int fps) =>
		from + (double)((frame + 1L) * CGameState.HoursPerDay * daysPerSecond) / fps - 1;

	/// <summary>
	/// How far a label glides toward where it belongs each frame (<see cref="CWikiVideoLabels.Glide"/>): <see cref="DayGlide"/>
	/// a day, so <c>1 − 0.82^(hours a frame / 24)</c> a frame - a day's frame its own figure, to the last bit, so that a
	/// frame a day glides as it always did.
	/// </summary>
	public static double Glide(int daysPerSecond, int fps) =>
		daysPerSecond == fps ? DayGlide : 1 - Math.Pow(1 - DayGlide, (double)daysPerSecond / fps);

	/// <summary>
	/// The most frames a caption waits to be shown: <paramref name="days"/> of the war in frames, at least one - as many
	/// frames as days where a frame is a day.
	/// </summary>
	public static int FramesIn(int days, int daysPerSecond, int fps) => (int)Math.Max(1, (long)days * fps / daysPerSecond);
}
