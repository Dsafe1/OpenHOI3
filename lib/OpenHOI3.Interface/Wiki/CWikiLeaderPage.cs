using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A commander's page (<c>docs/mechanics/wiki.md</c>, section 4): who and whose, the career - the commands held as a
/// table, promotions, skill and traits told - and the battles fought as a table: those he led a side in, and those a unit
/// under him fought in. A leader's sex is not known to the record, so the page names the leader where English would say
/// "he" or "she".
/// </summary>
public static class CWikiLeaderPage
{
	public static CWikiPage? Build(CWikiRecord r, int id)
	{
		if (!r.State.Leaders.TryGetValue(id, out CLeader? leader))
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable rank = r.T("leader_rank"), skill = r.T("leader_skill"), traits = r.T("leader_trait"), given = r.T("unit_leader");
		CPlaythroughTable removed = r.T("unit_removed");
		string name = r.Leader(id), Name = CWikiWords.Capital(name);
		// One who left service - killed, or gone - is told in the past.
		CPlaythroughTable leftTable = r.T("leader_left");
		int left = leftTable.Where(CWikiRecord.C(leftTable, "leader"), id).LastOrDefault(-1);
		long leftAt = left >= 0 ? leftTable.Hours[left] : -1;
		(long entered, int enteredRank, bool active, CDate? enters) = Service(r, leader, left >= 0);
		string service = leader.Type switch { ELeaderType.Land => w.Text("WIKI_SERVICE_ARMY", "army"), ELeaderType.Sea => w.Text("WIKI_SERVICE_NAVY", "navy"), _ => w.Text("WIKI_SERVICE_AIR", "air force") };
		string tag = CWikiAsOf.LeaderCountry(r, leader);

		// The battles fought: by battle, the camp he fought for, the engagements he was in and his units that fought.
		var byBattle = r.LeaderBattles(id);
		int won = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) == p.Value.Camp);
		int lost = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) != p.Value.Camp);
		int undecided = byBattle.Count - won - lost;

		// His commands: each from the hour he was given it until the unit's next leader, his own next command, the unit's
		// end or his leaving service; -1 while he holds it.
		var mine = given.Where(CWikiRecord.C(given, "to"), id);
		var commands = new List<(int Unit, long From, long To)>();
		foreach (int row in mine)
		{
			int unit = given[row, CWikiRecord.C(given, "unit")];
			var ends = new List<long>();
			int next = given.Where(CWikiRecord.C(given, "unit"), unit).FirstOrDefault(x => x > row, -1);
			if (next >= 0)
			{
				ends.Add(given.Hours[next]);
			}
			int another = mine.FirstOrDefault(x => x > row, -1);
			if (another >= 0)
			{
				ends.Add(given.Hours[another]);
			}
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(x => removed.Hours[x] >= given.Hours[row], -1);
			if (gone >= 0)
			{
				ends.Add(removed.Hours[gone]);
			}
			if (leftAt >= 0)
			{
				ends.Add(leftAt);
			}
			commands.Add((unit, given.Hours[row], ends.Count > 0 ? ends.Min() : -1));
		}
		commands.RemoveAll(command => CWikiUnitPage.Passing(r, command.From, command.To));

		var page = new CWikiPage(new CWikiAddress(EWikiKind.Leader, id.ToString()), name)
		{
			Kind = w.Text("WIKI_KIND_PERSON", "Military person · $SERVICE$", ("SERVICE", service)),
			From = Plain(w.Text("WIKI_FROM", "From the Wiki, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.Today)))),
			InfoboxTitle = name,
			// The portrait the unit panel shows, a file named for the leader's picture; the window draws nothing where none is.
			Picture = leader.Picture.Length > 0 ? Screens.CUnitPanelText.Portrait(leader) : null,
		};
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_ALLEGIANCE", "Allegiance"), Value = Country(r, tag) });
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SERVICE", "Service"), Value = Plain(char.ToUpperInvariant(service[0]) + service[1..]) });
		// As of a past day, his rank, skill, command and traits are the record's then: the last change by then, else what the
		// first change after it changed from.
		int rankThen = r.Past ? CWikiAsOf.Held(r, "leader_rank", "leader", id, "to", "from") ?? leader.Rank : leader.Rank;
		int skillThen = r.Past ? CWikiAsOf.Held(r, "leader_skill", "leader", id, "to", "from") ?? leader.Skill : leader.Skill;
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RANK", "Rank"), Value = Plain(r.Past ? Tooltips.CLeaderTooltip.RankName(w.Game, leader, rankThen)
			: Tooltips.CLeaderTooltip.RankName(w.Game, leader)) });
		page.Infobox.Add(ServiceRow(r, entered, leftAt, active, enters));
		var skillRows = skill.Where(CWikiRecord.C(skill, "leader"), id);
		int firstSkill = skillRows.Count > 0 ? skill[skillRows[0], CWikiRecord.C(skill, "from")] : skillThen;
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SKILL", "Skill"), Value = Plain(firstSkill != skillThen
			? w.Text("WIKI_SKILL_FROM", "$N$ (from $FROM$)", ("N", skillThen.ToString()), ("FROM", firstSkill.ToString())) : skillThen.ToString()) });
		int? commanding = r.Past ? commands.Where(c => c.To < 0).Select(c => (int?)c.Unit).LastOrDefault() : leader.Unit?.Id;
		if (commanding is { } now && left < 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_COMMAND", "Command"), Value = Unit(r, now) });
		}
		if (byBattle.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_RECORD", "Record"), Value = Plain(w.Text("WIKI_LEADER_RECORD", "$N$: $W$ won, $L$ lost",
				("N", w.Counted(byBattle.Count, "WIKI_N_BATTLES", "battle", "battles")), ("W", CWikiWords.Figure(won)), ("L", CWikiWords.Figure(lost)))
				+ (undecided > 0 ? w.Text("WIKI_LEADER_RECORD_UNDECIDED", ", $N$ undecided", ("N", CWikiWords.Figure(undecided))) : "")) });
		}
		// The wars he fought in, each with the campaigns of his battles beneath it.
		var wars = byBattle.Keys.Select(b => r.Eng(b).War).Where(x => x != 0).Distinct().OrderBy(x => x).ToList();
		if (wars.Count > 0)
		{
			var runs = new List<CWikiRun>();
			foreach (int war in wars)
			{
				if (runs.Count > 0)
				{
					runs.Add(CWikiRun.Plain("\n"));
				}
				runs.AddRange(War(r, war));
				foreach (var campaign in byBattle.Keys.Where(b => r.Eng(b).War == war).OrderBy(b => r.Eng(b).Start).Select(r.CampaignOf).Where(c => c is not null).Distinct())
				{
					runs.Add(CWikiRun.Plain("\n  • "));
					runs.AddRange(CWikiBattlesPage.CampaignLink(r, campaign!));
				}
			}
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_WARS", "Battles/wars"), Value = runs });
		}
		var traitsThen = r.Past ? TraitsThen(r, leader) : leader.Traits;
		if (traitsThen.Count > 0)
		{
			page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_TRAITS", "Traits"), Value = Traits(r, traitsThen, "\n") });
		}

		page.Lead.AddRange(left >= 0
			? w.Runs("WIKI_LEADER_WAS", "$NAME$ was a commander of the $ADJ$ $SERVICE$, until $DATE$. ",
				("NAME", Bold(Name)), ("ADJ", Plain(r.Adjective(tag))), ("SERVICE", Plain(service)), ("DATE", Plain(w.Date(leftAt))))
			: IsLead(r, Name, tag, service, entered, active, enters));
		page.Lead.AddRange(Plain(Record(r, name, byBattle.Keys.ToList(), won, lost)));
		// Where he fought, on a map in the infobox (wiki.md, section 5a).
		Maps.CWikiLeaderMap.AddTo(r, page, id, commands, leftAt);

		// The career: the commands held, a table where there were more than one; then promotions, skill, traits and leaving.
		var career = new CWikiSection(w.Text("WIKI_SECTION_CAREER", "Career"));
		var told = new List<CWikiRun>();
		// Who each sentence is about. With no pronoun - the record does not know a leader's sex - the name and "the
		// commander" take turns, and the first command joins the sentence he entered service in, so that no name starts
		// every sentence.
		int mentions = 0;
		string Who(bool start, bool named = false)
		{
			// A sentence that must name him - "At the start the commander commanded" would not do - names him, and the next takes the other turn.
			mentions = named ? 0 : mentions;
			return CareerSubject(w, name, mentions++, start);
		}
		bool joined = entered >= 0 && commands.Count == 1 && !r.AtStart(commands[0].From);
		if (entered >= 0 && !joined)
		{
			told.AddRange(Plain(w.Text("WIKI_ENTERED_SERVICE", "$NAME$ entered service on $DATE$, as $RANK$. ", ("NAME", Who(true)), ("DATE", w.Date(entered)),
				("RANK", RankName(enteredRank)))));
		}
		if (commands.Count == 1)
		{
			(int unit, long from, long to) = commands[0];
			string until = to >= 0 ? w.Text("WIKI_UNTIL_DATE", ", until $DATE$", ("DATE", w.Date(to))) : "";
			told.AddRange(joined
				? w.Runs("WIKI_ENTERED_AND_TOOK_COMMAND", "$NAME$ entered service on $ENTERED$, as $RANK$, and on $DATE$ took command of the $UNIT$$UNTIL$. ",
					("NAME", Plain(Who(true))), ("ENTERED", Plain(w.Date(entered))), ("RANK", Plain(RankName(enteredRank))), ("DATE", Plain(w.Date(from))),
					("UNIT", Unit(r, unit)), ("UNTIL", Plain(until)))
				: r.AtStart(from)
				? w.Runs("WIKI_COMMANDED_AT_START", "At the start $NAME$ commanded the $UNIT$$UNTIL$. ", ("NAME", Plain(Who(false, named: true))), ("UNIT", Unit(r, unit)), ("UNTIL", Plain(until)))
				: w.Runs("WIKI_TOOK_COMMAND", "On $DATE$ $NAME$ took command of the $UNIT$$UNTIL$. ", ("DATE", Plain(w.Date(from))), ("NAME", Plain(Who(false, named: true))),
					("UNIT", Unit(r, unit)), ("UNTIL", Plain(until))));
		}
		else if (commands.Count > 1)
		{
			var table = new CWikiTable { Cap = 15 };
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_UNIT", "Unit"), false), (w.Text("WIKI_COL_TYPE", "Type"), false), (w.Text("WIKI_COL_FROM", "From"), false),
				(w.Text("WIKI_COL_TO", "To"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true) });
			foreach ((int unit, long from, long to) in commands)
			{
				int battles = byBattle.Values.Count(v => v.Units.Contains(unit));
				table.Rows.Add((new List<List<CWikiRun>> { Unit(r, unit), Plain(CWikiWords.Capital(CWikiUnitPage.KindName(w, r.UnitKind(unit)))),
					Plain(CWikiUnitPage.Begun(r, from)), Plain(to >= 0 ? w.ShortDate(to) : w.Text("WIKI_PRESENT", "present")),
					Plain(battles > 0 ? CWikiWords.Figure(battles) : "–") }, false));
			}
			career.Blocks.Add(new CWikiBlock { Table = table });
		}
		string RankName(int number) => number <= 0 ? w.Game("INACTIVE")
			: w.Game((leader.Type switch { ELeaderType.Sea => "SEA_RANK", ELeaderType.Air => "AIR_RANK", _ => "LAND_RANK" }) + number);
		var ranks = rank.Where(CWikiRecord.C(rank, "leader"), id).Where(row => rank[row, CWikiRecord.C(rank, "from")] != 0).ToList();
		foreach (bool up in new[] { true, false })
		{
			var steps = ranks.Where(row => rank[row, CWikiRecord.C(rank, "to")] > rank[row, CWikiRecord.C(rank, "from")] == up)
				.Select(row => Plain(w.Text("WIKI_RANK_STEP", "to $RANK$ on $DATE$", ("RANK", RankName(rank[row, CWikiRecord.C(rank, "to")])), ("DATE", w.Date(rank.Hours[row])))))
				.ToList();
			if (steps.Count > 0)
			{
				told.AddRange(w.Runs(up ? "WIKI_PROMOTED" : "WIKI_DEMOTED", up ? "$NAME$ was promoted $STEPS$. " : "$NAME$ was reduced $STEPS$. ",
					("NAME", Plain(Who(true))), ("STEPS", List(w, steps))));
			}
		}
		if (skillRows.Count > 0)
		{
			int last = skill[skillRows[^1], CWikiRecord.C(skill, "to")];
			string verb = last > firstSkill ? w.Text("WIKI_SKILL_ROSE_VERB", "rose") : last < firstSkill ? w.Text("WIKI_SKILL_FELL_VERB", "fell")
				: w.Text("WIKI_SKILL_CHANGED_VERB", "changed");
			string Step(int row, bool first) => first
				? w.Text("WIKI_SKILL_STEP_FIRST", "to $N$ on $DATE$", ("N", skill[row, CWikiRecord.C(skill, "to")].ToString()), ("DATE", w.Date(skill.Hours[row])))
				: w.Text("WIKI_SKILL_STEP", "$N$ on $DATE$", ("N", skill[row, CWikiRecord.C(skill, "to")].ToString()), ("DATE", w.Date(skill.Hours[row])));
			told.AddRange(Plain(skillRows.Count == 1
				? w.Text("WIKI_SKILL_ONCE", "$NAME$'s skill $VERB$ from $FROM$ to $TO$ on $DATE$. ", ("NAME", Who(true)), ("VERB", verb), ("FROM", firstSkill.ToString()),
					("TO", last.ToString()), ("DATE", w.Date(skill.Hours[skillRows[0]])))
				: w.Text("WIKI_SKILL_STEPS", "$NAME$'s skill $VERB$ from $FROM$ to $TO$: $STEPS$. ", ("NAME", Who(true)), ("VERB", verb), ("FROM", firstSkill.ToString()),
					("TO", last.ToString()), ("STEPS", Says(List(w, skillRows.Select((row, i) => Plain(Step(row, i == 0)))))))));
		}
		var earned = traits.Where(CWikiRecord.C(traits, "leader"), id);
		if (earned.Count > 0)
		{
			told.AddRange(w.Runs("WIKI_EARNED_TRAITS", "$NAME$ earned $TRAITS$. ", ("NAME", Plain(Who(true))),
				// Each trait a link to its page, as in the infobox.
				("TRAITS", List(w, earned.Select(row => w.Runs("WIKI_TRAIT_ON", "$TRAIT$ ($DATE$)", ("TRAIT", Trait(r, r.Text(traits[row, CWikiRecord.C(traits, "trait")]))),
					("DATE", CWikiTraitBattle.When(r, id, r.Text(traits[row, CWikiRecord.C(traits, "trait")]), traits.Hours[row]))))))));
		}
		if (left >= 0)
		{
			told.AddRange(Plain(w.Text("WIKI_LEFT_SERVICE_ON", "$NAME$ left service on $DATE$. ", ("NAME", Who(true)), ("DATE", w.Date(leftAt)))));
		}
		if (told.Count > 0)
		{
			career.Text(told);
		}
		if (career.Blocks.Count > 0)
		{
			page.Sections.Add(career);
		}

		// The battles, by when each began: the side, the engagements he was in, his units that fought, the result for his side.
		if (byBattle.Count > 0)
		{
			bool kinds = byBattle.Keys.Select(b => r.Eng(b).Kind).Distinct().Count() > 1;
			// Which of his units fought, only where it was not always the one.
			bool units = byBattle.Values.SelectMany(v => v.Units).Distinct().Count() > 1
				|| byBattle.Values.Any(v => v.Units.Count > 0) && byBattle.Values.Any(v => v.Units.Count == 0);
			var table = new CWikiTable { Sortable = true, Cap = 15 };
			table.Columns.Add((w.Text("WIKI_COL_BATTLE", "Battle"), false));
			table.Columns.Add((w.Text("WIKI_COL_DATES", "Dates"), false));
			if (kinds)
			{
				table.Columns.Add((w.Text("WIKI_COL_KIND", "Kind"), false));
			}
			table.Columns.Add((w.Text("WIKI_COL_SIDE", "Side"), false));
			if (units)
			{
				table.Columns.Add((w.Text("WIKI_COL_COMMAND", "Command"), false));
			}
			table.Columns.Add((w.Text("WIKI_COL_ENGAGEMENTS", "Engagements"), true));
			table.Columns.Add((w.Text("WIKI_COL_RESULT", "Result"), false));
			// The latest first, as a unit's battles are.
			foreach (var pair in byBattle.OrderByDescending(p => r.Eng(p.Key).Start).ThenByDescending(p => p.Key))
			{
				string result = CWikiUnitPage.Result(r, pair.Key, pair.Value.Camp);
				string side = CWikiUnitPage.Side(w, pair.Value.Camp);
				string kind = CWikiWords.Capital(CWikiWarPage.KindName(w, r.Eng(pair.Key).Kind));
				var cells = new List<List<CWikiRun>> { Battle(r, pair.Key), Plain(CWikiUnitPage.Dates(r, pair.Key)) };
				var keys = new List<System.IComparable> { r.BattleName(pair.Key), r.Eng(pair.Key).Start };
				if (kinds)
				{
					cells.Add(Plain(kind));
					keys.Add(kind);
				}
				cells.Add(Plain(side));
				keys.Add(side);
				if (units)
				{
					cells.Add(pair.Value.Units.Count > 0 ? List(w, pair.Value.Units.Select(u => Unit(r, u))) : Plain("–"));
					keys.Add(pair.Value.Units.Count > 0 ? r.UnitName(pair.Value.Units[0]) : "");
				}
				cells.Add(Plain(CWikiWords.Figure(pair.Value.Engagements.Count)));
				keys.Add(pair.Value.Engagements.Count);
				cells.Add(Plain(result));
				keys.Add(result);
				table.Rows.Add((cells, false));
				table.Keys.Add(keys.ToArray());
			}
			var battles = new CWikiSection(w.Text("WIKI_SECTION_BATTLES", "Battles"));
			if (Inflicted(r, id, name) is { } inflicted)
			{
				battles.Text(Plain(inflicted));
			}
			battles.Blocks.Add(new CWikiBlock { Table = table });
			page.Sections.Add(battles);
		}
		AddCircumstances(r, page, id);
		CWikiRivals.Add(r, page, 'L', id.ToString());
		CWikiCareer.AddLeader(r, page, id);
		CWikiSuccession.AddLeader(r, page, id);
		return page;
	}

	/// <summary>
	/// The lead's sentence of the battles fought: "has fought 23 battles, winning 21 and losing none, the rest undecided";
	/// "one battle, and won it"; none at all said so.
	/// </summary>
	private static string Record(CWikiRecord r, string name, List<int> battles, int won, int lost)
	{
		CWikiWords w = r.Words;
		if (battles.Count == 0)
		{
			return w.Text("WIKI_LEADER_FOUGHT_NONE", "In this playthrough $NAME$ has fought no battle yet.", ("NAME", name));
		}
		if (battles.Count == 1)
		{
			return w.Text("WIKI_LEADER_FOUGHT_ONE", "In this playthrough $NAME$ has fought one battle, $RESULT$.", ("NAME", name),
				("RESULT", won == 1 ? w.Text("WIKI_AND_WON_IT", "and won it") : lost == 1 ? w.Text("WIKI_AND_LOST_IT", "and lost it")
					: r.BattleOver(battles[0]) ? w.Text("WIKI_WHICH_WAS_UNDECIDED", "which was not decided") : w.Text("WIKI_WHICH_GOES_ON", "which is still being fought")));
		}
		string counted = w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles");
		return won + lost == 0
			? w.Text("WIKI_LEADER_FOUGHT_UNDECIDED", "In this playthrough $NAME$ has fought $N$, none of them decided.", ("NAME", name), ("N", counted))
			: w.Text("WIKI_LEADER_FOUGHT", "In this playthrough $NAME$ has fought $N$, winning $W$ and losing $L$$REST$.", ("NAME", name), ("N", counted),
				("W", w.CountNone(won)), ("L", w.CountNone(lost)),
				("REST", won + lost < battles.Count ? w.Text("WIKI_THE_REST_UNDECIDED", ", the rest undecided") : ""));
	}

	/// <summary>
	/// What his sides inflicted in his land battles against what they lost, a sentence: "In battles on land, the side
	/// Rommel fought on cost the enemy 52,000 men and lost 31,000, 1.7 times what it lost" - the name once, and no pronoun:
	/// the record does not know a leader's sex. Null where the record has nothing dealt to tell
	/// (<see cref="CWikiRecord.LeaderInflicted"/>).
	/// </summary>
	private static string? Inflicted(CWikiRecord r, int id, string name)
	{
		CWikiWords w = r.Words;
		(long dealt, long lost) = r.LeaderInflicted(id);
		long inflicted = CWikiRecord.Men(dealt), men = CWikiRecord.Men(lost);
		if (inflicted <= 0)
		{
			return null;
		}
		return r.Ratio(inflicted, men) is { } ratio
			? w.Text("WIKI_LEADER_INFLICTED_RATIO", "In battles on land, the side $NAME$ fought on cost the enemy $N$ and lost $M$: it inflicted $RATIO$.",
				("NAME", name), ("N", w.Counted(inflicted, "WIKI_N_MEN", "man", "men")), ("M", CWikiWords.Figure(men)), ("RATIO", ratio))
			: w.Text("WIKI_LEADER_INFLICTED", "In battles on land, the side $NAME$ fought on cost the enemy $N$.",
				("NAME", name), ("N", w.Counted(inflicted, "WIKI_N_MEN", "man", "men")));
	}

	/// <summary>The fewest battles decided a commander's record by circumstance is told for: fewer say nothing of him.</summary>
	public const int CircumstanceBattles = 5;

	/// <summary>
	/// His record by circumstance, in the statistics (<see cref="CWikiRecord.LeaderRecordBy"/>): a narrow table for each of
	/// the ground, the weather and the season, a row for each with battles - battles, won, lost and the share of those
	/// decided that his side won.
	/// </summary>
	private static void AddCircumstances(CWikiRecord r, CWikiPage page, int id)
	{
		CWikiWords w = r.Words;
		// Battles decided, not fought: an airman's are nearly all undecided, and a rate of one battle says nothing.
		if (r.LeaderBattles(id).Count(p => r.Victor(p.Key) != 0) < CircumstanceBattles)
		{
			return;
		}
		var rows = r.LeaderRecordBy(id);
		var stat = new CWikiSection(w.Text("WIKI_STAT_CIRCUMSTANCE", "Record by circumstance"));
		foreach ((int group, string heading) in new[] { (CWikiCircumstance.Ground, w.Text("WIKI_COL_GROUND", "Ground")),
			(CWikiCircumstance.Weather, w.Text("WIKI_COL_WEATHER", "Weather")), (CWikiCircumstance.Season, w.Text("WIKI_COL_SEASON", "Season")) })
		{
			var mine = rows.Where(x => x.Group == group).ToList();
			if (mine.Count == 0)
			{
				continue;
			}
			var table = new CWikiTable { Fit = true };
			table.Columns.AddRange(new[] { (heading, false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true),
				(w.Text("WIKI_COL_LOST", "Lost"), true), (w.Text("WIKI_COL_WIN_RATE", "Win rate"), true) });
			foreach (var row in mine)
			{
				int decided = row.Won + row.Lost;
				table.Rows.Add((new List<List<CWikiRun>> { Plain(row.Label), Plain(CWikiWords.Figure(row.Battles)), Plain(row.Won > 0 ? CWikiWords.Figure(row.Won) : "–"),
					Plain(row.Lost > 0 ? CWikiWords.Figure(row.Lost) : "–"),
					Plain(decided > 0 ? (row.Won * 100 / decided).ToString(System.Globalization.CultureInfo.InvariantCulture) + "%" : "–") }, false));
			}
			stat.Blocks.Add(new CWikiBlock { Table = table });
		}
		if (stat.Blocks.Count == 0)
		{
			return;
		}
		stat.Blocks.Add(new CWikiBlock { Note = w.Text("WIKI_NOTE_CIRCUMSTANCE",
			"A battle is counted by the ground of its province, on land; by the sky and the season most of his engagements in it began in, and at night, on frozen ground or in mud where half of them did. Win rate: of the battles decided.") });
		page.Statistics.Add(stat);
	}

	private static string Says(List<CWikiRun> runs) => string.Concat(runs.Select(x => x.Text));

	/// <summary>
	/// When he came into service, as the record and his history tell it: the hour of the record's row that put him in
	/// service from no rank, and the rank it gave - -1 where there is none, or it was in the record's first day, so in
	/// service from the start or never yet; whether he is in service now; and, for one not in service who has not left,
	/// the day his history first gives him a rank, on which a day's pass puts him in service, where it is still to come.
	/// </summary>
	private static (long Entered, int Rank, bool Active, CDate? Enters) Service(CWikiRecord r, CLeader leader, bool left)
	{
		CPlaythroughTable rank = r.T("leader_rank");
		int row = rank.Where(CWikiRecord.C(rank, "leader"), leader.Id)
			.FirstOrDefault(x => rank[x, CWikiRecord.C(rank, "from")] == 0 && rank[x, CWikiRecord.C(rank, "to")] > 0, -1);
		bool entered = row >= 0 && !r.AtStart(rank.Hours[row]);
		// As of a past day, in service while his rank then was one.
		bool active = r.Past ? !left && (CWikiAsOf.Held(r, "leader_rank", "leader", leader.Id, "to", "from") ?? leader.Rank) > 0
			: leader.Unit is not null || leader.Country is { } tag && r.State.Country(tag) is { } country && country.ActiveLeaders.Contains(leader);
		CDate? enters = !active && !left && leader.FirstRankDate is { } first && first > r.Today ? first : null;
		return (entered ? rank.Hours[row] : -1, entered ? rank[row, CWikiRecord.C(rank, "to")] : 0, active, enters);
	}

	/// <summary>
	/// The infobox's "In service": since the start or since the day the record put him in service; for one who left, until
	/// that day, or the span; for one not in service, the day his history puts him in it, or that he is not.
	/// </summary>
	private static CWikiInfoRow ServiceRow(CWikiRecord r, long entered, long leftAt, bool active, CDate? enters)
	{
		CWikiWords w = r.Words;
		string value = leftAt >= 0
			? entered >= 0 ? w.Span(entered, leftAt) : w.Text("WIKI_SERVICE_UNTIL", "Until $DATE$", ("DATE", w.Date(leftAt)))
			: active
				? entered >= 0 ? w.Text("WIKI_SERVICE_SINCE", "Since $DATE$", ("DATE", w.Date(entered))) : w.Text("WIKI_SERVICE_SINCE_START", "Since the start")
				: enters is { } day ? w.Text("WIKI_SERVICE_ENTERS", "Enters service on $DATE$", ("DATE", w.Date(day)))
				: w.Text("WIKI_LEADER_RESERVE", "Not in service");
		return new CWikiInfoRow { Label = w.Text("WIKI_INFO_IN_SERVICE", "In service"), Value = Plain(value) };
	}

	/// <summary>
	/// The lead's first sentence for one who has not left service: what he is, and since when, the day he will enter
	/// service, or that he is not in it. One in service from the start is told nothing of when.
	/// </summary>
	private static List<CWikiRun> IsLead(CWikiRecord r, string Name, string tag, string service, long entered, bool active, CDate? enters)
	{
		CWikiWords w = r.Words;
		var name = ("NAME", Bold(Name));
		var adjective = ("ADJ", Plain(r.Adjective(tag)));
		var what = ("SERVICE", Plain(service));
		if (active)
		{
			return entered >= 0
				? w.Runs("WIKI_LEADER_IS_SINCE", "$NAME$ is a commander of the $ADJ$ $SERVICE$, in service since $DATE$. ", name, adjective, what, ("DATE", Plain(w.Date(entered))))
				: w.Runs("WIKI_LEADER_IS", "$NAME$ is a commander of the $ADJ$ $SERVICE$. ", name, adjective, what);
		}
		return enters is { } day
			? w.Runs("WIKI_LEADER_WILL_ENTER", "$NAME$ is a commander of the $ADJ$ $SERVICE$ who will enter service on $DATE$. ", name, adjective, what,
				("DATE", Plain(w.Date(day))))
			: w.Runs("WIKI_LEADER_IS_RESERVE", "$NAME$ is a commander of the $ADJ$ $SERVICE$, not in service. ", name, adjective, what);
	}

	/// <summary>His traits as of a past day: those he has now, but for one the record tells him earning after it.</summary>
	private static List<OpenHOI3.Sim.Leaders.CTrait> TraitsThen(CWikiRecord r, CLeader leader) => CWikiAsOf.Traits(r, leader);

	/// <summary>
	/// The subject of the career's <paramref name="mention"/>th sentence about him, counted from 0: his name and "the
	/// commander" in turn - no pronoun, for the record does not know a leader's sex - capital at a sentence's
	/// <paramref name="start"/>; <paramref name="name"/> as running text writes it ("von Manstein").
	/// </summary>
	public static string CareerSubject(CWikiWords w, string name, int mention, bool start)
	{
		string who = mention % 2 == 0 ? name : w.Text("WIKI_THE_COMMANDER", "the commander");
		return start ? CWikiWords.Capital(who) : who;
	}
}
