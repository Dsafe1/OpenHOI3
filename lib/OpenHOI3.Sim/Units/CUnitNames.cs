using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// What a newly ordered unit is called. A country's file lists names by unit type; one
/// that the country does not have in use is taken from where the country last left
/// off, and when there is none a number is counted up until the name is free. See
/// <c>docs/mechanics/builders.md</c>, section 8.
/// </summary>
public static class CUnitNames
{
	internal const string Number = "$NUM$";
	private const string Order = "$ORDER$";
	internal const string Roman = "$ROMAN$";
	private const string Type = "$TYPE$";
	private const string Province = "$PROV$";

	/// <summary>
	/// A name for a division, from the list its country keeps for the type of its first
	/// brigade. The name is not taken until it is handed to <see cref="Register"/>.
	/// </summary>
	public static string ForDivision(CGameState state, CCountry country, CSubUnitType first)
	{
		return FromList(state, country, first)
			?? Numbered(state, country, EUnitNameKind.Division, state.NameTexts.ShortName(first));
	}

	/// <summary>
	/// The name <see cref="ForDivision"/> would give, for a window to show: the country's place in its list stays where it is.
	/// </summary>
	public static string NextForDivision(CGameState state, CCountry country, CSubUnitType first)
	{
		return FreeInList(country, first)?.Name
			?? Numbered(state, country, EUnitNameKind.Division, state.NameTexts.ShortName(first));
	}

	/// <summary>
	/// A name for a brigade, a ship or a wing. A ship or a wing takes one of its type's
	/// own list first; a land brigade never does, its type's list being names for
	/// divisions.
	/// </summary>
	public static string ForSubUnit(CGameState state, CCountry country, CSubUnitType type)
	{
		if (type.Branch == EUnitBranch.Land)
		{
			return Numbered(state, country, EUnitNameKind.Brigade, state.NameTexts.ShortName(type));
		}
		return FromList(state, country, type) ?? Numbered(state, country, EUnitNameKind.SubUnit, state.NameTexts.ShortName(type));
	}

	/// <summary>
	/// A name for a theatre headquarters: first <c>NAMED_THEATHRE</c> after the province given, where one is; then, or
	/// where that is taken, <c>THEATRE_NAME</c> numbered - from 2 where the named one was tried. The original's
	/// <c>MakeUnitName</c> at level 0 (<c>docs/mechanics/theatres.md</c>, section 10).
	/// </summary>
	public static string ForTheatre(CGameState state, CCountry country, string? provinceName)
	{
		int number = 1;
		if (provinceName is not null)
		{
			string named = (OwnNames(state, country, EUnitNameKind.NamedTheatre)?.Pattern ?? state.NameTexts.NamedTheatre)
				.Replace(Province, provinceName, StringComparison.Ordinal);
			if (!country.UnitNamesInUse.Contains(named))
			{
				return named;
			}
			number = 2;
		}
		return Numbered(state, country, EUnitNameKind.Theatre, null, number);
	}

	/// <summary>
	/// A name for a command, a fleet or an air group the AI makes: its kind's pattern numbered, the first number free in
	/// the country, <c>$TYPE$</c> the short name of its first brigade's type where it has one. The original's
	/// <c>MakeUnitName</c> with no province (<c>docs/mechanics/agents.md</c>, sections 4.4 and 5.4).
	/// </summary>
	public static string ForKind(CGameState state, CCountry country, EUnitKind kind, CSubUnitType? first)
	{
		EUnitNameKind naming = kind switch
		{
			EUnitKind.ArmyGroup => EUnitNameKind.ArmyGroup,
			EUnitKind.Army => EUnitNameKind.Army,
			EUnitKind.Corps => EUnitNameKind.Corps,
			EUnitKind.Navy => EUnitNameKind.Navy,
			EUnitKind.Air => EUnitNameKind.Air,
			_ => EUnitNameKind.Division,
		};
		return Numbered(state, country, naming, first is null ? "" : state.NameTexts.ShortName(first));
	}

	/// <summary>
	/// Marks a name as in use by the country: the original keeps a set for each country, so two
	/// countries may call units the same.
	/// </summary>
	public static void Register(CCountry country, string name)
	{
		if (name.Length != 0)
		{
			country.UnitNamesInUse.Add(name);
		}
	}

	/// <summary>
	/// The ending a number takes, as the original picks it: by its last digit, with 11,
	/// 12 and 13 - and only those - sent to the first. So 111 comes out as a first.
	/// </summary>
	/// <param name="byLastTwo">An enhanced game's fix: every number ending in 11, 12 or 13 is sent to the first, 111 and 1012 with them.</param>
	public static string Ordinal(CUnitNameTexts texts, int number, bool byLastTwo = false)
	{
		int digit = number % 10;
		if (number is >= 11 and <= 13 || byLastTwo && number % 100 is >= 11 and <= 13)
		{
			digit = 0;
		}
		return digit is >= 1 and <= 3 && digit < texts.Ordinals.Length
			? texts.Ordinals[digit]
			: texts.Ordinals.Length > 0 ? texts.Ordinals[0] : "";
	}

	/// <summary>
	/// Once round the country's list for a type from where it left off, passing over
	/// what is in use. Where it stops is remembered, on the name it took.
	/// </summary>
	private static string? FromList(CGameState state, CCountry country, CSubUnitType type)
	{
		if (FreeInList(country, type) is not { } found)
		{
			return null;
		}
		country.UnitNameCursors[type.Key] = found.At;
		return found.Name;
	}

	/// <summary>
	/// What <see cref="FromList"/> takes, and where in the list it stops: on the name, or with none free on the last it
	/// tried. Null for a type the country has no list for.
	/// </summary>
	private static (int At, string? Name)? FreeInList(CCountry country, CSubUnitType type)
	{
		if (!country.UnitNames.TryGetValue(type.Key, out CUnitNameList? names) || names.Count == 0)
		{
			return null;
		}
		int at = country.UnitNameCursors.GetValueOrDefault(type.Key);
		if (at < 0 || at >= names.Count)
		{
			at = 0;
		}
		int last = at;
		for (int tries = names.Count; tries > 0; tries--)
		{
			last = at;
			string name = names[at];
			at = at + 1 >= names.Count ? 0 : at + 1;
			if (!country.UnitNamesInUse.Contains(name))
			{
				return (last, name);
			}
		}
		return (last, null);
	}

	/// <summary>
	/// The kind's pattern with 1, 2, 3 ... until the name is free: the country's own pattern where an enhanced game's mod
	/// gives one, and its name for a number in the pattern's place where it gives that (<c>docs/mechanics/builders.md</c>,
	/// section 13).
	/// </summary>
	/// <param name="shortName">What <c>$TYPE$</c> stands for; null leaves it as it is, as the original does for a theatre.</param>
	private static string Numbered(CGameState state, CCountry country, EUnitNameKind kind, string? shortName, int from = 1)
	{
		CUnitNameTexts texts = state.NameTexts;
		CCountryUnitNames? own = OwnNames(state, country, kind);
		string pattern = own?.Pattern ?? texts.General(kind);
		// A pattern with no number in it would never come out any different.
		if (!pattern.Contains(Number, StringComparison.Ordinal)
			&& !(state.Rules.Enhanced && pattern.Contains(Roman, StringComparison.Ordinal)))
		{
			if (own is not null)
			{
				foreach ((int number, string given) in own.Numbered)
				{
					string name = Expand(state, given, number, shortName);
					if (number >= from && !own.Reserved.Contains(number) && !country.UnitNamesInUse.Contains(name))
					{
						return name;
					}
				}
			}
			return pattern;
		}
		for (int number = from; ; number++)
		{
			if (own is not null && own.Reserved.Contains(number))
			{
				continue;
			}
			string name = Expand(state, own is not null && own.Numbered.TryGetValue(number, out string? given) ? given : pattern,
				number, shortName);
			if (!country.UnitNamesInUse.Contains(name))
			{
				return name;
			}
		}
	}

	/// <summary>
	/// The country's own names for a kind of unit - in an enhanced game alone, so that a faithful game's save goes on as it
	/// was with a mod that has them.
	/// </summary>
	private static CCountryUnitNames? OwnNames(CGameState state, CCountry country, EUnitNameKind kind)
	{
		return state.Rules.Enhanced ? state.NameTexts.Of(kind, country.Tag) : null;
	}

	internal static string Expand(CGameState state, string pattern, int number, string? shortName)
	{
		string name = pattern
			.Replace(Number, number.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal)
			.Replace(Order, Ordinal(state.NameTexts, number, state.Rules.Has(Rules.EFix.UnitOrdinals)), StringComparison.Ordinal);
		// The original does not know this one, and writes it as it stands.
		if (state.Rules.Enhanced)
		{
			name = name.Replace(Roman, RomanOf(number), StringComparison.Ordinal);
		}
		return shortName is null ? name : name.Replace(Type, shortName, StringComparison.Ordinal);
	}

	/// <summary>A number in Roman numerals: 4 is <c>IV</c>, 49 <c>XLIX</c>. From 4000 on, which has none, in digits.</summary>
	public static string RomanOf(int number)
	{
		if (number is < 1 or >= 4000)
		{
			return number.ToString(CultureInfo.InvariantCulture);
		}
		var text = new StringBuilder();
		foreach ((int value, string letters) in RomanLetters)
		{
			for (; number >= value; number -= value)
			{
				text.Append(letters);
			}
		}
		return text.ToString();
	}

	private static readonly (int Value, string Letters)[] RomanLetters =
	{
		(1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"), (50, "L"), (40, "XL"),
		(10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I"),
	};
}
