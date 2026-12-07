namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// One subject's part in one battle, as the record book counts it (<see cref="CWikiRecordBook"/>): a commander's, a
/// unit's or a country's - the camp it fought for, when the battle began and ended, whether it is over, its result for
/// that camp, and what was lost and dealt. A commander's losses are his camp's in the land engagements he was in, as his
/// page counts them; a unit's its own over the battle; a country's the men its army lost and the men the other camp lost.
/// </summary>
public sealed class CWikiBout
{
	public required int Battle { get; init; }

	/// <summary>The camp it fought for: 1 those who attacked first, 2 the others.</summary>
	public required int Camp { get; init; }

	/// <summary>The hour the battle's first engagement began.</summary>
	public long Start { get; init; }

	/// <summary>The hour its last engagement ended, or now for one still being fought.</summary>
	public long End { get; init; }

	/// <summary>Whether none of its engagements is still being fought.</summary>
	public bool Over { get; init; }

	/// <summary>1 its camp won the battle, -1 it lost, 0 neither - undecided, or not yet.</summary>
	public int Result { get; init; }

	/// <summary>
	/// Strength lost, in thousandths - a commander's camp's on land, a unit's own, a country's army's on land and under air
	/// attack.
	/// </summary>
	public long LostRaw { get; set; }

	/// <summary>A country's: the strength the other camp's armies lost in the battle, in thousandths.</summary>
	public long EnemyRaw { get; set; }

	/// <summary>Strength dealt as <c>battle_unit.strength_dealt</c> keeps it, on land alone, before <see cref="CWikiRecord.Dealt"/>.</summary>
	public long DealtRaw { get; set; }

	/// <summary>A country's: the men its army lost in the battle, <see cref="LostRaw"/> rounded once.</summary>
	public long MenLost { get; set; }

	/// <summary>A country's: the men the other camp's countries lost in it, <see cref="EnemyRaw"/> rounded once.</summary>
	public long EnemyMen { get; set; }
}
