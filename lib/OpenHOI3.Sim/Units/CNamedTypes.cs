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

	/// <summary>The type the game has under a named type's key, or null where no unit file has it.</summary>
	public static CSubUnitType? Find(CGameState state, ENamedType named)
	{
		return state.SubUnitTypes.TryGetValue(Keys[(int)named], out CSubUnitType? type) ? type : null;
	}
}
