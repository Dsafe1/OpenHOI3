namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country another has fought, and what passed between them (<see cref="CWikiRecord.Enemies"/>): the battles in which
/// they stood in opposing camps, won and lost by the first; the men each lost in them, a hundred to a strength point - a
/// coalition's battle counted for each enemy in it; the provinces that passed between them, each way; the convoy ships
/// each sank of the other's.
/// </summary>
public sealed class CWikiEnemy
{
	public required string Country { get; init; }

	public int Battles { get; set; }
	public int Won { get; set; }
	public int Lost { get; set; }

	/// <summary>Strength the first country's army lost in those battles, in thousandths, summed exact.</summary>
	public long StrengthLost { get; set; }

	/// <summary>Strength the enemy's army lost in them, in thousandths, summed exact.</summary>
	public long EnemyStrengthLost { get; set; }

	/// <summary>Men the first country lost in those battles: <see cref="StrengthLost"/> rounded once.</summary>
	public long MenLost => CWikiRecord.Men(StrengthLost);

	/// <summary>Men the enemy lost in them: <see cref="EnemyStrengthLost"/> rounded once.</summary>
	public long EnemyMenLost => CWikiRecord.Men(EnemyStrengthLost);

	/// <summary>Provinces whose control passed from the enemy to the first country.</summary>
	public int ProvincesTaken { get; set; }

	/// <summary>Provinces whose control passed from the first country to the enemy.</summary>
	public int ProvincesLost { get; set; }

	/// <summary>Convoy ships of the enemy's the first country's raiders sank.</summary>
	public int ConvoySunk { get; set; }

	/// <summary>Convoy ships of the first country's the enemy's raiders sank.</summary>
	public int ConvoyLost { get; set; }
}
