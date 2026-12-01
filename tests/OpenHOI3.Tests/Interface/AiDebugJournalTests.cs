using System.Collections.Generic;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents.Journal;
using Xunit;

namespace OpenHOI3.Tests.Interface;

/// <summary>The AI debugger's decision journal as the window keeps it, and its words (<c>docs/aidebug.md</c>, section 5).</summary>
public sealed class AiDebugJournalTests
{
	private const int Headquarters = 11;
	private const int Other = 12;
	private const int Infantry = 101;
	private const int Panzer = 102;
	private const int Posen = 2;
	private const int Kalisz = 3;

	private static CJournalCandidate Candidate(long hour, int unit, EJournalCandidate outcome, long odds = 0, int headquarters = Headquarters)
	{
		return new CJournalCandidate(hour, headquarters, Kalisz, unit, Posen, 20_000, outcome, odds, 0, 0);
	}

	private static CJournalAttack Attack(long hour, EJournalAttackOutcome outcome, IReadOnlyList<int> sent, IReadOnlyList<int> supporting)
	{
		return new CJournalAttack(hour, Headquarters, Kalisz, 4, 4, true, false, 2, 800, 1650, 1100, 800, outcome, sent, supporting,
			new List<int>());
	}

	[Fact]
	public void The_journal_keeps_five_days_and_finds_an_agents_hours_and_entries_and_a_units_newest_first()
	{
		var journal = new CAiDebugJournal();
		journal.Add(new CJournalEntry[] { Candidate(10, Infantry, EJournalCandidate.Joined), Candidate(10, Panzer, EJournalCandidate.Worn) }, 10);
		journal.Add(new CJournalEntry[]
		{
			Candidate(13, Infantry, EJournalCandidate.OddsFell), Attack(13, EJournalAttackOutcome.Launched, new[] { Panzer }, new[] { Infantry }),
			Candidate(13, Panzer, EJournalCandidate.Joined, headquarters: Other),
		}, 13);
		Assert.Equal(new long[] { 10, 13 }, journal.Hours(Headquarters));
		Assert.Equal(new long[] { 13 }, journal.Hours(Other));
		Assert.Equal(2, journal.Of(Headquarters, 13).Count);
		// The newest first: the attack it supports, then its trial at 13, then its joining at 10.
		List<CJournalEntry> infantry = journal.OfUnit(Infantry);
		Assert.Equal(3, infantry.Count);
		Assert.IsType<CJournalAttack>(infantry[0]);
		Assert.Equal(10, infantry[2].Hour);
		// Five days on, the first hour is let go.
		journal.Add(new CJournalEntry[] { Candidate(10 + CAiDebugJournal.KeptHours + 1, Infantry, EJournalCandidate.Enough) },
			10 + CAiDebugJournal.KeptHours + 1);
		Assert.DoesNotContain(10L, journal.Hours(Headquarters));
	}

	[Fact]
	public void An_hour_is_dated_back_from_the_hour_now()
	{
		var date = new CDate(1939, 9, 2);
		Assert.Equal("1939.9.2 06:00", CAiDebugJournalText.When(30, 30, date, 6));
		Assert.Equal("1939.9.2 00:00", CAiDebugJournalText.When(24, 30, date, 6));
		Assert.Equal("1939.9.1 23:00", CAiDebugJournalText.When(23, 30, date, 6));
		Assert.Equal("1939.8.31 23:00", CAiDebugJournalText.When(-1, 30, date, 6));
	}

	[Fact]
	public void The_words_of_a_candidate_an_attack_a_weight_and_a_caller()
	{
		Assert.Equal("passed over: joining made the odds worse, 0.75", CAiDebugJournalText.Candidate(Candidate(1, Infantry, EJournalCandidate.OddsFell, 750)));
		Assert.Equal("not a candidate: held back", CAiDebugJournalText.Candidate(Candidate(1, Infantry, EJournalCandidate.HeldBack)));
		Assert.False(CAiDebugJournalText.WasCandidate(EJournalCandidate.ReservedForTransport));
		Assert.True(CAiDebugJournalText.WasCandidate(EJournalCandidate.AlreadyGoing));
		Assert.Equal("supports", CAiDebugJournalText.CandidateShort(EJournalCandidate.JoinedMustStay));
		Assert.Equal(">10", CAiDebugJournalText.OddsShort(100_000));
		Assert.Equal("1.65", CAiDebugJournalText.OddsShort(1650));
		var target = new CJournalTarget(1, Headquarters, Kalisz, 1240_000, 1, 4, new[]
		{
			new CJournalPart(EJournalWeightPart.Ramp, 500_000), new CJournalPart(EJournalWeightPart.Routes, 1000_000),
			new CJournalPart(EJournalWeightPart.DeadEndCut, -260_000),
		}, EJournalDrop.None);
		Assert.Equal("1240 = distance ramp 500 + hostile routes 1000 - dead end, cut 260", CAiDebugJournalText.Weight(target));
		Assert.Equal("the line (CLineFill.SendEach)", CAiDebugJournalText.By("CLineFill.SendEach"));
		Assert.Equal("CSomethingNew.Do", CAiDebugJournalText.By("CSomethingNew.Do"));
		string about = CAiDebugJournalText.AboutUnit(Attack(1, EJournalAttackOutcome.Launched, new[] { Panzer }, new[] { Infantry }), Infantry,
			province => "P" + province);
		Assert.Equal("attack on P3 launched at odds 1.65 against 1.10: supports", about);
	}

	[Fact]
	public void The_commitment_the_garrisons_the_line_and_the_pulls_in_words_and_found_by_their_unit()
	{
		Assert.Equal("held back by the test - strength 0.55 against 0.6, organisation 0.9 against 0.3",
			CAiDebugJournalText.Commitment(new CJournalCommitment(1, Headquarters, Infantry, EJournalCommit.HeldBackByTest, 550, 900, 600, 0f)));
		Assert.Equal("detached to the reserve: the highest score of the committed - score 2.25",
			CAiDebugJournalText.Commitment(new CJournalCommitment(1, Headquarters, Infantry, EJournalCommit.Detached, 0, 0, 0, 2.25f)));
		Assert.StartsWith("marked a garrison", CAiDebugJournalText.Garrison(EJournalGarrison.Marked));
		var line = new CJournalLine(1, Headquarters, Infantry, Posen, Posen, EJournalLine.Sent, Kalisz,
			new[] { new CJournalKey(Kalisz, 12.5f), new CJournalKey(Posen, 40.25f) });
		Assert.Equal("line: sent to P3, the lowest key it can reach", CAiDebugJournalText.Line(line, province => "P" + province));
		Assert.Equal("P3 12.5*, P2 40.25", CAiDebugJournalText.Keys(line.Keys, line.To, province => "P" + province));
		var pull = new CJournalPull(1, Headquarters, Kalisz, 3, 1, 0.5f, new[] { new CJournalKey(Panzer, 4f) }, 0, new[] { Infantry });
		Assert.Equal("P3 wants 3, has 1: nobody could come - reserves sent: U101", CAiDebugJournalText.Pull(pull, province => "P" + province, unit => "U" + unit));
		var journal = new CAiDebugJournal();
		journal.Add(new CJournalEntry[] { line, pull, new CJournalGarrison(1, Headquarters, Panzer, EJournalGarrison.Kept) }, 1);
		Assert.Equal(2, journal.OfUnit(Infantry).Count);
		Assert.Single(journal.OfUnit(Panzer));
		Assert.Equal("sent from the reserve to P3, short of 2", CAiDebugJournalText.AboutUnit(pull, Infantry, province => "P" + province));
	}

	[Fact]
	public void The_game_side_journal_takes_what_was_written_and_wants_its_own_country_alone()
	{
		var journal = new CAiJournal(new OpenHOI3.Sim.Countries.CCountryTag("GER"));
		journal.Write(Candidate(1, Infantry, EJournalCandidate.Joined));
		Assert.Single(journal.Take());
		Assert.Empty(journal.Take());
		Assert.True(journal.Wants(new OpenHOI3.Sim.Countries.CCountry { Tag = new("GER"), Name = "", DefinitionFile = "" }));
		Assert.False(journal.Wants(new OpenHOI3.Sim.Countries.CCountry { Tag = new("FRA"), Name = "", DefinitionFile = "" }));
		Assert.Equal("CLandAttack.Attack", CAiJournal.By(@"C:\src\lib\OpenHOI3.Sim\Agents\CLandAttack.cs", "Attack"));
	}
}
