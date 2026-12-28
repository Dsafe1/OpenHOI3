namespace OpenHOI3.Sim.Combat;

/// <summary>
/// What one line of a battle's condition asks: a tactic's <c>trigger</c>, or a gainable
/// trait's. All of them ask of a side of a battle, and some of a leader on it.
/// </summary>
public enum ECombatCondition
{
	/// <summary>The side attacks, or does not.</summary>
	IsAttacker,

	/// <summary>The side's front takes more than the battle's width, or does not.</summary>
	FrontageFull,

	/// <summary>The side has a unit in reserve, or has not.</summary>
	Reserves,

	/// <summary>The side's leader has that much more skill than the other side's, or more.</summary>
	SkillAdvantage,

	/// <summary>The side's leader has that much skill, or more.</summary>
	Skill,

	/// <summary>A unit on the side's front has an armoured brigade, or none has.</summary>
	HasArmourUnit,

	/// <summary>The side's leader has the trait himself, by its name.</summary>
	Trait,

	/// <summary>The battle's province is of that terrain, by its name.</summary>
	Terrain,

	/// <summary>The battle's province is colder than that many degrees.</summary>
	ProvinceTemperature,

	/// <summary>A unit of the side, of the leader asked about if there is one, makes combined arms. Whatever is written after it.</summary>
	HasCombinedArms,

	/// <summary>The side had that modifier in its last hour, by its <c>BM_</c> name.</summary>
	HasCombatModifier,

	/// <summary>The battle is a raid on a convoy, or is not.</summary>
	IsConvoy,

	/// <summary>The battle is over and the side has not lost it, or has.</summary>
	IsWinner,

	/// <summary>An enhanced game's tactic at sea: it is night in the battle's province, or it is not.</summary>
	IsNight,

	/// <summary>An enhanced game's tactic at sea: a surface ship of the side carries torpedoes, or none does.</summary>
	HasTorpedoes,

	/// <summary>An enhanced game's tactic at sea: every ship of the side is a submarine, or one is not.</summary>
	OnlySubmarines,

	/// <summary>An enhanced game's tactic at sea: every ship of the other side is a submarine, or one is not.</summary>
	EnemyOnlySubmarines,

	/// <summary>An enhanced game's tactic at sea: a ship of the side is of the type by its name, matched without case.</summary>
	HasShipType,

	/// <summary>
	/// An enhanced game's <c>openhoi_has_carrier</c>: a fleet of the side - the leader's own, where a gainable trait asks for
	/// one - has a carrier. Never in a faithful game.
	/// </summary>
	HasCarrier,

	/// <summary>
	/// An enhanced game's <c>openhoi_has_capital</c>: a fleet of the side - the leader's own, where one is asked for - has a
	/// capital ship that is not a carrier. Never in a faithful game.
	/// </summary>
	HasCapital,

	/// <summary>
	/// An enhanced game's tactic at sea: a country whose ships fight on the side has the technology by its name at that
	/// level or higher.
	/// </summary>
	Technology,

	/// <summary>As <see cref="Technology"/>, of the other side.</summary>
	EnemyTechnology,

	/// <summary>A condition nothing here understands. It never holds.</summary>
	Never,

	All,
	Any,
	None,
}
