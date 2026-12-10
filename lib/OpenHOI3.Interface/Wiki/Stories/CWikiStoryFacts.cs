using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// What several patterns ask of the record, read once for all of them as the stories are sifted: each unit's land battles
/// with the camp it fought in, the battles' victors, and how each unit left.
/// </summary>
public sealed class CWikiStoryFacts
{
	private readonly CWikiRecord _r;
	private Dictionary<int, List<(int Battle, int Camp)>>? _landBattles;
	private readonly Dictionary<int, int> _victors = new();
	private Dictionary<int, (long Hour, EUnitRemoval Reason, int Province)>? _removed;

	public CWikiStoryFacts(CWikiRecord r)
	{
		_r = r;
	}

	/// <summary>
	/// A unit's land battles, in the order they began, each once with the camp it fought in (its first engagement's): what
	/// <c>battle_unit</c> tells of its sides, a unit only hit and on neither side left out.
	/// </summary>
	public IReadOnlyList<(int Battle, int Camp)> LandBattles(int unit)
	{
		if (_landBattles is null)
		{
			var all = new Dictionary<int, List<(int Battle, int Camp)>>();
			var seen = new HashSet<(int Unit, int Battle)>();
			CPlaythroughTable units = _r.T("battle_unit");
			for (int row = 0; row < units.Count; row++)
			{
				AddLandBattle(all, seen, units, row);
			}
			foreach (var list in all.Values)
			{
				SortByStart(list);
			}
			(_landBattles, _landRows) = (all, units.Count);
		}
		return _landBattles.TryGetValue(unit, out var found) ? found : new List<(int Battle, int Camp)>();
	}

	/// <summary>The units whose land battles were read again as these facts were grown (<see cref="Grown"/>); null where they were not grown.</summary>
	public IReadOnlySet<int>? Redone { get; private set; }

	/// <summary>The rows of <c>battle_unit</c> <see cref="_landBattles"/> was read from.</summary>
	private int _landRows;

	/// <summary>A row of <c>battle_unit</c> added to its unit's land battles: on a side, of a land engagement, its battle once.</summary>
	private void AddLandBattle(Dictionary<int, List<(int Battle, int Camp)>> all, HashSet<(int Unit, int Battle)> seen, CPlaythroughTable units, int row)
	{
		int engagement = units[row, CWikiRecord.C(units, "battle")], side = units[row, CWikiRecord.C(units, "side")];
		if (side is not (1 or 2) || !_r.IsEngagement(engagement) || _r.Eng(engagement).Kind != ECombatKind.Land)
		{
			return;
		}
		int battle = _r.BattleOf(engagement), u = units[row, CWikiRecord.C(units, "unit")];
		if (!seen.Add((u, battle)))
		{
			return;
		}
		if (!all.TryGetValue(u, out var list))
		{
			all[u] = list = new();
		}
		list.Add((battle, _r.UnitCamp(units, row)));
	}

	private void SortByStart(List<(int Battle, int Camp)> list) => list.Sort((a, b) => _r.Eng(a.Battle).Start.CompareTo(_r.Eng(b.Battle).Start));

	/// <summary>
	/// The facts of a record read later, from these: the land battles of each unit with a row of a battle touched since, or
	/// added since, read again from its rows in order, as read whole - every other unit's stay, its battles and camps as they
	/// were; a unit met first since put after the others; how each unit left, the rows since added; the victors kept of the
	/// battles settled. What the patterns make of them is made again.
	/// </summary>
	/// <param name="touched">The battles whose engagements were placed again or begun since, or whose units' rows grew.</param>
	/// <param name="placedAgain">The engagements placed again: their units' rows may now be of other battles.</param>
	/// <param name="kept">Whether a battle's victor holds as it was; null for none.</param>
	internal CWikiStoryFacts Grown(CWikiRecord r, IReadOnlySet<int> touched, IReadOnlySet<int> placedAgain, System.Func<int, bool>? kept)
	{
		var facts = new CWikiStoryFacts(r);
		CPlaythroughTable units = r.T("battle_unit");
		if (_landBattles is { } all && units.Count >= _landRows)
		{
			int cBattle = CWikiRecord.C(units, "battle"), cUnit = CWikiRecord.C(units, "unit");
			var redo = new HashSet<int>();
			// The units met first since, in the order of their first rows, and every unit of a row since.
			for (int row = _landRows; row < units.Count; row++)
			{
				redo.Add(units[row, cUnit]);
			}
			foreach (int n in placedAgain.Concat(touched.Where(r.IsBattle).SelectMany(r.EngagementsOf)))
			{
				foreach (int row in units.Where(cBattle, n))
				{
					redo.Add(units[row, cUnit]);
				}
			}
			var seen = new HashSet<(int Unit, int Battle)>();
			var fresh = new Dictionary<int, List<(int Battle, int Camp)>>();
			for (int row = _landRows; row < units.Count; row++)
			{
				int unit = units[row, cUnit];
				if (!all.ContainsKey(unit) && !fresh.ContainsKey(unit))
				{
					// Its place among the units, where its first row on a side of a land engagement puts it.
					var one = new Dictionary<int, List<(int Battle, int Camp)>>();
					facts.AddLandBattle(one, new HashSet<(int, int)>(), units, row);
					if (one.Count > 0)
					{
						all[unit] = new List<(int Battle, int Camp)>();
						fresh[unit] = all[unit];
					}
				}
			}
			foreach (int unit in redo)
			{
				var one = new Dictionary<int, List<(int Battle, int Camp)>>();
				seen.Clear();
				foreach (int row in units.Where(cUnit, unit))
				{
					facts.AddLandBattle(one, seen, units, row);
				}
				if (one.TryGetValue(unit, out var list))
				{
					facts.SortByStart(list);
					if (all.ContainsKey(unit))
					{
						all[unit] = list;
					}
				}
				else if (all.TryGetValue(unit, out var held) && held.Count > 0)
				{
					// A unit whose every land battle is gone has no place among them read whole: read them whole.
					all = null;
					break;
				}
			}
			if (all is not null)
			{
				(facts._landBattles, facts._landRows, facts.Redone) = (all, units.Count, redo);
			}
		}
		CPlaythroughTable removed = r.T("unit_removed");
		if (_removed is { } gone && removed.Count >= _removedRows)
		{
			AddRemoved(gone, removed, _removedRows);
			(facts._removed, facts._removedRows) = (gone, removed.Count);
		}
		if (kept is not null)
		{
			foreach ((int battle, int victor) in _victors)
			{
				if (kept(battle))
				{
					facts._victors[battle] = victor;
				}
			}
		}
		return facts;
	}

	/// <summary>
	/// The units a sifting kept per unit finds again (<see cref="CWikiStoryGrowth"/>): those whose land battles were read
	/// again, those with a row of a battle the book made again - whose being over or victor may have changed - those told
	/// made or gone since, and the <paramref name="more"/> a pattern names; null where any of it is not known, for every unit.
	/// </summary>
	internal HashSet<int>? Again(CWikiStoryGrowth growth, int createdFrom, int removedFrom, IEnumerable<int>? more = null)
	{
		if (growth.Redone is not { } redone || growth.Again is not { } again)
		{
			return null;
		}
		CPlaythroughTable units = _r.T("battle_unit"), created = _r.T("unit_created"), removed = _r.T("unit_removed");
		if (created.Count < createdFrom || removed.Count < removedFrom)
		{
			return null;
		}
		var set = new HashSet<int>(redone);
		int cBattle = CWikiRecord.C(units, "battle"), cUnit = CWikiRecord.C(units, "unit");
		foreach (int battle in again)
		{
			if (_r.IsBattle(battle))
			{
				foreach (int n in _r.EngagementsOf(battle))
				{
					foreach (int row in units.Where(cBattle, n))
					{
						set.Add(units[row, cUnit]);
					}
				}
			}
		}
		for (int row = createdFrom; row < created.Count; row++)
		{
			set.Add(created[row, CWikiRecord.C(created, "unit")]);
		}
		for (int row = removedFrom; row < removed.Count; row++)
		{
			set.Add(removed[row, CWikiRecord.C(removed, "unit")]);
		}
		if (more is not null)
		{
			set.UnionWith(more);
		}
		return set;
	}

	/// <summary>The units that fought on land, as <see cref="LandBattles"/> has them.</summary>
	public IEnumerable<int> LandUnits()
	{
		LandBattles(0);
		return _landBattles!.Keys;
	}

	private Dictionary<int, List<int>>? _unitsIn;

	/// <summary>The units that fought in a land battle, as <see cref="LandBattles"/> has them, the other way round.</summary>
	public IReadOnlyList<int> UnitsIn(int battle)
	{
		if (_unitsIn is null)
		{
			var all = new Dictionary<int, List<int>>();
			foreach (int unit in LandUnits())
			{
				foreach ((int b, _) in LandBattles(unit))
				{
					if (!all.TryGetValue(b, out var list))
					{
						all[b] = list = new();
					}
					list.Add(unit);
				}
			}
			_unitsIn = all;
		}
		return _unitsIn.TryGetValue(battle, out var units) ? units : new List<int>();
	}

	/// <summary>A battle's victor's camp, the Wiki's (<see cref="CWikiRecord.Victor"/>), asked once.</summary>
	public int Victor(int battle)
	{
		if (!_victors.TryGetValue(battle, out int victor))
		{
			_victors[battle] = victor = _r.Victor(battle);
		}
		return victor;
	}

	/// <summary>Whether a unit's camp lost a battle: it is over, and the other camp won it.</summary>
	public bool Lost(int battle, int camp) => _r.BattleOver(battle) && Victor(battle) is int v && v != 0 && v != camp;

	/// <summary>How a unit left the game, from <c>unit_removed</c>: its hour, why and where; null for one still in it.</summary>
	public (long Hour, EUnitRemoval Reason, int Province)? Removed(int unit)
	{
		if (_removed is null)
		{
			var removed = new Dictionary<int, (long Hour, EUnitRemoval Reason, int Province)>();
			CPlaythroughTable table = _r.T("unit_removed");
			AddRemoved(removed, table, 0);
			(_removed, _removedRows) = (removed, table.Count);
		}
		return _removed.TryGetValue(unit, out var gone) ? gone : null;
	}

	/// <summary>The rows of <c>unit_removed</c> <see cref="_removed"/> was read from.</summary>
	private int _removedRows;

	/// <summary>How each unit left, from a row of <c>unit_removed</c> on: its last row's.</summary>
	private static void AddRemoved(Dictionary<int, (long Hour, EUnitRemoval Reason, int Province)> removed, CPlaythroughTable table, int from)
	{
		int cUnit = CWikiRecord.C(table, "unit"), cReason = CWikiRecord.C(table, "reason"), cProvince = CWikiRecord.C(table, "province");
		for (int row = from; row < table.Count; row++)
		{
			removed[table[row, cUnit]] = (table.Hours[row], (EUnitRemoval)table[row, cReason], table[row, cProvince]);
		}
	}

	/// <summary>"the 7. Panzer-Division", a unit's name linked, with the article a division's name takes in a sentence.</summary>
	public static List<CWikiRun> The(CWikiRecord r, int unit) => CWikiLinks.Join(CWikiLinks.Plain(r.Words.Text("WIKI_STORY_THE", "the ")), CWikiLinks.Unit(r, unit));

	/// <summary>"The 7. Panzer-Division", as a sentence begins with it.</summary>
	public static List<CWikiRun> TheCapital(CWikiRecord r, int unit) =>
		CWikiLinks.Join(CWikiLinks.Plain(CWikiWords.Capital(r.Words.Text("WIKI_STORY_THE", "the "))), CWikiLinks.Unit(r, unit));

	/// <summary>The words of a hook that lead to its story's page, in bold, as an encyclopedia's front page marks the article a hook is from.</summary>
	public static List<CWikiRun> Told(CWikiStory story, string text) => new() { new CWikiRun(text, story.Address, Bold: true) };

	/// <summary>A place in a ranking as a sentence says it, before "-longest": "second", "third"; "11th" beyond ten.</summary>
	public static string Place(CWikiWords w, int n) => n switch
	{
		2 => w.Text("WIKI_STORY_PLACE_2", "second"),
		3 => w.Text("WIKI_STORY_PLACE_3", "third"),
		_ => w.Ordinal(n).ToLowerInvariant(),
	};
}
