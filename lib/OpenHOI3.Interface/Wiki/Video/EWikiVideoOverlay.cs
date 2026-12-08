namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// What a video of the war draws over the land (<c>docs/mechanics/video.md</c>, section 4), under the date, the caption,
/// the legend and the credit, which every frame has: the armies' men written large, the divisions' counters where they
/// stand, or nothing. Chosen in the dialog, <c>--video-overlay=</c> or a command's <c>overlay=</c>; the numbers by default.
/// </summary>
public enum EWikiVideoOverlay
{
	/// <summary>Each army's men, "3,137,624", written over its land (<see cref="CWikiWarVideo.LeastMen"/>): the video as it was first made.</summary>
	Numbers,

	/// <summary>
	/// A counter for each side's divisions in a province, where they stand: the game's own counter, in its side's colour in
	/// the factions' shading and its owner's in the others, its largest division's unit type and a size mark by how many
	/// divisions it stands for (<see cref="CWikiWarVideo.CounterSize"/>).
	/// </summary>
	Counters,

	/// <summary>Nothing over the land: its colours, the borders and the front alone.</summary>
	Nothing,

	/// <summary>
	/// The counters as <see cref="Counters"/> draws them, and under them, under the front, each army's men lettered large onto
	/// the land it holds, as an atlas names a country - along the land's length, as large as it holds, in a darker shade of
	/// its colour, the terrain showing through (<see cref="CWikiVideoLetters"/>).
	/// </summary>
	CountersAndNumbers,
}
