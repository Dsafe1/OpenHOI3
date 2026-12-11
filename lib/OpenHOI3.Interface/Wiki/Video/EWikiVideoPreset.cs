namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// How an MP4 made by ffmpeg is compressed (<c>docs/mechanics/video.md</c>, section 1, <i>The presets</i>): chosen in the
/// dialog, <c>--video-preset=</c> or a command's <c>preset=</c>; <see cref="Normal"/> by default, the film every MP4 was
/// until 11 December 2026. A WebM, the pictures and an MP4 by Windows' encoder have none.
/// </summary>
public enum EWikiVideoPreset
{
	/// <summary>H.264 at CRF 19, x264's <c>medium</c>, at the film's size: the film as it always was, to the byte.</summary>
	Normal,

	/// <summary>Drawn at twice the film's width and height and kept sharper: a film to zoom into, some 2.3 times the size.</summary>
	Quality,

	/// <summary>Compressed harder at the same size: some 42% of the normal file, a little softer.</summary>
	Low,

	/// <summary>Made to fit under Discord's 20 MB: a bit rate worked out from the length, two passes, smaller and fewer frames where needed.</summary>
	Discord,
}
