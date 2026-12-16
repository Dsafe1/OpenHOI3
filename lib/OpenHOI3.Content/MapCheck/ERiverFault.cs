namespace OpenHOI3.Content.MapCheck;

/// <summary>The ways a river can be painted wrongly (<c>docs/maprivers.md</c>, section 2).</summary>
public enum ERiverFault
{
	/// <summary>It goes round in a ring.</summary>
	Ring,

	/// <summary>River pixels on land no source leads to: never drawn, and a crossing all the same.</summary>
	NoSource,

	/// <summary>A source with no river beside it: nothing is drawn.</summary>
	LoneSource,

	/// <summary>It ends a pixel or two short of another river, with no junction.</summary>
	StopsShort,

	/// <summary>A junction with no river beyond it.</summary>
	JunctionToNothing,
}
