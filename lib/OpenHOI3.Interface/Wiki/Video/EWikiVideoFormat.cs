namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>What a video is written as (<c>docs/mechanics/video.md</c>, section 1).</summary>
public enum EWikiVideoFormat
{
	/// <summary>A WebM film of VP8 key frames, written by the engine itself: always there.</summary>
	Webm,

	/// <summary>An MP4 film of H.264, by ffmpeg where it is found, or by Windows' own encoder.</summary>
	Mp4,

	/// <summary>A folder of PNG pictures, one a frame: no video, and only where it is chosen.</summary>
	Frames,
}
