using System.Collections.Generic;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Wars;

/// <summary>
/// One war: its two sides, the first of each leading it, its name, whether it is limited, the hour it
/// was last declared into, its war goals by the country holding them, and the calls to arms waiting.
/// See <c>docs/mechanics/war.md</c>, section 1.
/// </summary>
public sealed class CWar
{
	public CWar(string name, CDate started = default)
	{
		Name = name;
		Started = started;
		Attackers = new CWarSide(this);
		Defenders = new CWarSide(this);
	}

	/// <summary>
	/// The game whose wars it is in (<see cref="CWarList"/>), told of every change to a side; none before it is put there. A
	/// war is one game's: put in a second game's list, it is that one's.
	/// </summary>
	internal CGameState? Game { get; set; }

	/// <summary>The name the history gives it; empty for a war made in play, which has <see cref="MadeName"/>.</summary>
	public string Name { get; }

	/// <summary>The name a declaration made it, written out when shown (<c>war.md</c>, section 7); none for the history's.</summary>
	public CWarName? MadeName { get; set; }

	/// <summary>The day it began.</summary>
	public CDate Started { get; }

	/// <summary>
	/// For a finished war, the day of the last entry of its history - when it ended; <see cref="CDate.Zero"/> where it has
	/// none. A new game's war exhaustion counts from it (<c>warexhaustion.md</c>, section 3).
	/// </summary>
	public CDate Ended { get; set; }

	public CWarSide Attackers { get; }

	public CWarSide Defenders { get; }

	/// <summary>A limited war: its declarer's allies are not called and its faction does not join (section 5).</summary>
	public bool IsLimited { get; set; }

	/// <summary>A war a country freed by rebels makes on its former owner (<c>rebels.md</c>, section 12). Nothing reads it.</summary>
	public bool IsRevolutionary { get; set; }

	/// <summary>The hour it was last declared into, the original's <c>action</c>.</summary>
	public long Action { get; set; }

	/// <summary>The war goals, under the country holding them, each list in the order they were added.</summary>
	public Dictionary<CCountryTag, List<CWarGoal>> Goals { get; } = new();

	/// <summary>The countries a call to arms in this war waits on, the original's call map. Not saved.</summary>
	public HashSet<CCountryTag> CallsWaiting { get; } = new();

	public bool Involves(CCountryTag tag)
	{
		return Attackers.Contains(tag) || Defenders.Contains(tag);
	}

	/// <summary>The goals the country holds in this war, none where it holds none.</summary>
	public IReadOnlyList<CWarGoal> GoalsOf(CCountryTag holder)
	{
		return Goals.TryGetValue(holder, out List<CWarGoal>? goals) ? goals : System.Array.Empty<CWarGoal>();
	}

	public override string ToString()
	{
		return $"{(MadeName?.ToString() ?? Name)}: {string.Join(' ', Attackers)} against {string.Join(' ', Defenders)}";
	}
}
