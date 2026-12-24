using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// A technology another one asks for in its <c>allow</c> block, and the level of it: what a window that lists them shows
/// (<c>docs/mechanics/technologyscreen.md</c>, section 7). The block's other conditions are its account of itself in the
/// tooltips (section 9).
/// </summary>
/// <param name="Technology">What is asked for.</param>
/// <param name="Level">The level of it that is.</param>
/// <param name="Has">The level the country has.</param>
/// <param name="OneOf">Whether it stands in an "one of": another in its place will do.</param>
public readonly record struct CTechnologyNeed(CTechnology Technology, int Level, int Has, bool OneOf)
{
	public bool IsMet => Has >= Level;

	/// <summary>The level had of the level asked for.</summary>
	public string Figure => Has.ToString(CultureInfo.InvariantCulture) + "/" + Level.ToString(CultureInfo.InvariantCulture);

	/// <summary>
	/// The technologies the block asks for, in its order, each once at the highest level asked. What stands in a "none of" is not
	/// needed and is left out, and so is one the screen does not show.
	/// </summary>
	public static List<CTechnologyNeed> Of(CGameState state, CCountry country, CTechnology technology)
	{
		var needs = new List<CTechnologyNeed>();
		if (technology.Allow is { } allow)
		{
			Walk(allow.Children, false);
		}
		return needs;

		void Walk(IReadOnlyList<CTrigger> conditions, bool oneOf)
		{
			foreach (CTrigger condition in conditions)
			{
				if (condition.Kind == ETriggerKind.Technology)
				{
					if (state.Technologies.TryGetValue(condition.Key, out CTechnology? asked) && asked.Folder.Length > 0
						&& !asked.Name.Equals(technology.Name, StringComparison.OrdinalIgnoreCase))
					{
						Take(new CTechnologyNeed(asked, (int)(condition.Argument.Amount.Raw / CFixedPoint.Scale),
							country.TechnologyLevels.GetValueOrDefault(asked.Name), oneOf));
					}
				}
				else if (condition.Keyword is "and" or "or")
				{
					Walk(condition.Children, oneOf || condition.Keyword == "or");
				}
			}
		}

		void Take(CTechnologyNeed need)
		{
			if (need.Level <= 0)
			{
				return;
			}
			int at = needs.FindIndex(one => one.Technology == need.Technology);
			if (at < 0)
			{
				needs.Add(need);
			}
			else if (need.Level > needs[at].Level && !need.OneOf)
			{
				needs[at] = need;
			}
		}
	}
}
