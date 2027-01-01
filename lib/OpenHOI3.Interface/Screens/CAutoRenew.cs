using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Settings;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The player's tick "Auto renew" on the research queue, where a mod declares it: the research puts the next level of a
/// technology at the end of the queue as a level is finished (<c>docs/mechanics/research.md</c>, section 4), and with the
/// tick off the client takes it off again with a command of the player's, before the next day's research. The game's rule
/// stands and nothing the game holds knows of the tick. See <c>docs/mechanics/technologyscreen.md</c>, section 6.1.
/// </summary>
public sealed class CAutoRenew
{
	/// <summary>The mod's window that holds the tick; where none is declared there is none, and every level renews.</summary>
	public const string WindowName = "openhoi_tech_renew";

	/// <summary>The checkbox in it.</summary>
	public const string BoxName = "auto_renew_checkbox";

	private readonly List<string> _finished = new();

	/// <summary>Whether a message of the game's tells this player of a level finished of a technology of several.</summary>
	public static bool Tells(CPactMessage message, CCountryTag player)
	{
		return message.We == CResearchMessages.Repeat && message.Told == player;
	}

	/// <summary>
	/// Such a message's technology kept until the hour is over: as it is told, the technology is not back on the queue yet.
	/// </summary>
	public void Hear(CPactMessage message)
	{
		foreach ((string key, string value) in message.Values)
		{
			if (key == "TYPE")
			{
				_finished.Add(value);
			}
		}
	}

	/// <summary>
	/// The hour over: what is to be ordered of the levels finished in it, one order a technology the research put back on
	/// the queue. Nothing where levels renew, or where the AI has a part in the technology page - its minister takes them
	/// off itself. What was finished is forgotten either way, so that a tick taken off later takes off nothing renewed before.
	/// </summary>
	public IReadOnlyList<CCommand> Due(CGameState state, CCountry player, bool renews)
	{
		var due = new List<CCommand>();
		if (!renews && !LeftToAi(state, player.Tag))
		{
			foreach (string technology in _finished)
			{
				// One with no level left, or whose next level may not be researched, never went back on.
				if (player.ResearchQueue.Contains(technology))
				{
					due.Add(new CStopResearchCommand(player.Tag, technology));
				}
			}
		}
		_finished.Clear();
		return due;
	}

	/// <summary>Whether the AI has the technology page or a part of it, when the tick does nothing.</summary>
	public static bool LeftToAi(CGameState state, CCountryTag player) => CAutomation.HandedOver(state, player, EAutomation.Technology);
}
