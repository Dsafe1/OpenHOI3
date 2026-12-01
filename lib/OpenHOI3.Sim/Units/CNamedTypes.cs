using System;
using System.Collections.Generic;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// The one place that knows the keys of the original's named unit types (<see cref="ENamedType"/>). A rule asks a type
/// which of them it is (<see cref="CSubUnitType.Named"/>) or asks here for the type that stands for one
/// (<see cref="Find"/>); no rule spells a unit's key out itself. The keys are the original's own, kept where its
/// database keeps a type under each as it reads the unit files. See <c>docs/mechanics/units.md</c>, section 10.
/// </summary>
public static class CNamedTypes
{
	/// <summary>How many there are.</summary>
	public const int Count = 33;

	/// <summary>An enhanced game's key in a unit's file: the named type the unit counts as, by that type's key.</summary>
	public const string CountsAsKey = "openhoi_counts_as";

	/// <summary>An enhanced game's key in a unit's file: yes on the one type that stands for the named type it counts as.</summary>
	public const string StandardKey = "openhoi_standard";

	private static readonly string[] Keys =
	{
		"armor_brigade",
		"heavy_armor_brigade",
		"infantry_brigade",
		"motorized_brigade",
		"mechanized_brigade",
		"bergsjaeger_brigade",
		"marine_brigade",
		"paratrooper_brigade",
		"police_brigade",
		"garrison_brigade",
		"militia_brigade",
		"tactical_bomber",
		"cas",
		"cag",
		"strategic_bomber",
		"naval_bomber",
		"interceptor",
		"multi_role",
		"transport_plane",
		"hq_brigade",
		"cavalry_brigade",
		"anti_tank_brigade",
		"light_armor_brigade",
		"transport_ship",
		"assault_ship",
		"submarine",
		"nuclear_submarine",
		"battleship",
		"battlecruiser",
		"heavy_cruiser",
		"light_cruiser",
		"destroyer",
		"carrier",
	};

	private static readonly Dictionary<string, ENamedType> ByKey = Index();

	private static Dictionary<string, ENamedType> Index()
	{
		var index = new Dictionary<string, ENamedType>(StringComparer.OrdinalIgnoreCase);
		for (int at = 0; at < Keys.Length; at++)
		{
			index[Keys[at]] = (ENamedType)at;
		}
		return index;
	}

	/// <summary>The key the unit files give a named type.</summary>
	public static string Key(ENamedType named) => Keys[(int)named];

	/// <summary>Which named type a key is, as the game's list of types finds a key: without case. Null for any other.</summary>
	public static ENamedType? Of(string key) => ByKey.TryGetValue(key, out ENamedType named) ? named : null;

	/// <summary>Whether a named type is of the land, the sea or the air, as Their Finest Hour's own files have each.</summary>
	public static EUnitBranch Branch(ENamedType named)
	{
		if (named >= ENamedType.TransportShip)
		{
			return EUnitBranch.Naval;
		}
		return named is >= ENamedType.TacticalBomber and <= ENamedType.TransportPlane ? EUnitBranch.Air : EUnitBranch.Land;
	}

	/// <summary>
	/// The type that stands for a named type - the one the engine makes a unit of, or takes a figure from, where the
	/// original takes the type it keeps under that key - or null where the game has none. In a game whose unit files
	/// declare nothing it is the type under the key. In an enhanced game it is the type its file marks the standard
	/// (<see cref="CSubUnitType.IsStandard"/>) of those that count as the named type, else the type under the key where
	/// that still counts as it (<see cref="Standards"/>, worked out as the files are read).
	/// </summary>
	public static CSubUnitType? Find(CGameState state, ENamedType named)
	{
		if (state.NamedStandards is { } standards)
		{
			return standards.TryGetValue(named, out CSubUnitType? standard) ? standard : null;
		}
		return state.SubUnitTypes.TryGetValue(Keys[(int)named], out CSubUnitType? type) ? type : null;
	}

	/// <summary>The type under a named type's own key, whatever stands for it: what a rule that is not the AI's asks.</summary>
	public static CSubUnitType? FindKeyed(CGameState state, ENamedType named)
	{
		return state.SubUnitTypes.TryGetValue(Keys[(int)named], out CSubUnitType? type) ? type : null;
	}

	/// <summary>
	/// Which type stands for each named type among these, taken in the order given: the first marked the standard of
	/// those that count as it, else the one whose own key is the named type's where it counts as it still. A named type
	/// nothing stands for is left out. A second type marked for one named type, and a type marked that counts as none,
	/// are reported and their mark dropped.
	/// </summary>
	public static Dictionary<ENamedType, CSubUnitType> Standards(IEnumerable<CSubUnitType> types, Action<string>? report = null)
	{
		var marked = new Dictionary<ENamedType, CSubUnitType>();
		var keyed = new Dictionary<ENamedType, CSubUnitType>();
		foreach (CSubUnitType type in types)
		{
			if (type.Named is not { } named)
			{
				if (type.IsStandard)
				{
					report?.Invoke($"{type.Key}: '{StandardKey}' is set on a type that counts as no named type and was ignored");
					type.IsStandard = false;
				}
				continue;
			}
			if (type.IsStandard)
			{
				if (marked.TryGetValue(named, out CSubUnitType? first))
				{
					report?.Invoke($"{type.Key}: '{StandardKey}' is set for '{Keys[(int)named]}' a second time; the first, {first.Key}, stands");
					type.IsStandard = false;
				}
				else
				{
					marked[named] = type;
				}
			}
			if (Of(type.Key) == named)
			{
				keyed.TryAdd(named, type);
			}
		}
		foreach ((ENamedType named, CSubUnitType type) in keyed)
		{
			marked.TryAdd(named, type);
		}
		return marked;
	}
}
