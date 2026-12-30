using System;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Theatres;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Commands;

/// <summary>
/// A country taken up by a player in play, or left to the AI: a player of a game between several machines who drops,
/// and one who comes back and chooses among the countries nobody plays (<c>docs/multiplayer.md</c>, sections 2 and
/// 4.1). *Ours* - the original changes who plays a country in its lobby alone. The host posts it; the console's
/// <c>tag</c> does the same two things (<see cref="CCheatCommand"/>).
/// </summary>
public sealed class CSetPlayedCommand : CCommand
{
	private readonly CCountryTag _country;
	private readonly bool _played;

	public CSetPlayedCommand(CCountryTag country, bool played)
	{
		_country = country;
		_played = played;
	}

	public override bool MayExecute(CGameState state)
	{
		return state.Country(_country) is not null && state.Played.Contains(_country) != _played;
	}

	public override void Execute(CGameState state)
	{
		CCountry country = state.Country(_country)!;
		if (_played)
		{
			Take(state, country);
		}
		else
		{
			Leave(state, country);
		}
	}

	/// <summary>
	/// A country a player takes up: the AI no longer runs its units, and every headquarters the AI ran is let go - its
	/// plan switched off, by what the game holds of it - as a player who wants one run for him hands it over himself.
	/// **A country a person played in the save just loaded keeps them**: the AI ran none but those its player gave it.
	/// So with the areas handed to the AI: the player has a record of his own, the save's where a person played the
	/// country there, and else a fresh one with everything his (<see cref="CGameState.OtherAutomation"/>).
	/// </summary>
	public static void Take(CGameState state, CCountry country)
	{
		state.Played.Add(country.Tag);
		country.UnitAi.RunsUnits = false;
		if (country.UnitAi.PlayersPlansHour == state.TotalHours)
		{
			state.OtherAutomation.TryAdd(country.Tag, new Settings.CPlayerAutomation());
			return;
		}
		state.OtherAutomation[country.Tag] = new Settings.CPlayerAutomation();
		state.AutomateTrade.Remove(country.Tag);
		foreach (CUnit unit in country.AllUnits())
		{
			if (unit.Plan.Active || unit.Agent is not null)
			{
				CAgents.TakeBack(unit);
			}
		}
		// An order of the AI's last pass that switches a theatre's plan on may still wait to run: this one runs after it.
		foreach (CTheatre theatre in country.Strategy.Theatres)
		{
			if (CTheatres.Headquarters(state, theatre) is { } headquarters)
			{
				state.Outbox.Add(new CActivatePlanCommand(country.Tag, headquarters.Id, active: false, headquarters.Plan.AllowHqReorg));
			}
		}
		country.UnitAi.Agents.Clear();
	}

	/// <summary>
	/// What Play makes of a loaded save's game: the country chosen played in its player's place, by the lobby's choices. A
	/// playback of a recording does the same to the save it loads (<c>docs/replay.md</c>, section 10). What a save of one
	/// player's has handed over goes with him to the country he chooses, as in the original; **in a save of a game several
	/// people played it stays with each country**, whichever of them hosts it now (<c>docs/multiplayer.md</c>, section 16).
	/// </summary>
	/// <param name="applyChoices">Writes the lobby's choices into the game: over the chosen country's record, once that is
	/// <see cref="CGameState.Automation"/>.</param>
	public static void TakeUpLoaded(CGameState state, CCountryTag chosen, Action applyChoices)
	{
		Observer.CObserverGame.End(state);
		if (Settings.CAutomation.SeveralPlayedSave(state))
		{
			var own = new Settings.CPlayerAutomation();
			own.CopyFrom(Settings.CAutomation.OfSave(state, chosen));
			foreach (CCountryTag left in state.Played)
			{
				// The save's own player's record leaves the top of the game for his country, where he may join it.
				var kept = new Settings.CPlayerAutomation();
				kept.CopyFrom(state.Automation);
				state.OtherAutomation[left] = kept;
			}
			state.Automation.CopyFrom(own);
		}
		else
		{
			bool automated = false;
			foreach (CCountryTag left in state.Played)
			{
				automated |= state.AutomateTrade.Remove(left);
			}
			state.AutomateTrade.Remove(chosen);
			if (automated)
			{
				state.AutomateTrade.Add(chosen);
			}
		}
		state.OtherAutomation.Remove(chosen);
		state.Played.Clear();
		state.Played.Add(chosen);
		applyChoices();
		// Another player or other choices: each country's ministers by who does its work now, and its modifier by the
		// difficulty it is now played at.
		Settings.CAutomation.SetMinisters(state);
		Modifiers.CCountryModifiers.Rebuild(state);
	}

	/// <summary>
	/// A country left to the AI: it runs its units again, and its ministers, whose countdowns stood at nought while it was
	/// played, start again at their next hour.
	/// </summary>
	/// <param name="waitedFor">Whether its player is about to join, before the AI has run it: the plans stay known as theirs.</param>
	public static void Leave(CGameState state, CCountry country, bool waitedFor = false)
	{
		state.Played.Remove(country.Tag);
		if (!waitedFor)
		{
			country.UnitAi.PlayersPlansHour = -1;
			state.OtherAutomation.Remove(country.Tag);
			state.AutomateTrade.Remove(country.Tag);
		}
		country.UnitAi.RunsUnits = true;
		country.PoliticsCountdown = Math.Max(country.PoliticsCountdown, 1);
		country.IntelligenceCountdown = Math.Max(country.IntelligenceCountdown, 1);
		country.ForeignCountdown = Math.Max(country.ForeignCountdown, 1);
		country.ProductionCountdown = Math.Max(country.ProductionCountdown, 1);
		country.TechCountdown = Math.Max(country.TechCountdown, 1);
	}
}
