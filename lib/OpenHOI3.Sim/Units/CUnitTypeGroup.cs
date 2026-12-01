using OpenHOI3.Sim.Combat;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The group a unit type falls in, as the original's ration of a type counts it - the original's
/// <c>SubUnitTypeGroup</c>, answering the group's representative type. Every figure and key is the original's own. See
/// <c>reversing/findings/FINDINGS-ministers.md</c> C.5.
/// </summary>
public static class CUnitTypeGroup
{
	/// <summary>Under this softness a land brigade is in the armour's group.</summary>
	private const long ArmourSoftness = 500;

	private const string Paradrop = "can_paradrop";

	/// <summary>
	/// A ship: a carrier's group where it carries aircraft, the heavy cruiser its own, a capital ship the battleship's,
	/// a transport or a submarine its own, and any other the destroyer's. Anything else: its own where it is no land
	/// type, has no width or is the headquarters; the armour's where it is softer than a half; its own where it may
	/// drop or is the mountain or marine brigade; and the infantry's otherwise. A representative the files do not have
	/// leaves the type its own.
	/// </summary>
	public static CSubUnitType Of(CGameState state, CSubUnitType type)
	{
		ENamedType? group;
		if (type.Branch == EUnitBranch.Naval)
		{
			if (type.Stats[CShipCensus.CarrierSize].Raw > 0)
			{
				group = ENamedType.Carrier;
			}
			else if (type.Named == ENamedType.HeavyCruiser)
			{
				group = null;
			}
			else if (type.Flag(CShipCensus.CapitalFlag))
			{
				group = ENamedType.Battleship;
			}
			else if (type.Flag(CShipCensus.TransportFlag) || type.Flag(CShipCensus.SubmarineFlag))
			{
				group = null;
			}
			else
			{
				group = ENamedType.Destroyer;
			}
		}
		else if (type.Branch != EUnitBranch.Land || type.Stats[CSubUnitType.CombatWidth].Raw <= 0 || type.Named == ENamedType.HqBrigade)
		{
			group = null;
		}
		else if (type.Stats[CUnitTotals.Softness].Raw < ArmourSoftness)
		{
			group = ENamedType.ArmorBrigade;
		}
		else if (type.Flag(Paradrop) || type.Named is ENamedType.BergsjaegerBrigade or ENamedType.MarineBrigade)
		{
			group = null;
		}
		else
		{
			group = ENamedType.InfantryBrigade;
		}
		return group is { } named && CNamedTypes.Find(state, named) is { } representative ? representative : type;
	}
}
