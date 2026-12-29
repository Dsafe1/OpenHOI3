using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Leaders;

/// <summary>
/// A general, an admiral or an air marshal, as <c>history/leaders</c> declares him and
/// as the game has made of him since. See <c>docs/mechanics/leaders.md</c>.
/// </summary>
public sealed class CLeader
{
	public CLeader(int id)
	{
		Id = id;
	}

	/// <summary>The number his file gives him, which is what an order of battle names him by.</summary>
	public int Id { get; }

	public string Name { get; set; } = "";

	/// <summary>The country whose leader he is, which his file says.</summary>
	public CCountryTag? Country { get; set; }

	public ELeaderType Type { get; set; }

	/// <summary>
	/// 0 for a leader not yet in service, then 1 to 4. Which units he may command depends
	/// on it, and nothing else about him.
	/// </summary>
	public int Rank { get; set; }

	public int Skill { get; set; }

	/// <summary>
	/// Not a cap: how fast he learns. What a battle gives him is taken times one and a
	/// fifth of the square of how far his skill is from it - six times at five below -
	/// and a third of that once he is at it or past it: a third at it, and more again
	/// the further past, two fifths at one above. His file's figure for life.
	/// <see cref="CLeaders.AddExperience"/>.
	/// </summary>
	public int MaxSkill { get; set; }

	/// <summary>The skill his file gave him, or -1 where it gave none.</summary>
	public int StartingSkill { get; set; } = -1;

	/// <summary>The experience his file gave him, in whole points; almost always nothing.</summary>
	public int StartingExperience { get; set; }

	/// <summary>
	/// What he has learned, in whole points with 15 binary places as the original keeps
	/// it. Never less than his skill's floor.
	/// </summary>
	public CFixed15 Experience { get; set; }

	public CFixedPoint Loyalty { get; set; }

	/// <summary>The name of his portrait, without the folder or the extension.</summary>
	public string Picture { get; set; } = "";

	/// <summary>His traits, in the order he gained them. One may be there twice.</summary>
	public List<CTrait> Traits { get; } = new();

	/// <summary>
	/// The traits an enhanced game's <c>remove_leader_trait</c> took from him, which a save has to name: a load gives him
	/// his file's traits before it reads what he has.
	/// </summary>
	public HashSet<CTrait> TraitsTaken { get; } = new();

	/// <summary>
	/// Whether an enhanced game's effect changed him while he was not in service. A save holds the leaders in service
	/// alone, so it has to name him beside them.
	/// </summary>
	public bool ChangedWhileInactive { get; set; }

	/// <summary>How far he is towards the traits battles earn, and the hours he has banked.</summary>
	public CTraitProgress TraitProgress { get; } = new();

	/// <summary>
	/// The day his history first gives him a rank, on which a day's pass puts him in
	/// service if he is not already; null where it never does, and then he never is.
	/// </summary>
	public CDate? FirstRankDate { get; set; }

	/// <summary>
	/// The rank that first line of his history names. The original's pass never asks it and gives him rank 1; an
	/// enhanced game's gives him this, held between 1 and 4 (<see cref="Rules.EFix.HistoryLeaderRanks"/>).
	/// </summary>
	public int FirstRank { get; set; }

	/// <summary>The unit he commands, or null.</summary>
	public CUnit? Unit { get; set; }

	public bool HasTrait(ETraitEffect kind)
	{
		foreach (CTrait trait in Traits)
		{
			if (trait.Has(kind))
			{
				return true;
			}
		}
		return false;
	}

	public override string ToString()
	{
		return $"{Name} ({Id})";
	}
}
