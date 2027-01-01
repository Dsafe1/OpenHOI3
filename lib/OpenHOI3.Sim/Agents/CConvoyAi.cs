using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Agents;

/// <summary>
/// The AI's care for its convoys, by the commands a player gives: seas marked for them to avoid or never to enter
/// (<see cref="CConvoyAiSeas"/>), and a convoy of its own along its own coast where the land way does not feed a harbour
/// (<see cref="CConvoyAiOwn"/>). What a player marked or made it leaves as it is and works round. An enhanced game's with the
/// choice <see cref="EChoice.ConvoyAi"/>, and of it what the other two choices turn on. A country looks once a week and at
/// the end of the day a war of its begins or ends. It keeps nothing for itself, draws on no generator, and knows what a
/// player in its place would: its own country, the danger it was told of or saw (<see cref="CConvoyDanger"/>) and who holds
/// which land. See <c>docs/mechanics/ownconvoys.md</c>, section 9.
/// </summary>
public static class CConvoyAi
{
	private const int DaysBetweenLooks = 7;

	public static void RunDaily(CGameState state)
	{
		if (state.IsBeingMade || !state.Rules.Chooses(EChoice.ConvoyAi))
		{
			return;
		}
		CSupplyNetwork? network = null;
		foreach (CCountry country in state.Countries)
		{
			if (!state.Played.Contains(country.Tag) && !country.AiPaused && (country.Convoys.Count > 0 || country.Transports > 0) && IsDue(state, country))
			{
				state.Outbox.AddRange(Look(state, network ??= CSupplyNetworks.Refresh(state), country));
			}
		}
	}

	/// <summary>
	/// Whether a country looks today: its day of the week, or a war of its began or ended in the last day, the hour of
	/// yesterday's look among it - a command run while the clock stood there came after that look. One of that hour from
	/// before the look is met twice, which finds nothing more to do.
	/// </summary>
	public static bool IsDue(CGameState state, CCountry country)
	{
		return (state.TotalHours / CGameState.HoursPerDay + country.Index) % DaysBetweenLooks == 0
			|| CConvoyLookAgain.IsWarChangeFresh(state, country);
	}

	/// <summary>The commands one look comes to, none where nothing is to change.</summary>
	public static List<CCommand> Look(CGameState state, CSupplyNetwork network, CCountry country)
	{
		var commands = new List<CCommand>();
		if (state.Rules.Chooses(EChoice.ConvoySeaMarks))
		{
			CConvoyAiPlan plan = CConvoyAiSeas.Decide(state, network, country, CConvoyDanger.Known(state, country));
			foreach (ESeaMark mark in new[] { ESeaMark.None, ESeaMark.Avoid, ESeaMark.Never })
			{
				List<int> changed = mark == ESeaMark.None
					? country.SeaMarks.Keys.Where(sea => !plan.Marks.ContainsKey(sea)).ToList()
					: plan.Marks.Where(made => made.Value == mark && country.SeaMarks.GetValueOrDefault(made.Key) != mark)
						.Select(made => made.Key).ToList();
				if (changed.Count > 0)
				{
					commands.Add(new CMarkSeasCommand(country.Tag, changed, mark, byAi: true));
				}
			}
		}
		if (state.Rules.Chooses(EChoice.OwnConvoys))
		{
			commands.AddRange(CConvoyAiOwn.AlongTheCoast(state, network, country));
		}
		return commands;
	}
}
