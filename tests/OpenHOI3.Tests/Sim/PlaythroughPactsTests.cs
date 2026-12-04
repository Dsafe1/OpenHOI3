using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Sim;

/// <summary>
/// The playthrough record's pacts and what a war's end gave (<c>docs/mechanics/playthrough.md</c>, sections 2 and 3): the
/// pacts standing as the record begins told as such, with their own start; a pact made, broken by a declaration of war and
/// ended, at the hour it happened in; one changed between hours told at the next after a save and a load as without them;
/// a war goal enforced at a capitulation and what it did; a peace and the land it gave; a government going into exile and
/// coming home; and a save recorded before pacts were kept, its standing pacts told at the load.
/// </summary>
public class PlaythroughPactsTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Pol = new("POL");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Fra = new("FRA");
	private static readonly CCountryTag Eng = new("ENG");

	/// <summary><see cref="WarTests.World"/> as an enhanced game, recorded from now: France guarantees Poland, Poland and Britain allied.</summary>
	private static CGameState Recorded(Action<CGameState>? before = null)
	{
		CGameState state = WarTests.World();
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		before?.Invoke(state);
		state.Playthrough.Start(state);
		return state;
	}

	private static CPlaythroughTable T(CGameState state, string name) => state.Playthrough.TableNamed(name)!;

	private static string Text(CGameState state, CPlaythroughTable table, int row, string column) =>
		state.Playthrough.Texts.Text(table[row, table.ColumnOf(column)]);

	private static int Figure(CPlaythroughTable table, int row, string column) => table[row, table.ColumnOf(column)];

	/// <summary>Each pact row: its hour, kind, countries, made and since.</summary>
	private static List<(long Hour, EPact Kind, string Country, string Other, int Made, int Since)> Pacts(CGameState state)
	{
		CPlaythroughTable pact = T(state, "pact");
		return Enumerable.Range(0, pact.Count).Select(row => ((long)pact.Hours[row], (EPact)Figure(pact, row, "pact"), Text(state, pact, row, "country"),
			Text(state, pact, row, "other"), Figure(pact, row, "made"), Figure(pact, row, "since"))).ToList();
	}

	private static void Hour(CGameState state)
	{
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
	}

	/// <summary>Every row of every table, its texts as texts.</summary>
	private static List<string> Rows(CGameState state)
	{
		var rows = new List<string>();
		foreach (CPlaythroughTable table in state.Playthrough.Tables)
		{
			for (int row = 0; row < table.Count; row++)
			{
				rows.Add(table.Name + " " + table.Hours[row] + ": " + string.Join(",", Enumerable.Range(0, table.Columns.Length)
					.Select(c => table.IsText[c] ? state.Playthrough.Texts.Text(table[row, c]) : table[row, c].ToString())));
			}
		}
		return rows;
	}

	private static string Save(CGameState state)
	{
		var writer = new CSaveTextWriter();
		CSavePlaythrough.Write(writer, state);
		return writer.Text;
	}

	/// <summary>The save read into a game made as the saved one, at its hour: forgotten, read, and the record started.</summary>
	private static CGameState Load(string save, long hour, Action<CGameState> asSaved)
	{
		CGameState loaded = WarTests.World();
		loaded.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		while (loaded.TotalHours < hour)
		{
			loaded.AdvanceOneHour();
		}
		asSaved(loaded);
		loaded.Playthrough.Clear();
		var report = new CSaveReport();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), report);
		Assert.Empty(report.UnreadKeys);
		loaded.Playthrough.Start(loaded);
		return loaded;
	}

	[Fact]
	public void The_pacts_standing_as_the_record_begins_are_told_as_standing_with_their_own_start()
	{
		long signed = new CDate(1934, 1, 26).DayNumber * (long)CGameState.HoursPerDay;
		CGameState state = Recorded(s => s.Naps.Add(new CNap(Pol, Ger, signed)));
		long start = state.TotalHours;

		// An alliance's and a NAP's two in tag order; a guarantee's the guarantor first. None keeps a start but the NAP.
		Assert.Equal(new[]
		{
			(start, EPact.Alliance, "ENG", "POL", CPlaythroughPacts.Standing, 0),
			(start, EPact.NonAggression, "GER", "POL", CPlaythroughPacts.Standing, (int)signed),
			(start, EPact.Guarantee, "FRA", "POL", CPlaythroughPacts.Standing, 0),
		}, Pacts(state));

		// Nothing more while nothing changes.
		Hour(state);
		Assert.Equal(3, Pacts(state).Count);
	}

	[Fact]
	public void A_pact_made_and_one_broken_by_a_declaration_of_war_are_told_at_the_hour_they_happened_in()
	{
		CGameState state = Recorded();
		Hour(state);
		new COfferCommand(new COffer(EOfferKind.NonAggressionPact, Ger, Ita, EOfferStage.Accepted, true, state.TotalHours)).Execute(state);
		CGameState.Status(state.Country(Ger)!, state.Country(Ita)!).HasMilitaryAccess = true;
		Hour(state);
		long made = state.TotalHours;
		// The declaration as it takes effect, the NAP's breaking past whatever gate the offer has.
		Assert.NotNull(CDeclarations.Apply(state, state.Country(Ger)!, state.Country(Ita)!, true, new CWarGoal(state.CasusBelliTypes[1], Ger, Ita)));
		Hour(state);
		long broken = state.TotalHours;

		var rows = Pacts(state).Skip(2).ToList();
		Assert.Equal(new[]
		{
			(made, EPact.NonAggression, "GER", "ITA", 1),
			(made, EPact.MilitaryAccess, "GER", "ITA", 1),
			(broken, EPact.NonAggression, "GER", "ITA", 0),
			(broken, EPact.MilitaryAccess, "GER", "ITA", 0),
		}, rows.Select(r => (r.Hour, r.Kind, r.Country, r.Other, r.Made)));
		// A NAP keeps its start, told with its making and its end; access keeps none.
		Assert.Equal(new[] { true, false, true, false }, rows.Select(r => r.Since > 0));
	}

	/// <summary>While paused: Germany given access to Italy, and France's guarantee of Poland ended.</summary>
	private static void BetweenHours(CGameState state)
	{
		CGameState.Status(state.Country(Ger)!, state.Country(Ita)!).HasMilitaryAccess = true;
		state.Guarantees.Clear();
	}

	[Fact]
	public void A_pact_changed_between_hours_is_told_at_the_next_hour_after_a_load_as_without_one()
	{
		CGameState straight = Recorded();
		Hour(straight);
		BetweenHours(straight);
		CPlaythroughOpenHour open = straight.Playthrough.OpenHour(straight);
		Assert.Equal(new[] { (EPact.MilitaryAccess, "GER", "ITA", false), (EPact.Guarantee, "FRA", "POL", true) },
			open.Pacts.Select(p => (p.Kind, p.Country, p.Other, p.Seen)).OrderBy(p => p.Item4));
		string save = Save(straight);
		CGameState loaded = Load(save, straight.TotalHours, BetweenHours);
		Assert.Equal(save, Save(loaded));

		Hour(straight);
		Hour(loaded);
		Assert.Equal(Rows(straight), Rows(loaded));
		Assert.Equal(2, Pacts(loaded).Count(p => p.Made != CPlaythroughPacts.Standing));
	}

	[Fact]
	public void A_save_recorded_before_pacts_were_kept_tells_its_standing_pacts_at_the_load()
	{
		CGameState straight = Recorded();
		Hour(straight);
		// The block as an older engine wrote it: no pact rows, and no hour they were kept from.
		CGameState trimmed = Load(Save(straight), straight.TotalHours, _ => { });
		Assert.NotEmpty(Pacts(trimmed));
		T(trimmed, "pact").Clear();
		trimmed.Playthrough.Pacts.Reopen(-1);
		string without = Save(trimmed);
		Assert.DoesNotContain("pact=", without, StringComparison.Ordinal);
		Assert.DoesNotContain("pacts_kept=", without, StringComparison.Ordinal);

		CGameState loaded = Load(without, straight.TotalHours, _ => { });
		Assert.Equal(new[] { (EPact.Alliance, CPlaythroughPacts.Standing), (EPact.Guarantee, CPlaythroughPacts.Standing) },
			Pacts(loaded).Select(p => (p.Kind, p.Made)));
		Assert.All(Pacts(loaded), p => Assert.Equal(loaded.TotalHours, p.Hour));
		Assert.Equal(loaded.TotalHours, loaded.Playthrough.Pacts.KeptFrom);

		// A save of this engine's from before the hour was written: read from its first pact told standing.
		string written = Save(straight).Replace("pacts_kept=", "unused_kept=", StringComparison.Ordinal);
		Assert.Equal(straight.Playthrough.Pacts.KeptFrom, LoadUnchecked(written, straight.TotalHours).Playthrough.Pacts.KeptFrom);
	}

	[Fact]
	public void A_record_with_no_pact_standing_as_it_began_keeps_them_from_then_over_a_save()
	{
		CGameState state = Recorded(s =>
		{
			s.Alliances.Clear();
			s.Guarantees.Clear();
			s.Country(new CCountryTag("LIT"))!.Overlord = null;
		});
		long began = state.TotalHours;
		Hour(state);
		Assert.Empty(Pacts(state));
		Assert.Equal(began, state.Playthrough.Pacts.KeptFrom);
		string saved = Save(state);
		Assert.Contains("pacts_kept=" + began, saved, StringComparison.Ordinal);

		// Loaded, nothing is told standing at the load, and a pact made after is told made.
		CGameState loaded = Load(saved, state.TotalHours, s =>
		{
			s.Alliances.Clear();
			s.Guarantees.Clear();
			s.Country(new CCountryTag("LIT"))!.Overlord = null;
		});
		Assert.Equal(began, loaded.Playthrough.Pacts.KeptFrom);
		Hour(loaded);
		Assert.Empty(Pacts(loaded));
		loaded.Guarantees.Add(new CGuarantee(Fra, Pol, loaded.TotalHours));
		Hour(loaded);
		Assert.Equal(new[] { (EPact.Guarantee, 1) }, Pacts(loaded).Select(p => (p.Kind, p.Made)));
	}

	/// <summary>The save read as <see cref="Load"/> reads it, a key it does not know allowed.</summary>
	private static CGameState LoadUnchecked(string save, long hour)
	{
		CGameState loaded = WarTests.World();
		loaded.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		while (loaded.TotalHours < hour)
		{
			loaded.AdvanceOneHour();
		}
		loaded.Playthrough.Clear();
		CSavePlaythrough.Read(loaded, ClausewitzParser.Parse(save).Children.Single(node => node.Key == CSavePlaythrough.Key), new CSaveReport());
		return loaded;
	}

	/// <summary>Poland attacking France, the two alone.</summary>
	private static (CGameState State, CWar War) PolandAgainstFrance(bool annexes = false)
	{
		CGameState state = Recorded(s =>
		{
			s.Alliances.Clear();
			s.Guarantees.Clear();
			s.Country(new CCountryTag("LIT"))!.Overlord = null;
			if (annexes)
			{
				s.CasusBelliTypes[1].PeaceOptions.Add(CWarGoalEnforcement.Annex);
			}
		});
		var war = new CWar("test");
		state.Wars.Add(war);
		CWarSides.Join(state, war, Pol, attacking: true);
		CWarSides.Join(state, war, Fra, attacking: false);
		return (state, war);
	}

	[Fact]
	public void A_war_goal_enforced_at_a_capitulation_is_told_with_what_it_did()
	{
		(CGameState state, CWar war) = PolandAgainstFrance(annexes: true);
		CCountry france = state.Country(Fra)!;

		CCapitulation.Capitulate(state, france, state.Country(Pol)!);

		CPlaythroughTable goals = T(state, "war_goal");
		Assert.Equal(1, goals.Count);
		// No goal of the war's passed: a conquer of the victor's made up, annexing France, its one province going to its holder.
		Assert.Equal((1, "POL", "FRA", "conquer", 1, 1, 1, 0, 0, 1, "", ""), (Figure(goals, 0, "war"), Text(state, goals, 0, "actor"),
			Text(state, goals, 0, "country"), Text(state, goals, 0, "type"), Figure(goals, 0, "unasked"), Figure(goals, 0, "peace"),
			Figure(goals, 0, "annexed"), Figure(goals, 0, "exiled"), Figure(goals, 0, "puppet"), Figure(goals, 0, "provinces"),
			Text(state, goals, 0, "region"), Text(state, goals, 0, "third")));
	}

	[Fact]
	public void A_war_goal_of_the_war_s_own_is_told_as_asked()
	{
		(CGameState state, CWar war) = PolandAgainstFrance();
		war.Goals[Pol] = new List<CWarGoal> { new(state.CasusBelliTypes[2], Pol, Fra) };
		state.CasusBelliTypes[2].PeaceOptions.Add(CWarGoalEnforcement.MakePuppet);

		CCapitulation.Capitulate(state, state.Country(Fra)!, state.Country(Pol)!);

		CPlaythroughTable goals = T(state, "war_goal");
		Assert.Equal(("puppet", 0, 1, 0), (Text(state, goals, 0, "type"), Figure(goals, 0, "unasked"), Figure(goals, 0, "puppet"), Figure(goals, 0, "annexed")));
	}

	[Fact]
	public void A_peace_is_told_with_who_offered_it_and_the_land_it_gave()
	{
		(CGameState state, CWar _) = PolandAgainstFrance();
		CProvince paris = state.Province(4);
		paris.Controller = Pol;
		paris.Cores.Add(Pol);

		CPeace.Apply(state, new COffer(EOfferKind.Peace, Fra, Pol, EOfferStage.Accepted, true, state.TotalHours), state.Country(Fra)!, state.Country(Pol)!);

		CPlaythroughTable peace = T(state, "peace");
		Assert.Equal(1, peace.Count);
		Assert.Equal((1, "FRA", "POL", 1), (Figure(peace, 0, "war"), Text(state, peace, 0, "actor"), Text(state, peace, 0, "recipient"),
			Figure(peace, 0, "provinces")));
	}

	[Fact]
	public void A_government_going_into_exile_and_coming_home_is_told_each_time()
	{
		CGameState state = Recorded();
		CCountry poland = state.Country(Pol)!;

		CExile.Enter(state, poland);
		CExile.Enter(state, poland);
		CExile.Leave(state, poland);

		CPlaythroughTable exile = T(state, "exile");
		Assert.Equal(new[] { ("POL", 1), ("POL", 0) },
			Enumerable.Range(0, exile.Count).Select(row => (Text(state, exile, row, "country"), Figure(exile, row, "entered"))));
	}

	[Fact]
	public void A_faithful_game_tells_no_pact()
	{
		CGameState state = WarTests.World();
		state.Playthrough.Start(state);
		Hour(state);
		CExile.Enter(state, state.Country(Pol)!);
		Assert.Equal(0, state.Playthrough.Rows);
	}
}
