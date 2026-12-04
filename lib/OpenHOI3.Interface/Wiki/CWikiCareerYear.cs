namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A year of a career as the record book counts it (<see cref="CWikiRecordBook"/>): the battles begun in it, won and lost,
/// and the men lost and the enemy's men lost in them - each figure exact for its subject's own rule, rounded once.
/// </summary>
public sealed class CWikiCareerYear
{
	public required int Year { get; init; }
	public int Battles { get; set; }
	public int Won { get; set; }
	public int Lost { get; set; }

	/// <summary>Men lost, a strength point a hundred men; nothing for a fleet or a wing.</summary>
	public long MenLost { get; set; }

	/// <summary>The enemy's men lost to the subject's fire (a unit), its side's (a commander), or its enemies' in its battles (a country).</summary>
	public long EnemyMen { get; set; }
}
