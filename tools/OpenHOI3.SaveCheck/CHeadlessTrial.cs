using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Replays;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

/// <summary>
/// Stage 2's run: a new game with the install's Lua and nobody playing, run hour by hour from the start to a year's
/// first day, with nothing given to it by hand:
///
///   OpenHOI3.SaveCheck headless &lt;install folder&gt; [until year or date] [from=DATE | load=FILE] [savegame ...]
///
/// 1948 with none given; from= makes the game at a later bookmark's date, and load= plays the game of a save of ours
/// on where a new one would be made; arcade makes the new game in the Arcade game mode. Twice a year it writes each great power's
/// figures and the world's; every day it looks for a stockpile or a manpower below nought; at the end it tells how
/// long each year took, what fired, what the Lua failed and what of the script met something not built. Given savegames of the same start, it sets every country's
/// stockpile, manpower, officers, influence and technology beside each save as the run reaches its hour. A run that
/// throws stops there and says where. See <c>docs/mechanics/headless.md</c>.
/// </summary>
internal static class CHeadlessTrial
{
	private static readonly string[] Majors = { "GER", "ENG", "FRA", "ITA", "SOV", "USA", "JAP", "CHI" };

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck headless <install folder> [until year or date] [from=DATE | load=FILE] [savegame ...] [arcade] [inspect=TAG] [refining=BUILDING] [convoys=FILE [convoyraids=FILE] [convoywatch=PROVINCE,...]] [convoyorders=FILE] [attaches=TAG,TAG] [journal=TAG [journalarea=PROVINCE]] [hash] [inturn | firstlate] [checkkept] [enhanced] [noplaythrough] [nostatistics] [without=FIX ...] [record=FILE | replay=FILE] [saves=FOLDER [quarterly=PREFIX] [savedates=DATE,DATE,...] [recordreplay] [compress]] [player=TAG | player=none] [setup=FILE] [decision=NAME ...] [answer=EVENT:OPTION ...]");
			return 2;
		}
		// from=1941.6.22: the new game made at that date, as the lobby's bookmark of it makes it (bookmarks.md, section 3).
		CDate? from = null;
		if (args.FirstOrDefault(a => a.StartsWith("from=", StringComparison.Ordinal)) is { } fromArgument)
		{
			if (!CDate.TryParse(fromArgument["from=".Length..], out CDate fromDate))
			{
				Console.Error.WriteLine($"'{fromArgument}' is not a date");
				return 2;
			}
			from = fromDate;
		}
		CDate end = args.Length > 2 && int.TryParse(args[2], out int year) ? new CDate(year, 1, 1)
			: args.Length > 2 && CDate.TryParse(args[2], out CDate given) ? given : new CDate(1948, 1, 1);
		if (from is { } start && end <= start)
		{
			Console.Error.WriteLine($"the run would end on {end}, not after its start on {start}: give an end after it");
			return 2;
		}
		string lastInspected = "";
		var armySeen = new Dictionary<int, string>();
		// Each midnight, the state's hash part by part (docs/replay.md): two runs of one game should agree on every line.
		bool hash = args.Contains("hash");
		// monthly: the snapshot on every month's first day, for a run of a few months.
		bool monthly = args.Contains("monthly");
		var armyMarks = new Dictionary<int, (bool Retreating, int Destination)>();
		string? inspect = args.FirstOrDefault(a => a.StartsWith("inspect=", StringComparison.Ordinal))?["inspect=".Length..];
		// load=FILE: the game of a save of ours played on, nobody playing, where a new game would be made - a headless
		// run's own save of an earlier day taken further. The save of its first day is the file itself and is not written.
		string? loadFrom = args.FirstOrDefault(a => a.StartsWith("load=", StringComparison.Ordinal))?["load=".Length..];
		if (loadFrom is not null && from is not null)
		{
			Console.Error.WriteLine("load= plays a save on and from= makes a new game: give one of them");
			return 2;
		}
		if (loadFrom is not null && !File.Exists(loadFrom))
		{
			Console.Error.WriteLine($"no save at '{loadFrom}'");
			return 2;
		}
		var saves = new List<(long Hour, string Path)>();
		foreach (string path in args.Skip(2).Where(a => a.EndsWith(".hoi3", StringComparison.OrdinalIgnoreCase)
			&& !a.StartsWith("load=", StringComparison.Ordinal)))
		{
			ClausewitzNode head = OpenHOI3.Content.Saves.CSaveArchive.Parse(path);
			if (TryHour(head.GetString("date"), out long hour))
			{
				saves.Add((hour, path));
			}
		}
		saves.Sort();

		var loading = Stopwatch.StartNew();
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		var luaReports = new List<string>();
		using var scripts = new CAiScripts(directories, luaReports.Add);
		// player=TAG, player=none, decision=NAME, answer=EVENT:OPTION, over the mod's common/openhoi_headless.txt or the
		// file setup= names: the country the AI plays in a person's place, what a person would set up by hand set up
		// (headless.md, section 6). No save holds it, so a game loaded is given it again, its answers with it - its set-up
		// decisions are not taken twice. The answers go in as the game is made, beside the stand-in, so that a new game's
		// two days before its first hour have them.
		if (CToolStandIn.Choose(directories, args) is not { } setup)
		{
			return 2;
		}
		CCountryTag? standIn = setup.Player;
		// arcade: a new game made and played in the Arcade game mode, as the lobby's Game Mode row sets it before Play
		// (supply.md, section 19). A save keeps its own mode, so with load= it says nothing.
		int gameMode = CToolGameMode.Of(args);
		if (gameMode != 0 && loadFrom is not null)
		{
			Console.Error.WriteLine("arcade makes a new game in the Arcade game mode; a save played on with load= keeps its own mode");
			return 2;
		}
		CGameState state = loadFrom is null
			? CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, aiScripts: scripts, date: from,
				standIns: CToolStandIn.Of(setup), standInAnswers: CToolStandIn.Answers(setup),
				gameMode: gameMode)
			: OpenHOI3.Content.Saves.CSaveLoader.Load(directories, map, localisation, countries, loadFrom, played: null, scripts,
				warnings.Add, standIns: CToolStandIn.Of(setup), standInAnswers: CToolStandIn.Answers(setup)).State;
		Console.WriteLine($"the game mode: {(state.GamePlay.IsArcade ? "Arcade" : "Normal")}");
		// What the making or the load let go of given back before the hours begin, as the client does (docs/performance.md,
		// section 12).
		Console.WriteLine(OpenHOI3.Content.Memory.CMemoryReturn.GiveBack());
		if (end <= state.Date)
		{
			Console.Error.WriteLine($"the run would end on {end}, not after its start on {state.Date}: give an end after it");
			return 2;
		}
		state.Played.Clear();
		if (!CToolStandIn.Check(state, setup))
		{
			return 2;
		}
		state.ScriptReport = new CScriptReport();
		// enhanced, without=NAME: the game played by other rules than its folders' from its first hour on - the new game
		// itself is made by the folders' (CToolRules).
		CToolRules.Apply(state, args);
		// inturn: the AI's passes that run their countries side by side run them in turn, which should come out the same.
		// firstlate: in turn too, with the unit AI's first countries' passes as late as they can be - the same again.
		state.AiFirstLate = args.Contains("firstlate");
		state.AiInTurn = args.Contains("inturn") || state.AiFirstLate;
		// checkkept: what is kept to save work worked out again at every ask and set beside the kept, a difference thrown
		// (CGameState.CheckKept; docs/performance.md, section 15).
		state.CheckKept = args.Contains("checkkept");
		// statistics: every country's figures kept each day, and the record's size told at the end.
		state.Statistics.Forced = args.Contains("statistics");
		// seed=N: another game of the same start. watch=TAG,TAG: those countries' hold on their land each midnight.
		if (args.FirstOrDefault(a => a.StartsWith("seed=", StringComparison.Ordinal)) is { } seedArgument)
		{
			state.Seed = uint.Parse(seedArgument["seed=".Length..]);
		}
		string[] watched = args.FirstOrDefault(a => a.StartsWith("watch=", StringComparison.Ordinal))?["watch=".Length..].Split(',') ?? Array.Empty<string>();
		// attaches=TAG,TAG: at the end, how often each of the AI's passes took a division from its corps, those countries' and the
		// world's (sectors.md, section 6). It changes nothing: the run with it ends on the same hash.
		CAttachCount? attaches = args.FirstOrDefault(a => a.StartsWith("attaches=", StringComparison.Ordinal)) is { } attachesArgument
			? new CAttachCount(attachesArgument["attaches=".Length..].Split(',')) : null;
		if (attaches is not null)
		{
			state.AttachTrace = attaches.Count;
		}
		if (inspect is not null)
		{
			state.UnitRemovedTrace = unit => TellRemoved(state, unit, inspect);
			// Of the AI's own trace, only the moves it posts for a unit in a battle, and which step posted each, and each cut of a sector with its cause.
			state.AiTrace = (new CCountryTag(inspect), line =>
			{
				if (line.StartsWith("  sector of ", StringComparison.Ordinal)
					|| (line.Contains("    move ", StringComparison.Ordinal) && line.Contains("(fighting)", StringComparison.Ordinal)))
				{
					Console.WriteLine($"  {state.Date} {state.Hour}h ai{line}");
				}
			});
		}
		// journal=TAG: the AI debugger's decision journal kept for that country, taken each hour as the window takes it, and each
		// day's count of its entries by kind told - with hash, the gate of docs/aidebug.md, section 5: a run with it and one
		// without should agree on every midnight.
		string? journalled = args.FirstOrDefault(a => a.StartsWith("journal=", StringComparison.Ordinal))?["journal=".Length..];
		if (journalled is not null)
		{
			state.AiJournal = new OpenHOI3.Sim.Agents.Journal.CAiJournal(new CCountryTag(journalled.ToUpperInvariant()));
		}
		var journalCounts = new SortedDictionary<string, int>(StringComparer.Ordinal);
		// journalarea=PROVINCE: with journal=, the sealift's records of the area that province heads, as they are written - its
		// need, have and want, and the target set for it.
		int journalArea = args.FirstOrDefault(a => a.StartsWith("journalarea=", StringComparison.Ordinal)) is { } areaArgument
			? int.Parse(areaArgument["journalarea=".Length..], CultureInfo.InvariantCulture) : 0;
		string? recordTo = args.FirstOrDefault(a => a.StartsWith("record=", StringComparison.Ordinal))?["record=".Length..];
		string? replayFrom = args.FirstOrDefault(a => a.StartsWith("replay=", StringComparison.Ordinal))?["replay=".Length..];
		// recordreplay, with saves=: the game recorded beside its saves as the client records one (docs/replay.md, section
		// 10): with load= a recording in the folder's replays, on from the place the save names or with the save as a start of
		// its own, each save a mark in it. A recorded game is always one loaded from a save, so a new game is written as its
		// first save and the run ends there, to be played on with load=.
		bool recordReplay = args.Contains("recordreplay");
		string? savesFolder = args.FirstOrDefault(a => a.StartsWith("saves=", StringComparison.Ordinal))?["saves=".Length..];
		if (recordReplay && (savesFolder is null || recordTo is not null || replayFrom is not null || !state.Rules.Enhanced))
		{
			Console.Error.WriteLine("recordreplay wants saves=FOLDER and an enhanced game, and neither record= nor replay=");
			return 2;
		}
		CReplayFile? Beside()
		{
			if (!recordReplay || loadFrom is null)
			{
				return null;
			}
			string store = CReplayStore.Folder(savesFolder!);
			CReplayLink? parent = state.ReplayLink is { } link && File.Exists(CReplayStore.PathOf(store, link.Segment)) ? link : null;
			string name = CReplayStore.NewName();
			CReplayStore.WriteStart(store, name, OpenHOI3.Content.Saves.CSaveArchive.ReadBytes(loadFrom));
			(CReplayFile file, CReplay recording) = CReplayStore.Begin(store, new CReplayHeader(state.Played.ToList(), state.Seed, name,
				parent, "SaveCheck headless " + state.Rules.Text, StandIns: state.StandIns.ToList(), StandInAnswers: state.StandInAnswers.ToList()));
			state.ReplayLink = parent;
			state.Replay = recording;
			Console.WriteLine($"recording {name}" + (parent is null ? ", from a start of its own" : $", on from {parent.Text}"));
			return file;
		}
		using CReplayFile? besideFile = Beside();
		var simulation = new CSimulation(state);
		string playing = standIn is { } asWho ? $"played as {asWho} by the AI" : "nobody playing";
		Console.WriteLine($"{(loadFrom is null ? "a new game" : $"the game of {Path.GetFileName(loadFrom)}")}, {state.Date}, {playing}, loaded in {loading.ElapsedMilliseconds} ms; " +
			$"the Lua with {scripts.Failures} errors, {warnings.Count} warnings while loading");
		foreach (string warning in warnings.Take(20))
		{
			Console.WriteLine($"  warning: {Shorten(warning)}");
		}
		// The wars a later start begins with, and its exiles.
		foreach (var war in state.Wars)
		{
			Console.WriteLine($"  war '{war.Name}': {string.Join(" ", war.Attackers)} against {string.Join(" ", war.Defenders)}");
		}
		string exiles = string.Join(" ", state.Countries.Where(country => country.InExile).Select(country => country.Tag.Value));
		if (exiles.Length > 0)
		{
			Console.WriteLine($"  in exile: {exiles}");
		}
		// The AI recorded to a file as the game runs, or a recording played back in its place, from the first hour
		// (docs/replay.md). A recording holds only while the rules are the same; a run that adds only what it tells may
		// replay one.
		using CReplayFile? replayFile = recordTo is not null
			? CReplayFile.Create(recordTo, new CReplayHeader(state.Played.ToList(), state.Seed))
			: replayFrom is not null ? CReplayFile.Open(replayFrom, state) : null;
		if (replayFile is not null)
		{
			state.Replay = recordTo is not null ? CReplay.Recording(replayFile.Write) : CReplay.Replaying(replayFile);
			Console.WriteLine(recordTo is not null ? $"recording the AI to {recordTo}" : $"replaying the AI from {replayFrom}");
		}

		// What happens, counted by year.
		var fired = new SortedDictionary<int, Dictionary<string, int>>();
		var taken = new SortedDictionary<int, Dictionary<string, int>>();
		var messages = new SortedDictionary<int, Dictionary<string, int>>();
		state.EventFired += (fired_, scope) => Count(fired, state.Date.Year, fired_.Id.ToString(CultureInfo.InvariantCulture));
		state.DecisionTaken += (decision, scope) => Count(taken, state.Date.Year, decision.Name);
		// A message with no key of its own on our side is counted by the other side's key, which says what it was.
		state.PactMessaged += pact => Count(messages, state.Date.Year, pact.We.Length != 0 ? pact.We : $"(none; they {pact.They})");

		var below = new SortedDictionary<string, (CDate First, int Days)>(StringComparer.Ordinal);
		var yearTimes = new List<(int Year, long Ms)>();
		var factions = state.Countries.ToDictionary(country => country.Tag.Value, country => country.Faction);
		var wars = state.Wars.ToDictionary(war => war, war => $"{string.Join(" ", war.Attackers)} against {string.Join(" ", war.Defenders)}");
		var living = new HashSet<string>(state.Countries.Where(c => CResources.HoldsCapital(state, c)).Select(c => c.Tag.Value));
		var happenings = new List<string>();
		// tell=TAG,TAG: every message whose actor or recipient is one of them, printed as it is raised.
		string[] told = args.FirstOrDefault(a => a.StartsWith("tell=", StringComparison.Ordinal))?["tell=".Length..].Split(',') ?? Array.Empty<string>();
		// What ends a country or a war, as it is told: who and to whom.
		state.PactMessaged += pact =>
		{
			if (pact.We is "ANNEX" or "THEYSURRENDERUS" or "WESURRENDER" or "WEDECLWAR" or "PEACE" or "PUPPET" or "EXILE")
			{
				happenings.Add($"{state.Date} {state.Hour}h: {pact.We} {pact.Actor} -> {pact.Recipient}");
			}
			if (told.Contains(pact.Actor.Value) || told.Contains(pact.Recipient.Value))
			{
				Console.WriteLine($"TELL {state.Date} {state.Hour}h: {pact.We}/{pact.They}/{pact.Other} {pact.Actor} -> {pact.Recipient}");
			}
		};
		// Who took which decision, and when - the AI's foreign minister takes them all, nobody playing.
		state.DecisionTaken += (decision, scope) => happenings.Add($"{state.Date} {state.Hour}h: {scope.Country} takes {decision.Name}");
		// And how the stand-in answers its events, which a person would have answered.
		state.EventAnswered += (event_, scope, option) =>
		{
			if (scope.Country is { } answerer && state.StandIns.Contains(answerer))
			{
				string name = option >= 0 && option < event_.Options.Count ? event_.Options[option].Name : $"option {option + 1}";
				happenings.Add($"{state.Date} {state.Hour}h: {answerer} answers event {event_.Id} '{name}'");
			}
		};
		state.EventFired += (event_, scope) =>
		{
			if (scope.Country is { } firedFor && told.Contains(firedFor.Value))
			{
				Console.WriteLine($"TELL {state.Date} {state.Hour}h: event {event_.Id} for {firedFor}");
			}
		};
		// The set-up's decisions, taken by the stand-in before the first hour - and before the save of the start, so that a
		// game loaded from it has them - in a new game only: a loaded one took them when it was new.
		if (loadFrom is null)
		{
			CToolStandIn.TakeDecisions(simulation, setup);
		}
		// define=NAME:VALUE: a figure of the military defines for this run (CConvoyAiLook).
		CConvoyAiLook.SetDefines(state, args);
		// losses: what the countries know of the danger at sea filled from the save's record of raids (CConvoyAiLook).
		if (args.Contains("losses"))
		{
			CConvoyAiLook.Remember(state);
		}
		CConvoyMarksWatch? marksWatch = args.Contains("watchmarks") ? new CConvoyMarksWatch(state) : null;
		// markseas: marked seas and own convoys given to every country with convoys (CToolSeaMarks).
		CToolSeaMarks.Give(simulation, args);
		int luaFailuresBefore = scripts.Failures;

		Snapshot(state);
		// saves=FOLDER: the game saved as the client saves it at the start and on each 1 January, <year>.hoi3, each with
		// its size and the recording's size on disk at that moment; the time it takes is not counted in the year's.
		string? savesTo = args.FirstOrDefault(a => a.StartsWith("saves=", StringComparison.Ordinal))?["saves=".Length..];
		// quarterly=PREFIX, with saves=: a save at the start and on the first day of each quarter instead,
		// <prefix>_<year>_<month>.hoi3, so that a run's saves have names of their own in a folder of other saves.
		string? quarterly = args.FirstOrDefault(a => a.StartsWith("quarterly=", StringComparison.Ordinal))?["quarterly=".Length..];
		// savedates=DATE,DATE,..., with saves=: a save on the first hour of each of those days besides,
		// <prefix>_<year>_<month>_<day>.hoi3, the prefix quarterly='s or "day": the days a later run is to start from.
		var saveDates = new HashSet<CDate>();
		foreach (string text in args.FirstOrDefault(a => a.StartsWith("savedates=", StringComparison.Ordinal))?["savedates=".Length..].Split(',')
			?? Array.Empty<string>())
		{
			if (savesTo is null || !CDate.TryParse(text, out CDate day) || day <= state.Date || day >= end)
			{
				Console.Error.WriteLine($"savedates= wants saves= and days within the run, after {state.Date} and before {end}: '{text}'");
				return 2;
			}
			saveDates.Add(day);
		}
		void SaveYear(bool byDay = false)
		{
			if (savesTo is null)
			{
				return;
			}
			Directory.CreateDirectory(savesTo);
			string path = Path.Combine(savesTo, byDay ? $"{quarterly ?? "day"}_{state.Date.Year}_{state.Date.Month:00}_{state.Date.Day:00}.hoi3" : quarterly is null ? $"{state.Date.Year}.hoi3" : $"{quarterly}_{state.Date.Year}_{state.Date.Month:00}.hoi3");
			var writing = Stopwatch.StartNew();
			if (besideFile is not null)
			{
				// As the menu's save: after a drain, its place marked and the recording on disk up to it before the save names it.
				simulation.Pump();
				simulation.MarkSaved();
				besideFile.Flush();
			}
			OpenHOI3.Content.Saves.CSaveFiles.Write(state, localisation.Localise, path, args.Contains("compress"));
			string recording = "";
			if (recordTo is not null && replayFile is not null)
			{
				replayFile.Flush();
				recording = $", recording {new FileInfo(recordTo).Length} bytes";
			}
			if (besideFile is not null)
			{
				recording = $", at {state.ReplayLink?.Text} of its recording";
			}
			Console.WriteLine($"SAVE {state.Date} {new FileInfo(path).Length} bytes, written in {writing.ElapsedMilliseconds} ms{recording}");
		}
		if (loadFrom is null)
		{
			SaveYear();
			if (recordReplay)
			{
				Console.WriteLine("the new game is saved; play it on, recorded, with load= and recordreplay");
				return 0;
			}
		}
		var clock = Stopwatch.StartNew();
		var yearClock = Stopwatch.StartNew();

		// refining=BUILDING: each month, what every country refined a day beside what it had to refine and the levels it holds.
		CRefiningTally? refining = null;
		if (args.FirstOrDefault(a => a.StartsWith("refining=", StringComparison.Ordinal)) is { } refiningArgument
			&& (refining = CRefiningTally.Of(state, refiningArgument["refining=".Length..])) is null)
		{
			return 2;
		}

		// convoys=FILE: each month, how every country's convoys did. convoyorders=FILE: orders about convoys a player would
		// give, each on its day.
		using CConvoyFigures? convoyFigures = args.FirstOrDefault(a => a.StartsWith("convoys=", StringComparison.Ordinal)) is { } convoysArgument
			? new CConvoyFigures(state, convoysArgument["convoys=".Length..],
				args.FirstOrDefault(a => a.StartsWith("convoyraids=", StringComparison.Ordinal))?["convoyraids=".Length..],
				args.FirstOrDefault(a => a.StartsWith("convoywatch=", StringComparison.Ordinal))?["convoywatch=".Length..]) : null;
		CConvoyOrders? convoyOrders = null;
		if (args.FirstOrDefault(a => a.StartsWith("convoyorders=", StringComparison.Ordinal)) is { } ordersArgument
			&& (convoyOrders = CConvoyOrders.Read(ordersArgument["convoyorders=".Length..])) is null)
		{
			return 2;
		}
		convoyOrders?.Give(simulation);

		int saveIndex = 0;
		var toldStates = new Dictionary<string, string>(StringComparer.Ordinal);
		try
		{
			while (state.Date < end)
			{
				CDate before = state.Date;
				simulation.RunHours(1);
				if (state.Hour == 0)
				{
					attaches?.Midnight(state);
				}
				if (state.AiJournal is { } journal)
				{
					foreach (OpenHOI3.Sim.Agents.Journal.CJournalEntry entry in journal.Take())
					{
						if (journalArea > 0 && entry is OpenHOI3.Sim.Agents.Journal.CJournalSealiftArea areaRecord && areaRecord.Area == journalArea)
						{
							Console.WriteLine($"AREA {state.Date} {state.Hour}h {journalArea}: need {areaRecord.Need}, have {areaRecord.Have}, " +
								$"want {areaRecord.Want}, target {areaRecord.Target}");
						}
						string kind = entry switch
						{
							OpenHOI3.Sim.Agents.Journal.CJournalAttack attack => "attack " + attack.Outcome,
							OpenHOI3.Sim.Agents.Journal.CJournalCandidate candidate => "candidate " + candidate.Outcome,
							OpenHOI3.Sim.Agents.Journal.CJournalTarget target => target.Dropped == OpenHOI3.Sim.Agents.Journal.EJournalDrop.None
								? "target" : "dropped " + target.Dropped,
							OpenHOI3.Sim.Agents.Journal.CJournalMove move => "move " + move.Kind + " by " + move.By,
							OpenHOI3.Sim.Agents.Journal.CJournalCommitment commitment => "commit " + commitment.Kind,
							OpenHOI3.Sim.Agents.Journal.CJournalGarrison garrison => "garrison " + garrison.Kind,
							OpenHOI3.Sim.Agents.Journal.CJournalLine line => "line " + line.Decision,
							OpenHOI3.Sim.Agents.Journal.CJournalPull pull => pull.Pulled != 0 ? (pull.BySea ? "pull by sea" : "pull") : "pull none, reserves " + pull.Reserves.Count,
							OpenHOI3.Sim.Agents.Journal.CJournalSplit => "split",
							OpenHOI3.Sim.Agents.Journal.CJournalReserve => "reserve",
							OpenHOI3.Sim.Agents.Journal.CJournalDispatch dispatch => "dispatch " + (dispatch.LineMoved ? "line"
								: dispatch.GarrisonsMoved ? "garrisons" : dispatch.ReserveMoved ? "reserve" : "nothing moved"),
							OpenHOI3.Sim.Agents.Journal.CJournalGarrisonTarget garrisonTarget => garrisonTarget.Short > 0 ? "garrison target short" : "garrison target",
							OpenHOI3.Sim.Agents.Journal.CJournalReservePlace place => "reserve place " + place.Outcome,
							OpenHOI3.Sim.Agents.Journal.CJournalFallBack fallBack => "fallback " + fallBack.Outcome,
							OpenHOI3.Sim.Agents.Journal.CJournalMarch march => "march " + march.Kind,
							OpenHOI3.Sim.Agents.Journal.CJournalParadrop paradrop => "paradrop " + paradrop.Kind,
							OpenHOI3.Sim.Agents.Journal.CJournalSealiftTarget sealiftTarget => "sealift target " + sealiftTarget.Why,
							OpenHOI3.Sim.Agents.Journal.CJournalSealiftArea sealiftArea => sealiftArea.Want < 1 ? "sealift area wants nothing"
								: sealiftArea.Target > 0 ? "sealift area with a target" : "sealift area without a target",
							OpenHOI3.Sim.Agents.Journal.CJournalSealiftPick pick => pick.Picked != 0 ? "sealift pick" : "sealift pick none",
							OpenHOI3.Sim.Agents.Journal.CJournalSealiftPlan plan => plan.Debark > 0 ? "sealift plan paired" : "sealift plan none",
							OpenHOI3.Sim.Agents.Journal.CJournalSealiftBoard => "sealift board",
							OpenHOI3.Sim.Agents.Journal.CJournalSail sail => "sail " + sail.Outcome,
							OpenHOI3.Sim.Agents.Journal.CJournalArrivalBoard => "boarded on arrival",
							OpenHOI3.Sim.Agents.Journal.CJournalInvasion invasion => "invasion " + invasion.Step,
							OpenHOI3.Sim.Agents.Journal.CJournalSectorCut => "sector cut",
							OpenHOI3.Sim.Agents.Journal.CJournalRelief => "relief",
							OpenHOI3.Sim.Agents.Journal.CJournalNote note => "note " + note.Topic,
							_ => entry.GetType().Name,
						};
						journalCounts[kind] = journalCounts.GetValueOrDefault(kind) + 1;
					}
					if (state.Date != before && journalCounts.Count > 0)
					{
						Console.WriteLine($"journal {before}: " + string.Join(", ", journalCounts.Select(pair => $"{pair.Key} {pair.Value}")));
						journalCounts.Clear();
					}
				}
				while (saveIndex < saves.Count && state.TotalHours >= saves[saveIndex].Hour)
				{
					CompareWithSave(state, saves[saveIndex].Path);
					saveIndex++;
				}
				// For tell=: each hour a told country's whole national unity, capital, exile, faction or enemies change, what they
				// now are.
				foreach (string tag in told)
				{
					if (state.Country(new CCountryTag(tag)) is { } toldCountry)
					{
						string now = $"unity {toldCountry.NationalUnity.ToInt()}, capital {toldCountry.Capital}, exile {toldCountry.InExile}, " +
							$"faction '{toldCountry.Faction}', enemies " + string.Join(" ", state.Countries
							.Where(other => OpenHOI3.Sim.Countries.CCountryLists.AtWar(state, toldCountry.Tag, other.Tag)).Select(other => other.Tag.Value));
						if (toldStates.GetValueOrDefault(tag) != now)
						{
							Console.WriteLine($"TELL {state.Date} {state.Hour}h: {tag} {now}");
							toldStates[tag] = now;
						}
					}
				}
				if (inspect is not null && state.Country(new CCountryTag(inspect)) is { } looked)
				{
					lastInspected = Inspect(state, looked, lastInspected);
					InspectArmy(state, looked, armySeen, armyMarks);
				}
				if (state.Date == before)
				{
					continue;
				}
				foreach (string tag in watched)
				{
					if (state.Country(new CCountryTag(tag)) is { } held)
					{
						Console.WriteLine($"HOLD {state.Date} {tag} owned {state.Provinces.Count(p => p.Owner == held.Tag)} held {state.Provinces.Count(p => p.Controller == held.Tag)} " +
							$"unity {held.NationalUnity.Raw} occupied {OpenHOI3.Sim.Wars.CSurrender.Occupied(held)} progress {OpenHOI3.Sim.Wars.CSurrender.Progress(state, held)} war {(state.IsAtWar(held.Tag) ? 1 : 0)} " +
							$"supplies {(state.Stockpile(held) is { } heldPool ? Whole(heldPool[EGoods.Supplies]) + " fuel " + Whole(heldPool[EGoods.Fuel]) : "-")} " +
							$"IC {held.TotalIc} shares {string.Join(" ", held.ProductionShares.Select(share => share.ToThousandths().ToString()))}");
					}
				}
				if (hash)
				{
					ulong[] parts = OpenHOI3.Sim.Replay.CStateHash.Of(state);
					Console.WriteLine($"  {state.Date} hash {OpenHOI3.Sim.Replay.CStateHash.Whole(parts):x16} " +
						string.Join(" ", parts.Select((part, i) => $"{OpenHOI3.Sim.Replay.CStateHash.Parts[i]} {part:x16}")));
				}
				refining?.Midnight(state);
				convoyFigures?.Midnight(state);
				marksWatch?.Midnight(state);
				convoyOrders?.Give(simulation);
				Below(state, below);
				Happenings(state, factions, wars, living, happenings);
				if (state.Date.Day == 1 && (monthly || state.Date.Month is 1 or 7))
				{
					Snapshot(state);
				}
				if (state.Date.Year != before.Year)
				{
					yearTimes.Add((before.Year, yearClock.ElapsedMilliseconds));
					Console.WriteLine($"   {before.Year} run in {yearClock.ElapsedMilliseconds / 1000.0:0.0} s; the Lua's errors so far " +
						$"{scripts.Failures - luaFailuresBefore}");
					if (quarterly is null)
					{
						SaveYear();
					}
					yearClock.Restart();
				}
				if (quarterly is not null && state.Date.Day == 1 && state.Date.Month is 1 or 4 or 7 or 10)
				{
					yearClock.Stop();
					SaveYear();
					yearClock.Start();
				}
				if (saveDates.Contains(state.Date))
				{
					yearClock.Stop();
					SaveYear(byDay: true);
					yearClock.Start();
				}
			}
			marksWatch?.End();
			// And where the run ends, unless that was a snapshot's day.
			if (!(state.Date.Day == 1 && (monthly || state.Date.Month is 1 or 7)))
			{
				Snapshot(state);
			}
		}
		catch (Exception exception)
		{
			Console.WriteLine();
			Console.WriteLine($"THE RUN THREW on {state.Date} hour {state.Hour}:");
			Console.WriteLine(exception);
			Report(state, scripts, luaReports, fired, taken, messages, below, yearTimes, happenings, clock);
			if (args.Contains("reports"))
			{
				CCombatReportsSize.Report(state);
			}
			return 1;
		}
		Report(state, scripts, luaReports, fired, taken, messages, below, yearTimes, happenings, clock);
		if (state.Statistics.Forced)
		{
			CStatisticsSize.Report(state);
		}
		if (args.Contains("reports"))
		{
			CCombatReportsSize.Report(state);
		}
		attaches?.Print(state);
		return 0;
	}

	private static void Count(SortedDictionary<int, Dictionary<string, int>> byYear, int year, string key)
	{
		if (!byYear.TryGetValue(year, out Dictionary<string, int>? counts))
		{
			byYear[year] = counts = new Dictionary<string, int>(StringComparer.Ordinal);
		}
		counts[key] = counts.GetValueOrDefault(key) + 1;
	}

	/// <summary>Every country's goods and manpower below nought today, by what, with the first day and how many days.</summary>
	private static void Below(CGameState state, SortedDictionary<string, (CDate First, int Days)> below)
	{
		foreach (CCountry country in state.Countries)
		{
			void Note(string what)
			{
				string key = country.Tag.Value + " " + what;
				(CDate first, int days) = below.GetValueOrDefault(key, (state.Date, 0));
				below[key] = (first, days + 1);
			}
			if (country.Manpower < CFixedPoint.Zero)
			{
				Note("manpower");
			}
			if (state.Stockpile(country) is { } stockpile)
			{
				foreach (EGoods goods in Enum.GetValues<EGoods>())
				{
					if (stockpile[goods] < CFixedPoint.Zero)
					{
						Note(goods.ToString());
					}
				}
			}
		}
	}

	/// <summary>Wars begun and ended and countries changing faction, as they happen.</summary>
	private static void Happenings(CGameState state, Dictionary<string, string> factions, Dictionary<OpenHOI3.Sim.Wars.CWar, string> wars,
		HashSet<string> living, List<string> happenings)
	{
		foreach (var war in state.Wars)
		{
			string sides = $"{string.Join(" ", war.Attackers)} against {string.Join(" ", war.Defenders)}";
			if (!wars.TryGetValue(war, out string? was))
			{
				happenings.Add($"{state.Date}: war '{war.Name}' - {sides}");
			}
			else if (was != sides)
			{
				happenings.Add($"{state.Date}: war '{war.Name}' now {sides}");
			}
			wars[war] = sides;
		}
		foreach (var war in wars.Keys.Where(war => !state.Wars.Contains(war)).ToList())
		{
			happenings.Add($"{state.Date}: war '{war.Name}' over ({wars[war]})");
			wars.Remove(war);
		}
		foreach (CCountry country in state.Countries)
		{
			string was = factions.GetValueOrDefault(country.Tag.Value, "");
			if (was != country.Faction)
			{
				happenings.Add($"{state.Date}: {country.Tag} from '{was}' to '{country.Faction}'");
				factions[country.Tag.Value] = country.Faction;
			}
			bool holds = CResources.HoldsCapital(state, country);
			if (holds && living.Add(country.Tag.Value))
			{
				happenings.Add($"{state.Date}: {country.Tag} appears, capital {country.Capital}");
			}
			else if (!holds && living.Remove(country.Tag.Value))
			{
				happenings.Add($"{state.Date}: {country.Tag} no longer holds its capital");
			}
		}
	}

	/// <summary>A country's hold on its land each day, for <c>inspect=TAG</c>: what its surrender is reckoned from.</summary>
	private static string Inspect(CGameState state, CCountry country, string last)
	{
		int owned = state.Provinces.Count(province => province.Owner == country.Tag);
		int controlled = state.Provinces.Count(province => province.Controller == country.Tag);
		int cores = state.Provinces.Count(province => province.Owner == country.Tag && province.Cores.Contains(country.Tag));
		int units = country.AllUnits().Count();
		string line = $"{country.Tag}: owns {owned}, controls {controlled}, owns {cores} cores, {units} units, " +
			$"core points owned {country.OwnedCoreVictoryPoints} held {country.HeldCoreVictoryPoints}, " +
			$"progress {OpenHOI3.Sim.Wars.CSurrender.Progress(state, country)}, capital {country.Capital} " +
			$"({(country.Capital > 0 ? state.Province(country.Capital).Controller?.ToString() : "-")} holds it), at war {state.IsAtWar(country.Tag)}";
		if (line != last)
		{
			Console.WriteLine($"  {state.Date} {state.Hour}h {line}");
			// Its own land that another holds, and who stands there.
			foreach (var province in state.Provinces.Where(p => p.Owner == country.Tag && p.Controller != country.Tag).Take(10))
			{
				Console.WriteLine($"      {province.Id} {province.Name} ({province.Points} points) held by {province.Controller}; " +
					$"units {string.Join(", ", state.UnitsIn(province.Id).Select(unit => unit.Owner + " " + unit.Name))}");
			}
		}
		return line;
	}

	/// <summary>
	/// A country's land army for <c>inspect=TAG</c>: on the first of each month its units, brigades, strength and
	/// organisation, with its manpower and its reinforcement share; and each land unit that leaves the game, told as it
	/// stood the hour before.
	/// </summary>
	private static void InspectArmy(CGameState state, CCountry country, Dictionary<int, string> seen,
		Dictionary<int, (bool Retreating, int Destination)> marks)
	{
		List<CUnit> land = country.AllUnits().Where(unit => unit.Kind is not (EUnitKind.Navy or EUnitKind.Air)).ToList();
		if (state.Date.Day == 1 && state.Hour == 0)
		{
			List<CSubUnit> brigades = land.SelectMany(unit => unit.SubUnits).ToList();
			long strength = brigades.Sum(brigade => brigade.Strength.Raw);
			long organisation = brigades.Count == 0 ? 0 : brigades.Sum(brigade => brigade.Organisation.Raw) / brigades.Count;
			Console.WriteLine($"  {state.Date} army {country.Tag}: land units {land.Count} (divisions " +
				$"{land.Count(unit => unit.Kind == EUnitKind.Division)}), brigades {brigades.Count}, strength {strength / 1000}, " +
				$"organisation {organisation / 1000.0:0.0} average, manpower {Whole(country.Manpower)}, " +
				$"IC shares {string.Join(" ", country.ProductionShares.Select(share => share.ToThousandths().ToString()))}, " +
				$"in the queue {country.Constructions.Count}");
		}
		// On the 1st, 11th and 21st, what its land units with brigades are doing - the figures a save can be set beside - and
		// those of every country at war with it standing on land it owns.
		if (state.Date.Day is 1 or 11 or 21 && state.Hour == 0)
		{
			string Doing(IEnumerable<CUnit> units)
			{
				List<CUnit> withBrigades = units.Where(unit => unit.SubUnits.Count > 0).ToList();
				List<CUnit> delayed = withBrigades.Where(unit => unit.AttackDelay > CFixedPoint.Zero).ToList();
				double mean = delayed.Count == 0 ? 0 : delayed.Average(unit => unit.AttackDelay.Raw / 1000.0);
				return $"{withBrigades.Count} with brigades ({withBrigades.Sum(unit => unit.SubUnits.Count)}): delayed {delayed.Count} " +
					$"(mean {mean:0.0} h), falling back {withBrigades.Count(unit => unit.IsRetreating)}, moving " +
					$"{withBrigades.Count(unit => unit.IsMoving && !unit.IsRetreating)}, fighting {withBrigades.Count(unit => unit.IsFighting)}";
			}
			Console.WriteLine($"  {state.Date} doing {country.Tag}: {Doing(land)}");
			var enemies = state.Countries.Where(other => OpenHOI3.Sim.Movement.CMovementRules.IsEnemy(state, other.Tag, country.Tag));
			foreach (CCountry enemy in enemies)
			{
				List<CUnit> inside = enemy.AllUnits().Where(unit => unit.Kind is not (EUnitKind.Navy or EUnitKind.Air)
					&& unit.Location > 0 && state.Province(unit.Location).Owner == country.Tag).ToList();
				if (inside.Count > 0)
				{
					Console.WriteLine($"  {state.Date} doing {enemy.Tag} on {country.Tag}'s land: {Doing(inside)}");
				}
			}
		}
		var now = new HashSet<int>();
		foreach (CUnit unit in land)
		{
			now.Add(unit.Id);
			if (unit.SubUnits.Count == 0)
			{
				continue;
			}
			var here = state.Province(unit.Location);
			string next = unit.Path.Count > 0 ? $"{unit.Path[0]} ({state.Province(unit.Path[0]).Controller})" : "-";
			// A unit marked falling back, or given a new way while so marked: its whole path and who holds each step.
			(bool Retreating, int Destination) mark = (unit.IsRetreating, unit.Path.Count > 0 ? unit.Path[^1] : 0);
			if (marks.TryGetValue(unit.Id, out var before) && mark != before && unit.IsRetreating)
			{
				Console.WriteLine($"  {state.Date} {state.Hour}h falling back: {unit.Kind} '{unit.Name}' in {unit.Location} ({here.Controller}), " +
					$"order {unit.Order}, was {(before.Retreating ? "falling back" : "not")} to {before.Destination}, path " +
					string.Join(" ", unit.Path.Select(p => $"{p}({state.Province(p).Controller})")));
			}
			marks[unit.Id] = mark;
			seen[unit.Id] = $"{unit.Kind} '{unit.Name}' in {unit.Location} {here.Name} ({here.Controller}), " +
				$"{unit.SubUnits.Count} brigades, strength {CUnitTotals.Strength(unit)}, organisation {CUnitTotals.AverageOrganisation(unit)}, " +
				$"retreating {unit.IsRetreating}, battles {unit.Combats.Count}, next {next}, supplies {unit.SuppliesReceived}, " +
				$"enemy here {state.UnitsIn(unit.Location).Count(other => OpenHOI3.Sim.Movement.CMovementRules.IsEnemy(state, other.Owner, unit.Owner))}";
		}
		foreach (int id in seen.Keys.Where(id => !now.Contains(id)).ToList())
		{
			Console.WriteLine($"  {state.Date} {state.Hour}h lost: {seen[id]}");
			seen.Remove(id);
		}
	}

	/// <summary>
	/// A land unit of the inspected country taken out of the game, as it is: where it stands and where it was going, who
	/// holds each and who stands there, and the calls that took it out.
	/// </summary>
	private static void TellRemoved(CGameState state, CUnit unit, string tag)
	{
		if (unit.Owner.Value != tag || unit.Kind is EUnitKind.Navy or EUnitKind.Air || unit.SubUnits.Count == 0)
		{
			return;
		}
		string Enemies(int province) => string.Join(" ", state.UnitsIn(province)
			.Where(other => OpenHOI3.Sim.Movement.CMovementRules.IsEnemy(state, other.Owner, unit.Owner))
			.Select(other => $"{other.Owner}{(other.IsRetreating ? "(falling back)" : "")}"));
		var here = state.Province(unit.Location);
		string next = unit.Path.Count > 0
			? $"{unit.Path[0]} held by {state.Province(unit.Path[0]).Controller}, enemies [{Enemies(unit.Path[0])}], " +
				$"path {unit.Path.Count} long, progress {unit.MovementProgress}"
			: "no path";
		IEnumerable<string> calls = new System.Diagnostics.StackTrace(2, false).GetFrames()
			.Select(frame => frame.GetMethod())
			.Where(method => method is not null)
			.Take(5)
			.Select(method => $"{method!.DeclaringType?.Name}.{method.Name}");
		Console.WriteLine($"  {state.Date} {state.Hour}h removed: {unit.Kind} '{unit.Name}' in {unit.Location} {here.Name} held by " +
			$"{here.Controller}, enemies [{Enemies(unit.Location)}]; next {next}; falling back {unit.IsRetreating}, battles " +
			$"{unit.Combats.Count}, strength {CUnitTotals.Strength(unit)}, organisation {CUnitTotals.AverageOrganisation(unit)}, " +
			$"supplies {unit.SuppliesReceived}; by {string.Join(" < ", calls)}");
	}

	/// <summary>The great powers' figures and the world's.</summary>
	private static void Snapshot(CGameState state)
	{
		Console.WriteLine();
		Console.WriteLine($"== {state.Date} ==");
		Console.WriteLine("        IC  maxIC     manpower  leadership  officers    money  supplies     fuel    metal   energy     rare    crude" +
			"  units brigades queue tech  unity dissent neutr  party        faction");
		foreach (string tag in Majors)
		{
			if (state.Country(new CCountryTag(tag)) is not { } country)
			{
				continue;
			}
			CGoodsPool? pool = state.Stockpile(country);
			string Goods(EGoods goods) => pool is null ? "-" : Whole(pool[goods]);
			List<CUnit> units = country.AllUnits().ToList();
			int technology = country.TechnologyLevels.Values.Sum();
			Console.WriteLine($"  {tag} {country.TotalIc,5} {country.IcBeforeCap,6} {Whole(country.Manpower),12} {Tenth(country.TotalLeadership),11} " +
				$"{Whole(country.Officers),9} {Goods(EGoods.Money),8} {Goods(EGoods.Supplies),9} {Goods(EGoods.Fuel),8} " +
				$"{Goods(EGoods.Metal),8} {Goods(EGoods.Energy),8} {Goods(EGoods.RareMaterials),8} {Goods(EGoods.CrudeOil),8} " +
				$"{units.Count,6} {units.Sum(unit => unit.SubUnits.Count),8} {country.Constructions.Count,5} {technology,4} " +
				$"{Tenth(country.NationalUnity),6} {Tenth(country.Dissent),7} {Tenth(country.Neutrality),6}  " +
				$"{country.RulingIdeology,-12} {country.Faction}");
		}
		// What the ministers have set: the research queue and the shares of leadership and of IC (ministers.md).
		foreach (string tag in Majors)
		{
			if (state.Country(new CCountryTag(tag)) is not { } country)
			{
				continue;
			}
			string Shares(CFixed15[] shares) => string.Join(" ", shares.Select(share => share.ToThousandths().ToString()));
			Console.WriteLine($"  {tag} research {country.ResearchQueue.Count} queued; leadership {Shares(country.LeadershipShares)}; " +
				$"IC {Shares(country.ProductionShares)}; waiting to be placed {country.Deployments.Count}");
			long progress = country.ResearchProgress.Values.Sum(value => value.ToThousandths().Raw);
			Console.WriteLine($"    research progress summed {progress / 1000.0:0.00}, levels summed {country.TechnologyLevels.Values.Sum()}");
			// The wars its foreign minister has prepared, and whether each is ready as far as that is built (foreignminister.md).
			if (country.WarTargets.Count > 0)
			{
				Console.WriteLine("    wars prepared: " + string.Join(", ", country.WarTargets.Select(t =>
					$"{t.Target}{(t.Decision is { } d ? " for " + d.Name : "")} since {CDate.FromDayNumber((int)(t.Hour / CGameState.HoursPerDay))}" +
					(OpenHOI3.Sim.Ai.CWarReadiness.IsReady(state, country, t) ? " ready" : " not ready"))));
			}
		}
		var living = state.Countries.Where(country => CResources.HoldsCapital(state, country)).ToList();
		Console.WriteLine($"  the world: {living.Count} countries holding their capital, IC {living.Sum(c => c.TotalIc)}, " +
			$"{living.Sum(c => c.AllUnits().Count())} units, {state.Wars.Count} wars, {state.TradeRoutes.Count} trade routes, " +
			$"research queued in {living.Count(c => c.ResearchQueue.Count > 0)}, building in {living.Count(c => c.Constructions.Count > 0)}");
	}

	/// <summary>Every country's figures beside a save of the same game at the hour the run has reached.</summary>
	private static void CompareWithSave(CGameState state, string path)
	{
		ClausewitzNode save = OpenHOI3.Content.Saves.CSaveArchive.Parse(path);
		Console.WriteLine();
		Console.WriteLine($"== beside {System.IO.Path.GetFileName(path)}, {save.GetString("date")}, player {save.GetString("player")} ==");
		var ratios = new SortedDictionary<string, List<(double Ratio, string Who, CFixedPoint Saved, CFixedPoint Ours)>>(StringComparer.Ordinal);
		void Add(string what, string who, CFixedPoint saved, CFixedPoint ours)
		{
			if (saved == CFixedPoint.Zero && ours == CFixedPoint.Zero)
			{
				return;
			}
			if (!ratios.TryGetValue(what, out var list))
			{
				ratios[what] = list = new();
			}
			double ratio = saved == CFixedPoint.Zero ? double.PositiveInfinity : (double)ours.Raw / saved.Raw;
			list.Add((ratio, who, saved, ours));
		}
		foreach (ClausewitzNode node in save.Children)
		{
			if (node.Key is null || !node.IsBlock || !CCountryTag.TryParse(node.Key, out CCountryTag tag)
				|| state.Country(tag) is not { } country || !CResources.HoldsCapital(state, country))
			{
				continue;
			}
			string who = tag.Value;
			bool shared = state.Countries.Any(other => other != country && other.Capital == country.Capital
				&& CResources.HoldsCapital(state, other));
			ClausewitzNode? pool = save.Get(country.Capital.ToString(CultureInfo.InvariantCulture))?.Get("pool");
			if (!shared && pool is not null && state.Stockpile(country) is { } stockpile)
			{
				foreach (EGoods goods in Enum.GetValues<EGoods>())
				{
					Add(CGoodsPool.KeyOf(goods), who, Number(pool.GetString(CGoodsPool.KeyOf(goods))), stockpile[goods]);
				}
			}
			Add("manpower", who, Number(node.GetString("manpower")), country.Manpower);
			Add("officers", who, Number(node.GetString("officers")), country.Officers);
			Add("diplomatic influence", who, Number(node.GetString("diplo_influence")), country.DiplomaticInfluence);
			long technology = 0;
			foreach (ClausewitzNode entry in node.Get("technology")?.Children ?? new List<ClausewitzNode>())
			{
				if (entry.Key is not null && entry.IsBlock && entry.Children.Count > 0 && state.Technologies.ContainsKey(entry.Key))
				{
					technology += Number(entry.Children[0].Value).ToInt();
				}
			}
			Add("technology levels, summed", who, CFixedPoint.FromInt(technology),
				CFixedPoint.FromInt(country.TechnologyLevels.Values.Sum()));
		}
		Console.WriteLine("  ours over the save's, by country: median, the middle half, and the farthest");
		foreach (var (what, list) in ratios)
		{
			var finite = list.Where(entry => !double.IsInfinity(entry.Ratio)).OrderBy(entry => entry.Ratio).ToList();
			if (finite.Count == 0)
			{
				continue;
			}
			double Quantile(double q) => finite[(int)Math.Min(finite.Count - 1, Math.Floor(q * finite.Count))].Ratio;
			var farthest = list.OrderByDescending(entry => double.IsInfinity(entry.Ratio) ? double.MaxValue
				: Math.Abs(Math.Log(Math.Max(entry.Ratio, 1e-6)))).Take(3);
			Console.WriteLine($"  {what,-26} {list.Count,4} countries  median {Quantile(0.5):0.000}  middle half " +
				$"{Quantile(0.25):0.000}-{Quantile(0.75):0.000}  farthest: " +
				string.Join(", ", farthest.Select(entry => $"{entry.Who} {entry.Saved} -> {entry.Ours}")));
		}
		foreach (string tag in Majors)
		{
			var line = ratios.Where(pair => pair.Value.Any(entry => entry.Who == tag))
				.Select(pair => (pair.Key, pair.Value.First(entry => entry.Who == tag)))
				.Select(pair => $"{pair.Key} {pair.Item2.Saved}/{pair.Item2.Ours}");
			Console.WriteLine($"  {tag} save/ours: {string.Join("; ", line)}");
		}
	}

	private static void Report(CGameState state, CAiScripts scripts, List<string> luaReports,
		SortedDictionary<int, Dictionary<string, int>> fired, SortedDictionary<int, Dictionary<string, int>> taken,
		SortedDictionary<int, Dictionary<string, int>> messages, SortedDictionary<string, (CDate First, int Days)> below,
		List<(int Year, long Ms)> yearTimes, List<string> happenings, Stopwatch clock)
	{
		Console.WriteLine();
		Console.WriteLine($"== the run: to {state.Date} in {clock.ElapsedMilliseconds / 1000.0:0.0} s ==");
		if (yearTimes.Count > 0)
		{
			Console.WriteLine("  each year: " + string.Join(", ", yearTimes.Select(y => $"{y.Year} {y.Ms / 1000.0:0}s")));
		}
		Console.WriteLine($"  events fired by year: " + string.Join(", ", fired.Select(y => $"{y.Key} {y.Value.Values.Sum()} ({y.Value.Count} kinds)")));
		Console.WriteLine($"  the most often fired: " + string.Join(", ", fired.Values.SelectMany(d => d)
			.GroupBy(p => p.Key).Select(g => (g.Key, g.Sum(p => p.Value))).OrderByDescending(p => p.Item2).Take(12)
			.Select(p => $"{p.Key} x{p.Item2}")));
		Console.WriteLine($"  decisions taken by year: " + string.Join(", ", taken.Select(y => $"{y.Key} {y.Value.Values.Sum()}")));
		Console.WriteLine($"  the decisions: " + string.Join(", ", taken.Values.SelectMany(d => d)
			.GroupBy(p => p.Key).Select(g => (g.Key, g.Sum(p => p.Value))).OrderByDescending(p => p.Item2)
			.Select(p => $"{p.Key} x{p.Item2}")));
		Console.WriteLine($"  pact messages by kind: " + string.Join(", ", messages.Values.SelectMany(d => d)
			.GroupBy(p => p.Key).Select(g => (g.Key, g.Sum(p => p.Value))).OrderByDescending(p => p.Item2).Take(30)
			.Select(p => $"{p.Key} x{p.Item2}")));
		Console.WriteLine($"  wars and factions, {happenings.Count} changes:");
		foreach (string line in happenings)
		{
			Console.WriteLine("    " + line);
		}
		Console.WriteLine($"  below nought, {below.Count} country-goods:");
		foreach (var (what, (first, days)) in below.OrderByDescending(pair => pair.Value.Days).Take(30))
		{
			Console.WriteLine($"    {what}: from {first}, {days} days");
		}
		Console.WriteLine($"  the Lua: {scripts.Failures} errors in all; the first of what it reported:");
		foreach (string line in luaReports.GroupBy(line => line).OrderByDescending(group => group.Count()).Take(15).Select(group => group.Key))
		{
			Console.WriteLine($"    x{luaReports.Count(l => l == line)} {Shorten(line)}");
		}
		Console.WriteLine($"  the script's gaps met by events, {state.ScriptReport?.Gaps.Count ?? 0} keys:");
		foreach (var (key, (why, times)) in (state.ScriptReport?.Gaps ?? new()).OrderByDescending(pair => pair.Value.Times).Take(25))
		{
			Console.WriteLine($"    {key} ({why}) x{times}");
		}
	}

	private static string Shorten(string text)
	{
		string line = text.Replace('\n', ' ').Replace('\r', ' ');
		return line.Length > 160 ? line[..160] + "..." : line;
	}

	private static string Whole(CFixedPoint value)
	{
		return value.ToInt().ToString(CultureInfo.InvariantCulture);
	}

	private static string Tenth(CFixedPoint value)
	{
		return (value.Raw / 100 / 10.0).ToString("0.0", CultureInfo.InvariantCulture);
	}

	private static CFixedPoint Number(string? text)
	{
		return CFixedPoint.TryParse(text, out CFixedPoint value) ? value : CFixedPoint.Zero;
	}

	private static bool TryHour(string text, out long hours)
	{
		hours = 0;
		string[] parts = text.Split('.');
		if (parts.Length < 3 || !int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int year)
			|| !int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int month)
			|| !int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int day))
		{
			return false;
		}
		int hour = parts.Length > 3 && int.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int h) ? h : 0;
		hours = (long)new CDate(year, month, day).DayNumber * CGameState.HoursPerDay + hour;
		return true;
	}
}
