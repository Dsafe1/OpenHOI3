using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A ship hit again and again and never sunk: hit in twenty battles or more (<c>ship_hit</c>, a battle once however often
/// in it), and on no row of <c>ship_sunk</c>. Open while it serves.
/// </summary>
public sealed class CWikiAfloatPattern : CWikiStoryPattern
{
	/// <summary>The fewest battles it was hit in.</summary>
	public const int LeastBattles = 20;

	public override string Key => "afloat";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_AFLOAT", "Ships hit and never sunk");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_AFLOAT_DEF",
		"A ship the record saw hit by enemy fire in twenty battles or more - a battle counted once however often it was hit in it - and never sunk. A game recorded before the Wiki kept the ships hit has none.");

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable hit = r.T("ship_hit"), sunk = r.T("ship_sunk");
		if (hit is null || hit.Count == 0)
		{
			return new();
		}
		var gone = new HashSet<int>();
		for (int row = 0; row < sunk.Count; row++)
		{
			gone.Add(sunk[row, CWikiRecord.C(sunk, "brigade")]);
		}
		int cBattle = CWikiRecord.C(hit, "battle"), cShip = CWikiRecord.C(hit, "ship");
		var battles = new Dictionary<int, List<(int Battle, long Hour)>>();
		for (int row = 0; row < hit.Count; row++)
		{
			int ship = hit[row, cShip], engagement = hit[row, cBattle];
			if (gone.Contains(ship) || !r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			if (!battles.TryGetValue(ship, out var list))
			{
				battles[ship] = list = new();
			}
			if (!list.Any(b => b.Battle == battle))
			{
				list.Add((battle, hit.Hours[row]));
			}
		}
		var found = new List<CWikiStory>();
		foreach ((int ship, var list) in battles.Where(p => p.Value.Count >= LeastBattles).OrderByDescending(p => p.Value.Count))
		{
			int fleet = r.UnitOfBrigadeAt(ship, r.Now);
			// As of a past day, from the record: its fleet in service then and holding it.
			bool serving = fleet != 0 && (r.Past ? r.Alive(fleet) && r.Holding(fleet).Contains(ship) : r.LiveUnit(fleet)?.SubUnits.Any(s => s.Id == ship) == true);
			string type = TypeOf(r, ship);
			string named = r.ShipName(ship);
			int firstBattle = list.MinBy(b => r.Eng(b.Battle).Start).Battle, lastBattle = list.MaxBy(b => b.Hour).Battle;
			var story = new CWikiStory(this, ship.ToString(), w.Text("WIKI_STORY_AFLOAT_TITLE", "$SHIP$ under fire", ("SHIP", CWikiGiantKillerPattern.TheShip(w, named, capital: true))))
			{
				Hour = list.Max(b => b.Hour),
				Open = serving,
				Weight = list.Count,
				Developing = serving ? w.Runs("WIKI_STORY_AFLOAT_DEVELOPING", "$SHIP$: hit in $N$ and still afloat", ("SHIP", Ship(r, ship)),
					("N", Plain(w.Counted(list.Count, "WIKI_N_BATTLES", "battle", "battles")))) : null,
			};
			// The ship the subject, its type after it as the game words it: a plural type ("Destroyers") no longer takes "has".
			story.Hook.AddRange(w.Runs("WIKI_STORY_AFLOAT_HOOK", "$SHIP$ $TOLD$", ("SHIP", CWikiGiantKillerPattern.Typed(r, ship, type, capital: false)),
				("TOLD", CWikiStoryFacts.Told(story, w.Text(serving ? "WIKI_STORY_AFLOAT_TOLD" : "WIKI_STORY_AFLOAT_TOLD_PAST",
					serving ? "has been hit in $N$ and never sunk" : "was hit in $N$ and never sunk", ("N", w.Counted(list.Count, "WIKI_N_BATTLES", "battle", "battles")))))));
			story.Telling.Add(w.Runs(serving ? "WIKI_STORY_AFLOAT_1" : "WIKI_STORY_AFLOAT_1_PAST",
				serving ? "$SHIP$ has been hit in $N$, from the $FIRST$ to the $LAST$, and has never been sunk. It still serves with the $FLEET$."
					: "$SHIP$ was hit in $N$, from the $FIRST$ to the $LAST$, and was never sunk.",
				("SHIP", CWikiGiantKillerPattern.Typed(r, ship, type, capital: true)),("N", Plain(w.Counted(list.Count, "WIKI_N_BATTLES", "battle", "battles"))),
				("FIRST", Battle(r, firstBattle)), ("LAST", Battle(r, lastBattle)), ("FLEET", fleet != 0 ? Unit(r, fleet) : Plain(""))));
			int more = battles.Count(p => p.Value.Count > list.Count);
			if (more == 0 && battles.Count(p => p.Value.Count == list.Count) == 1)
			{
				story.Telling.Add(w.Runs("WIKI_STORY_AFLOAT_MOST", "No other ship has been hit in as many battles without being sunk."));
			}
			story.Subjects.Add(new CWikiAddress(EWikiKind.Ship, ship.ToString()));
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TYPE", "Type"), Value = Plain(type.Length > 0 && w.Has(type) ? w.Game(type) : type) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_HIT_IN", "Hit in"), Value = Plain(w.Counted(list.Count, "WIKI_N_BATTLES", "battle", "battles")) });
			found.Add(story);
		}
		return found.OrderBy(s => s.Hour).ToList();
	}

	private static string TypeOf(CWikiRecord r, int ship) => r.Brigade(ship).Type;

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Ship };
}
