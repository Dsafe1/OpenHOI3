using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A division back where it was driven out: on the losing side of a land battle whose province passed to the attackers,
/// and thirty days or more later among those who took it back (<see cref="CWikiRecord.ProvincesTaken"/>).
/// </summary>
public sealed class CWikiReturnPattern : CWikiStoryPattern
{
	/// <summary>The fewest days between the loss and the return: a province lost and retaken within the month is the ebb and flow of a front.</summary>
	public const long LeastDays = 30;

	public override string Key => "return";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_RETURN", "Returns");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_RETURN_DEF",
		"A division that fought on the losing side of a land battle whose province passed to the attackers during it or within two days, and that thirty days or more later moved into that province in the hour it passed to the division's country - as a division's page counts the provinces it took. The days are counted between the two changes of hands, and a division's first return to a place is told.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts) => Find(r, facts, new CWikiStoryGrowth());

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts, CWikiStoryGrowth growth)
	{
		var kept = growth.Was as CWikiReturnKept;
		HashSet<int>? again = kept is null || growth.Taken is not { } taken ? null : facts.Again(growth, kept.Created, kept.Removed, taken);
		if (kept is null || again is null)
		{
			kept = new CWikiReturnKept();
			foreach (int unit in facts.LandUnits().Where(r.IsDivision))
			{
				if (Detect(r, facts, unit) is { Count: > 0 } returns)
				{
					kept.Found[unit] = returns;
				}
			}
		}
		else
		{
			growth.Grew = true;
			foreach (int unit in again)
			{
				if (r.IsDivision(unit) && Detect(r, facts, unit) is { Count: > 0 } returns)
				{
					kept.Found[unit] = returns;
				}
				else
				{
					kept.Found.Remove(unit);
				}
			}
		}
		(kept.Created, kept.Removed) = (r.T("unit_created").Count, r.T("unit_removed").Count);
		growth.Now = r.Past ? null : kept;
		var found = new List<(CWikiStory Story, long Days)>();
		foreach (int unit in facts.LandUnits())
		{
			if (kept.Found.TryGetValue(unit, out var returns))
			{
				foreach (var t in returns)
				{
					found.Add((Tell(r, unit, t.Battle, t.LostAt, t.LostTo, t.BackAt, t.BackFrom, t.Owner, t.Days), t.Days));
				}
			}
		}
		// The three longest waits are ranked among them all, where three or more are told and none shares its wait.
		if (found.Count >= 3)
		{
			var ranked = found.OrderByDescending(f => f.Days).ToList();
			for (int i = 0; i < 3; i++)
			{
				bool shared = ranked.Count(f => f.Days == ranked[i].Days) > 1;
				if (i == 0)
				{
					ranked[i].Story.Telling.Add(r.Words.Runs("WIKI_STORY_RETURN_LONGEST", "Of the $N$ returns in the record, none came after a longer wait.",
						("N", Plain(CWikiWords.Figure(found.Count)))));
				}
				else if (!shared)
				{
					ranked[i].Story.Telling.Add(r.Words.Runs("WIKI_STORY_RETURN_RANK", "It came after the $ORDINAL$-longest wait of the $N$ returns in the record.",
						("ORDINAL", Plain(CWikiStoryFacts.Place(r.Words, i + 1))), ("N", Plain(CWikiWords.Figure(found.Count)))));
				}
			}
		}
		return found.Select(f => f.Story).OrderBy(s => s.Hour).ToList();
	}

	/// <summary>A division's returns, in the order of its land battles: each the first to a place it had lost.</summary>
	private static List<(int Battle, long LostAt, string LostTo, long BackAt, string BackFrom, string Owner, long Days)> Detect(CWikiRecord r, CWikiStoryFacts facts, int unit)
	{
		var found = new List<(int Battle, long LostAt, string LostTo, long BackAt, string BackFrom, string Owner, long Days)>();
		var taken = r.ProvincesTaken(unit);
		if (taken.Count == 0)
		{
			return found;
		}
		var told = new HashSet<int>();
		foreach ((int battle, int camp) in facts.LandBattles(unit))
		{
			var first = r.Eng(battle);
			if (camp != 2 || told.Contains(first.Province) || !r.BattleOver(battle) || facts.Victor(battle) != 1)
			{
				continue;
			}
			// The hour the province passed to the attackers, as the victor is judged.
			var attackers = new HashSet<string>(r.CampCountries(battle, 1));
			long end = r.BattleEnd(battle);
			var control = r.ControlOf(first.Province);
			int lost = control.FindIndex(c => c.Hour >= first.Start && c.Hour <= end + 48 && attackers.Contains(c.To));
			if (lost < 0)
			{
				continue;
			}
			int back = taken.FindIndex(t => t.Province == first.Province && t.Hour > control[lost].Hour);
			if (back < 0)
			{
				continue;
			}
			long days = CWikiRecord.DaysBetween(control[lost].Hour, taken[back].Hour);
			if (days < LeastDays)
			{
				continue;
			}
			told.Add(first.Province);
			string owner = control.Where(c => c.Hour == taken[back].Hour).Select(c => c.To).LastOrDefault() ?? "";
			found.Add((battle, control[lost].Hour, control[lost].To, taken[back].Hour, taken[back].From, owner, days));
		}
		return found;
	}

	private CWikiStory Tell(CWikiRecord r, int unit, int battle, long lostAt, string lostTo, long backAt, string backFrom, string owner, long days)
	{
		CWikiWords w = r.Words;
		int province = r.Eng(battle).Province;
		var story = new CWikiStory(this, $"{unit}-{province}-{backAt / OpenHOI3.Sim.CGameState.HoursPerDay}",
			w.Text("WIKI_STORY_RETURN_TITLE", "Return of the $UNIT$ to $PLACE$", ("UNIT", r.UnitName(unit)), ("PLACE", r.Province(province))))
		{
			Hour = backAt,
			Province = province,
		};
		string wait = w.Counted(days, "WIKI_N_DAYS", "day", "days");
		story.Hook.AddRange(w.Runs("WIKI_STORY_RETURN_HOOK", "$UNIT$, driven out of $PLACE$ on $DATE$, $TOLD$",
			("UNIT", CWikiStoryFacts.The(r, unit)), ("PLACE", Province(r, province)), ("DATE", Plain(w.Date(lostAt))),
			("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_RETURN_TOLD", "took it back $DAYS$ later", ("DAYS", wait))))));
		story.Telling.Add(Join(CWikiStoryFacts.TheCapital(r, unit), w.Runs("WIKI_STORY_RETURN_1", " fought on the losing side of the $BATTLE$, and on $DATE$ $PLACE$ passed to $COUNTRY$.",
			("BATTLE", Battle(r, battle)), ("DATE", Plain(w.Date(lostAt))), ("PLACE", Province(r, province)), ("COUNTRY", Prose(r, lostTo)))));
		story.Telling.Add(w.Runs("WIKI_STORY_RETURN_2", "On $DATE$, $DAYS$ later, the division moved back into $PLACE$ as $OWNER$ took it from $FROM$.",
			("DATE", Plain(w.Date(backAt))), ("DAYS", Plain(wait)), ("PLACE", Province(r, province)), ("OWNER", Prose(r, owner)), ("FROM", Prose(r, backFrom))));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()));
		story.Subjects.Add(new CWikiAddress(EWikiKind.Province, province.ToString()));
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT", "Unit"), Value = Unit(r, unit) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_PLACE", "Place"), Value = Province(r, province) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_DRIVEN_OUT", "Driven out"), Value = Plain(w.ShortDate(lostAt)) });
		story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_RETURNED", "Returned"), Value = Plain(w.ShortDate(backAt)) });
		return story;
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Unit, EWikiKind.Province };
}
