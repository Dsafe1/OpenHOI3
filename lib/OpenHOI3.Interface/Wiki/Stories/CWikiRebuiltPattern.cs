using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A division brought back from near destruction: on the first of a month a tenth or less of the most it had held on an
/// earlier first, then back to three quarters of that with the same brigades, and in battle again after.
/// </summary>
public sealed class CWikiRebuiltPattern : CWikiStoryPattern
{
	/// <summary>The least strength at its lowest, in the record's thousandths: a point, a hundred men - below it a division is a name, not a force.</summary>
	public const long LeastStrength = 1000;

	public override string Key => "rebuilt";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_REBUILT", "Divisions rebuilt from near destruction");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_REBUILT_DEF",
		"A division whose strength on the first of a month was a hundred men or more but a tenth or less of the most it had held on any earlier first of a month, which was brought back to three quarters of that figure or more - never below a hundred men on the way - with the same brigades - none joining or leaving it from the high point to the recovery - and which then fought another battle on land. Strength is the record's on the first of each month, a point a hundred men.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => Find(r, facts, new CWikiStoryGrowth());

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts, CWikiStoryGrowth growth)
	{
		CPlaythroughTable months = r.T("unit_month"), moved = r.T("brigade_moved"), created = r.T("unit_created");
		bool grew = growth.Was is CWikiRebuiltKept was && growth.Redone is { } redone && Grow(r, facts, was, redone);
		CWikiRebuiltKept kept = grew ? (CWikiRebuiltKept)growth.Was! : Whole(r, facts);
		growth.Grew = grew;
		(kept.Months, kept.Moved, kept.Created) = (months.Count, moved.Count, created.Count);
		growth.Now = r.Past ? null : kept;
		var found = new List<CWikiStory>();
		foreach (int unit in kept.Units)
		{
			if (kept.Found.TryGetValue(unit, out var at))
			{
				var rows = Months(r, unit);
				found.Add(Tell(r, unit, rows[at.Peak], rows[at.Low], rows[at.Back], Later(r, facts, unit, rows[at.Back].Hour)));
			}
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	/// <summary>Every division's months read in one pass, each found rebuilt or not, in the order of their first month.</summary>
	private static CWikiRebuiltKept Whole(CWikiRecord r, CWikiStoryFacts facts)
	{
		CPlaythroughTable months = r.T("unit_month"), moved = r.T("brigade_moved");
		int cUnit = CWikiRecord.C(months, "unit"), cStrength = CWikiRecord.C(months, "strength");
		var byUnit = new Dictionary<int, List<(long Hour, long Strength)>>();
		for (int row = 0; row < months.Count; row++)
		{
			int unit = months[row, cUnit];
			if (!r.IsDivision(unit))
			{
				continue;
			}
			if (!byUnit.TryGetValue(unit, out var list))
			{
				byUnit[unit] = list = new();
			}
			list.Add((months.Hours[row], months[row, cStrength]));
		}
		// The hours a brigade joined or left each division.
		var changes = new Dictionary<int, List<long>>();
		int cFrom = CWikiRecord.C(moved, "from"), cTo = CWikiRecord.C(moved, "to");
		for (int row = 0; row < moved.Count; row++)
		{
			foreach (int unit in new[] { moved[row, cFrom], moved[row, cTo] })
			{
				if (byUnit.ContainsKey(unit))
				{
					if (!changes.TryGetValue(unit, out var list))
					{
						changes[unit] = list = new();
					}
					list.Add(moved.Hours[row]);
				}
			}
		}
		var kept = new CWikiRebuiltKept();
		foreach ((int unit, var rows) in byUnit)
		{
			kept.Units.Add(unit);
			kept.Known.Add(unit);
			if (Detect(r, facts, unit, rows, changes.GetValueOrDefault(unit)) is { } at)
			{
				kept.Found[unit] = at;
			}
		}
		return kept;
	}

	/// <summary>
	/// The divisions the changes reach found again: those with a month or a brigade's move told since, or whose land battles
	/// were read again; a division with its first month since put after the others. False where a unit became a division
	/// since with months before, whose place among them the whole sifting would give otherwise.
	/// </summary>
	private static bool Grow(CWikiRecord r, CWikiStoryFacts facts, CWikiRebuiltKept kept, IReadOnlySet<int> redone)
	{
		CPlaythroughTable months = r.T("unit_month"), moved = r.T("brigade_moved"), created = r.T("unit_created");
		if (months.Count < kept.Months || moved.Count < kept.Moved || created.Count < kept.Created)
		{
			return false;
		}
		int cUnit = CWikiRecord.C(months, "unit"), createdUnit = CWikiRecord.C(created, "unit");
		for (int row = kept.Created; row < created.Count; row++)
		{
			int unit = created[row, createdUnit];
			if (!kept.Known.Contains(unit) && r.IsDivision(unit) && months.Where(cUnit, unit).FirstOrDefault(int.MaxValue) < kept.Months)
			{
				return false;
			}
		}
		var again = new HashSet<int>();
		for (int row = kept.Months; row < months.Count; row++)
		{
			int unit = months[row, cUnit];
			if (r.IsDivision(unit))
			{
				if (kept.Known.Add(unit))
				{
					kept.Units.Add(unit);
				}
				again.Add(unit);
			}
		}
		int cFrom = CWikiRecord.C(moved, "from"), cTo = CWikiRecord.C(moved, "to");
		for (int row = kept.Moved; row < moved.Count; row++)
		{
			foreach (int unit in new[] { moved[row, cFrom], moved[row, cTo] })
			{
				if (kept.Known.Contains(unit))
				{
					again.Add(unit);
				}
			}
		}
		again.UnionWith(redone.Where(kept.Known.Contains));
		foreach (int unit in again)
		{
			// The hours a brigade joined or left it, in the order the record told them.
			var changes = moved.Where(cFrom, unit).Concat(moved.Where(cTo, unit)).Order().Distinct().Select(row => (long)moved.Hours[row]).ToList();
			if (Detect(r, facts, unit, Months(r, unit), changes) is { } at)
			{
				kept.Found[unit] = at;
			}
			else
			{
				kept.Found.Remove(unit);
			}
		}
		return true;
	}

	/// <summary>A division's months, each its hour and strength, in order.</summary>
	private static List<(long Hour, long Strength)> Months(CWikiRecord r, int unit)
	{
		CPlaythroughTable months = r.T("unit_month");
		int cUnit = CWikiRecord.C(months, "unit"), cStrength = CWikiRecord.C(months, "strength");
		return months.Where(cUnit, unit).Select(row => ((long)months.Hours[row], (long)months[row, cStrength])).ToList();
	}

	/// <summary>The land battles a division began after it was brought back.</summary>
	private static List<(int Battle, int Camp)> Later(CWikiRecord r, CWikiStoryFacts facts, int unit, long back) =>
		facts.LandBattles(unit).Where(b => r.Eng(b.Battle).Start > back).ToList();

	/// <summary>
	/// Whether a division was rebuilt: its first collapse from a high point brought back with its brigades unchanged, never
	/// below a hundred men on the way, and a land battle fought after; its high point, low and recovery among its months.
	/// </summary>
	private static (int Peak, int Low, int Back)? Detect(CWikiRecord r, CWikiStoryFacts facts, int unit, List<(long Hour, long Strength)> rows, List<long>? changes)
	{
		bool Steady(long from, long to) => changes is null || !changes.Any(h => h > from && h <= to);
		int peak = -1;
		for (int i = 0; i < rows.Count; i++)
		{
			if (peak >= 0 && rows[peak].Strength > 0 && rows[i].Strength >= LeastStrength && rows[i].Strength * 10 <= rows[peak].Strength && Steady(rows[peak].Hour, rows[i].Hour))
			{
				long top = rows[peak].Strength;
				int back = Enumerable.Range(i + 1, rows.Count - i - 1).FirstOrDefault(j => rows[j].Strength * 4 >= top * 3, -1);
				// Never below a hundred men on the way: a division at nothing is a name kept, not a force rebuilt.
				if (back >= 0 && Steady(rows[peak].Hour, rows[back].Hour) && Enumerable.Range(i, back - i).All(j => rows[j].Strength >= LeastStrength))
				{
					int low = Enumerable.Range(i, back - i).MinBy(j => rows[j].Strength);
					if (Later(r, facts, unit, rows[back].Hour).Count > 0)
					{
						return (peak, low, back);
					}
				}
				// Not rebuilt from this low month: a later one, after this collapse or another, may still meet the rule.
			}
			if (peak < 0 || rows[i].Strength > rows[peak].Strength)
			{
				peak = i;
			}
		}
		return null;
	}

	private CWikiStory Tell(CWikiRecord r, int unit, (long Hour, long Strength) peak, (long Hour, long Strength) low, (long Hour, long Strength) back, List<(int Battle, int Camp)> later)
	{
		CWikiWords w = r.Words;
		var story = new CWikiStory(this, unit.ToString(), w.Text("WIKI_STORY_REBUILT_TITLE", "Rebuilding of the $UNIT$", ("UNIT", r.UnitName(unit))))
		{
			Hour = back.Hour,
		};
		string Men(long strength) => CWikiWords.Figure(CWikiRecord.Men(strength));
		int first = later[0].Battle;
		story.Hook.AddRange(w.Runs("WIKI_STORY_REBUILT_HOOK", "$UNIT$, down to $MEN$ men on $DATE$, $TOLD$", ("UNIT", CWikiStoryFacts.The(r, unit)),
			("MEN", Plain(Men(low.Strength))), ("DATE", Plain(w.Date(low.Hour))), ("TOLD", CWikiStoryFacts.Told(story, later.Count == 1
				? w.Text("WIKI_STORY_REBUILT_TOLD_1", "was rebuilt and fought again")
				: w.Text("WIKI_STORY_REBUILT_TOLD", "was rebuilt and fought $N$ more battles", ("N", w.Count(later.Count)))))));
		story.Telling.Add(Join(CWikiStoryFacts.TheCapital(r, unit),
			w.Runs("WIKI_STORY_REBUILT_1", " had $PEAK$ men on $PEAK_DATE$. By $LOW_DATE$ it was down to $LOW$ men, and with its brigades unchanged it was brought back to $BACK$ men by $BACK_DATE$.",
				("PEAK", Plain(Men(peak.Strength))), ("PEAK_DATE", Plain(w.Date(peak.Hour))), ("LOW_DATE", Plain(w.Date(low.Hour))), ("LOW", Plain(Men(low.Strength))),
				("BACK", Plain(Men(back.Strength))), ("BACK_DATE", Plain(w.Date(back.Hour))))));
		story.Telling.Add(later.Count == 1
			? w.Runs("WIKI_STORY_REBUILT_2_1", "It fought again in the $BATTLE$, which began on $DATE$.", ("BATTLE", Battle(r, first)), ("DATE", Plain(w.Date(r.Eng(first).Start))))
			: w.Runs("WIKI_STORY_REBUILT_2", "It went on to fight $N$ more battles, the first of them the $BATTLE$, which began on $DATE$.",
				("N", Plain(w.Count(later.Count))), ("BATTLE", Battle(r, first)), ("DATE", Plain(w.Date(r.Eng(first).Start)))));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()));
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT", "Unit"), Value = Unit(r, unit) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_LOWEST", "Lowest"), Value = Plain(w.Text("WIKI_STORY_MEN_ON", "$MEN$ men, $DATE$", ("MEN", Men(low.Strength)), ("DATE", w.ShortDate(low.Hour)))) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_RECOVERED", "Recovered"), Value = Plain(w.Text("WIKI_STORY_MEN_ON", "$MEN$ men, $DATE$", ("MEN", Men(back.Strength)), ("DATE", w.ShortDate(back.Hour)))) });
		return story;
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Unit };
}
