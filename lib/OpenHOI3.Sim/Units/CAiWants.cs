using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The chain of unit types each of a plan's wants (<see cref="EAiWant"/>) may be written on, the most preferred first.
/// A type's preference for a want is the figure its file gives in an enhanced game (<c>openhoi_ai_armour = 100</c>),
/// else the original's by the type's own key: the original's chains are fixed lists of its named types, here 100 for a
/// chain's first, 80, 60, 40 and 20 down it, and nought for a type that is in none. A want's chain is every type with a
/// preference above nought, the highest first, equals in the database's order. See <c>docs/mechanics/units.md</c>,
/// section 10.2.
/// </summary>
public static class CAiWants
{
	/// <summary>What the key of a want's preference in a unit's file begins with; the want's name follows.</summary>
	public const string KeyPrefix = "openhoi_ai_";

	/// <summary>How many wants there are.</summary>
	public const int Count = 21;

	private static readonly string[] Names =
	{
		"armour", "fast", "mechanised", "mountain", "garrison", "infantry", "paratroops", "marines", "transport_plane",
		"strategic_bomber", "tactical_bomber", "interceptor", "multi_role", "naval_bomber", "submarine", "transport_ship",
		"destroyer", "light_cruiser", "cruiser", "capital_ship", "carrier",
	};

	/// <summary>The original's chains, each its named types in the order it tries them.</summary>
	private static readonly ENamedType[][] Originals =
	{
		new[] { ENamedType.ArmorBrigade, ENamedType.LightArmorBrigade, ENamedType.MechanizedBrigade, ENamedType.MotorizedBrigade, ENamedType.InfantryBrigade },
		new[] { ENamedType.MechanizedBrigade, ENamedType.MotorizedBrigade, ENamedType.CavalryBrigade, ENamedType.InfantryBrigade },
		new[] { ENamedType.MechanizedBrigade, ENamedType.MotorizedBrigade, ENamedType.InfantryBrigade },
		new[] { ENamedType.BergsjaegerBrigade, ENamedType.InfantryBrigade },
		new[] { ENamedType.GarrisonBrigade, ENamedType.InfantryBrigade },
		new[] { ENamedType.InfantryBrigade },
		new[] { ENamedType.ParatrooperBrigade },
		new[] { ENamedType.MarineBrigade },
		new[] { ENamedType.TransportPlane },
		new[] { ENamedType.StrategicBomber },
		new[] { ENamedType.TacticalBomber, ENamedType.Cas },
		new[] { ENamedType.Interceptor },
		new[] { ENamedType.MultiRole },
		new[] { ENamedType.NavalBomber },
		new[] { ENamedType.NuclearSubmarine, ENamedType.Submarine },
		new[] { ENamedType.TransportShip },
		new[] { ENamedType.Destroyer },
		new[] { ENamedType.LightCruiser },
		new[] { ENamedType.HeavyCruiser, ENamedType.LightCruiser },
		new[] { ENamedType.Battleship, ENamedType.HeavyCruiser, ENamedType.LightCruiser },
		new[] { ENamedType.Carrier },
	};

	/// <summary>The preference of a chain's first type where no file says; each place down it is this much less.</summary>
	public const int FirstPreference = 100;

	private const int PreferenceStep = 20;

	/// <summary>A want's name, as a unit's file writes it after <see cref="KeyPrefix"/>.</summary>
	public static string Name(EAiWant want) => Names[(int)want];

	/// <summary>The want a key of a unit's file names, or null where it names none.</summary>
	public static EAiWant? OfKey(string key)
	{
		if (!key.StartsWith(KeyPrefix, StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		string name = key[KeyPrefix.Length..];
		for (int at = 0; at < Names.Length; at++)
		{
			if (Names[at].Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				return (EAiWant)at;
			}
		}
		return null;
	}

	/// <summary>Whether a want is for the land, the sea or the air: its original chain's.</summary>
	public static EUnitBranch Branch(EAiWant want) => CNamedTypes.Branch(Originals[(int)want][0]);

	/// <summary>The original's chain for a want.</summary>
	public static IReadOnlyList<ENamedType> Original(EAiWant want) => Originals[(int)want];

	/// <summary>A type's preference for a want: its file's where it gives one, else the original's by its own key.</summary>
	public static int Preference(CSubUnitType type, EAiWant want)
	{
		if (type.AiPreferences is { } declared && declared.TryGetValue(want, out int given))
		{
			return given;
		}
		if (CNamedTypes.Of(type.Key) is { } own)
		{
			int place = Array.IndexOf(Originals[(int)want], own);
			if (place >= 0)
			{
				return FirstPreference - PreferenceStep * place;
			}
		}
		return 0;
	}

	/// <summary>
	/// The types a want may be written on, the most preferred first. Made once a game - the types and their files'
	/// figures never change in one - and the same whoever makes it first.
	/// </summary>
	public static IReadOnlyList<CSubUnitType> Chain(CGameState state, EAiWant want)
	{
		CSubUnitType[][] chains = state.AiWantChains ??= Build(state);
		return chains[(int)want];
	}

	private static CSubUnitType[][] Build(CGameState state)
	{
		var chains = new CSubUnitType[Count][];
		var found = new List<(int Preference, CSubUnitType Type)>();
		for (int want = 0; want < Count; want++)
		{
			found.Clear();
			foreach (CSubUnitType type in state.SubUnitTypes.Values)
			{
				int preference = Preference(type, (EAiWant)want);
				if (preference > 0)
				{
					found.Add((preference, type));
				}
			}
			found.Sort((a, b) => a.Preference != b.Preference ? b.Preference.CompareTo(a.Preference)
				: a.Type.DatabaseIndex != b.Type.DatabaseIndex ? a.Type.DatabaseIndex.CompareTo(b.Type.DatabaseIndex)
				: string.CompareOrdinal(a.Type.Key, b.Type.Key));
			var chain = new CSubUnitType[found.Count];
			for (int at = 0; at < chain.Length; at++)
			{
				chain[at] = found[at].Type;
			}
			chains[want] = chain;
		}
		return chains;
	}

	/// <summary>The first type of a want's chain that passes a test of the caller's - whether the country may use it - or null.</summary>
	public static CSubUnitType? FirstThat(CGameState state, EAiWant want, Func<CSubUnitType, bool> usable)
	{
		foreach (CSubUnitType type in Chain(state, want))
		{
			if (usable(type))
			{
				return type;
			}
		}
		return null;
	}

	/// <summary>
	/// The type a want is written on where the original writes it whether the country may use one or not: the first that
	/// passes the caller's test, else the chain's last - the original's chains all ending in what every country has - or
	/// null for a chain of none.
	/// </summary>
	public static CSubUnitType? FirstOrLast(CGameState state, EAiWant want, Func<CSubUnitType, bool> usable)
	{
		IReadOnlyList<CSubUnitType> chain = Chain(state, want);
		return FirstThat(state, want, usable) ?? (chain.Count > 0 ? chain[^1] : null);
	}
}
