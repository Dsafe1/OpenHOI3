using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Research;

/// <summary>
/// What the player is told as a level of the day's research is finished: <c>TECH_ONCE</c> for a technology of one
/// level, <c>TECH_REPEAT</c> for one of several, with the level, the technology and, for its <c>EFFECT</c>, the
/// technologies the level has just allowed. Only the country's player is told. See
/// <c>docs/mechanics/research.md</c>, section 11.
/// </summary>
public static class CResearchMessages
{
	public const string Once = "TECH_ONCE";
	public const string Repeat = "TECH_REPEAT";

	/// <summary>
	/// The value that carries the technologies the level allowed, by name and comma-separated, for the message's
	/// EFFECT. It is not a variable of the message's text.
	/// </summary>
	public const string Unlocked = "UNLOCKED";

	/// <summary>
	/// Every technology whose next level the country may not research, in the database's order - but a technology of
	/// one level it already has. Made before a level is gained, so that the message can say what the level allowed.
	/// </summary>
	public static List<CTechnology> Locked(CGameState state, CCountry country)
	{
		var locked = new List<CTechnology>();
		foreach (CTechnology technology in state.TechnologiesInOrder)
		{
			if (technology.IsSingleLevel && country.TechnologyLevels.GetValueOrDefault(technology.Name) >= 1)
			{
				continue;
			}
			if (!CResearch.MayResearchNext(state, country, technology))
			{
				locked.Add(technology);
			}
		}
		return locked;
	}

	/// <summary>
	/// Tells the country's player of a level just gained, <paramref name="locked"/> being what it could not research
	/// before: those it now may are the level's to name. Tagged with the country and the null country, as the
	/// original's.
	/// </summary>
	public static void Raise(CGameState state, CCountry country, CTechnology technology, IReadOnlyList<CTechnology> locked)
	{
		var unlocked = new List<string>();
		foreach (CTechnology other in locked)
		{
			if (CResearch.MayResearchNext(state, country, other))
			{
				unlocked.Add(other.Name);
			}
		}
		string level = country.TechnologyLevels.GetValueOrDefault(technology.Name).ToString(CultureInfo.InvariantCulture);
		state.RaisePactMessage(new CPactMessage(technology.IsSingleLevel ? Once : Repeat, "", "", country.Tag,
			new CCountryTag(CNationSize.NullCountry))
		{
			Told = country.Tag,
			Values = new[]
			{
				("LEVEL", level), ("TYPE", technology.Name), ("EFFECT", technology.Name), (Unlocked, string.Join(",", unlocked)),
			},
		});
	}
}
