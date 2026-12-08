using System.Collections.Generic;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// One frame of a video of the war (<c>docs/mechanics/video.md</c>): the hour it shows - a day's last where a frame is a day, else the last of its share of the war - its date as the
/// corner writes it, the moment of the video's scene - the land's holders and sides, the front stressed, the armies' men
/// as labels - and the caption shown, empty for none, with the day it tells of, as a caption may be shown some days after.
/// </summary>
public sealed record CWikiVideoFrame(long Hour, string Date, CWikiMapMoment Moment, string Caption, string CaptionDate)
{
	/// <summary>
	/// The sweeps under way at the frame's moment to the fraction of an hour (<see cref="CWikiWarVideo.Exact"/>), where the
	/// video draws them (<see cref="CWikiWarVideo.Sweep"/>) and any is in view; else null.
	/// Where it is not null, <see cref="Moment"/> holds each sweeping province's holder before its sweep.
	/// </summary>
	public CWikiVideoSweepFrame? Sweep { get; init; }

	/// <summary>
	/// The armies' men lettered onto their land, drawn over the land and under the lines and the counters
	/// (<see cref="EWikiVideoOverlay.CountersAndNumbers"/>); none for the other overlays.
	/// </summary>
	public IReadOnlyList<CWikiVideoLettering> Letters { get; init; } = System.Array.Empty<CWikiVideoLettering>();
}
