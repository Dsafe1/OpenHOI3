namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Where a province's sweep starts from (<c>docs/mechanics/video.md</c>, section 4, <i>Borders that move</i>): the side its
/// taker came over, the taker's land about it, its own middle, or - a handover with no division taking it - the taker's
/// land about the whole region handed over.
/// </summary>
public enum EWikiVideoSweepSeeds
{
	/// <summary>Its texels next to the province its taking divisions came from - a land province or, for a landing, the sea.</summary>
	Origin,

	/// <summary>Its texels next to land of the taker's side: no taker's division came over an edge of it in view - an encirclement closes in from all round.</summary>
	TakerLand,

	/// <summary>Nothing of the taker's about it - a drop from the air, an island: from the texel nearest its middle.</summary>
	Middle,

	/// <summary>Handed over with no division taking it - a peace, an annexation: a region swept from the taker's land about it after the change.</summary>
	Handover,
}
