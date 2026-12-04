using System.Collections.Generic;
using System.Linq;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A division in every campaign of a war: of a war with three campaigns or more (<see cref="CWikiRecord.Campaigns"/>),
/// one that fought in a battle of each. Open while the war goes on.
/// </summary>
public sealed class CWikiCampaignsPattern : CWikiStoryPattern
{
	/// <summary>The fewest campaigns of the war.</summary>
	public const int LeastCampaigns = 3;

	public override string Key => "campaigns";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_CAMPAIGNS", "Divisions in every campaign of a war");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_CAMPAIGNS_DEF",
		"A division that fought in at least one battle of every campaign of a war with three campaigns or more, the campaigns as the war's page lists them. While the war goes on, it is told as it stands today.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		var found = new List<CWikiStory>();
		var ended = r.T("war_ended");
		for (int war = 1; war <= r.State.Wars.Count; war++)
		{
			var campaigns = r.Campaigns(war, out _);
			if (campaigns.Count < LeastCampaigns)
			{
				continue;
			}
			bool open = ended.Where(CWikiRecord.C(ended, "war"), war).Count == 0;
			var campaignOf = new Dictionary<int, int>();
			for (int i = 0; i < campaigns.Count; i++)
			{
				foreach (int b in campaigns[i].Battles)
				{
					campaignOf[b] = i;
				}
			}
			var every = new List<(int Unit, int[] Battles)>();
			// Only a division of the first campaign can have fought in every one.
			foreach (int unit in campaigns[0].Battles.SelectMany(facts.UnitsIn).Distinct().Where(r.IsDivision).OrderBy(u => u))
			{
				var counts = new int[campaigns.Count];
				foreach ((int battle, _) in facts.LandBattles(unit))
				{
					if (campaignOf.TryGetValue(battle, out int c))
					{
						counts[c]++;
					}
				}
				if (counts.All(n => n > 0))
				{
					every.Add((unit, counts));
				}
			}
			foreach ((int unit, int[] counts) in every)
			{
				var story = new CWikiStory(this, $"{unit}-{war}", w.Text("WIKI_STORY_CAMPAIGNS_TITLE", "The $UNIT$ in the $WAR$", ("UNIT", r.UnitName(unit)), ("WAR", r.WarName(war))))
				{
					Hour = campaigns[^1].Engagements[0].Start,
					Open = open,
				};
				string n = w.Count(campaigns.Count);
				story.Hook.AddRange(w.Runs("WIKI_STORY_CAMPAIGNS_HOOK", "$UNIT$ $TOLD$ of the $WAR$", ("UNIT", CWikiStoryFacts.The(r, unit)), ("WAR", War(r, war)),
					("TOLD", CWikiStoryFacts.Told(story, open ? w.Text("WIKI_STORY_CAMPAIGNS_TOLD_OPEN", "has fought in all $N$ campaigns", ("N", n))
						: w.Text("WIKI_STORY_CAMPAIGNS_TOLD", "fought in all $N$ campaigns", ("N", n))))));
				var parts = campaigns.Select((c, i) => Join(new List<CWikiRun> { new(c.Display, new CWikiAddress(EWikiKind.Campaign, c.Id.ToString())) },
					Plain(" (" + w.Counted(counts[i], "WIKI_N_BATTLES", "battle", "battles") + ")")));
				story.Telling.Add(Join(w.Runs(open ? "WIKI_STORY_CAMPAIGNS_1_OPEN" : "WIKI_STORY_CAMPAIGNS_1",
						open ? "The $WAR$ has had $N$ campaigns so far, and " : "The $WAR$ had $N$ campaigns, and ", ("WAR", War(r, war)), ("N", Plain(n))),
					Plain(w.Text("WIKI_STORY_THE", "the ")), Unit(r, unit),
					w.Runs(open ? "WIKI_STORY_CAMPAIGNS_2_OPEN" : "WIKI_STORY_CAMPAIGNS_2", open ? " has fought in every one: $LIST$." : " fought in every one: $LIST$.",
						("LIST", List(w, parts)))));
				story.Telling.Add(every.Count == 1
					? w.Runs("WIKI_STORY_CAMPAIGNS_ONLY", "No other division has done so.")
					: w.Runs("WIKI_STORY_CAMPAIGNS_ONE_OF", "It is one of $N$ divisions to have done so.", ("N", Plain(w.Count(every.Count)))));
				story.Subjects.Add(new CWikiAddress(EWikiKind.Unit, unit.ToString()));
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_UNIT", "Unit"), Value = Unit(r, unit) });
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WAR", "War"), Value = War(r, war) });
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_CAMPAIGNS", "Campaigns"), Value = Plain(CWikiWords.Figure(campaigns.Count)) });
				found.Add(story);
			}
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Unit };
}
