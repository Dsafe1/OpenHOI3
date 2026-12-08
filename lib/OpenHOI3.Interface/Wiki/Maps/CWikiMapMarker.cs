namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A unit's counter, or a mark, at a place: the unit type whose counter sprite it draws, as the game's map chooses one
/// (<c>CCounterText.TypeKey</c>; empty for a plain mark), its shade - its side's - and the words under it, a strength or a
/// name, already written. Markers at one place are drawn stacked, in their order, the first at the bottom, and a stack's
/// words are its top marker's, as only the top counter of the game's stacks carries its figures: a page that sums a
/// stack writes the sum on its last.
/// </summary>
public sealed class CWikiMapMarker
{
	public CWikiMapPoint At { get; init; }

	/// <summary>
	/// Where it stands between two places, in map pixels as <see cref="At"/>'s with their fractions kept - a video's counter
	/// on its way from one province to the next (<c>video.md</c>, section 4, <i>Moving</i>), <see cref="At"/> the province
	/// it left; none, at <see cref="At"/>. A marker standing between places is a stack of its own.
	/// </summary>
	public (double X, double Y)? Between { get; init; }

	public string Type { get; init; } = "";

	public CWikiMapShade Shade { get; init; }

	public string Label { get; init; } = "";

	/// <summary>
	/// The hours it stands, where it is keyed by time - a unit's counter at a step of its road, a battle from its start: a
	/// moment shows it where its hour is at or after <see cref="From"/> and before <see cref="To"/>
	/// (<see cref="CWikiMapScene.LayersOf"/>). Unset, it stands at every moment.
	/// </summary>
	public long From { get; init; } = long.MinValue;

	public long To { get; init; } = long.MaxValue;

	/// <summary>Whether it stands only for a time.</summary>
	public bool IsTimed => From != long.MinValue || To != long.MaxValue;

	/// <summary>Whether a moment at an hour shows it.</summary>
	public bool StandsAt(long hour) => hour >= From && hour < To;

	/// <summary>The page it stands for - a battle's - for a renderer that opens it on a click; none for a mark of nothing.</summary>
	public CWikiAddress? Link { get; init; }

	/// <summary>
	/// The counter's size mark, as the game's map gives a unit's (<c>CCounterText.Size</c>; <c>mapunits.md</c>, section 2):
	/// 0 a division of one brigade (X), 1 a division (XX), up to 5 a theatre (XXXXXX).
	/// </summary>
	public int Size { get; init; } = 1;

	/// <summary>
	/// How many units it stands for, where one counter is drawn for several - a video's, its divisions
	/// (<c>video.md</c>, section 4, <i>The choices</i>): more than one drawn as a stack, plates behind it and the figure in
	/// its corner; one, a counter alone.
	/// </summary>
	public int Count { get; init; } = 1;
}
