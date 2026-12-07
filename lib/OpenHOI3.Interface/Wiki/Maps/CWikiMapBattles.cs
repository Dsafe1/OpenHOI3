using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// A unit's or a commander's battles as marks on its map (<c>docs/mechanics/wiki.md</c>, section 5a): a plain mark at each
/// battle's province, shaded by how it went for the camp it fought in - as the page's table of battles words it
/// (<see cref="CWikiUnitPage.Result"/>) - and linked to its page. Several battles of one outcome at a province are one mark,
/// their count under it.
/// </summary>
public static class CWikiMapBattles
{
	public const int Ongoing = 0, Won = 1, Lost = 2, Undecided = 3;

	/// <summary>Each outcome's colour: won green, lost orange, undecided grey, still fought yellow - none a side's grey or the road's red.</summary>
	public static CWikiMapShade Shade(int outcome) => outcome switch
	{
		Won => CWikiMapShade.Colour(46, 139, 87),
		Lost => CWikiMapShade.Colour(226, 112, 24),
		Undecided => CWikiMapShade.Colour(120, 120, 128),
		_ => CWikiMapShade.Colour(236, 200, 40),
	};

	/// <summary>How a battle went for a camp: won, lost, undecided once over, or still fought (<see cref="CWikiUnitPage.Result"/>).</summary>
	public static int Outcome(CWikiRecord r, int battle, int camp)
	{
		int victor = r.Victor(battle);
		return victor == camp ? Won : victor != 0 ? Lost : r.BattleOver(battle) ? Undecided : Ongoing;
	}

	/// <summary>The legend's words for an outcome.</summary>
	public static string Words(CWikiWords w, int outcome) => outcome switch
	{
		Won => w.Text("WIKI_MAP_KEY_WON", "Battle won"),
		Lost => w.Text("WIKI_MAP_KEY_LOST", "Battle lost"),
		Undecided => w.Text("WIKI_MAP_KEY_UNDECIDED", "Battle undecided"),
		_ => w.Text("WIKI_MAP_KEY_ONGOING", "Battle still fought"),
	};

	/// <summary>
	/// The battles at every moment: a mark for each province and outcome, its count under it where more than one - each battle's
	/// page its link where one, the province's where more. Returns the outcomes shown.
	/// </summary>
	public static List<int> Marks(CWikiMapItems<CWikiMapMarker> layer, CWikiRecord r, CWikiMapPlaces places, CWikiMapView view, IEnumerable<(int Battle, int Camp)> battles)
	{
		var shown = new List<int>();
		foreach (var group in battles.Select(b => (b.Battle, Province: r.Eng(b.Battle).Province, Outcome: Outcome(r, b.Battle, b.Camp)))
			.Where(b => places.Drawn(b.Province))
			.GroupBy(b => (b.Province, b.Outcome)).OrderBy(g => g.Key.Outcome).ThenBy(g => g.Key.Province))
		{
			int count = group.Count();
			layer.Items.Add(new CWikiMapMarker
			{
				At = places.Point(group.Key.Province, view),
				Shade = Shade(group.Key.Outcome),
				Label = count > 1 ? CWikiWords.Figure(count) : "",
				Link = count == 1 ? new CWikiAddress(EWikiKind.Battle, group.First().Battle.ToString())
					: new CWikiAddress(EWikiKind.Province, group.Key.Province.ToString()),
			});
			if (!shown.Contains(group.Key.Outcome))
			{
				shown.Add(group.Key.Outcome);
			}
		}
		return shown;
	}

	/// <summary>
	/// The battles keyed by time, for a slider: each a mark of a battle still fought from its start until it ends; then, for
	/// each province and outcome, a mark from each one's end standing until the next's, the count of them so far under it.
	/// Returns the outcomes shown at any moment.
	/// </summary>
	public static List<int> TimedMarks(CWikiMapItems<CWikiMapMarker> layer, CWikiRecord r, CWikiMapPlaces places, CWikiMapView view, IEnumerable<(int Battle, int Camp)> battles)
	{
		var shown = new List<int>();
		var all = battles.Select(b => (b.Battle, Province: r.Eng(b.Battle).Province, Start: r.Eng(b.Battle).Start,
				Over: r.BattleOver(b.Battle), Outcome: Outcome(r, b.Battle, b.Camp)))
			.Where(b => places.Drawn(b.Province)).ToList();
		foreach (var b in all.OrderBy(b => b.Start).ThenBy(b => b.Battle))
		{
			long end = b.Over ? r.BattleEnd(b.Battle) : long.MaxValue;
			if (end > b.Start)
			{
				layer.Items.Add(new CWikiMapMarker
				{
					At = places.Point(b.Province, view),
					Shade = Shade(Ongoing),
					From = b.Start,
					To = end,
					Link = new CWikiAddress(EWikiKind.Battle, b.Battle.ToString()),
				});
				if (!shown.Contains(Ongoing))
				{
					shown.Add(Ongoing);
				}
			}
		}
		foreach (var group in all.Where(b => b.Over).GroupBy(b => (b.Province, b.Outcome)).OrderBy(g => g.Key.Outcome).ThenBy(g => g.Key.Province))
		{
			var ends = group.Select(b => (End: r.BattleEnd(b.Battle), b.Battle)).OrderBy(e => e.End).ThenBy(e => e.Battle).ToList();
			for (int i = 0; i < ends.Count; i++)
			{
				layer.Items.Add(new CWikiMapMarker
				{
					At = places.Point(group.Key.Province, view),
					Shade = Shade(group.Key.Outcome),
					Label = i > 0 ? CWikiWords.Figure(i + 1) : "",
					From = ends[i].End,
					To = i + 1 < ends.Count ? ends[i + 1].End : long.MaxValue,
					Link = i == 0 ? new CWikiAddress(EWikiKind.Battle, ends[i].Battle.ToString()) : new CWikiAddress(EWikiKind.Province, group.Key.Province.ToString()),
				});
			}
			if (!shown.Contains(group.Key.Outcome))
			{
				shown.Add(group.Key.Outcome);
			}
		}
		return shown;
	}
}
