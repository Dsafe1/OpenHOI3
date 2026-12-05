using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Notes;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// The final review of the Wiki (4 December 2026): a country's posts held only while it stood - begun at its forming,
/// ended at its annexation; a paper's run from its country's forming, and its own annexation printed; a war the record
/// never saw start begun as it began; a date the calendar has not, no date; an article's name that reads as a day; a
/// past page's fold led to its day; the foot found in a page; and a battle in which nobody fell, not graded close.
/// </summary>
public class WikiFinalReviewTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Vic = new("VIC");

	private static string Localise(string key) => key switch
	{
		"GER" => "Germany",
		"GER_ADJ" => "German",
		"POL" => "Poland",
		"POL_ADJ" => "Polish",
		"VIC" => "Vichy France",
		"VIC_ADJ" => "Vichy French",
		"head_of_state" => "Head of State",
		"BATTLE_OF" => "Battle of",
		"LAND_RANK1" => "Maj. General",
		_ => key,
	};

	private static long Hour(int year, int month, int day) => (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay;

	private static string Says(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => r.Text));

	private static string Text(CWikiSection section) => string.Join("\n", section.Blocks.Select(b => Says(b.Paragraph ?? new())));

	/// <summary>
	/// The record from 1 January 1936, the game on 1 January 1942: Poland's head of state Moscicki at the start, Paderewski
	/// from 1 June 1938, Poland annexed by Germany on 1 October 1939 - and the game choosing it another head of state,
	/// Wieniawa, on 6 November 1941, as it goes on doing for a country gone; Vichy France formed in play on 7 March 1940,
	/// with Petain at its head ever since; and a war of Italy's and Ethiopia's under way as the record began, its first
	/// battle told on 3 January 1936.
	/// </summary>
	private static (CGameState State, CWiki Wiki) World()
	{
		var state = new CGameState(new CDate(1936, 1, 1),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) { Owner = Ger, Controller = Ger },
				new CProvince(2, "Warszawa", isSea: false) { Owner = Ger, Controller = Ger }, new CProvince(3, "Casablanca", isSea: false) { Owner = Vic, Controller = Vic },
			},
			new[]
			{
				new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "", Capital = 1 },
				new CCountry { Tag = Pol, Name = "Poland", DefinitionFile = "" },
				new CCountry { Tag = Vic, Name = "Vichy France", DefinitionFile = "", Capital = 3 },
			})
		{
			GovernmentPositions = new[] { new CGovernmentPosition("head_of_state", 1, false) },
		};
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Wars.Add(new CWar("Second Italo-Abyssinian War"));
		CCountry poland = state.Country(Pol)!, vichy = state.Country(Vic)!, germany = state.Country(Ger)!;
		foreach (var (id, name) in new[] { (1, "Ignacy Moscicki"), (2, "Ignacy Jan Paderewski"), (3, "Boleslaw Wieniawa-Dlugoszowski") })
		{
			poland.Ministers[id] = new CMinister(id, name);
		}
		poland.Government["head_of_state"] = poland.Ministers[3];
		vichy.Ministers[10] = new CMinister(10, "Phillipe Petain");
		vichy.Government["head_of_state"] = vichy.Ministers[10];
		germany.Ministers[20] = new CMinister(20, "Adolf Hitler");
		germany.Government["head_of_state"] = germany.Ministers[20];
		state.Playthrough.Start(state);

		CPlaythrough record = state.Playthrough;
		int Of(string text) => record.Texts.Of(text);
		void Row(string table, long hour, params int[] figures) => record.TableNamed(table)!.Add(hour, figures);
		int ger = Of("GER"), pol = Of("POL"), vic = Of("VIC");
		Row("minister", Hour(1938, 6, 1), pol, Of("head_of_state"), 2, 1);
		Row("province_owner", Hour(1939, 10, 1), 2, pol, ger, 0);
		Row("annexed", Hour(1939, 10, 1), pol, ger);
		Row("province_owner", Hour(1940, 3, 7), 3, Of("FRA"), vic, 0);
		Row("minister", Hour(1941, 11, 6), pol, Of("head_of_state"), 3, 2);
		Row("battle_ended", Hour(1936, 1, 3), 1, (int)ECombatKind.Land, 1, 0, 0, 1, 0, 0, 1, 0, 0, 0);
		state.SetClock(Hour(1942, 1, 1));
		return (state, new CWiki(Localise));
	}

	private static CWikiPage Page(CGameState state, CWiki wiki, string address) => wiki.Page(state, CWikiAddress.Parse(address)!.Value)!;

	[Fact]
	public void An_annexed_countrys_terms_end_at_its_annexation_and_the_games_later_choice_is_none_of_them()
	{
		(CGameState state, CWiki wiki) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var terms = CWikiOffices.Holders(r, state.Country(Pol)!, "head_of_state");
		Assert.Equal(new[] { new CWikiTerm(1, -1, Hour(1938, 6, 1)), new CWikiTerm(2, Hour(1938, 6, 1), Hour(1939, 10, 1)) }, terms);

		CWikiPage office = Page(state, wiki, "wiki://office/POL-head_of_state");
		Assert.Contains("has had two holders", Says(office.Lead));
		Assert.Contains("Ignacy Jan Paderewski was the last to hold it, from 1 June 1938 to 1 October 1939.", Says(office.Lead));
		Assert.DoesNotContain(office.Sections.SelectMany(s => s.Blocks).SelectMany(b => b.Table?.Rows ?? new()).SelectMany(row => row.Cells), cell => Says(cell).StartsWith("-", StringComparison.Ordinal));

		// The politician chosen after the annexation held no post of Poland's; the one before it last served until it.
		Assert.Contains("has held no post", Says(Page(state, wiki, "wiki://minister/POL-3").Lead));
		CWikiPage paderewski = Page(state, wiki, "wiki://minister/POL-2");
		Assert.Contains("who last served as its head of state until 1 October 1939", Says(paderewski.Lead));
		Assert.DoesNotContain(paderewski.Infobox, row => row.Label == "Succeeded by");
	}

	[Fact]
	public void A_country_formed_in_play_holds_its_posts_and_prints_its_paper_from_its_forming()
	{
		(CGameState state, CWiki wiki) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		Assert.Equal(Hour(1940, 3, 7), r.Formed("VIC"));
		Assert.Equal(-1, r.Formed("GER"));
		Assert.Equal(-1, r.Formed("POL"));
		Assert.Equal(new[] { new CWikiTerm(10, Hour(1940, 3, 7), -1) }, CWikiOffices.Holders(r, state.Country(Vic)!, "head_of_state"));
		Assert.True(CWikiOffices.FirstKnown(r, state.Country(Vic)!, CWikiOffices.Holders(r, state.Country(Vic)!, "head_of_state")[0]));

		CWikiPage office = Page(state, wiki, "wiki://office/VIC-head_of_state");
		Assert.Contains("Phillipe Petain has held it since 7 March 1940.", Says(office.Lead));

		// Its paper's first issue is the first dated on or after its forming, and covers the days from it.
		CWikiPage first = Page(state, wiki, "wiki://paper/VIC/1936-02-01");
		Assert.Equal("wiki://paper/VIC/1940-03-11", first.Address.ToString());
		Assert.Contains("No. 1 · 7–11 March 1940", Says(first.From));
		// A paper of the record's start covers its days from the record's first - its first row, each country's capital as
		// the record began on 1 January - not before it.
		Assert.Contains("No. 1 · 1–4 January 1936", Says(Page(state, wiki, "wiki://paper/GER/1936-01-01").From));
	}

	[Fact]
	public void A_paper_prints_its_own_countrys_annexation()
	{
		(CGameState state, CWiki wiki) = World();
		CWikiPage last = Page(state, wiki, "wiki://paper/POL");
		Assert.Equal("wiki://paper/POL/1939-10-01", last.Address.ToString());
		string front = Text(last.Sections.First());
		Assert.Contains("annexed", front, StringComparison.OrdinalIgnoreCase);
		Assert.DoesNotContain("No news", front, StringComparison.Ordinal);
	}

	[Fact]
	public void A_war_the_record_never_saw_start_was_begun_as_the_record_began()
	{
		(CGameState state, _) = World();
		var r = new CWikiRecord(state, new CWikiWords(Localise), CWikiAsOf.Hour(new CDate(1936, 1, 2).DayNumber));
		Assert.True(CWikiAsOf.WarBegun(r, 1));
		Assert.Equal(1, CWikiAsOf.Wars(r));

		// A record that kept no war's start at all, as one begun before it did: a war begun in play by its first joining -
		// Spain's on 14 February 1937 - and one whose first row is a leaving, Italy's, under way as the record began.
		state.Wars.Add(new CWar("Spanish Civil War"));
		CPlaythrough record = state.Playthrough;
		record.TableNamed("war_side")!.Add(Hour(1936, 4, 20), 1, record.Texts.Of("ETH"), 0, 0, 4, record.Texts.Of("ITA"));
		record.TableNamed("war_side")!.Add(Hour(1937, 2, 14), 2, record.Texts.Of("SPR"), 1, 1, 0, 0);
		var before = new CWikiRecord(state, new CWikiWords(Localise), CWikiAsOf.Hour(new CDate(1936, 6, 1).DayNumber));
		var after = new CWikiRecord(state, new CWikiWords(Localise), CWikiAsOf.Hour(new CDate(1937, 3, 1).DayNumber));
		Assert.True(CWikiAsOf.WarBegun(before, 1));
		Assert.False(CWikiAsOf.WarBegun(before, 2));
		Assert.True(CWikiAsOf.WarBegun(after, 2));
	}

	[Fact]
	public void A_sieges_history_is_its_pockets()
	{
		(CGameState state, _) = World();
		CPlaythrough record = state.Playthrough;
		record.TableNamed("pocket_started")!.Add(Hour(1939, 9, 20), 5, record.Texts.Of("POL"), record.Texts.Of("GER"), 0, 2, 3, 2, 20000, 0, (int)Hour(1939, 9, 13));
		record.TableNamed("pocket_ended")!.Add(Hour(1939, 10, 1), 5, 2, 3, 2, 20000);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var siege = CWikiHistoryPage.Hours(r, new CWikiAddress(EWikiKind.Siege, "5")).ToList();
		Assert.Equal(new[] { Hour(1939, 9, 20), Hour(1939, 10, 1) }, siege.Order());
		Assert.Equal(CWikiHistoryPage.Hours(r, new CWikiAddress(EWikiKind.Pocket, "5")).Order(), siege.Order());
	}

	[Fact]
	public void A_day_the_calendar_has_not_is_no_date()
	{
		Assert.Null(CWikiAsOf.Split("wiki://country/GER@1938-02-31"));
		Assert.Null(CWikiAsOf.Split("wiki://country/GER@1940-02-29"));
		Assert.NotNull(CWikiAsOf.Split("wiki://country/GER@1938-02-28"));
		Assert.Equal(0, CWikiAddress.Parse("wiki://country/GER@1938-02-31")!.Value.AsOfDay);
	}

	[Fact]
	public void An_articles_name_may_not_end_in_a_day()
	{
		var w = new CWikiWords(Localise);
		var notes = new CPlayerNotes();
		Assert.NotNull(CWikiNotes.NameProblem(w, notes, "Diary@1940-05-10"));
		Assert.NotNull(CWikiNotes.NameProblem(w, notes, "Plans @1940-5-1 "));
		Assert.Null(CWikiNotes.NameProblem(w, notes, "Diary of 1940"));
		Assert.Null(CWikiNotes.NameProblem(w, notes, "Diary@home"));
	}

	[Fact]
	public void A_past_pages_fold_is_led_to_its_day_and_the_foot_is_found_and_numbered()
	{
		var page = new CWikiPage(new CWikiAddress(EWikiKind.Country, "GER"), "Germany");
		var fold = new CWikiFold { Label = "1938", Link = CWikiAddress.OfYear(1938) };
		fold.Blocks.Add(new CWikiBlock { Paragraph = CWikiLinks.Plain("Anschluss") });
		var section = new CWikiSection("History");
		section.Blocks.Add(new CWikiBlock { Fold = fold });
		page.Sections.Add(section);
		var navbox = new CWikiFold { Label = "Government of Germany" };
		navbox.Blocks.Add(new CWikiBlock { Paragraph = CWikiLinks.Plain("Cabinet of Rudolf Hess") });
		page.Footer.Add(new CWikiBlock { Fold = navbox });

		int day = new CDate(1938, 3, 9).DayNumber;
		CWikiAsOf.Date(page, day);
		Assert.Equal(day, fold.Link!.Value.AsOfDay);

		Assert.Contains(navbox, CWikiFind.Parts(page).Keys);
		Assert.True(CWikiFind.Parts(page)[navbox] > CWikiFind.Parts(page)[fold]);
		Assert.NotEmpty(CWikiFind.Find(page, "Rudolf Hess"));
	}

	// ---- A battle in which nobody fell ------------------------------------------------------------------------------

	private static CGameState Front()
	{
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 1; i <= 4; i++)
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

	private static void Fight(CGameState state, int day, int place, bool won, long germanLost, long polishLost)
	{
		long start = state.TotalHours - state.TotalHours % 24 + day * 24L + 1;
		To(state, start);
		var fight = new CCombat(place, ECombatKind.Land);
		fight.Attacker.Add(U(state, 1));
		fight.Defender.Add(U(state, 2));
		state.Combats.Add(fight);
		foreach ((CUnit firing, CSubUnit target, long strength) in new[] { (U(state, 2), U(state, 1).SubUnits[0], germanLost), (U(state, 1), U(state, 2).SubUnits[0], polishLost) })
		{
			if (strength == 0)
			{
				continue;
			}
			CUnit unit = target.Unit!;
			CDamageTrace.ShotAtUnit(state, fight, firing, unit, strength, 1000);
			target.Strength = new CFixedPoint(target.Strength.Raw - strength);
			CDamageTrace.SettledUnit(state, fight, unit, strength, 1000, target.Strength.Raw + strength, target.Organisation.Raw, target.Strength.Raw, target.Organisation.Raw);
			CStrengthTrace.Lost(state, target, strength, ELossCause.Combat, fight);
		}
		To(state, start + 5);
		fight.IsConcluded = true;
		fight.AttackerLost = !won;
		state.Playthrough.BattleEnded(state, fight);
		state.Combats.Remove(fight);
		To(state, start + 6);
	}

	[Fact]
	public void A_victory_in_which_nobody_fell_is_not_graded_close()
	{
		CGameState state = Front();
		Fight(state, 1, 1, won: true, germanLost: 0, polishLost: 0);
		Fight(state, 10, 2, won: true, germanLost: 5_000, polishLost: 5_400);
		// Past the second battle's lull: until then another engagement there would be the same battle, not yet graded.
		To(state, state.TotalHours + CWikiRecord.SameBattleHours);
		var r = new CWikiRecord(state, new CWikiWords(Localise));
		var battles = r.AllBattles().OrderBy(b => r.Eng(b).Start).ToList();
		Assert.Equal(new[] { EWikiGrade.None, EWikiGrade.Close }, battles.Select(b => CWikiBattleGrade.Of(r, b)));
		Assert.Equal("German victory", CWikiBattleGrade.Result(r, battles[0], new CWikiCamp("German", "Germany", "Germany", false)));
	}
}
