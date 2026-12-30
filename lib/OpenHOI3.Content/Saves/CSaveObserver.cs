using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// That a save is of a game watched and not played (<c>docs/mechanics/observer.md</c>): a block of ours at the top,
/// <c>openhoi_observer</c>, with the country the AI plays in a person's place and the options its events are answered with,
/// so that the game loaded goes on as it would have. Written only by such a game, and only by an enhanced one.
/// <code>
/// openhoi_observer={ standin="BOL" answers={ 50163="Normal Soviets" } }
/// </code>
/// </summary>
public static class CSaveObserver
{
	public const string Key = "openhoi_observer";
	private const string StandInKey = "standin";
	private const string AnswersKey = "answers";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced || !state.Observed)
		{
			return;
		}
		writer.Begin(Key);
		foreach (CCountryTag tag in state.StandIns)
		{
			writer.Quoted(StandInKey, tag.Value);
		}
		if (state.StandInAnswers.Count > 0)
		{
			writer.Begin(AnswersKey);
			foreach ((int id, string option) in state.StandInAnswers.OrderBy(answer => answer.Key))
			{
				writer.Quoted(id.ToString(CultureInfo.InvariantCulture), option);
			}
			writer.End();
		}
		writer.End();
	}

	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		state.Observed = true;
		foreach (ClausewitzNode child in node.Children)
		{
			if (child.Key == StandInKey && CCountryTag.TryParse(child.Value ?? "", out CCountryTag tag))
			{
				state.StandIns.Add(tag);
			}
			else if (child.Key == AnswersKey && child.IsBlock)
			{
				foreach (ClausewitzNode answer in child.Children)
				{
					if (int.TryParse(answer.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int id) && answer.Value is { } option)
					{
						state.StandInAnswers[id] = option;
					}
					else
					{
						report.Unread(Key, AnswersKey);
					}
				}
			}
			else
			{
				report.Unread(Key, child.Key ?? "");
			}
		}
	}
}
