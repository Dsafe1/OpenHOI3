using System;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// One place in a restructuring's template: a brigade, a ship or a wing of one type - or any brigade of one combined
/// arms group, which is how the hundreds of headquarters brigades a mod may have are asked for as one. See
/// <c>docs/mechanics/restructure.md</c>, section 3.
/// </summary>
public readonly record struct CRestructureSlot
{
	private CRestructureSlot(CSubUnitType? type, string group)
	{
		Type = type;
		Group = group;
	}

	/// <summary>The type asked for; null where any brigade of <see cref="Group"/> will do.</summary>
	public CSubUnitType? Type { get; }

	/// <summary>The combined arms group asked for, as the game's own list spells it; empty where a type is asked for.</summary>
	public string Group { get; }

	public bool IsGroup => Type is null;

	/// <summary>A place for one of a type.</summary>
	public static CRestructureSlot Of(CSubUnitType type) => new(type, "");

	/// <summary>A place for any brigade of a combined arms group.</summary>
	public static CRestructureSlot OfGroup(string group) => new(null, group);

	/// <summary>Whether the brigade may stand in this place.</summary>
	public bool Takes(CSubUnit subUnit)
	{
		return Type is not null
			? ReferenceEquals(subUnit.Type, Type)
			: Group.Length != 0 && subUnit.Type.UnitGroup.Equals(Group, StringComparison.OrdinalIgnoreCase);
	}

	public override string ToString() => Type is not null ? Type.Key : "any " + Group;
}
