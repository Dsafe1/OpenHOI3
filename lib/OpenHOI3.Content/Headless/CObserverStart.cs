using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Observer;

namespace OpenHOI3.Content.Headless;

/// <summary>A new observer game made from a world as Play makes a played one (<c>docs/mechanics/observer.md</c>, section 2).</summary>
public static class CObserverStart
{
	/// <summary>
	/// The game set up with nobody playing and the mod's stand-in in a person's place, entered, and its set-up's decisions
	/// taken. Answers its simulation, which whoever shows the game has to go on with: another would enter it again.
	/// </summary>
	/// <param name="answers">The options the stand-in's events are answered with, by event id, as chosen.</param>
	public static CSimulation New(CDirectorySettings directories, CGameState world, CCountries countries, CHeadlessSetup setup,
		IEnumerable<KeyValuePair<int, string>> answers, uint seed, Action<string> warn)
	{
		CCountryTag[] standIns = setup.Player is { } tag && world.Country(tag) is not null ? new[] { tag } : Array.Empty<CCountryTag>();
		CGameState state = CGameStateLoader.StartNewGame(directories, world, countries, Array.Empty<CCountryTag>(), seed: seed,
			standIns: standIns, standInAnswers: standIns.Length > 0 ? answers : null);
		var simulation = new CSimulation(state);
		CObserverGame.Begin(simulation, setup.Decisions, line => warn($"{CHeadlessFile.FileName}: {line}"));
		return simulation;
	}
}
