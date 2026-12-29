namespace OpenHOI3.Sim.Units;

/// <summary>Why a brigade, ship or air wing lost strength, as <see cref="CStrengthTrace"/> tells the playthrough record.</summary>
public enum ELossCause
{
	/// <summary>A land, naval or air battle's fire.</summary>
	Combat,
	/// <summary>A bombing mission: the bombed - land units, a fleet in port - and the bombers to its defence.</summary>
	Bombing,
	/// <summary>A nuclear bomb.</summary>
	Nuke,
	/// <summary>Carried on a transport, a carrier or a plane that was hit.</summary>
	Transport,
	/// <summary>The day's attrition.</summary>
	Attrition,
	/// <summary>The day's troop rotation.</summary>
	Rotation,
	/// <summary>Shattered in a retreat, cut to a tenth.</summary>
	Shattered,
	/// <summary>An event's or a decision's <c>damage_units</c>, in an enhanced game.</summary>
	Script,
}
