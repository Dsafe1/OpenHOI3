using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Screens;

/// <summary>What the go-to box, <c>goto_box</c>, offers for what has been typed and where it goes. See <c>docs/mechanics/convoywindows.md</c>, section 8.</summary>
public static class CGotoBoxText
{
	public const string WindowName = "goto_box";
	public const string RowName = "save_game_entry";

	private const string Unnamed = "PROV";
	private const int LeastLength = 1;

	/// <summary>The leading whole number of a text, nought where it has none: C's <c>atoi</c>.</summary>
	public static int Number(string text)
	{
		int at = 0;
		while (at < text.Length && char.IsWhiteSpace(text[at]))
		{
			at++;
		}
		bool negative = at < text.Length && text[at] == '-';
		if (at < text.Length && (text[at] == '-' || text[at] == '+'))
		{
			at++;
		}
		long value = 0;
		while (at < text.Length && char.IsAsciiDigit(text[at]) && value < int.MaxValue)
		{
			value = value * 10 + (text[at] - '0');
			at++;
		}
		return (int)(negative ? -value : value);
	}

	private static bool IsNamed(CProvince province) =>
		province.Name.Length < Unnamed.Length + 1 || !province.Name.StartsWith(Unnamed, StringComparison.Ordinal);

	/// <summary>What the list holds for a text of more than one character, and whether Go may be pressed: the province of the number typed, then every named province whose name begins with the text.</summary>
	public static (List<CProvince> Rows, bool MayGo) Filter(CGameState state, string text)
	{
		var rows = new List<CProvince>();
		if (text.Length <= LeastLength)
		{
			return (rows, false);
		}
		string typed = text.ToLowerInvariant();
		bool mayGo = false;
		int number = Number(typed);
		if (number > 0 && number < state.Provinces.Count)
		{
			rows.Add(state.Province(number));
			mayGo = true;
		}
		foreach (CProvince province in state.Provinces.Skip(1).Where(IsNamed))
		{
			string name = province.Name.ToLowerInvariant();
			if (name.StartsWith(typed, StringComparison.Ordinal))
			{
				rows.Add(province);
				mayGo |= name == typed;
			}
		}
		return (rows, mayGo);
	}

	/// <summary>How many provinces a mod's list offers at the most; it says where there are more.</summary>
	public const int MostFound = 200;

	/// <summary>
	/// Ours, for a mod's list, which says more of a province than its name: the province of the number typed, then the name that is
	/// the text, then those that begin with it and those that only hold it - each kind by its victory points, the most first, and
	/// then by name. Capitals and accents aside, as every search of ours; the original's order is that of the provinces' numbers.
	/// </summary>
	/// <returns>The provinces in the list's order, and whether there are more than it offers.</returns>
	public static (List<CProvince> Rows, bool More) Found(CGameState state, string text)
	{
		string typed = text.Trim();
		if (typed.Length <= LeastLength)
		{
			return (new List<CProvince>(), false);
		}
		int number = Number(typed);
		var found = new List<(CProvince Province, int Kind)>();
		foreach (CProvince province in state.Provinces.Skip(1))
		{
			int kind = province.Id == number ? 0 : !IsNamed(province) ? -1 : Kind(province.Name, typed);
			if (kind >= 0)
			{
				found.Add((province, kind));
			}
		}
		List<CProvince> rows = found.OrderBy(one => one.Kind).ThenByDescending(one => one.Province.Points)
			.ThenBy(one => one.Province.Name, StringComparer.OrdinalIgnoreCase).ThenBy(one => one.Province.Id)
			.Select(one => one.Province).Take(MostFound).ToList();
		return (rows, found.Count > MostFound);
	}

	private static int Kind(string name, string typed)
	{
		int at = Text.CSearchMatch.Place(name, typed);
		return at < 0 ? -1 : at > 0 ? 3 : Text.CSearchMatch.Holds(typed, name) ? 1 : 2;
	}

	/// <summary>How many provinces a region may have and still say where one is: "South Europe" has 472.</summary>
	private const int LargestTold = 60;

	/// <summary>
	/// The region a province is told by: the smallest of several provinces whose own name the localisation has and that is no half
	/// of a continent; else the smallest, by the name the region map mode gives it. Nothing where it is in none.
	/// </summary>
	public static string Region(Func<string, string> localise, CGameState state, CProvince province)
	{
		List<CRegion> regions = province.Regions.Select(region => state.Regions[region]).Where(region => region.Provinces.Count > 1)
			.OrderBy(region => region.Provinces.Count).ToList();
		CRegion? told = regions.Find(region => region.Provinces.Count <= LargestTold && localise(region.Name) != region.Name) ?? regions.FirstOrDefault();
		return told is null ? "" : CMapModeText.RegionName(localise, state, told);
	}

	/// <summary>Where Go goes, nought for nowhere: the number typed, whatever province that is; otherwise the first by number whose name begins with the text, or equals it.</summary>
	public static int Target(CGameState state, string text, bool exact)
	{
		string typed = text.ToLowerInvariant();
		if (Number(typed) is var number && number != 0)
		{
			return number > 0 && number < state.Provinces.Count ? number : 0;
		}
		foreach (CProvince province in state.Provinces.Skip(1))
		{
			string name = province.Name.ToLowerInvariant();
			if (exact ? name == typed : name.StartsWith(typed, StringComparison.Ordinal))
			{
				return province.Id;
			}
		}
		return 0;
	}
}
