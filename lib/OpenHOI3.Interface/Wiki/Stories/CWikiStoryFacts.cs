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
			int cBattle = CWikiRecord.C(units, "battle"), cUnit = CWikiRecord.C(units, "unit"), cSide = CWikiRecord.C(units, "side");
			for (int row = 0; row < units.Count; row++)
			{
				int engagement = units[row, cBattle], side = units[row, cSide];
				if (side is not (1 or 2) || !_r.IsEngagement(engagement) || _r.Eng(engagement).Kind != ECombatKind.Land)
				{
					continue;
				}
				int battle = _r.BattleOf(engagement), u = units[row, cUnit];
				if (!seen.Add((u, battle)))
				{
					continue;
				}
				if (!all.TryGetValue(u, out var list))
				{
					all[u] = list = new();
				}
				list.Add((battle, _r.Camp(engagement, side)));
			}
			foreach (var list in all.Values)
			{
				list.Sort((a, b) => _r.Eng(a.Battle).Start.CompareTo(_r.Eng(b.Battle).Start));
			}
			_landBattles = all;
		}
		return _landBattles.TryGetValue(unit, out var found) ? found : new List<(int Battle, int Camp)>();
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
			int cUnit = CWikiRecord.C(table, "unit"), cReason = CWikiRecord.C(table, "reason"), cProvince = CWikiRecord.C(table, "province");
			for (int row = 0; row < table.Count; row++)
			{
				removed[table[row, cUnit]] = (table.Hours[row], (EUnitRemoval)table[row, cReason], table[row, cProvince]);
			}
			_removed = removed;
		}
		return _removed.TryGetValue(unit, out var gone) ? gone : null;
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

	/// <summary>A count of days between two hours, as a calendar counts them: the days from the first's to the second's.</summary>
	public static long DaysBetween(long from, long to) => to / OpenHOI3.Sim.CGameState.HoursPerDay - from / OpenHOI3.Sim.CGameState.HoursPerDay;
}
