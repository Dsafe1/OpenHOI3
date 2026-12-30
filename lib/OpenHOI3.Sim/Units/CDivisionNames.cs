using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// An enhanced game's: a player's own names for the divisions of a design, a text with a place for a number, and the
/// country's count of each such text. The count goes on whatever becomes of the divisions, until the player sets it back;
/// a number whose name a division of the country bears now is passed over either way. See
/// <c>docs/mechanics/builders.md</c>, section 14.
/// </summary>
public static class CDivisionNames
{
	/// <summary>The most characters a player's text holds.</summary>
	public const int MostCharacters = 60;

	/// <summary>What a text may not hold: a quote would end it in the save, and the rest are the texts' own marks.</summary>
	public const string Refused = "\"§¤£@{}\\";

	/// <summary>The short way to write <c>$NUM$</c>.</summary>
	private const string NumberSign = "#";

	/// <summary>The highest number counted to, so that a save written by hand cannot run the count over.</summary>
	public const int MostNumber = 999999;

	/// <summary>A text as it is kept: without what it may not hold, without blanks at its ends, and no longer than it may be.</summary>
	public static string Clean(string? scheme)
	{
		var kept = new StringBuilder();
		foreach (char letter in scheme ?? "")
		{
			// Not char.IsControl: a text is held as its Windows-1252 bytes, which have letters at 0x80 to 0x9F, a Š among them.
			if (letter is >= ' ' and not '\x7F' && !Refused.Contains(letter))
			{
				kept.Append(letter);
			}
		}
		string text = kept.ToString().Trim();
		return text.Length <= MostCharacters ? text : text[..MostCharacters].TrimEnd();
	}

	/// <summary>The number the country tries next for a text: 1 for one it has not used, or has set back.</summary>
	public static int Counter(CCountry country, string scheme) => country.DivisionNameCounters.GetValueOrDefault(scheme, 1);

	/// <summary>The number a text goes on with, as the player sets it: 1 is a text not yet used, of which nothing is kept.</summary>
	public static void SetCounter(CCountry country, string scheme, int number)
	{
		if (number <= 1)
		{
			country.DivisionNameCounters.Remove(scheme);
		}
		else
		{
			country.DivisionNameCounters[scheme] = Math.Min(number, MostNumber);
		}
	}

	/// <summary>
	/// The next name of a text and its number, nothing taken: from the count on, the first that no unit of the country
	/// has, on the map, waiting to be placed or being built.
	/// </summary>
	/// <param name="first">The type of the division's first brigade, for <c>$TYPE$</c>; null with no design.</param>
	/// <param name="from">The number to begin at in the count's place, or 0 for the count.</param>
	public static (int Number, string Name) Next(CGameState state, CCountry country, string scheme, CSubUnitType? first, int from = 0)
	{
		string shortName = first is null ? "" : state.NameTexts.ShortName(first);
		// Asked of the units themselves: the country's names in use keep a lost division's until the game is loaded.
		HashSet<string> borne = country.AllUnits().Concat(country.Deployments).Select(unit => unit.Name)
			.Concat(country.Constructions.Select(line => line.Name)).ToHashSet(StringComparer.Ordinal);
		for (int number = from > 0 ? from : Counter(country, scheme); ; number++)
		{
			string name = Name(state, scheme, number, shortName);
			if (!borne.Contains(name))
			{
				return (number, name);
			}
		}
	}

	/// <summary>The next name of a text, its number counted and the name in use.</summary>
	public static string Take(CGameState state, CCountry country, string scheme, CSubUnitType first)
	{
		(int number, string name) = Next(state, country, scheme, first);
		country.DivisionNameCounters[scheme] = Math.Min(number + 1, MostNumber);
		CUnitNames.Register(country, name);
		return name;
	}

	/// <summary>
	/// A text with a number in it. One with no place for a number is the name itself for the first division, and has the
	/// number after it from the second on.
	/// </summary>
	private static string Name(CGameState state, string scheme, int number, string shortName)
	{
		string pattern = scheme.Replace(NumberSign, CUnitNames.Number, StringComparison.Ordinal);
		if (!pattern.Contains(CUnitNames.Number, StringComparison.Ordinal) && !pattern.Contains(CUnitNames.Roman, StringComparison.Ordinal)
			&& number > 1)
		{
			pattern += " " + CUnitNames.Number;
		}
		return CUnitNames.Expand(state, pattern, number, shortName);
	}
}
