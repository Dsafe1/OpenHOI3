using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The factions of a game and the colour each is shown in, by the Wiki's maps and war videos and by the faction map mode
/// alike (<c>docs/mechanics/video.md</c>, section 3; <c>custommapmodes.md</c>, section 10). The original gives a faction no
/// colour in any file: these are this engine's.
/// </summary>
public static class CFactionColours
{
	/// <summary>
	/// The factions' colours by their usual keys: the Axis a clear mid grey, lighter than the sea's dark blue and darker than
	/// the neutrals' paper; the Allies blue and the Comintern red, full but not glaring, as they are laid nearly solid.
	/// </summary>
	public static readonly (byte R, byte G, byte B) Axis = (132, 132, 138), Allies = (32, 82, 200), Comintern = (196, 32, 32);

	private static readonly (string Key, (byte R, byte G, byte B) Colour)[] Known =
	{
		("axis", Axis), ("allies", Allies), ("comintern", Comintern),
	};

	/// <summary>A faction of a mod's own, in the order met.</summary>
	public static readonly IReadOnlyList<(byte R, byte G, byte B)> Spare = new (byte R, byte G, byte B)[] { (46, 140, 80), (130, 70, 160), (30, 140, 150) };

	/// <summary>The game's factions: the usual three first, then any other an ideology group names or a country is in.</summary>
	public static List<string> Factions(CGameState state)
	{
		var factions = new List<string>();
		foreach ((string key, _) in Known)
		{
			string named = state.IdeologyGroups.Select(g => g.Faction).FirstOrDefault(f => f.Equals(key, StringComparison.OrdinalIgnoreCase)) ?? "";
			if (named.Length > 0)
			{
				factions.Add(named);
			}
		}
		foreach (string faction in state.IdeologyGroups.Select(g => g.Faction).Concat(state.Countries.Select(c => c.Faction)))
		{
			if (faction.Length > 0 && !factions.Contains(faction, StringComparer.OrdinalIgnoreCase))
			{
				factions.Add(faction);
			}
		}
		return factions;
	}

	/// <summary>The colour of a faction by its place in <see cref="Factions"/>.</summary>
	public static (byte R, byte G, byte B) Of(IReadOnlyList<string> factions, int index)
	{
		return KnownColour(factions[index]) ?? Spare[factions.Take(index).Count(f => KnownColour(f) is null) % Spare.Count];
	}

	private static (byte R, byte G, byte B)? KnownColour(string faction)
	{
		foreach ((string key, (byte R, byte G, byte B) colour) in Known)
		{
			if (key.Equals(faction, StringComparison.OrdinalIgnoreCase))
			{
				return colour;
			}
		}
		return null;
	}
}
