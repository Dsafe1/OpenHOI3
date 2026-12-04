namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// A line of a video's caption (<c>docs/mechanics/video.md</c>, section 5): what happened - "Germany declares war on
/// Poland" - the hour the record told it at, and how much it matters beside the others waiting, its kind's weight grown with
/// the size of the countries in it.
/// </summary>
public sealed record CWikiVideoCaption(long Hour, double Weight, string Text);
