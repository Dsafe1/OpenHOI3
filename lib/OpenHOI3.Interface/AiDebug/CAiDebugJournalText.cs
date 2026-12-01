using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents.Journal;

namespace OpenHOI3.Interface.AiDebug;

/// <summary>
/// The AI debugger's words for its decision journal (<c>docs/aidebug.md</c>, section 5): each entry as a line, each outcome,
/// test and weight's part in words, and the short words written on the map. In English, as the rest of the debugger.
/// </summary>
public static class CAiDebugJournalText
{
	/// <summary>When an hour of the game was, from the hour now and its date: <c>1939.9.2 14:00</c>.</summary>
	public static string When(long hour, long nowHour, CDate nowDate, int nowHourOfDay)
	{
		long fromMidnight = nowHourOfDay - (nowHour - hour);
		int days = (int)Math.Floor(fromMidnight / 24.0);
		long ofDay = fromMidnight - days * 24L;
		return nowDate.AddDays(days) + " " + ofDay.ToString("00", CultureInfo.InvariantCulture) + ":00";
	}

	/// <summary>A figure of odds in thousandths, to two places.</summary>
	public static string Odds(long odds) => (odds / 1000m).ToString("0.00", CultureInfo.InvariantCulture);

	/// <summary>Odds as the map writes them: to two places, and ten or more as <c>&gt;10</c>, where every bar is long passed.</summary>
	public static string OddsShort(long odds) => odds >= 10_000 ? ">10" : Odds(odds);

	/// <summary>What became of a unit beside a target, in words; the figures where the test asked them.</summary>
	public static string Candidate(CJournalCandidate entry) => entry.Outcome switch
	{
		EJournalCandidate.BoundForEnemy => "not a candidate: bound for enemy land",
		EJournalCandidate.BoundGarrison => "not a candidate: a garrison, bound elsewhere",
		EJournalCandidate.BoundOtherAgent => "not a candidate: another agent's, bound elsewhere",
		EJournalCandidate.MayNotAttack => "not a candidate: the target may not be attacked",
		EJournalCandidate.HoldingGround => "not a candidate: holding its ground in a battle",
		EJournalCandidate.HeldBack => "not a candidate: held back",
		EJournalCandidate.ReservedForTransport => "not a candidate: reserved for a sealift",
		EJournalCandidate.AlreadyGoing => "passed over: already bound for it",
		EJournalCandidate.AttackDelay => "passed over: its attack delay runs, and the target is defended",
		EJournalCandidate.Retreating => "passed over: retreating",
		EJournalCandidate.Reserved => "passed over: reserved for a sealift",
		EJournalCandidate.Enough => "passed over: the odds, " + Odds(entry.Odds) + ", reach the bar already, and more than one enemy is beside it",
		EJournalCandidate.Worn => "passed over: worn - strength " + CAiDebugText.Thousandths(entry.Strength) + ", organisation "
			+ CAiDebugText.Thousandths(entry.Organisation) + ", under the stance's bars",
		EJournalCandidate.OddsFell => "passed over: joining made the odds worse, " + Odds(entry.Odds),
		EJournalCandidate.Joined => "joined, to march in: odds " + Odds(entry.Odds),
		EJournalCandidate.JoinedMustStay => "joined, but must stay and support: odds " + Odds(entry.Odds),
		_ => entry.Outcome.ToString(),
	};

	/// <summary>The word on the map beside a candidate's line.</summary>
	public static string CandidateShort(EJournalCandidate outcome) => outcome switch
	{
		EJournalCandidate.AlreadyGoing => "going",
		EJournalCandidate.AttackDelay => "delay",
		EJournalCandidate.Retreating => "retreat",
		EJournalCandidate.Reserved or EJournalCandidate.ReservedForTransport => "sealift",
		EJournalCandidate.Enough => "enough",
		EJournalCandidate.Worn => "worn",
		EJournalCandidate.OddsFell => "odds",
		EJournalCandidate.Joined => "joins",
		EJournalCandidate.JoinedMustStay => "supports",
		EJournalCandidate.BoundForEnemy => "bound",
		EJournalCandidate.BoundGarrison => "garrison",
		EJournalCandidate.BoundOtherAgent => "other agent",
		EJournalCandidate.MayNotAttack => "may not",
		EJournalCandidate.HoldingGround => "holding",
		EJournalCandidate.HeldBack => "held back",
		_ => outcome.ToString(),
	};

	/// <summary>Whether the unit was a candidate at all - taken by its cost - and not refused before.</summary>
	public static bool WasCandidate(EJournalCandidate outcome) => outcome >= EJournalCandidate.AlreadyGoing;

	/// <summary>What an attack came to, in words.</summary>
	public static string Outcome(EJournalAttackOutcome outcome) => outcome switch
	{
		EJournalAttackOutcome.Launched => "launched",
		EJournalAttackOutcome.CalledOff => "called off: the odds under the cancel bar before and after",
		EJournalAttackOutcome.MayNotAttack => "not launched: it may not be attacked",
		EJournalAttackOutcome.OddsUnderBar => "not launched: the odds under the attack bar",
		EJournalAttackOutcome.AllMustStay => "not launched: every unit joined must stay",
		EJournalAttackOutcome.Nothing => "nothing: no unit joined",
		_ => outcome.ToString(),
	};

	/// <summary>A weight's part in words.</summary>
	public static string Part(EJournalWeightPart part) => part switch
	{
		EJournalWeightPart.Ramp => "distance ramp",
		EJournalWeightPart.SmallArea => "small area, doubled",
		EJournalWeightPart.EnemyNeighbourPriority => "enemy neighbours' objective priority",
		EJournalWeightPart.ObjectivePriority => "objective priority",
		EJournalWeightPart.OnTheWay => "on or beside the axis",
		EJournalWeightPart.AllTargets => "every approach a target",
		EJournalWeightPart.Nearness => "nearness to the objectives",
		EJournalWeightPart.Approaches => "approaches beyond the first",
		EJournalWeightPart.Routes => "hostile routes",
		EJournalWeightPart.DeadEndCut => "dead end, cut",
		EJournalWeightPart.Salients => "salients beside it",
		EJournalWeightPart.Disconnected => "approaches cut off from each other",
		EJournalWeightPart.NavalBase => "naval base",
		_ => part.ToString(),
	};

	/// <summary>A target's weight and its parts: <c>1840 = distance ramp 500 + hostile routes 1000 + ...</c>.</summary>
	public static string Weight(CJournalTarget target)
	{
		var parts = new System.Text.StringBuilder();
		foreach (CJournalPart part in target.Parts)
		{
			if (parts.Length > 0)
			{
				parts.Append(part.Value < 0 ? " - " : " + ");
			}
			else if (part.Value < 0)
			{
				parts.Append("- ");
			}
			parts.Append(Part(part.Part)).Append(' ').Append(CAiDebugText.Thousandths(Math.Abs(part.Value)));
		}
		return CAiDebugText.Thousandths(target.Weight) + (parts.Length > 0 ? " = " + parts : "");
	}

	/// <summary>Why a front province was dropped from the targets.</summary>
	public static string Dropped(EJournalDrop drop) => drop switch
	{
		EJournalDrop.NotWorth => "dropped: nothing of a country that exists to attack it from",
		EJournalDrop.DeadEnd => "dropped: a dead end another front province covers",
		_ => "",
	};

	/// <summary>A move or stand-down in words, with the part of the AI that asked.</summary>
	public static string Move(CJournalMove move, Func<int, string> province)
	{
		string what = move.Kind switch
		{
			EJournalMoveKind.Move => "moved " + province(move.From) + " -> " + province(move.To),
			EJournalMoveKind.Redeploy => "redeployed " + province(move.From) + " -> " + province(move.To),
			_ => "stood down at " + province(move.From) + (move.Note.Length > 0 ? " (" + move.Note + ")" : ""),
		};
		return what + " by " + By(move.By);
	}

	/// <summary>
	/// The part of the AI a caller is, in words where it is known - the attack, the line, the garrisons - and as the
	/// compiler gave it otherwise.
	/// </summary>
	public static string By(string caller)
	{
		string type = caller.Split('.')[0];
		string? part = type switch
		{
			"CLandAttack" => "the attack",
			"CLineFill" => "the line",
			"CGarrisonFill" => "the garrisons",
			"CReservePlacing" => "the reserve",
			"CCommandProvince" => "the headquarters' march",
			"CLandBlock" => "the land block",
			"CSealift" or "CSealiftArrival" or "CSealiftSailing" => "the sealift",
			_ => null,
		};
		return part is null ? caller : part + " (" + caller + ")";
	}

	/// <summary>What the commitment made of a division, with its figures against the bars where the test asked them.</summary>
	public static string Commitment(CJournalCommitment entry)
	{
		string figures = " - strength " + CAiDebugText.Thousandths(entry.Strength) + " against " + CAiDebugText.Thousandths(entry.Factor)
			+ ", organisation " + CAiDebugText.Thousandths(entry.Organisation) + " against 0.3";
		string score = " - score " + entry.Score.ToString("0.###", CultureInfo.InvariantCulture);
		return entry.Kind switch
		{
			EJournalCommit.Committed => "committed" + figures,
			EJournalCommit.HeldBackByTest => "held back by the test" + figures,
			EJournalCommit.KeptHeldBack => "kept held back: the bar for coming back is never reached",
			EJournalCommit.HeldBackAirborne => "held back: airborne, the frontier at war",
			EJournalCommit.CommittedAtPeace => "committed: the frontier not at war",
			EJournalCommit.CommittedOutside => "committed: outside the theatre's largest area",
			EJournalCommit.ReservedForTransport => "passed over by the commitment: reserved for a sealift",
			EJournalCommit.AirborneWithTransports => "passed over by the commitment: airborne, with air transports about",
			EJournalCommit.Recalled => "recalled from the reserve: the fittest held back" + score,
			EJournalCommit.Detached => "detached to the reserve: the highest score of the committed" + score,
			_ => entry.Kind.ToString(),
		};
	}

	/// <summary>What the split made of a division as a garrison.</summary>
	public static string Garrison(EJournalGarrison kind) => kind switch
	{
		EJournalGarrison.Brigaded => "a garrison by its garrison brigade",
		EJournalGarrison.Kept => "kept a garrison",
		EJournalGarrison.Unmarked => "a garrison no more: not on its country's land, or airborne with transports",
		EJournalGarrison.Dropped => "dropped as a garrison: its block had more than targets, and it was the worst",
		EJournalGarrison.Marked => "marked a garrison: its block had fewer than targets, and it was the best of the rest",
		_ => kind.ToString(),
	};

	/// <summary>What the line made of a division, and where to.</summary>
	public static string Line(CJournalLine entry, Func<int, string> province) => entry.Decision switch
	{
		EJournalLine.KeepsAttack => "line: left to its attack on " + province(entry.Bound),
		EJournalLine.Stays => "line: stays at " + province(entry.Bound) + ", a position that wants it",
		EJournalLine.MayNotLeave => "line: may not leave where it is",
		EJournalLine.AlreadyBest => "line: the best position is where it is bound, " + province(entry.Bound),
		EJournalLine.Sent => "line: sent to " + province(entry.To) + ", the lowest key it can reach",
		EJournalLine.SecondRing => "line: no position took it - sent to " + province(entry.To) + " of the second ring",
		EJournalLine.Nowhere => "line: no position took it",
		_ => entry.Decision.ToString(),
	};

	/// <summary>A line's keys, the lowest first, the one taken marked: <c>Posen 12.5*, Kalisz 40.2</c>.</summary>
	public static string Keys(IReadOnlyList<CJournalKey> keys, int taken, Func<int, string> name)
	{
		return keys.Count == 0 ? "-" : string.Join(", ", keys.OrderBy(key => key.Key)
			.Select(key => name(key.Id) + " " + key.Key.ToString("0.##", CultureInfo.InvariantCulture) + (key.Id == taken ? "*" : "")));
	}

	/// <summary>A pull in words: the position, its want and count, and whom it pulled - or the reserves, or nobody.</summary>
	public static string Pull(CJournalPull entry, Func<int, string> province, Func<int, string> unit)
	{
		string what = entry.Pulled != 0 ? "pulled " + unit(entry.Pulled)
			: entry.Reserves.Count > 0 ? "nobody could come - reserves sent: " + Units(entry.Reserves, unit)
			: "nobody could come, and no reserve";
		return province(entry.Position) + " wants " + entry.Want.ToString(CultureInfo.InvariantCulture) + ", has "
			+ entry.Counted.ToString(CultureInfo.InvariantCulture) + ": " + what;
	}

	/// <summary>
	/// An entry about a unit, for the Unit tab: what it was about and what came of it. The attack's entries say the target and
	/// what the unit was in it.
	/// </summary>
	public static string AboutUnit(CJournalEntry entry, int unit, Func<int, string> province) => entry switch
	{
		CJournalCommitment commitment => Commitment(commitment),
		CJournalGarrison garrison => Garrison(garrison.Kind),
		CJournalLine line => Line(line, province),
		CJournalPull pull => (pull.Pulled == unit ? "pulled to " : "sent from the reserve to ") + province(pull.Position)
			+ ", short of " + (pull.Want - pull.Counted).ToString(CultureInfo.InvariantCulture),
		CJournalCandidate candidate => "attack on " + province(candidate.Target) + ": " + Candidate(candidate)
			+ (WasCandidate(candidate.Outcome) ? ", cost " + CAiDebugText.Thousandths(candidate.Cost) : ""),
		CJournalAttack attack => "attack on " + province(attack.Target) + " " + Outcome(attack.Outcome) + " at odds "
			+ Odds(attack.Odds) + " against " + Odds(attack.AttackBar) + ": "
			+ (attack.Sent.Contains(unit) ? "sent in" : attack.Supporting.Contains(unit) ? "supports" : "stood down"),
		CJournalMove move => Move(move, province),
		CJournalGarrisonTarget target => "sent to garrison " + province(target.Province),
		CJournalReservePlace place => ReservePlace(place, province),
		CJournalFallBack fallBack => "falls back from the battle at " + province(fallBack.Province) + " to "
			+ province(fallBack.Sent.First(send => send.Unit == unit).To)
			+ (fallBack.Sent.First(send => send.Unit == unit).Taken ? "" : " - the move not taken"),
		CJournalMarch march => March(march, province),
		CJournalParadrop paradrop => Paradrop(paradrop, province, _ => paradrop.Unit == unit ? "it" : "an army"),
		_ => entry.ToString(),
	};

	/// <summary>The dispatcher in words: the budget and the split, and which of the line, the garrisons and the reserve ran and moved.</summary>
	public static string Dispatch(CJournalDispatch entry)
	{
		static string Ran(string what, bool ran, bool moved) => what + (ran ? moved ? " moved divisions" : " moved nobody" : " did not run");
		return string.Create(CultureInfo.InvariantCulture,
			$"{entry.Committed} divisions passed the commitment, {entry.HeldBack} held back; allied-soil budget {entry.Budget}; {entry.Line} to the line, {entry.Garrisons} garrisons. ")
			+ Ran("The line", entry.LineRan, entry.LineMoved) + "; " + Ran("the garrisons", entry.GarrisonsRan, entry.GarrisonsMoved) + "; "
			+ Ran("the reserve", entry.ReserveRan, entry.ReserveMoved) + ".";
	}

	/// <summary>A garrison target's fill: what it wanted and had, whom it got, and what it lacked.</summary>
	public static string GarrisonTarget(CJournalGarrisonTarget entry, Func<int, string> province, Func<int, string> unit)
	{
		string got = entry.Sent.Count > 0 ? "sent " + Units(entry.Sent, unit) : "nobody sent";
		string lacking = entry.Short > 0 ? "; still short of " + entry.Short.ToString(CultureInfo.InvariantCulture) + ", nobody else could come" : "";
		return province(entry.Province) + (entry.Threatened ? " (threatened from the sea)" : "") + " wants "
			+ entry.Want.ToString(CultureInfo.InvariantCulture) + ", had " + entry.Had.ToString(CultureInfo.InvariantCulture) + ": " + got + lacking;
	}

	/// <summary>What the reserve's placing made of a held-back division.</summary>
	public static string ReservePlace(CJournalReservePlace entry, Func<int, string> province) => entry.Outcome switch
	{
		EJournalReserve.Busy => "reserve: busy - retreating, holding, under an order, a garrison or nowhere",
		EJournalReserve.HasRoom => "reserve: stays bound for " + province(entry.Bound) + ", "
			+ entry.Have.ToString(CultureInfo.InvariantCulture) + " there of room " + entry.Room.ToString(CultureInfo.InvariantCulture),
		EJournalReserve.StrongPlace => "reserve: holds a strong place - across a river or in a fort beside a war candidate",
		EJournalReserve.Outnumbered => "reserve: stays - outnumbered beside a war candidate's units",
		EJournalReserve.Sent => "reserve: sent to " + province(entry.To) + " of the second ring, the lowest key",
		EJournalReserve.NoPlace => "reserve: nowhere to send it",
		_ => entry.Outcome.ToString(),
	};

	/// <summary>A battle the fallback looked at, and what came of it.</summary>
	public static string FallBack(CJournalFallBack entry, Func<int, string> province, Func<int, string> unit)
	{
		string head = "battle at " + province(entry.Province) + ", " + entry.Age.ToString(CultureInfo.InvariantCulture) + " hours (of "
			+ entry.AgeAsked.ToString(CultureInfo.InvariantCulture) + "), attacker " + CAiDebugText.Thousandths(entry.AttackerShare) + " (over 0.7 to fall back): ";
		string what = entry.Outcome switch
		{
			EJournalFallBack.Depot => "held - its own depot",
			EJournalFallBack.Forts => "held - forts enough",
			EJournalFallBack.TooYoung => "not old enough",
			EJournalFallBack.NotLosing => "not losing enough",
			EJournalFallBack.EnemyAcrossRiver => "no way back - an enemy across a river",
			EJournalFallBack.FriendComingIn => "held - a friend beside it is coming in",
			EJournalFallBack.NoWay => "no neighbour to go to",
			_ => "falls back to " + string.Join(", ", entry.Ways.Select(province)) + (entry.Ending ? " (stopping at the area)" : "") + ": "
				+ string.Join(", ", entry.Sent.Select(send => unit(send.Unit) + " to " + province(send.To) + (send.Taken ? "" : " (not taken)"))),
		};
		return head + what;
	}

	/// <summary>What the march check did to a unit.</summary>
	public static string March(CJournalMarch entry, Func<int, string> province) => entry.Kind switch
	{
		EJournalMarch.Redeployed => "march check: a long march to " + province(entry.Destination) + " - made a strategic redeployment",
		EJournalMarch.BattleAhead => "march check: fighting, its next step " + province(entry.Through) + " enemy land - stood down",
		EJournalMarch.HeadquartersThroughEnemy => "march check: a headquarters whose way crosses enemy " + province(entry.Through) + " - stood down",
		EJournalMarch.CutShort => "march check: its way to " + province(entry.Destination) + " crosses enemy " + province(entry.Through)
			+ " - cut to its next step",
		_ => entry.Kind.ToString(),
	};

	/// <summary>A paradrop step in words.</summary>
	public static string Paradrop(CJournalParadrop entry, Func<int, string> province, Func<int, string> unit) => entry.Kind switch
	{
		EJournalParadrop.Target => "paradrop target " + province(entry.Province) + ", from the air base at " + province(entry.Base),
		EJournalParadrop.Staged => "paradrop: " + unit(entry.Unit) + " to stage at " + province(entry.Base),
		EJournalParadrop.Rebased => "paradrop: a transport rebased to " + province(entry.Base) + " for " + unit(entry.Unit),
		EJournalParadrop.Boarded => "paradrop: " + unit(entry.Unit) + " boarded at " + province(entry.Base) + ", to drop at " + province(entry.Province),
		EJournalParadrop.Dropped => "paradrop on " + province(entry.Province) + (entry.Unit != 0 ? " with " + unit(entry.Unit) : " by a loaded transport"),
		_ => entry.Kind.ToString(),
	};

	/// <summary>The units a list holds, by name, for an attack's lines.</summary>
	public static string Units(IReadOnlyList<int> units, Func<int, string> unit)
	{
		return units.Count == 0 ? "-" : string.Join(", ", units.Select(unit));
	}
}
