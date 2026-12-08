namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// How a video's counter goes from one province to the next on a division's leg (<see cref="CWikiVideoLeg"/>;
/// <c>docs/mechanics/video.md</c>, section 4, <i>Moving</i>).
/// </summary>
public enum EWikiVideoLeg
{
	/// <summary>A march between two land provinces that touch, or a hop between two near that do not (<see cref="CWikiVideoMotion.HopReach"/>): the counter glides from one unit point to the other.</summary>
	Glide,

	/// <summary>Any other move between two land provinces - a teleport home, a move the record saw only its ends of: the counter stands until it arrives, and is then there.</summary>
	Jump,

	/// <summary>To or from the sea: a division aboard a fleet is not drawn, so the counter is gone at its boarding and back at its landing.</summary>
	Sea,
}
