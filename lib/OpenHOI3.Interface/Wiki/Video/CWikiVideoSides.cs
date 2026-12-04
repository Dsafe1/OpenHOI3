using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Video;

/// <summary>
/// Who stood on which side, hour by hour, for a video of the war (<c>docs/mechanics/video.md</c>, section 3): each
/// country's faction and the wars' sides, as the record tells them changing (<c>faction</c>, <c>war_side</c>), walked
/// forward from the hour it is made for. The state at that hour is the game's now with every later change undone, so it
/// is exact. A country's side is its faction's; one in no faction but at war takes the faction most of its fellow
/// belligerents are in, or else stands with the others at war; one at peace and in no faction stands on none.
/// </summary>
public sealed class CWikiVideoSides
{
	/// <summary>
	/// The factions' colours by their usual keys: the Axis a clear mid grey, lighter than the sea's dark blue and darker than
	/// the neutrals' paper; the Allies blue and the Comintern red, full but not glaring, as they are laid nearly solid.
	/// </summary>
	public static readonly (byte R, byte G, byte B) AxisColour = (132, 132, 138), AlliesColour = (32, 82, 200), CominternColour = (196, 32, 32);

	private static readonly Dictionary<string, (byte R, byte G, byte B)> Known = new(StringComparer.OrdinalIgnoreCase)
	{
		["axis"] = AxisColour,
		["allies"] = AlliesColour,
		["comintern"] = CominternColour,
	};

	/// <summary>A faction of a mod's own, in the order met.</summary>
	public static readonly IReadOnlyList<(byte R, byte G, byte B)> Spare = new (byte R, byte G, byte B)[] { (46, 140, 80), (130, 70, 160), (30, 140, 150) };

	/// <summary>The colour of those at war in no faction and beside none: an amber.</summary>
	public static readonly (byte R, byte G, byte B) OthersColour = (232, 140, 16);

	private readonly CWikiRecord _r;
	private readonly CPlaythroughTable _factionTable, _warSide;
	private readonly int _fCountry, _fFrom, _fTo, _wWar, _wCountry, _wAttacking, _wJoined;
	private int _factionRow, _warRow;
	private readonly Dictionary<string, string> _faction = new(StringComparer.Ordinal);
	private readonly List<(HashSet<string> Attackers, HashSet<string> Defenders)> _wars = new();
	private readonly Dictionary<string, int> _sides = new(StringComparer.Ordinal);
	private readonly HashSet<(string, string)> _enemies = new();
	private bool _dirty = true;

	/// <summary>The factions, a side each in this order from 1; the others at war the side after them (<see cref="Others"/>).</summary>
	public IReadOnlyList<string> Factions { get; }

	/// <summary>The side of those at war in no faction and beside none.</summary>
	public int Others => Factions.Count + 1;

	/// <summary>The hour the state stands at: every change recorded at or before it is made.</summary>
	public long Hour { get; private set; }

	/// <summary>Whether a change was made by the last <see cref="AdvanceTo"/>.</summary>
	public bool Changed { get; private set; }

	public CWikiVideoSides(CWikiRecord r, long hour)
	{
		_r = r;
		_factionTable = r.T("faction");
		_warSide = r.T("war_side");
		_fCountry = CWikiRecord.C(_factionTable, "country");
		_fFrom = CWikiRecord.C(_factionTable, "from");
		_fTo = CWikiRecord.C(_factionTable, "to");
		_wWar = CWikiRecord.C(_warSide, "war");
		_wCountry = CWikiRecord.C(_warSide, "country");
		_wAttacking = CWikiRecord.C(_warSide, "attacking");
		_wJoined = CWikiRecord.C(_warSide, "joined");
		CGameState state = r.State;

		// The factions: the usual three first, then any other a group names or a country is in.
		var factions = new List<string>();
		foreach (string key in Known.Keys)
		{
			string named = state.IdeologyGroups.Select(g => g.Faction).FirstOrDefault(f => f.Equals(key, StringComparison.OrdinalIgnoreCase)) ?? "";
			if (named.Length > 0)
			{
				factions.Add(named);
			}
		}
		foreach (string faction in state.IdeologyGroups.Select(g => g.Faction).Concat(state.Countries.Select(c => c.Faction)))
		{
			if (faction.Length > 0 && !factions.Contains(faction, StringComparer.OrdinalIgnoreCase))
			{
				factions.Add(faction);
			}
		}
		Factions = factions;

		// Now, then every change after the hour undone, the latest first.
		foreach (CCountry country in state.Countries)
		{
			_faction[country.Tag.Value] = country.Faction;
		}
		foreach (var war in state.Wars)
		{
			_wars.Add((war.Attackers.Select(t => t.Value).ToHashSet(StringComparer.Ordinal), war.Defenders.Select(t => t.Value).ToHashSet(StringComparer.Ordinal)));
		}
		_factionRow = _factionTable.FirstAtOrAfter(hour + 1);
		for (int row = _factionTable.Count - 1; row >= _factionRow; row--)
		{
			_faction[r.Text(_factionTable[row, _fCountry])] = r.Text(_factionTable[row, _fFrom]);
		}
		_warRow = _warSide.FirstAtOrAfter(hour + 1);
		for (int row = _warSide.Count - 1; row >= _warRow; row--)
		{
			if (War(_warSide[row, _wWar]) is not { } war)
			{
				continue;
			}
			string tag = r.Text(_warSide[row, _wCountry]);
			HashSet<string> side = _warSide[row, _wAttacking] == 1 ? war.Attackers : war.Defenders;
			if (_warSide[row, _wJoined] == 1)
			{
				side.Remove(tag);
			}
			else
			{
				side.Add(tag);
			}
		}
		Hour = hour;
	}

	private (HashSet<string> Attackers, HashSet<string> Defenders)? War(int number)
	{
		while (number > _wars.Count && number < 100_000)
		{
			_wars.Add((new HashSet<string>(StringComparer.Ordinal), new HashSet<string>(StringComparer.Ordinal)));
		}
		return number >= 1 && number <= _wars.Count ? _wars[number - 1] : null;
	}

	/// <summary>Makes every change recorded after the hour it stands at, up to and at <paramref name="hour"/>.</summary>
	public void AdvanceTo(long hour)
	{
		Changed = false;
		for (; _factionRow < _factionTable.Count && _factionTable.Hours[_factionRow] <= hour; _factionRow++)
		{
			_faction[_r.Text(_factionTable[_factionRow, _fCountry])] = _r.Text(_factionTable[_factionRow, _fTo]);
			Changed = true;
		}
		for (; _warRow < _warSide.Count && _warSide.Hours[_warRow] <= hour; _warRow++)
		{
			if (War(_warSide[_warRow, _wWar]) is not { } war)
			{
				continue;
			}
			string tag = _r.Text(_warSide[_warRow, _wCountry]);
			HashSet<string> side = _warSide[_warRow, _wAttacking] == 1 ? war.Attackers : war.Defenders;
			if (_warSide[_warRow, _wJoined] == 1)
			{
				side.Add(tag);
			}
			else
			{
				side.Remove(tag);
			}
			Changed = true;
		}
		_dirty |= Changed;
		Hour = Math.Max(Hour, hour);
	}

	/// <summary>A country's side now, numbered from 1 as <see cref="Factions"/> and then <see cref="Others"/>; 0 for none.</summary>
	public int SideOf(string tag)
	{
		Settle();
		return tag.Length > 0 ? _sides.GetValueOrDefault(tag) : 0;
	}

	/// <summary>Whether two countries are now on opposite sides of a war.</summary>
	public bool Enemies(string a, string b)
	{
		Settle();
		return a.Length > 0 && b.Length > 0 && _enemies.Contains(string.CompareOrdinal(a, b) < 0 ? (a, b) : (b, a));
	}

	/// <summary>Whether a country is now in a war.</summary>
	public bool AtWar(string tag) => _wars.Any(w => w.Attackers.Contains(tag) || w.Defenders.Contains(tag));

	/// <summary>Each side's shade and its name: a faction's name as the game's localisation writes it, raw where it has none.</summary>
	public List<(CWikiMapShade Shade, string Label)> Legend(CWikiWords w)
	{
		var legend = new List<(CWikiMapShade, string)>();
		for (int i = 0; i < Factions.Count; i++)
		{
			(byte r, byte g, byte b) = Colour(i + 1);
			legend.Add((CWikiMapShade.Colour(r, g, b), w.Has(Factions[i]) ? w.Game(Factions[i]) : Factions[i]));
		}
		legend.Add((CWikiMapShade.Colour(OthersColour.R, OthersColour.G, OthersColour.B), w.Text("WIKI_VIDEO_OTHERS_AT_WAR", "Others at war")));
		return legend;
	}

	/// <summary>A side's colour.</summary>
	public (byte R, byte G, byte B) Colour(int side)
	{
		if (side >= 1 && side <= Factions.Count)
		{
			if (Known.TryGetValue(Factions[side - 1], out var known))
			{
				return known;
			}
			int spare = Factions.Take(side - 1).Count(f => !Known.ContainsKey(f));
			return Spare[spare % Spare.Count];
		}
		return OthersColour;
	}

	/// <summary>Works the sides and the enemies out again where anything changed since they were.</summary>
	private void Settle()
	{
		if (!_dirty)
		{
			return;
		}
		_dirty = false;
		_enemies.Clear();
		foreach (var (attackers, defenders) in _wars)
		{
			foreach (string a in attackers)
			{
				foreach (string d in defenders)
				{
					_enemies.Add(string.CompareOrdinal(a, d) < 0 ? (a, d) : (d, a));
				}
			}
		}
		_sides.Clear();
		foreach ((string tag, string faction) in _faction)
		{
			int index = IndexOf(faction);
			if (index > 0)
			{
				_sides[tag] = index;
			}
		}
		// In no faction but at war: the faction most of its fellows on its wars' sides are in, the first of the list where as
		// many; else the others at war.
		var fellows = new Dictionary<string, Dictionary<int, int>>(StringComparer.Ordinal);
		foreach (var (attackers, defenders) in _wars)
		{
			foreach (HashSet<string> side in new[] { attackers, defenders })
			{
				foreach (string tag in side)
				{
					if (_sides.ContainsKey(tag))
					{
						continue;
					}
					if (!fellows.TryGetValue(tag, out var counts))
					{
						fellows[tag] = counts = new Dictionary<int, int>();
					}
					foreach (string fellow in side)
					{
						if (_sides.TryGetValue(fellow, out int faction))
						{
							counts[faction] = counts.GetValueOrDefault(faction) + 1;
						}
					}
				}
			}
		}
		foreach ((string tag, Dictionary<int, int> counts) in fellows)
		{
			_sides[tag] = counts.Count == 0 ? Others : counts.OrderByDescending(c => c.Value).ThenBy(c => c.Key).First().Key;
		}
	}

	private int IndexOf(string faction)
	{
		if (faction.Length == 0)
		{
			return 0;
		}
		for (int i = 0; i < Factions.Count; i++)
		{
			if (Factions[i].Equals(faction, StringComparison.OrdinalIgnoreCase))
			{
				return i + 1;
			}
		}
		return 0;
	}
}
