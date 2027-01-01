using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;

/// <summary>
/// <c>markseas</c> among a trial's arguments: every country with convoys given something of its own to keep, as a player's
/// clicks would give it, so that a save, a recording or a playback has it to lose - the seas most of its ways go through
/// avoided, the one most used after those never to be entered, and its first convoy its own with numbers to keep. Wants a
/// game with the choices <c>convoy_sea_marks</c> and <c>own_convoys</c> (<c>docs/mechanics/ownconvoys.md</c>, section 6).
/// </summary>
internal static class CToolSeaMarks
{
	public const string Switch = "markseas";

	private const int Avoided = 30;

	public static void Give(CSimulation simulation, IReadOnlyList<string> args)
	{
		if (!args.Contains(Switch))
		{
			return;
		}
		CGameState state = simulation.State;
		int refused = 0;
		void Post(CCommand command)
		{
			refused += command.MayExecute(state) ? 0 : 1;
			simulation.Post(command);
			simulation.Pump();
		}
		foreach (CCountry country in state.Countries.Where(country => country.Convoys.Count > 0).ToList())
		{
			List<int> seas = country.Convoys.SelectMany(convoy => convoy.Path).Where(id => CSeaMarks.CanMark(state.Province(id)))
				.GroupBy(id => id).OrderByDescending(used => used.Count()).ThenBy(used => used.Key).Select(used => used.Key).Take(Avoided + 1).ToList();
			if (seas.Count > 0)
			{
				Post(new CMarkSeasCommand(country.Tag, seas.Take(Avoided), ESeaMark.Avoid));
			}
			if (seas.Count > Avoided)
			{
				Post(new CMarkSeasCommand(country.Tag, seas.Skip(Avoided), ESeaMark.Never));
			}
			if (country.Convoys.FirstOrDefault(convoy => new CSetConvoyOwnCommand(country.Tag, convoy.Id, true).MayExecute(state)) is { } own)
			{
				Post(new CSetConvoyOwnCommand(country.Tag, own.Id, true));
				Post(new CKeepConvoyShipsCommand(country.Tag, own.Id, 3, 1));
			}
		}
		Console.WriteLine($"{Switch}: {state.Countries.Sum(country => country.SeaMarks.Count)} seas marked by {state.Countries.Count(country => country.SeaMarks.Count > 0)} countries, "
			+ $"{state.Countries.Sum(country => country.Convoys.Count(convoy => convoy.IsOwn))} own convoys, {refused} orders refused");
	}
}
