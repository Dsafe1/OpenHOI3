namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>An arrow from one place to another, what it tells and its shade.</summary>
public sealed class CWikiMapArrow
{
	public CWikiMapPoint From { get; init; }

	public CWikiMapPoint To { get; init; }

	public EWikiMapArrowStyle Style { get; init; }

	public CWikiMapShade Shade { get; init; }
}
