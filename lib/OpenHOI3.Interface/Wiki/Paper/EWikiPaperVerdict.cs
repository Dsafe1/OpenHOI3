namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>What a country's paper makes of a story (<c>docs/mechanics/wiki.md</c>, section 4.2).</summary>
public enum EWikiPaperVerdict
{
	/// <summary>Neither its side's success nor its loss: printed by its size.</summary>
	Other,

	/// <summary>Its side won it, or its enemies lost by it: printed first.</summary>
	Success,

	/// <summary>Its own country or its side lost by it: not printed.</summary>
	Loss,
}
