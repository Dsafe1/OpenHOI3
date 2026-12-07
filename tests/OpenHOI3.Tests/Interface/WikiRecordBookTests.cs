using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The record book (<c>docs/mechanics/wiki.md</c>, section 4, *The record book*) and the Trivia chapter: streaks, the
/// grades of a victory, careers year by year, rivals, the year's leaders, a battle's box score, and the random article.
/// </summary>
public class WikiRecordBookTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"BATTLE_OF" => "Battle of",
		"LAND_RANK1" => "Maj. General",
		_ => key,
	};

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Text(CWikiSection section) => string.Join("\n", section.Blocks.Select(b => Says(b.Paragraph ?? new())
		+ (b.List is { } list ? string.Join("\n", list.Items.Select(Says)) : "")));

	/// <summary>
	/// Germany at war with Poland from 1 September 1939, in ten provinces: a German division (1) under Rommel (1) and a
	/// Polish one (2) under Kutrzeba (2). The record begun.
	/// </summary>
	private static CGameState Game()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 1; i <= 10; i++)
		{
			provinces.Add(new CProvince(i, "Place " + i, isSea: false) { Owner = Pol, Controller = Pol });
		}
		var state = new CGameState(new CDate(1939, 9, 1), provinces.ToArray(),
			new[] { new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" }, new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		foreach ((int id, string name, CCountryTag tag) in new[] { (1, "Rommel", Ger), (2, "Kutrzeba", Pol) })
		{
			var leader = new CLeader(id) { Name = name, Country = tag, Type = ELeaderType.Land, Rank = 1, Skill = 3, MaxSkill = 5 };
			state.Leaders[id] = leader;
			state.Country(tag)!.ActiveLeaders.Add(leader);
			var unit = new CUnit(EUnitKind.Division, tag) { Id = id, Location = 1, Name = tag == Ger ? "1. Panzer-Division" : "8 Dywizja Piechoty", Leader = leader };
			unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = id * 10, Unit = unit,
				Strength = new CFixedPoint(3_000_000), Organisation = new CFixedPoint(30000) });
			state.Country(tag)!.Units.Add(unit);
		}
		new CStartWarCommand(Ger, Pol).Execute(state);
		state.Playthrough.Start(state);
		To(state, state.TotalHours + 1);
		return state;
	}

	private static void To(CGameState state, long hour)
	{
		CDate before = state.Date;
		state.SetClock(hour);
		state.Playthrough.RunHour(state, before);
	}

	private static CUnit U(CGameState state, int id) => state.Countries.SelectMany(c => c.Units).Single(u => u.Id == id);

	/// <summary>
	/// A German attack at a place, so many days after the day of the last, the Germans and Poles each losing so much strength in
	/// thousandths to the other's fire; won by the attackers or beaten off. <paramref name="days"/>, where given, is told the
	/// fight after the losses, to record its days (<see cref="Day"/>); without it the record holds no day of the battle, as
	/// a save from before the days were kept.
	/// </summary>
	private static void Fight(CGameState state, int day, int place, bool won, long germanLost, long polishLost, Action<CCombat>? days = null)
	{
		long start = state.TotalHours - state.TotalHours % 24 + day * 24L + 1;
		To(state, start);
		var fight = new CCombat(place, ECombatKind.Land);
		fight.Attacker.Add(U(state, 1));
		fight.Defender.Add(U(state, 2));
		state.Combats.Add(fight);
		Hit(state, fight, U(state, 2), U(state, 1).SubUnits[0], germanLost);
		Hit(state, fight, U(state, 1), U(state, 2).SubUnits[0], polishLost);
		days?.Invoke(fight);
		To(state, start + 5);
		fight.IsConcluded = true;
		fight.AttackerLost = !won;
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		To(state, start + 6);
	}

	/// <summary>Each side of a fight as it stands, recorded as the start of a day of it, so many hours in (<c>battle_day</c>).</summary>
	private static void Day(CGameState state, CCombat fight, int hours)
	{
		fight.Duration = hours;
		CBattleTrace.Hour(state, fight);
	}

	private static void Hit(CGameState state, CCombat fight, CUnit firing, CSubUnit target, long strength)
	{
		if (strength == 0)
		{
			return;
		}
		CUnit unit = target.Unit!;
		CDamageTrace.ShotAtUnit(state, fight, firing, unit, strength, 1000);
		target.Strength = new CFixedPoint(target.Strength.Raw - strength);
		CDamageTrace.SettledUnit(state, fight, unit, strength, 1000, target.Strength.Raw + strength, target.Organisation.Raw, target.Strength.Raw, target.Organisation.Raw);
		CStrengthTrace.Lost(state, target, strength, ELossCause.Combat, fight);
	}

	/// <summary>A page, the clock first moved past the last battle's lull (<see cref="PastLull"/>).</summary>
	private static CWikiPage Page(CGameState state, EWikiKind kind, string id)
	{
		PastLull(state);
		return new CWiki(Localise).Page(state, new CWikiAddress(kind, id))!;
	}

	/// <summary>The clock moved past the last battle's lull, in which an engagement at its place would still be the same battle: every battle over.</summary>
	private static void PastLull(CGameState state)
	{
		var ended = state.Playthrough.TableNamed("battle_ended")!;
		long over = ended.Count > 0 ? ended.Hours[ended.Count - 1] + CWikiRecord.SameBattleHours : 0;
		if (state.TotalHours < over)
		{
			To(state, over);
		}
	}

	private static CWikiBout Bout(int battle, int result, long end) => new() { Battle = battle, Camp = 1, Start = end - 1, End = end, Over = true, Result = result };

	[Fact]
	public void A_streak_is_counted_in_the_order_battles_ended_an_undecided_one_neither_adding_nor_ending_it()
	{
		var bouts = new[] { Bout(1, 1, 10), Bout(2, 1, 20), Bout(3, 0, 30), Bout(4, 1, 40), Bout(5, -1, 50), Bout(6, 1, 60) };
		var streaks = CWikiRecordBook.Streaks(bouts.Reverse());
		Assert.Equal(new CWikiStreak(true, 3, 1, 4, 5), streaks[0]);
		Assert.Equal(new CWikiStreak(false, 1, 5, 5, 6), streaks[1]);
		// The last still going: ended by nothing.
		Assert.Equal(new CWikiStreak(true, 1, 6, 6, 0), streaks[2]);
		Assert.True(CWikiRecordBook.IsMilestone(25));
		Assert.True(CWikiRecordBook.IsMilestone(300));
		Assert.False(CWikiRecordBook.IsMilestone(150));
	}

	[Fact]
	public void A_land_victory_is_graded_by_the_first_of_its_printed_rules()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 2_000, polishLost: 9_000);   // Decisive: 900 men to 200.
		// Pyrrhic: 100,000 men to 40,000, a third or more of the 199,800 the Germans had as it began.
		Fight(state, 10, 2, won: true, germanLost: 1_000_000, polishLost: 400_000, days: fight => Day(state, fight, 0));
		Fight(state, 20, 3, won: true, germanLost: 5_000, polishLost: 5_400);  // Close: 540 to 500.
		Fight(state, 30, 4, won: true, germanLost: 5_000, polishLost: 8_000);  // None: 800 to 500.
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var battles = r.AllBattles().OrderBy(b => r.Eng(b).Start).ToList();
		Assert.Equal(new[] { EWikiGrade.Decisive, EWikiGrade.Pyrrhic, EWikiGrade.Close, EWikiGrade.None }, battles.Select(b => CWikiBattleGrade.Of(r, b)));

		CWikiPage page = Page(state, EWikiKind.Battle, battles[1].ToString());
		Assert.Equal("Pyrrhic German victory", Says(page.Infobox.Single(x => x.Label == "Result").Value!));
		CWikiSection result = page.Statistics.Single(s => s.Heading == "Result");
		Assert.Equal("The German side lost 100,000 men and the Polish side 40,000 men; the German side won one of the engagements decided and the Polish side none. "
			+ "The victory is graded Pyrrhic: the victors lost more men than the vanquished, and a third or more of the 199,800 men they had at most.",
			Says(result.Blocks[0].Paragraph!));
		Assert.StartsWith("A land battle's victory is graded by the first rule that holds", result.Hint);
		Assert.Contains("a third or more of the most they had", result.Hint);
		Assert.Single(result.Blocks);
	}

	[Fact]
	public void A_victory_whose_victors_lost_a_little_more_than_the_vanquished_of_a_great_force_is_not_Pyrrhic()
	{
		// A Battle of Zaragoza's figures: 46,400 men attacking 498, who were 23,421 at most; 547 lost to 439.
		// The fight is told its start as the Poles are shot at, after the Germans' losses: the Germans are given theirs on top.
		CGameState state = Game();
		U(state, 1).SubUnits[0].Strength = new CFixedPoint(469_470);
		U(state, 2).SubUnits[0].Strength = new CFixedPoint(4_980);
		Fight(state, 1, 1, won: true, germanLost: 5_470, polishLost: 4_390, days: fight =>
		{
			Day(state, fight, 0);
			U(state, 2).SubUnits[0].Strength = new CFixedPoint(234_210);
			Day(state, fight, 24);
		});
		PastLull(state);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		int battle = r.AllBattles().Single();
		Assert.Equal(46_400, CWikiBattleGrade.MostMen(r, battle, 1));
		// Not Pyrrhic, 547 men being less than a third of 46,400; not close, the Germans having lost more than a tenth more.
		Assert.Equal(EWikiGrade.None, CWikiBattleGrade.Of(r, battle));

		CWikiPage page = Page(state, EWikiKind.Battle, battle.ToString());
		int band = page.Infobox.FindIndex(row => row.Band && row.Label == "Strength");
		Assert.Equal("46,400 men at the start", Says(page.Infobox[band + 1].Left!));
		Assert.Equal("498 men at the start\n23,421 men at most", Says(page.Infobox[band + 1].Right!));
		Assert.Equal("German victory", Says(page.Infobox.Single(x => x.Label == "Result").Value!));
		Assert.EndsWith("The victory is not graded: it meets none of the rules for a grade.",
			Says(page.Statistics.Single(s => s.Heading == "Result").Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_victors_most_is_the_larger_of_the_start_and_a_days_and_a_tenth_more_lost_is_still_close()
	{
		CGameState state = Game();
		// 120,000 Germans lost to 90,000 Poles, of the 180,000 the fight began with: Pyrrhic.
		Fight(state, 1, 1, won: true, germanLost: 1_200_000, polishLost: 900_000, days: fight => Day(state, fight, 0));
		// 70,000 to 60,000: a third or more of the 110,000 at the start, not of the 240,000 at the second day's.
		Fight(state, 10, 2, won: true, germanLost: 700_000, polishLost: 600_000, days: fight =>
		{
			Day(state, fight, 0);
			U(state, 1).SubUnits[0].Strength = new CFixedPoint(2_400_000);
			Day(state, fight, 24);
		});
		// 5,000 to 4,600: less than a third of the 235,000 they had, and no more than a tenth more - close.
		Fight(state, 20, 3, won: true, germanLost: 50_000, polishLost: 46_000, days: fight => Day(state, fight, 0));
		PastLull(state);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var battles = r.AllBattles().OrderBy(b => r.Eng(b).Start).ToList();
		Assert.Equal(new long?[] { 180_000, 240_000, 235_000 }, battles.Select(b => CWikiBattleGrade.MostMen(r, b, 1)));
		Assert.Equal(new[] { EWikiGrade.Pyrrhic, EWikiGrade.None, EWikiGrade.Close }, battles.Select(b => CWikiBattleGrade.Of(r, b)));
		Assert.Equal("close German victory", CWikiBattleGrade.Phrase(r, battles[2], new CWikiCamp("German", "Germany", "Germany", false)));
	}

	[Fact]
	public void A_victory_whose_victors_lost_more_is_not_graded_where_the_record_holds_no_day_of_it()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 2_900_000, polishLost: 400_000);
		PastLull(state);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		int battle = r.AllBattles().Single();
		Assert.Null(CWikiBattleGrade.MostMen(r, battle, 1));
		Assert.Equal(EWikiGrade.None, CWikiBattleGrade.Of(r, battle));

		CWikiPage page = Page(state, EWikiKind.Battle, battle.ToString());
		Assert.Equal("German victory", Says(page.Infobox.Single(x => x.Label == "Result").Value!));
		Assert.EndsWith("The victory is not graded: the victors lost more men than the vanquished, and the record does not give the most they had.",
			Says(page.Statistics.Single(s => s.Heading == "Result").Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_commanders_career_is_a_line_a_year_with_its_total_and_the_years_most_in_bold()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 1_000, polishLost: 3_000);
		Fight(state, 10, 2, won: true, germanLost: 1_000, polishLost: 3_000);
		Fight(state, 130, 3, won: false, germanLost: 2_000, polishLost: 1_000);
		CWikiPage page = Page(state, EWikiKind.Leader, "1");
		CWikiTable table = page.Statistics.Single(s => s.Heading == "Year by year").Blocks.Single().Table!;
		Assert.Equal(new[] { "Year", "Rank", "Skill", "Battles", "Won", "Lost", "Men lost", "Enemy men lost" }, table.Columns.Select(c => c.Header));
		Assert.Equal(new[] { "1939", "Maj. General", "3", "2", "2", "–", "200", "600" }, table.Rows[0].Cells.Select(Says));
		Assert.Equal(new[] { "1940", "Maj. General", "3", "1", "–", "1", "200", "100" }, table.Rows[1].Cells.Select(Says));
		Assert.True(table.Rows[2].Total);
		Assert.Equal(new[] { "Total", "", "", "3", "2", "1", "400", "700" }, table.Rows[2].Cells.Select(Says));
		// The year's most battles and victories of any army commander in bold; enemy men, his side's, never.
		Assert.True(table.Rows[0].Cells[3].Single().Bold);
		Assert.True(table.Rows[0].Cells[4].Single().Bold);
		Assert.False(table.Rows[0].Cells[7].Single().Bold);
	}

	[Fact]
	public void A_countrys_trivia_is_one_list_under_the_chapters_heading_a_sentence_an_item_and_no_line_in_the_contents()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: false, germanLost: 1_000, polishLost: 500);
		Fight(state, 10, 2, won: false, germanLost: 1_000, polishLost: 500);
		Fight(state, 20, 3, won: true, germanLost: 500, polishLost: 1_000);
		CWikiPage page = Page(state, EWikiKind.Country, "GER");
		// No subheading: the record book's link, then a bullet a sentence, the rules behind the list's "[?]".
		CWikiSection trivia = Assert.Single(page.Trivia);
		Assert.Equal("", trivia.Heading);
		Assert.Equal("Main article: Records of Germany", Says(trivia.Blocks[0].Paragraph!));
		CWikiBlock list = trivia.Blocks[1];
		Assert.Equal(new[] { "The enemy that beat Germany most often was Poland, in two of their three battles." }, list.List!.Items.Select(Says));
		Assert.False(list.List.Inline);
		Assert.StartsWith("Two countries met where they stood in opposing camps of one battle;", list.Hint);

		// The web page: the chapter's heading and its line in the contents, no heading or line of the list's own.
		string html = new CWikiHtml(new CWikiWords(Localise), _ => null).Write(page, "1 October 1939");
		Assert.Contains("<h2 id=\"trivia\">Trivia</h2>", html);
		Assert.DoesNotContain("<h3 id=\"v1\">", html);
		Assert.DoesNotContain("href=\"#v1\"", html);
		Assert.Contains("<span class=\"toc-number\">", html);
		Assert.Contains("Trivia</a></li>", html);
	}

	[Fact]
	public void Rivals_name_the_enemy_who_beat_one_most_and_lead_to_the_list_of_their_battles()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: false, germanLost: 1_000, polishLost: 500);
		Fight(state, 10, 2, won: false, germanLost: 1_000, polishLost: 500);
		Fight(state, 20, 3, won: true, germanLost: 500, polishLost: 1_000);
		CWikiPage page = Page(state, EWikiKind.Leader, "1");
		CWikiSection rivals = page.Trivia.Single(s => s.Heading == "Rivals");
		Assert.Equal("The enemy commander who beat Rommel most often was Kutrzeba, in two of their three meetings.", Says(rivals.Blocks[0].Paragraph!));
		CWikiRun link = rivals.Blocks[0].Paragraph!.Single(x => x.Text == "three meetings");
		Assert.Equal(new CWikiAddress(EWikiKind.Versus, "leader-1-2"), link.Link);
		// Rivals are trivia, never the lead's or the infobox's.
		Assert.DoesNotContain("Kutrzeba", Says(page.Lead));

		CWikiPage versus = Page(state, EWikiKind.Versus, "leader-1-2");
		Assert.Equal("Battles between Rommel and Kutrzeba", versus.Title);
		Assert.Equal("Rommel and Kutrzeba met in three battles, 2 September – 2 October 1939. Of these, Rommel won one and Kutrzeba two.", Says(versus.Lead));
		// The men each side lost, the first named's first, the latest battle first; the total last.
		CWikiTable met = versus.Sections.Single(s => s.Heading == "Battles").Blocks.Single().Table!;
		Assert.Equal("Casualties", met.Columns[^1].Header);
		Assert.Equal(new[] { "50–100", "100–50", "100–50", "250–200" }, met.Rows.Select(row => Says(row.Cells[^1])));
		Assert.True(met.Rows[^1].Total);
		// And the way on to their countries' battles.
		Assert.Equal(new CWikiAddress(EWikiKind.Versus, "country-GER-POL"),
			versus.Sections.Single(s => s.Heading == "See also").Blocks.Single().List!.Items.Single().Single().Link);
		Assert.Null(CWikiVersusPage.Parse("leader-1"));
		Assert.Null(CWikiVersusPage.Parse("unit-a-2"));
		// The same subject twice, however written; and each side as the record writes it.
		Assert.Null(CWikiVersusPage.Parse("country-ger-GER"));
		Assert.Null(CWikiVersusPage.Parse("unit-07-7"));
		Assert.Null(CWikiVersusPage.Parse("leader-0230-230"));
		Assert.Equal(('L', "230", "501"), CWikiVersusPage.Parse("leader-230-0501"));
		Assert.Equal(('C', "GER", "POL"), CWikiVersusPage.Parse("country-ger-pol"));
		Assert.Equal("Battles between Rommel and Kutrzeba", Page(state, EWikiKind.Versus, "leader-01-2").Title);
	}

	[Fact]
	public void A_battle_that_ends_a_run_of_five_victories_says_so_and_its_box_score_names_who_inflicted_most()
	{
		CGameState state = Game();
		for (int i = 0; i < 5; i++)
		{
			Fight(state, 1 + i * 10, 1 + i, won: true, germanLost: 500, polishLost: 1_000);
		}
		Fight(state, 60, 7, won: false, germanLost: 2_000, polishLost: 300);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		int last = r.AllBattles().OrderBy(b => r.Eng(b).Start).Last();
		CWikiPage page = Page(state, EWikiKind.Battle, last.ToString());
		string book = Text(page.Trivia.Single(s => s.Heading == "In the record book"));
		Assert.Contains("It ended Rommel's run of 5 victories, begun at the Battle of Place 1.", book);
		Assert.Contains("It ended the 1. Panzer-Division's run of 5 victories", book);
		CWikiSection box = page.Trivia.Single(s => s.Heading == "Box score");
		Assert.Equal("Man of the match: the 8 Dywizja Piechoty, whose fire cost the enemy 200 men, the most of any unit in the battle.", Says(box.Blocks[0].Paragraph!));
		Assert.Equal(new[] { "8 Dywizja Piechoty", "Poland", "Polish", "200", "30" }, box.Blocks[1].Table!.Rows[0].Cells.Select(Says));
		// The chapter comes after the statistics, and a search of the page finds its words.
		Assert.NotEmpty(CWikiFind.Find(page, "man of the match"));
	}

	[Fact]
	public void The_years_leaders_rank_with_shared_places_and_the_record_book_parses_alone()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 500, polishLost: 1_000);
		CWikiPage page = Page(state, EWikiKind.Records, "1939");
		Assert.Equal("Records of 1939", page.Title);
		CWikiTable won = page.Sections.Single(s => s.Heading == "Army commanders").Blocks.Single(b => b.Subheading == "Most battles won").Table!;
		Assert.Equal(new[] { "1", "Rommel", "Germany", "1", "1" }, won.Rows.Single().Cells.Select(Says));
		Assert.Equal(new CWikiAddress(EWikiKind.Records, ""), CWikiAddress.Parse("wiki://records"));
		Assert.NotNull(Page(state, EWikiKind.Records, ""));
		Assert.Equal("Records of Germany", Page(state, EWikiKind.Records, "GER").Title);
	}

	[Fact]
	public void An_empty_trivia_section_is_dropped_and_a_random_article_is_never_a_list()
	{
		var page = new CWikiPage(CWikiAddress.Main, "x");
		CWikiTrivia.Section(page, "Empty");
		CWikiTrivia.Say(page, "Said", new List<CWikiRun> { CWikiRun.Plain("Something.") });
		CWikiTrivia.Tidy(page);
		Assert.Equal(new[] { "Said" }, page.Trivia.Select(s => s.Heading));

		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 500, polishLost: 1_000);
		var wiki = new CWiki(Localise);
		var random = new Random(7);
		for (int i = 0; i < 30; i++)
		{
			CWikiAddress address = wiki.RandomArticle(state, random)!.Value;
			Assert.Contains(address.Kind, new[] { EWikiKind.War, EWikiKind.Battle, EWikiKind.Leader, EWikiKind.Unit, EWikiKind.Country, EWikiKind.Province, EWikiKind.Campaign });
		}
	}

	[Fact]
	public void An_enemy_who_won_every_meeting_is_told_so_not_as_two_of_two()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: false, germanLost: 1_000, polishLost: 500);
		Fight(state, 10, 2, won: false, germanLost: 1_000, polishLost: 500);
		CWikiSection rivals = Page(state, EWikiKind.Leader, "1").Trivia.Single(s => s.Heading == "Rivals");
		Assert.Equal("The enemy commander who beat Rommel most often was Kutrzeba, in both of their two meetings.", Says(rivals.Blocks[0].Paragraph!));

		Fight(state, 20, 3, won: false, germanLost: 1_000, polishLost: 500);
		rivals = Page(state, EWikiKind.Leader, "1").Trivia.Single(s => s.Heading == "Rivals");
		Assert.Equal("The enemy commander who beat Rommel most often was Kutrzeba, in every one of their three meetings.", Says(rivals.Blocks[0].Paragraph!));
	}

	[Fact]
	public void A_units_history_says_in_whose_land_it_fought_each_battle_by_the_owner_as_it_began()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 500, polishLost: 1_000);
		Fight(state, 10, 2, won: true, germanLost: 500, polishLost: 1_000);
		// Taken after its battle: that battle was still fought in Polish land.
		CProvinceHands.ChangeOwner(state, state.Province(2), Ger);
		// Taken before its battle: that one in German land.
		CProvinceHands.ChangeOwner(state, state.Province(3), Ger);
		Fight(state, 20, 3, won: true, germanLost: 500, polishLost: 1_000);
		CWikiSection history = Page(state, EWikiKind.Unit, "1").Sections.Single(s => s.Heading == "History");
		Assert.Contains("It fought two battles in Poland (1939) and one in Germany (1939).", Text(history));
		Assert.StartsWith("Where it fought:", history.Hint);
	}

	[Fact]
	public void A_battle_leads_to_the_battles_between_its_countries_and_between_its_leading_commanders()
	{
		CGameState state = Game();
		Fight(state, 1, 1, won: true, germanLost: 500, polishLost: 1_000);
		int battle = new CWikiRecord(state, new CWikiWords(Localise)).AllBattles().Single();
		CWikiSection see = Page(state, EWikiKind.Battle, battle.ToString()).Sections.Single(s => s.Heading == "See also");
		Assert.Equal(new[] { "Battles between Germany and Poland", "Battles between Rommel and Kutrzeba" }, see.Blocks.Single().List!.Items.Select(Says));
		Assert.Equal(new CWikiAddress?[] { new CWikiAddress(EWikiKind.Versus, "country-GER-POL"), new CWikiAddress(EWikiKind.Versus, "leader-1-2") },
			see.Blocks.Single().List!.Items.Select(item => item.Single().Link));
	}
}
