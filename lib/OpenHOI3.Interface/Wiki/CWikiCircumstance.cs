namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A row of a commander's record by circumstance (<see cref="CWikiRecord.LeaderRecordBy"/>): the battles he fought on a
/// ground, under a sky or in a season, and how many of them his side won and lost.
/// </summary>
public sealed class CWikiCircumstance
{
	/// <summary>The ground fought on: the province's terrain, land battles alone.</summary>
	public const int Ground = 0;

	/// <summary>The sky, night, and frozen or muddy ground.</summary>
	public const int Weather = 1;

	/// <summary>The season (<c>CProvince.Climate</c>).</summary>
	public const int Season = 2;

	public required int Group { get; init; }

	/// <summary>What sets the row apart within its group: a terrain's name, a sky's class, a season's number.</summary>
	public required string Key { get; init; }

	/// <summary>The row in words, in sentence case: "In the mountains", "Rain or storm", "Spring".</summary>
	public required string Label { get; init; }

	public int Battles { get; set; }
	public int Won { get; set; }
	public int Lost { get; set; }
}
