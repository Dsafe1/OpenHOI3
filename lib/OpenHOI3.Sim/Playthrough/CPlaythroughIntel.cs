using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;

namespace OpenHOI3.Sim.Playthrough;

/// <summary>
/// The playthrough record's account of what each country knows of each other (<c>intel_change</c>;
/// <c>docs/mechanics/playthrough.md</c>, section 3; <c>wiki.md</c>, section 10): looked at at every day's turn, a row
/// written only where a pair's state has changed since its last row - its spies there, its espionage factor towards it, or
/// whether the two share their intelligence. A state the Wiki cannot read - less than one whole spy, a factor of nought or
/// below, and no alliance - is written as none (0, 0, 0), and an alliance as itself alone (0, 0, 1): its spies and factor
/// move no day the Wiki gives. A pair whose reader holds no land or has no stockpile, or whose other country neither
/// holds land nor is a government in exile, is none.
/// So a state holds from its row's day to the next row of its pair, and spies placed and taken away within a month leave
/// their rows. Reads the game and changes nothing.
/// </summary>
public sealed class CPlaythroughIntel
{
	private readonly CPlaythroughTable _table;
	private readonly CPlaythroughTexts _texts;

	/// <summary>Each pair's last row, by the countries' places in the game's list: none where no row or none was written.</summary>
	private (int Spies, int Factor, int Allied)[] _last = Array.Empty<(int, int, int)>();
	private int _countries = -1;

	public CPlaythroughIntel(Func<string, string, CPlaythroughTable> table, CPlaythroughTexts texts)
	{
		_table = table("intel_change", "*$country *$target spies factor allied");
		_texts = texts;
	}

	/// <summary>The table's name in the record and the save.</summary>
	public const string TableName = "intel_change";

	/// <summary>Forgets the pairs' last rows: made again from the table as the record begins (<see cref="Begin"/>).</summary>
	public void Clear()
	{
		_last = Array.Empty<(int, int, int)>();
		_countries = -1;
	}

	/// <summary>
	/// The pairs' last rows made again from the table: as the record begins, a save's rows read into it, so that a game saved
	/// and loaded writes the rows it would have written without the load.
	/// </summary>
	public void Begin(CGameState state) => Rebuild(state);

	private void Rebuild(CGameState state)
	{
		int n = state.Countries.Count;
		_countries = n;
		_last = new (int, int, int)[n * n];
		int country = _table.ColumnOf("country"), target = _table.ColumnOf("target"), spies = _table.ColumnOf("spies"),
			factor = _table.ColumnOf("factor"), allied = _table.ColumnOf("allied");
		var index = new Dictionary<int, int>();
		int IndexOf(int code)
		{
			if (!index.TryGetValue(code, out int at))
			{
				string tag = _texts.Text(code);
				at = tag.Length > 0 && state.Country(new CCountryTag(tag)) is { } found ? found.Index : -1;
				index[code] = at;
			}
			return at;
		}
		for (int row = 0; row < _table.Count; row++)
		{
			int a = IndexOf(_table[row, country]), b = IndexOf(_table[row, target]);
			if (a >= 0 && b >= 0 && a < n && b < n)
			{
				_last[a * n + b] = (_table[row, spies], _table[row, factor], _table[row, allied]);
			}
		}
	}

	/// <summary>At a day's turn: a row for each pair whose state is other than its last row's.</summary>
	public void Day(CGameState state, Func<CCountryTag?, int> tag)
	{
		IReadOnlyList<CCountry> countries = state.Countries;
		int n = countries.Count;
		if (n != _countries)
		{
			Rebuild(state);
		}
		var holds = new bool[n];
		var reads = new bool[n];
		foreach (CCountry country in countries)
		{
			bool land = CCountryLists.OwnedCount(state, country.Tag) > 0;
			// Known of: a country that holds land, or a government in exile - a country of the world still, whose spies
			// and allies the Wiki counts today (CWikiAccess.LiveSpyFactor, IsAllied). Left out, what its spies gave today
			// was in no row, and the day it was known to fell back once they were gone.
			holds[country.Index] = land || country.InExile;
			reads[country.Index] = land && state.Stockpile(country) is not null;
		}
		// Who shares intelligence with whom (CProvinceIntel.SharesIntel), the alliances looked up once rather than a pair at a time.
		var alliances = new HashSet<long>();
		foreach (CAlliance alliance in state.Alliances)
		{
			if (state.Country(alliance.First) is { } first && state.Country(alliance.Second) is { } second)
			{
				alliances.Add((long)first.Index * n + second.Index);
				alliances.Add((long)second.Index * n + first.Index);
			}
		}
		long hour = state.TotalHours;
		foreach (CCountry country in countries)
		{
			int a = country.Index;
			foreach (CCountry other in countries)
			{
				int b = other.Index;
				if (a == b)
				{
					continue;
				}
				(int Spies, int Factor, int Allied) now = (0, 0, 0);
				if (reads[a] && holds[b])
				{
					bool allied = alliances.Contains((long)a * n + b) || other.Overlord == country.Tag || country.Overlord == other.Tag
						|| (country.Faction.Length > 0 && country.Faction == other.Faction);
					if (allied)
					{
						now = (0, 0, 1);
					}
					else if (country.Espionage.Length > b && CGameState.Presence(country, other).Level >= 1000)
					{
						int factor = Whole(CCountryIntel.Factor(state, country, other));
						if (factor > 0)
						{
							now = (Whole(CGameState.Presence(country, other).Level), factor, 0);
						}
					}
				}
				if (_last[a * n + b] != now)
				{
					_last[a * n + b] = now;
					_table.Add(hour, tag(country.Tag), tag(other.Tag), now.Spies, now.Factor, now.Allied);
				}
			}
		}
	}

	private static int Whole(long figure) => (int)Math.Clamp(figure, int.MinValue, int.MaxValue);
}
