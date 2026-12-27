namespace OpenHOI3.Sim.Leaders;

/// <summary>
/// The 31 things a trait can do, numbered as the original numbers them - which is the
/// order the comment at the head of <c>common/traits.txt</c> lists them in. The key a
/// trait writes is the name in lower case with words joined by underscores.
/// See <c>docs/mechanics/leaders.md</c>, section 3.
/// </summary>
public enum ETraitEffect
{
	XpGain = 0,
	SurpriseChance = 1,
	SupplyConsumption = 2,
	DefenceModifier = 3,
	OffenceModifier = 4,
	CombatMoveSpeed = 5,
	WinterAttrition = 6,
	RiverAttack = 7,
	FortAttack = 8,
	CombinedArmsBonus = 9,
	OutOfSupplyModifier = 10,
	SubmarineAttack = 11,
	DisengageTimer = 12,
	SpreadOut = 13,
	SpottingChance = 14,
	DefenderSoftness = 15,
	StrategicAttack = 16,
	NavalAttack = 17,
	NightAttack = 18,
	TacticalAttack = 19,
	DissentImpact = 20,
	EncirclementBonus = 21,
	EnvelopmentBonus = 22,
	ExperienceBonus = 23,
	FortDefence = 24,
	AmphAttack = 25,
	DiginBonus = 26,
	ParadropMission = 27,
	TerrainSpeed = 28,
	TerrainAttack = 29,
	TerrainDefence = 30,

	// An enhanced game's own, from 100 so the original's numbering is never met: read in any game, they do something
	// only in an enhanced one, and none counts towards the sixteen (docs/mechanics/leaders.md, section 3.1).

	/// <summary>Added to each of the fleet's ships' <c>convoy_attack</c> that has any, as it raids and as it fights a convoy.</summary>
	OpenhoiConvoyAttack = 100,

	/// <summary>Points added to the chance of a submarine's surprise, <c>NAVAL_COMBAT_SUB_SURPRISE_CHANCE</c>.</summary>
	OpenhoiSubSurpriseChance = 101,

	/// <summary>Points off the target's chance to avoid each of the fleet's torpedoes.</summary>
	OpenhoiTorpedoHitChance = 102,

	/// <summary>Points off the target's chance to avoid each of the fleet's gun shots.</summary>
	OpenhoiGunHitChance = 103,

	/// <summary>A share added to the fleet's spotting of submarines only, beside <see cref="SpottingChance"/>.</summary>
	OpenhoiSubSpottingChance = 104,

	/// <summary>
	/// A share added to the mission efficiency of the air groups aboard the fleet's carriers on carrier protection
	/// (<c>CAG_DUTY</c>), in the air and as they bomb ships.
	/// </summary>
	OpenhoiCagDutyEfficiency = 105,

	/// <summary>A share added to the attack of the fleet's capital ships that are not carriers.</summary>
	OpenhoiCapitalAttack = 106,

	/// <summary>Points added to the chances the fleet's ships avoid an enemy's torpedo, to the most a chance may be.</summary>
	OpenhoiTorpedoAvoidChance = 107,

	/// <summary>A share off the strength the fleet's ships lose to each hit at sea, guns' and torpedoes'.</summary>
	OpenhoiDamageReduction = 108,

	/// <summary>A share added to the mission efficiency an escorting or patrolling fleet looks for a raider with.</summary>
	OpenhoiEscortEfficiency = 109,
}
