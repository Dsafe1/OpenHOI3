using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// OpenHOI3Pedia (<c>docs/mechanics/pedia.md</c>): the page at an address, the pages to start from, and search by name.
/// Reads the game, so it is asked only while the game runs no hours; what it reads is kept while the record does not grow.
/// </summary>
public sealed class CPedia
{
	private readonly CPediaWords _words;
	private CPediaRecord? _record;

	public CPedia(Func<string, string> localise)
	{
		_words = new CPediaWords(localise);
	}

	public CPediaWords Words => _words;

	/// <summary>Whether the game has a record to read: an enhanced game's only.</summary>
	public static bool Available(CGameState state) => CPlaythrough.IsRecording(state);

	/// <summary>
	/// The record as the pages read it: read again when a page is asked for and the record has grown since; a search
	/// takes what was read last, so typing does not read it again.
	/// </summary>
	private CPediaRecord Record(CGameState state, bool fresh = true)
	{
		if (_record is null || !ReferenceEquals(_record.State, state) || (fresh && _record.Rows != state.Playthrough.Rows))
		{
			_record = new CPediaRecord(state, _words);
		}
		return _record;
	}

	/// <summary>
	/// The page at an address, or null where the address names nothing the record holds. <paramref name="player"/> is the
	/// country played, which the main page names.
	/// </summary>
	public CPediaPage? Page(CGameState state, CPediaAddress address, string player = "")
	{
		CPediaRecord r = Record(state);
		bool number = int.TryParse(address.Id, out int id);
		return address.Kind switch
		{
			EPediaKind.War when number => CPediaWarPage.Build(r, id),
			EPediaKind.Battle when number => CPediaBattlePage.Build(r, id),
			EPediaKind.Leader when number => CPediaLeaderPage.Build(r, id),
			EPediaKind.Unit when number => CPediaUnitPage.Build(r, id),
			EPediaKind.Country => CPediaCountryPage.Build(r, address.Id.ToUpperInvariant()),
			EPediaKind.Main => CPediaMainPage.Build(r, player),
			EPediaKind.Campaign when number => CPediaCampaignPage.Build(r, id),
			EPediaKind.Battles => CPediaBattlesPage.Build(r, address.Id),
			EPediaKind.Province when number => CPediaProvincePage.Build(r, id),
			EPediaKind.Ship when number => CPediaShipPage.Build(r, id),
			EPediaKind.Pocket when number => CPediaPocketPage.Build(r, id),
			EPediaKind.Minister => CPediaMinisterPage.Build(r, address.Id),
			EPediaKind.Countries => CPediaCountriesPage.Build(r, player),
			_ => null,
		};
	}

	/// <summary>The page the window opens on: the main page.</summary>
	public static CPediaAddress Home => CPediaAddress.Main;

	/// <summary>
	/// Pages whose names hold every word typed, best first - accents and case aside, so "lodz" finds Łódź: wars,
	/// campaigns, countries, battles, leaders, provinces, units and ships the record holds; at most <paramref name="most"/>.
	/// A name that begins with the first word comes before one that only holds it.
	/// </summary>
	public List<(CPediaAddress Address, string Name, string Kind)> Search(CGameState state, string text, int most = 20)
	{
		string[] words = Fold(text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
		var found = new List<(CPediaAddress, string, string, int)>();
		if (words.Length == 0 || text.Trim().Length < 2)
		{
			return new();
		}
		CPediaRecord r = Record(state, fresh: false);
		CPediaWords w = _words;
		void Consider(CPediaAddress address, string name, string kind, int weight)
		{
			string folded = Fold(name);
			if (words.All(folded.Contains))
			{
				found.Add((address, name, kind, weight * 10 + (folded.StartsWith(words[0], StringComparison.Ordinal) ? 5 : 0)));
			}
		}
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			Consider(new CPediaAddress(EPediaKind.War, war.ToString()), r.WarName(war), w.Text("OHP_SEARCH_WAR", "War"), 7);
			foreach (var c in r.Campaigns(war, out _))
			{
				Consider(new CPediaAddress(EPediaKind.Campaign, c.Id.ToString()), c.Display, w.Text("OHP_SEARCH_CAMPAIGN", "Campaign"), 6);
			}
		}
		foreach (var country in state.Countries)
		{
			Consider(new CPediaAddress(EPediaKind.Country, country.Tag.Value), r.Country(country.Tag.Value), w.Text("OHP_SEARCH_COUNTRY", "Country"), 5);
		}
		foreach (int battle in r.AllBattles())
		{
			Consider(new CPediaAddress(EPediaKind.Battle, battle.ToString()), r.BattleName(battle),
				w.Text("OHP_SEARCH_BATTLE", "Battle") + ", " + CPediaRecord.DateOf(r.Eng(battle).Start).Year, 4);
		}
		foreach (var leader in state.Leaders.Values)
		{
			Consider(new CPediaAddress(EPediaKind.Leader, leader.Id.ToString()), leader.Name,
				w.Text("OHP_SEARCH_LEADER", "Commander") + (leader.Country is { } t ? ", " + r.Country(t.Value) : ""), 3);
		}
		// The members of governments the record names or that sit now: not every name a country's file declares.
		CPlaythroughTable taken = r.T("minister");
		var named = new HashSet<(string, int)>();
		for (int row = 0; row < taken.Count; row++)
		{
			named.Add((r.Text(taken[row, CPediaRecord.C(taken, "country")]), taken[row, CPediaRecord.C(taken, "minister")]));
		}
		foreach (var country in state.Countries)
		{
			foreach (var minister in country.Government.Values)
			{
				named.Add((country.Tag.Value, minister.Id));
			}
		}
		foreach ((string tag, int id) in named)
		{
			if (state.Country(new OpenHOI3.Sim.Countries.CCountryTag(tag))?.Ministers.TryGetValue(id, out var minister) == true)
			{
				Consider(CPediaMinisterPage.Address(tag, id), minister!.Name, w.Text("OHP_SEARCH_MINISTER", "Politician") + ", " + r.Country(tag), 3);
			}
		}
		for (int province = 1; province < state.Provinces.Count; province++)
		{
			if (state.Province(province).Name.Length > 0)
			{
				Consider(new CPediaAddress(EPediaKind.Province, province.ToString()), state.Province(province).Name, w.Text("OHP_SEARCH_PROVINCE", "Province"), 2);
			}
		}
		CPlaythroughTable created = r.T("unit_created"), brigades = r.T("brigade_created");
		for (int row = 0; row < created.Count && found.Count < 2000; row++)
		{
			int unit = created[row, CPediaRecord.C(created, "unit")];
			Consider(new CPediaAddress(EPediaKind.Unit, unit.ToString()), r.UnitName(unit),
				w.Text("OHP_SEARCH_UNIT", "Unit") + ", " + r.Country(r.Text(created[row, CPediaRecord.C(created, "owner")])), 1);
		}
		var fleets = new HashSet<int>(Enumerable.Range(0, created.Count)
			.Where(row => created[row, CPediaRecord.C(created, "kind")] == (int)OpenHOI3.Sim.Units.EUnitKind.Navy).Select(row => created[row, CPediaRecord.C(created, "unit")]));
		for (int row = 0; row < brigades.Count && found.Count < 2000; row++)
		{
			if (fleets.Contains(brigades[row, CPediaRecord.C(brigades, "unit")]))
			{
				int ship = brigades[row, CPediaRecord.C(brigades, "brigade")];
				Consider(new CPediaAddress(EPediaKind.Ship, ship.ToString()), r.ShipName(ship),
					w.Text("OHP_SEARCH_SHIP", "Ship") + ", " + r.Country(r.Text(brigades[row, CPediaRecord.C(brigades, "owner")])), 1);
			}
		}
		return found.OrderByDescending(f => f.Item4).ThenBy(f => f.Item2.Length).Take(most).Select(f => (f.Item1, f.Item2, f.Item3)).ToList();
	}

	/// <summary>A text folded for search: lower case, without accents, and Ł, Ø, ß and the like as their plain letters.</summary>
	public static string Fold(string text)
	{
		var plain = new System.Text.StringBuilder(text.Length);
		foreach (char c in text.ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD))
		{
			if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark)
			{
				continue;
			}
			plain.Append(c switch { 'ł' => "l", 'ø' => "o", 'ß' => "ss", 'æ' => "ae", 'œ' => "oe", 'đ' => "d", 'ı' => "i", _ => c.ToString() });
		}
		return plain.ToString();
	}
}
