using System.Collections.Generic;
using System.Globalization;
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
	public static CWikiPage? Build(CWikiRecord r, int id, CWikiAccess access)
	{
		if (!r.State.Leaders.TryGetValue(id, out CLeader? leader))
		{
			return null;
		}
		if (access is { FullAccess: false } && !access.IsLeaderVisible(id))
		{
			return null;
		}
		CWikiWords w = r.Words;
		CPlaythroughTable rank = r.T("leader_rank"), skill = r.T("leader_skill"), traits = r.T("leader_trait"), given = r.T("unit_leader");
		CPlaythroughTable removed = r.T("unit_removed");
		string name = r.Leader(id), Name = CWikiWords.Capital(name);
		string tag = CWikiAsOf.LeaderCountry(r, leader);
		bool full = access is null || access.FullAccess || access.HasFullCountryAccess(tag);
		long horizon = full ? long.MaxValue : access!.KnownUpToHour(tag);
		// One who left service - killed, or gone - is told in the past.
		CPlaythroughTable leftTable = r.T("leader_left");
		int left = leftTable.Where(CWikiRecord.C(leftTable, "leader"), id).LastOrDefault(-1);
		if (!full && left >= 0 && leftTable.Hours[left] > horizon)
		{
			left = -1;
		}
		long leftAt = left >= 0 ? leftTable.Hours[left] : -1;
		(long entered, int enteredRank, bool active, CDate? enters) = Service(r, leader, left >= 0);
		if (!full && entered > horizon)
		{
			entered = -1;
		}
		string service = leader.Type switch { ELeaderType.Land => w.Text("WIKI_SERVICE_ARMY", "army"), ELeaderType.Sea => w.Text("WIKI_SERVICE_NAVY", "navy"), _ => w.Text("WIKI_SERVICE_AIR", "air force") };

		// The battles fought: by battle, the camp he fought for, the engagements he was in and his units that fought.
		var byBattle = access is { FullAccess: false }
			? r.LeaderBattles(id).Where(p => access.IsBattleVisible(p.Key)).ToDictionary(p => p.Key, p => p.Value)
			: r.LeaderBattles(id);
		int won = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) == p.Value.Camp);
		int lost = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) != p.Value.Camp);
		int undecided = byBattle.Count - won - lost;

		// His commands: each from the hour he was given it until the unit's next leader, his own next command, the unit's
		// end or his leaving service; -1 while he holds it.
		var mine = given.Where(CWikiRecord.C(given, "to"), id);
		var commands = new List<(int Unit, long From, long To)>();
		foreach (int row in mine)
		{
			if (!full && given.Hours[row] > horizon)
			{
				continue;
			}
			int unit = given[row, CWikiRecord.C(given, "unit")];
			if (!full && !access!.IsUnitKnown(unit))
			{
				continue;
			}
			var ends = new List<long>();
			int next = given.Where(CWikiRecord.C(given, "unit"), unit).FirstOrDefault(x => x > row, -1);
			if (next >= 0 && (full || given.Hours[next] <= horizon))
			{
				ends.Add(given.Hours[next]);
			}
			int another = mine.FirstOrDefault(x => x > row, -1);
			if (another >= 0 && (full || given.Hours[another] <= horizon))
			{
				ends.Add(given.Hours[another]);
			}
			int gone = removed.Where(CWikiRecord.C(removed, "unit"), unit).FirstOrDefault(x => removed.Hours[x] >= given.Hours[row], -1);
			if (gone >= 0 && (full || removed.Hours[gone] <= horizon))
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
			Kind = w.Text("WIKI_KIND_PERSON", "Military person · $SERVICE$", ("SERVICE", service)),			InfoboxTitle = name,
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
		var skillRows = full
			? skill.Where(CWikiRecord.C(skill, "leader"), id)
			: skill.Where(CWikiRecord.C(skill, "leader"), id).Where(row => skill.Hours[row] <= horizon).ToList();
		int firstSkill = skillRows.Count > 0 ? skill[skillRows[0], CWikiRecord.C(skill, "from")] : skillThen;
		page.Infobox.Add(new CWikiInfoRow { Label = w.Text("WIKI_INFO_SKILL", "Skill"), Value = Plain(firstSkill != skillThen
			? w.Text("WIKI_SKILL_FROM", "$N$ (from $FROM$)", ("N", skillThen.ToString()), ("FROM", firstSkill.ToString())) : skillThen.ToString()) });
		int? commanding = r.Past ? commands.Where(c => c.To < 0).Select(c => (int?)c.Unit).LastOrDefault()
			: full ? leader.Unit?.Id
			: leader.Unit is { } spottedUnit && access!.UnitSpotLevel(spottedUnit) >= 7 ? spottedUnit.Id
			: commands.Where(c => c.To < 0).Select(c => (int?)c.Unit).LastOrDefault();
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
		if (!full)
		{
			// A trait earned in play after what is known of his country is not his yet to the reader, as his career's steps cut it.
			traitsThen = traitsThen.Where(t => traits.Where(CWikiRecord.C(traits, "leader"), id)
				.Where(row => r.Text(traits[row, CWikiRecord.C(traits, "trait")]) == t.Key).Select(row => traits.Hours[row]).DefaultIfEmpty(-1).First() <= horizon).ToList();
		}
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
		if (full)
		{
			Maps.CWikiLeaderMap.AddTo(r, page, id, commands, leftAt);
		}

		// The career: the commands held, a table where there were more than one; then a list of its steps in the order they
		// came - entering service, a single command, each promotion, change of skill and trait earned, and leaving.
		var career = new CWikiSection(w.Text("WIKI_SECTION_CAREER", "Career"));
		var steps = new List<(long Hour, List<CWikiRun> Runs)>();
		if (entered >= 0)
		{
			steps.Add((entered, Plain(w.Text("WIKI_CAREER_ENTERED", "Entered service on $DATE$, as $RANK$", ("DATE", w.Date(entered)), ("RANK", RankName(enteredRank))))));
		}
		if (commands.Count == 1)
		{
			(int unit, long from, long to) = commands[0];
			string until = to >= 0 ? w.Text("WIKI_UNTIL_DATE", ", until $DATE$", ("DATE", w.Date(to))) : "";
			steps.Add((from, r.AtStart(from)
				? w.Runs("WIKI_CAREER_COMMANDED_AT_START", "Commanded the $UNIT$ at the start$UNTIL$", ("UNIT", Unit(r, unit)), ("UNTIL", Plain(until)))
				: w.Runs("WIKI_CAREER_TOOK_COMMAND", "Took command of the $UNIT$ on $DATE$$UNTIL$", ("UNIT", Unit(r, unit)), ("DATE", Plain(w.Date(from))),
					("UNTIL", Plain(until)))));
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
		foreach (int row in rank.Where(CWikiRecord.C(rank, "leader"), id).Where(row => rank[row, CWikiRecord.C(rank, "from")] != 0 && (full || rank.Hours[row] <= horizon)))
		{
			bool up = rank[row, CWikiRecord.C(rank, "to")] > rank[row, CWikiRecord.C(rank, "from")];
			steps.Add((rank.Hours[row], Plain(w.Text(up ? "WIKI_CAREER_PROMOTED" : "WIKI_CAREER_REDUCED", up ? "Promoted to $RANK$ on $DATE$" : "Reduced to $RANK$ on $DATE$",
				("RANK", RankName(rank[row, CWikiRecord.C(rank, "to")])), ("DATE", w.Date(rank.Hours[row]))))));
		}
		foreach (int row in skillRows)
		{
			int from = skill[row, CWikiRecord.C(skill, "from")], to = skill[row, CWikiRecord.C(skill, "to")];
			steps.Add((skill.Hours[row], Plain(w.Text(to >= from ? "WIKI_CAREER_SKILL_ROSE" : "WIKI_CAREER_SKILL_FELL",
				to >= from ? "Skill rose from $FROM$ to $TO$ on $DATE$" : "Skill fell from $FROM$ to $TO$ on $DATE$",
				("FROM", from.ToString(CultureInfo.InvariantCulture)), ("TO", to.ToString(CultureInfo.InvariantCulture)), ("DATE", w.Date(skill.Hours[row]))))));
		}
		foreach (int row in traits.Where(CWikiRecord.C(traits, "leader"), id).Where(row => full || traits.Hours[row] <= horizon))
		{
			// Each trait a link to its page, as in the infobox, with the battle it was earned in where the record ties it to one.
			string key = r.Text(traits[row, CWikiRecord.C(traits, "trait")]);
			steps.Add((traits.Hours[row], w.Runs("WIKI_CAREER_EARNED", "Earned $TRAIT$ on $DATE$$IN$", ("TRAIT", Trait(r, key)), ("DATE", Plain(w.Date(traits.Hours[row]))),
				("IN", CWikiTraitBattle.In(r, id, key, traits.Hours[row])))));
		}
		if (left >= 0)
		{
			steps.Add((leftAt, Plain(w.Text("WIKI_CAREER_LEFT", "Left service on $DATE$", ("DATE", w.Date(leftAt))))));
		}
		if (steps.Count > 0)
		{
			// In the order they came; steps of one hour in the order above.
			var list = new CWikiList();
			list.Items.AddRange(steps.OrderBy(s => s.Hour).Select(s => s.Runs));
			career.Blocks.Add(new CWikiBlock { List = list });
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
		if (full)
		{
			AddCircumstances(r, page, id);
			CWikiRivals.Add(r, page, 'L', id.ToString());
			CWikiCareer.AddLeader(r, page, id);
			CWikiSuccession.AddLeader(r, page, id);
		}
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
			return w.Text("WIKI_LEADER_FOUGHT_NONE_SINCE", "$NAME$ has fought no battle since $START$.", ("NAME", name), ("START", w.Date(r.Began)));
		}
		if (battles.Count == 1)
		{
			return w.Text("WIKI_LEADER_FOUGHT_ONE_SINCE", "Since $START$, $NAME$ has fought one battle, $RESULT$.", ("START", w.Date(r.Began)), ("NAME", name),
				("RESULT", won == 1 ? w.Text("WIKI_AND_WON_IT", "and won it") : lost == 1 ? w.Text("WIKI_AND_LOST_IT", "and lost it")
					: r.BattleOver(battles[0]) ? w.Text("WIKI_WHICH_WAS_UNDECIDED", "which was not decided") : w.Text("WIKI_WHICH_GOES_ON", "which is still being fought")));
		}
		string counted = w.Counted(battles.Count, "WIKI_N_BATTLES", "battle", "battles");
		return won + lost == 0
			? w.Text("WIKI_LEADER_FOUGHT_UNDECIDED_SINCE", "Since $START$, $NAME$ has fought $N$, none of them decided.", ("START", w.Date(r.Began)), ("NAME", name), ("N", counted))
			: w.Text("WIKI_LEADER_FOUGHT_SINCE", "Since $START$, $NAME$ has fought $N$, winning $W$ and losing $L$$REST$.", ("START", w.Date(r.Began)), ("NAME", name), ("N", counted),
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
		stat.Explain(w.Text("WIKI_NOTE_CIRCUMSTANCE",
			"A battle is counted by the ground of its province, on land; by the sky and the season most of his engagements in it began in, and at night, on frozen ground or in mud where half of them did. Win rate: of the battles decided."));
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
}
