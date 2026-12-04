using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Stories;

/// <summary>
/// A capital ship sunk by a smaller one: the ship <c>ship_sunk</c> names as sinking it is of a naval type its unit file
/// does not mark <c>capital = yes</c>, the one sunk of a type it does - the game's own class, a mod's with its files.
/// </summary>
public sealed class CWikiGiantKillerPattern : CWikiStoryPattern
{
	public override string Key => "giant-killers";

	public override string Name(CWikiWords w) => w.Text("WIKI_STORIES_GIANT", "Capital ships sunk by smaller ships");

	public override string Definition(CWikiWords w) => w.Text("WIKI_STORIES_GIANT_DEF",
		"A ship of a type its unit file marks a capital ship, sunk by a ship of a naval type it does not - a destroyer, a submarine or a light cruiser in the base game. The ship that sank it is the one the record names.");

	/// <summary>Whether a type is a ship's, and whether its file marks it a capital ship; null for a type that is no ship's or that the game does not know.</summary>
	public static bool? Capital(CWikiRecord r, string type) =>
		r.State.SubUnitTypes.TryGetValue(type, out CSubUnitType? t) && t.Branch == EUnitBranch.Naval ? t.Flag("capital") : null;

	public override List<CWikiStory> Find(CWikiRecord r, CWikiStoryFacts facts)
	{
		CWikiWords w = r.Words;
		CPlaythroughTable sunk = r.T("ship_sunk");
		int cShip = CWikiRecord.C(sunk, "brigade"), cType = CWikiRecord.C(sunk, "type"), cBy = CWikiRecord.C(sunk, "by"), cBattle = CWikiRecord.C(sunk, "battle");
		var matches = new List<(int Row, string Type, string ByType)>();
		for (int row = 0; row < sunk.Count; row++)
		{
			int by = sunk[row, cBy];
			string type = r.Text(sunk[row, cType]);
			if (by == 0 || Capital(r, type) != true)
			{
				continue;
			}
			string byType = r.Brigade(by).Type;
			if (Capital(r, byType) == false)
			{
				matches.Add((row, type, byType));
			}
		}
		var found = new List<CWikiStory>();
		foreach ((int row, string type, string byType) in matches)
		{
			int ship = sunk[row, cShip], by = sunk[row, cBy], engagement = sunk[row, cBattle];
			long hour = sunk.Hours[row];
			int battle = engagement != 0 && r.IsEngagement(engagement) ? r.BattleOf(engagement) : 0;
			string kind = TypeWord(w, type), byKind = TypeWord(w, byType);
			var story = new CWikiStory(this, ship.ToString(), w.Text("WIKI_STORY_GIANT_TITLE", "Sinking of $SHIP$", ("SHIP", TheShip(w, r.ShipName(ship), capital: false))))
			{
				Hour = hour,
				Province = battle != 0 ? r.Eng(battle).Province : 0,
			};
			var where = battle != 0 ? w.Runs("WIKI_STORY_GIANT_IN", " in the $BATTLE$", ("BATTLE", Battle(r, battle))) : new List<CWikiRun>();
			// Each ship's type after its name, as the game words it: a class's name or a plural is never bent into a common noun.
			story.Hook.AddRange(Join(w.Runs("WIKI_STORY_GIANT_HOOK", "$BY$ $TOLD$ $SHIP$", ("BY", Typed(r, by, byType, capital: false)),
				("TOLD", CWikiStoryFacts.Told(story, w.Text("WIKI_STORY_GIANT_TOLD", "sank"))), ("SHIP", Typed(r, ship, type, capital: false))), where));
			int byFleet = r.UnitOfBrigadeAt(by, hour), fleet = r.UnitOfBrigadeAt(ship, hour);
			string owner = r.Text(sunk[row, CWikiRecord.C(sunk, "owner")]);
			story.Telling.Add(Join(w.Runs("WIKI_STORY_GIANT_1", "On $DATE$ $SHIP$ of $COUNTRY$ was sunk by $BY$",
					("DATE", Plain(w.Date(hour))), ("SHIP", Typed(r, ship, type, capital: false)), ("COUNTRY", Prose(r, owner)), ("BY", Typed(r, by, byType, capital: false))),
				byFleet != 0 ? w.Runs("WIKI_STORY_GIANT_FLEET", " of the $FLEET$", ("FLEET", Unit(r, byFleet))) : new(), where, Plain(".")));
			// The pair of types counted, each type by its label as the game gives it - a label may be plural ("Destroyers").
			int times = matches.Count(m => m.Type == type && m.ByType == byType);
			string label = byType.Length > 0 && w.Has(byType) ? w.Game(byType) : byType;
			story.Telling.Add(times == 1
				? w.Runs("WIKI_STORY_GIANT_ONLY", "It is the only ship of its type the record has seen sunk by a ship of the type $LABEL$.", ("LABEL", Plain(label)))
				: w.Runs("WIKI_STORY_GIANT_TIMES", "It is one of $N$ ships of its type the record has seen sunk by a ship of the type $LABEL$.", ("N", Plain(w.Count(times))),
					("LABEL", Plain(label))));
			story.Subjects.Add(new CWikiAddress(EWikiKind.Ship, ship.ToString()));
			story.Subjects.Add(new CWikiAddress(EWikiKind.Ship, by.ToString()));
			if (battle != 0)
			{
				story.Subjects.Add(new CWikiAddress(EWikiKind.Battle, battle.ToString()));
			}
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_DATE", "Date"), Value = Plain(w.Date(hour)) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_SUNK", "Sunk"), Value = Join(Ship(r, ship), Plain(" (" + kind + ")")) });
			story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_SUNK_BY", "Sunk by"), Value = Join(Ship(r, by), Plain(" (" + byKind + ")")) });
			if (fleet != 0)
			{
				story.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_STORY_INFO_FLEET", "Its fleet"), Value = Unit(r, fleet) });
			}
			found.Add(story);
		}
		return found;
	}

	/// <summary>
	/// A ship's type as the game words it, never put in lower case - a mod's type may be a class's name ("Le Provence") or a
	/// plural ("Destroyers"); a key the localisation lacks, as it is; "ship" where it has none.
	/// </summary>
	public static string TypeWord(CWikiWords w, string type) => type.Length == 0 ? w.Text("WIKI_SHIP_LOWER", "ship") : w.Has(type) ? w.Game(type) : type;

	/// <summary>A ship's name with "the" before it, but not one that carries its navy's prefix ("HMS Hood", "USS Arizona").</summary>
	public static string TheShip(CWikiWords w, string name, bool capital)
	{
		int space = name.IndexOf(' ');
		bool prefixed = space is >= 2 and <= 5 && name[..space].All(char.IsUpper);
		if (prefixed)
		{
			return name;
		}
		string the = w.Text("WIKI_STORY_THE", "the ");
		return (capital ? CWikiWords.Capital(the) : the) + name;
	}

	public override IReadOnlyCollection<EWikiKind>? SubjectKinds { get; } = new[] { EWikiKind.Ship, EWikiKind.Battle };

	/// <summary>
	/// A ship in running text with its type after it: "the Provence (BB) (Le Provence)", "HMS Hood (Battlecruiser)" - "the"
	/// as <see cref="TheShip"/> puts it, the type as the game words it (<see cref="TypeWord"/>), none where it has none.
	/// The ship is the sentence's subject, so its verb agrees with it whatever number the type's word is in.
	/// </summary>
	public static List<CWikiRun> Typed(CWikiRecord r, int ship, string type, bool capital)
	{
		CWikiWords w = r.Words;
		string name = r.ShipName(ship), the = TheShip(w, name, capital);
		var runs = new List<CWikiRun>();
		if (the.Length > name.Length)
		{
			runs.Add(CWikiRun.Plain(the[..^name.Length]));
		}
		runs.AddRange(Ship(r, ship));
		if (type.Length > 0)
		{
			runs.Add(CWikiRun.Plain(" (" + TypeWord(w, type) + ")"));
		}
		return runs;
	}
}
