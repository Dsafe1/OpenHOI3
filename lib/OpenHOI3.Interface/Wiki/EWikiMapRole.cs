namespace OpenHOI3.Interface.Wiki;

/// <summary>What a province is in a map of an encirclement (<c>docs/mechanics/wiki.md</c>, section 5), and so its shade.</summary>
public enum EWikiMapRole
{
	/// <summary>Land held by neither side: a neutral's, or a country's in another war.</summary>
	Other,

	/// <summary>Land of the trapped country, or of one fighting on its side, outside the pocket.</summary>
	TrappedSide,

	/// <summary>Land of the encircler, or of one fighting on its side against the trapped country.</summary>
	EncirclerSide,

	/// <summary>The pocket's own land at the frame's stage.</summary>
	Encircled,

	/// <summary>Sea, and the map's pixels no province has.</summary>
	Sea,
}
