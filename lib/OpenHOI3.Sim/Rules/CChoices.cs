using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Sim.Rules;

/// <summary>
/// The mod's choices by the names a mod's file and a save know them under - lower case with underscores, matched case
/// and all, as a fix's is (<see cref="CFixes"/>). A name, once given out, is kept: a mod's file and every enhanced save
/// hold it. No choice bears a fix's name, so one word names one rule.
/// </summary>
public static class CChoices
{
	private static readonly (EChoice Choice, string Name)[] Table =
	{
		(EChoice.AiLendsNoUnits, "ai_lends_no_units"),
		(EChoice.LoneBrigadeTakesNoPlace, "lone_brigade_takes_no_place"),
		(EChoice.NoExhaustionToNeutrality, "no_exhaustion_to_neutrality"),
		(EChoice.SubSurprisePerShip, "sub_surprise_per_ship"),
	};

	/// <summary>
	/// The defines that were these choices until 2026-12-14, when a yes or no became a name in the rules file and a define
	/// was left to hold a figure: the section and name of each, and the choice that took its place. None is read any
	/// more; a game made from files that still give one is told so (<c>CGameStateLoader</c>).
	/// </summary>
	public static IReadOnlyList<(string Section, string Define, EChoice Choice)> RetiredDefines { get; } = new[]
	{
		("military", "OPENHOI_AI_LENDS_UNITS", EChoice.AiLendsNoUnits),
		("military", "OPENHOI_LONE_BRIGADE_TAKES_NO_PLACE", EChoice.LoneBrigadeTakesNoPlace),
		("diplomacy", "OPENHOI_WAR_EXHAUSTION_TO_NEUTRALITY", EChoice.NoExhaustionToNeutrality),
		("military", "OPENHOI_NAVAL_COMBAT_SUB_SURPRISE_PER_SHIP", EChoice.SubSurprisePerShip),
	};

	/// <summary>Every choice, in the order of their names.</summary>
	public static IEnumerable<EChoice> All => Table.OrderBy(entry => entry.Name, StringComparer.Ordinal).Select(entry => entry.Choice);

	/// <summary>A choice's name.</summary>
	public static string Name(EChoice choice)
	{
		foreach ((EChoice candidate, string name) in Table)
		{
			if (candidate == choice)
			{
				return name;
			}
		}
		throw new ArgumentOutOfRangeException(nameof(choice), choice, "a choice with no name");
	}

	/// <summary>The choice of a name, or none where no choice has it.</summary>
	public static EChoice? Named(string name)
	{
		foreach ((EChoice choice, string candidate) in Table)
		{
			if (string.Equals(candidate, name, StringComparison.Ordinal))
			{
				return choice;
			}
		}
		return null;
	}
}
