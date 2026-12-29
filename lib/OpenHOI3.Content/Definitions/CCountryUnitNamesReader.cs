using System;
using System.Collections.Generic;
using System.Globalization;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Definitions;

/// <summary>
/// What each country calls the units the game names by counting, out of an enhanced game's localisation:
/// <c>OPENHOI_UNITNAME_CORPS_GER;$ROMAN$. A.K.</c> is the pattern of Germany's corps, and
/// <c>OPENHOI_UNITNAME_ARMY_USA_1;First Army</c> what the American army numbered 1 is called in its place
/// (<c>docs/mechanics/builders.md</c>, section 13).
/// </summary>
public static class CCountryUnitNamesReader
{
	public const string Prefix = "OPENHOI_UNITNAME_";

	/// <summary>What stands in a number's place in the key of the numbers a country's count passes over: <c>1-10 12 14</c>.</summary>
	public const string ReservedWord = "RESERVED";

	/// <summary>The highest number that may be reserved, so that a slip in a range does not fill the memory.</summary>
	private const int MostReserved = 9999;

	private static readonly Dictionary<string, EUnitNameKind> Kinds = new(StringComparer.Ordinal)
	{
		["DIVISION"] = EUnitNameKind.Division,
		["BRIGADE"] = EUnitNameKind.Brigade,
		["SUBUNIT"] = EUnitNameKind.SubUnit,
		["THEATRE"] = EUnitNameKind.Theatre,
		["NAMED_THEATRE"] = EUnitNameKind.NamedTheatre,
		["ARMYGROUP"] = EUnitNameKind.ArmyGroup,
		["ARMY"] = EUnitNameKind.Army,
		["CORPS"] = EUnitNameKind.Corps,
		["NAVY"] = EUnitNameKind.Navy,
		["AIR"] = EUnitNameKind.Air,
	};

	/// <summary>Reads every key of the family into the texts; one that names no kind, no country or no number is reported and left out.</summary>
	public static void Read(CLocalisation localisation, CUnitNameTexts texts, IReadOnlySet<string> tags, Action<string> warn)
	{
		foreach ((string key, string text) in localisation.StartingWith(Prefix))
		{
			string rest = key[Prefix.Length..];
			int number = 0;
			int last = rest.LastIndexOf('_');
			bool reserved = last > 0 && rest[(last + 1)..] == ReservedWord;
			if (reserved)
			{
				rest = rest[..last];
				last = rest.LastIndexOf('_');
			}
			// A country's tag may be digits after its first letter, never all digits: a last word of digits is the number.
			else if (last > 0 && int.TryParse(rest[(last + 1)..], NumberStyles.None, CultureInfo.InvariantCulture, out number))
			{
				rest = rest[..last];
				last = rest.LastIndexOf('_');
				if (number < 1)
				{
					warn($"localisation: {key} is for the number {number}, and units are counted from 1; it is left out");
					continue;
				}
			}
			if (last <= 0 || !Kinds.TryGetValue(rest[..last], out EUnitNameKind kind))
			{
				warn($"localisation: {key} names no kind of unit; it is one of {string.Join(", ", Kinds.Keys)}, then a country's tag");
				continue;
			}
			string tag = rest[(last + 1)..];
			if (!tags.Contains(tag))
			{
				warn($"localisation: {key} names the country {tag}, which common/countries.txt does not have; it is left out");
				continue;
			}
			if ((number > 0 || reserved) && kind == EUnitNameKind.NamedTheatre)
			{
				warn($"localisation: {key} gives a number to a name that is not counted; it is left out");
				continue;
			}
			CCountryUnitNames names = texts.Declare(kind, new CCountryTag(tag));
			if (reserved)
			{
				ReadReserved(key, text, names.Reserved, warn);
			}
			else if (number > 0)
			{
				names.Numbered[number] = text;
			}
			else
			{
				names.Pattern = text;
			}
		}
	}

	/// <summary>Numbers and ranges of them with spaces between; a word that is neither is reported and left out.</summary>
	private static void ReadReserved(string key, string text, HashSet<int> into, Action<string> warn)
	{
		foreach (string word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
		{
			string[] ends = word.Split('-');
			if (ends.Length > 2 || !Number(ends[0], out int first) || !Number(ends[^1], out int last) || last < first)
			{
				warn($"localisation: {key} has \"{word}\", which is no number from 1 to {MostReserved} and no range such as 3-12; it is left out");
				continue;
			}
			for (int number = first; number <= last; number++)
			{
				into.Add(number);
			}
		}
	}

	private static bool Number(string text, out int number)
	{
		return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number) && number is >= 1 and <= MostReserved;
	}
}
