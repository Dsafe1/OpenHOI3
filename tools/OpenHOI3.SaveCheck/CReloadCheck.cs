using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Replay;

/// <summary>
/// Whether a game goes on after a save and a load as it would have without them - what a replay of a whole game needs
/// (<c>docs/enhanced.md</c>; <c>CLAUDE.md</c>, <i>Always</i>). A new game with the install's Lua is run to a date and
/// written as a save; the save is loaded as a second game; and the two are set beside each other field by field, every
/// object either holds walked - once as loaded, once as entered, its AI passes run - and then hour by hour for some hours,
/// the hash's parts and the first figures they part on told.
/// </summary>
internal static class CReloadCheck
{
	/// <summary>The events open for a person, each by its number, its country and its last hour to be answered (events.md, section 7).</summary>
	private static string Waiting(CGameState state) => state.OpenEvents.Count == 0 ? "none"
		: string.Join(", ", state.OpenEvents.Select(open => $"{open.Event.Id} {open.Country} {open.DeadlineHour}"));

	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck reload <install folder> [date] [hours after] [player=TAG] [standin=TAG | standin=none] [setup=FILE] [decision=NAME ...] [answer=EVENT:OPTION ...] [save=FILE] [groups=N] [examples=N] [enhanced] [between] [midbattle] [midland] [midsea]");
			return 2;
		}
		string install = args[1];
		string[] rest = args.Skip(2).ToArray();
		CDate end = rest.Length > 0 && CDate.TryParse(rest[0], out CDate given) ? given : new CDate(1936, 2, 1);
		int hoursAfter = rest.Length > 1 && int.TryParse(rest[1], out int h) ? h : 48;
		string? player = Option(rest, "player=");
		string savePath = Option(rest, "save=") ?? Path.Combine(Path.GetTempPath(), "openhoi3_reload.hoi3");
		int groups = int.TryParse(Option(rest, "groups="), out int g) ? g : 400;
		s_examples = int.TryParse(Option(rest, "examples="), out int e) ? e : 1;

		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(install);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		// Each game its own countries: a game holds the definitions' country objects and changes them.
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);

		using var scriptsA = new CAiScripts(directories, _ => { });
		CCountryTag[] played = player is null ? Array.Empty<CCountryTag>() : new[] { new CCountryTag(player) };
		// standin=TAG, standin=none, decision=NAME, answer=EVENT:OPTION, over the mod's common/openhoi_headless.txt or the
		// file setup= names: the country the AI plays in a person's place (headless.md, section 6), given to both games - no
		// save holds it - and its set-up's decisions taken in the first game alone, whose save the second loads. Its answers
		// go in as each game is made, the first's before its two days.
		if (CToolStandIn.Choose(directories, rest, CToolStandIn.StandInSwitch) is not { } setup)
		{
			return 2;
		}
		CGameState a = CGameStateLoader.LoadStart(directories, map, localisation, countries, warnings.Add, aiScripts: scriptsA,
			played: played, standIns: CToolStandIn.Of(setup), standInAnswers: CToolStandIn.Answers(setup),
			gameMode: CToolGameMode.Of(rest));
		if (player is null)
		{
			a.Played.Clear();
		}
		if (!CToolStandIn.Check(a, setup))
		{
			return 2;
		}
		// enhanced: the game made an enhanced one, so its own records - the playthrough's with them - are saved and loaded.
		CToolRules.Apply(a, rest);
		var runA = new CSimulation(a);
		CToolStandIn.TakeDecisions(runA, setup);
		while (a.Date < end)
		{
			runA.RunHours(1);
		}
		// midbattle: on, hour by hour for up to ten days, until a battle of another kind than land is being fought with damage
		// dealt in it - the record's open damage then has something for the save to keep.
		if (rest.Contains("midbattle"))
		{
			// Looked at after the hour's orders are drained, as a save then made sees it: a bomber sent elsewhere leaves.
			for (int more = 0; more < 240 && a.Playthrough.OpenDealt().Dealt.Count == 0; more++)
			{
				runA.RunHours(1);
				runA.Pump();
			}
			// Said as it is: a check that found no such battle in ten days checks no open damage, and must not read as one that did.
			Console.WriteLine(a.Playthrough.OpenDealt().Dealt.Count > 0
				? $"on to {a.Date} {a.Hour}:00, a battle of another kind than land being fought"
				: $"NO BATTLE: on to {a.Date} {a.Hour}:00 and no battle of another kind than land with damage dealt - the open damage is not checked");
		}
		// midland: on, the same way, until a land battle is being fought whose tally - its factors, shots, tactics and days
		// (playthrough.md, section 5) - holds both sides having fired and a tactic picked: something for the save to keep.
		if (rest.Contains("midland"))
		{
			bool Fought() => a.Playthrough.OpenAnalysis().Any(t => t.Tally.Sides.All(s => s.Shots > 0) && t.Tally.Tactics.Count > 0);
			for (int more = 0; more < 480 && !Fought(); more++)
			{
				runA.RunHours(1);
				runA.Pump();
			}
			Console.WriteLine(Fought()
				? $"on to {a.Date} {a.Hour}:00, {a.Playthrough.OpenAnalysis().Count} land battles with a tally being fought"
				: $"NO BATTLE: on to {a.Date} {a.Hour}:00 and no land battle with both sides firing - the open tallies are not checked");
		}
		// midsea: on, the same way for up to thirty days, until a battle at sea is being fought whose ships the record keeps
		// (battle_ship, playthrough.md, section 5), one of them hit: something for the save to keep.
		if (rest.Contains("midsea"))
		{
			bool Fought() => a.Playthrough.OpenShips().Any(s => s.Figures.StrengthTaken > 0);
			for (int more = 0; more < 720 && !Fought(); more++)
			{
				runA.RunHours(1);
				runA.Pump();
			}
			Console.WriteLine(Fought()
				? $"on to {a.Date} {a.Hour}:00, {a.Playthrough.OpenShips().Select(s => s.Battle).Distinct().Count()} battles at sea with their ships kept being fought"
				: $"NO BATTLE: on to {a.Date} {a.Hour}:00 and no battle at sea with a ship hit - the open ships are not checked");
		}
		// The orders the last hour's AI posted run in the next drain, which a save written now would leave out.
		runA.Pump();
		// markseas: marked seas and own convoys for the save to keep (CToolSeaMarks).
		CToolSeaMarks.Give(runA, rest);
		// between: orders given as a paused player gives them, between two hours, which the record tells at the next hour.
		if (rest.Contains("between"))
		{
			Between(runA);
		}
		long savedAt = a.TotalHours;
		CSaveFiles.Write(a, localisation.Localise, savePath);
		Console.WriteLine($"saved at {a.Date} to {savePath}");

		using var scriptsB = new CAiScripts(directories, _ => { });
		var loadWarnings = new List<string>();
		(CGameState b, CSaveReport _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add), savePath, played.FirstOrDefault(),
			scriptsB, loadWarnings.Add, standIns: CToolStandIn.Of(setup), standInAnswers: CToolStandIn.Answers(setup));
		if (player is null)
		{
			b.Played.Clear();
		}
		foreach (string line in loadWarnings.Where(line => line.Contains("not loaded yet", StringComparison.Ordinal)))
		{
			Console.WriteLine($"  {line}");
		}

		Console.WriteLine($"events waiting for an answer: {Waiting(a)}; after the load: {Waiting(b)}");
		Report("as loaded", a, b, groups);
		if (a.Rules.Enhanced)
		{
			// What the next hour will tell, set beside the game now, entry by entry: the same in the two, or the load lost or
			// changed some of it.
			OpenHOI3.Sim.Playthrough.CPlaythroughOpenHour openA = a.Playthrough.OpenHour(a), openB = b.Playthrough.OpenHour(b);
			Console.WriteLine($"the record's open hour, straight on: {OpenHour(a, openA)}");
			List<string> straight = OpenHourEntries(openA), loaded = OpenHourEntries(openB);
			if (straight.SequenceEqual(loaded))
			{
				Console.WriteLine($"  the same after the load, entry for entry: {straight.Count} entries");
			}
			else
			{
				Console.WriteLine($"  after the load: {OpenHour(b, openB)}");
				int at = Enumerable.Range(0, Math.Min(straight.Count, loaded.Count)).FirstOrDefault(i => straight[i] != loaded[i], Math.Min(straight.Count, loaded.Count));
				Console.WriteLine($"  {straight.Count} entries against {loaded.Count}, parting at entry {at}");
				foreach (string entry in straight.Except(loaded).Take(10))
				{
					Console.WriteLine($"    straight on only: {entry}");
				}
				foreach (string entry in loaded.Except(straight).Take(10))
				{
					Console.WriteLine($"    after the load only: {entry}");
				}
			}
			// The whole record's block - its tables and every key of its open part, the open hour's and the open day's among
			// them - written by the game played straight on and by the one loaded, before either plays on: the same word for
			// word, or the load lost or changed some of it, named by the first key that parts.
			var writtenA = new CSaveTextWriter();
			var writtenB = new CSaveTextWriter();
			CSavePlaythrough.Write(writtenA, a);
			CSavePlaythrough.Write(writtenB, b);
			if (writtenA.Text == writtenB.Text)
			{
				// The open part's keys it holds, and the open hour's, to say what the comparison covered.
				var keys = writtenA.Text.Split('\n').Select(line => line.Trim()).Where(line => line.Contains('='))
					.Select(line => line[..line.IndexOf('=')]).Where(key => key.Length > 0 && key != "y" && key != "b" && key != "p").Distinct().ToList();
				Console.WriteLine($"the record's block written by both: the same, word for word, {writtenA.Text.Length:N0} characters; its keys: {string.Join(" ", keys)}");
			}
			else
			{
				string[] linesA = writtenA.Text.Split('\n'), linesB = writtenB.Text.Split('\n');
				int at = Enumerable.Range(0, Math.Min(linesA.Length, linesB.Length)).FirstOrDefault(i => linesA[i] != linesB[i], Math.Min(linesA.Length, linesB.Length));
				string Line(string[] lines) => at < lines.Length ? lines[at].Trim() : "(none)";
				static string Excerpt(string line) => line.Length <= 160 ? line : line[..160] + "...";
				Console.WriteLine($"the record's block written by both: DIFFERENT at line {at}: straight on '{Excerpt(Line(linesA))}', after the load '{Excerpt(Line(linesB))}'");
				// Both written out to the temporary folder, to be set side by side - not beside the save, which save= may put in
				// the player's own folder of saves.
				string written = Path.Combine(Path.GetTempPath(), "openhoi3_reload_" + Path.GetFileNameWithoutExtension(savePath));
				File.WriteAllText(written + ".straight.txt", writtenA.Text);
				File.WriteAllText(written + ".loaded.txt", writtenB.Text);
				Console.WriteLine($"  both written to {written}.straight.txt and .loaded.txt");
			}
			// The damage dealt and the bombs of the battles of other kinds than land being fought, as the save kept them.
			List<string> dealtA = OpenDealtEntries(a), dealtB = OpenDealtEntries(b);
			Console.WriteLine(dealtA.SequenceEqual(dealtB)
				? $"the record's open damage and bombing: the same after the load, entry for entry: {dealtA.Count} entries"
				: $"the record's open damage and bombing: {dealtA.Count} entries straight on against {dealtB.Count} after the load - "
					+ string.Join("; ", dealtA.Except(dealtB).Take(5).Select(e => "straight on only: " + e).Concat(dealtB.Except(dealtA).Take(5).Select(e => "after the load only: " + e))));
		}
		var runB = new CSimulation(b);
		Report("as entered, its AI passes run", a, b, groups);

		int firstPart = -1;
		for (int hour = 1; hour <= hoursAfter; hour++)
		{
			runA.RunHours(1);
			runB.RunHours(1);
			ulong[] pa = CStateHash.Of(a);
			ulong[] pb = CStateHash.Of(b);
			string[] parted = CStateHash.Parts.Where((_, i) => pa[i] != pb[i]).ToArray();
			if (parted.Length > 0 && firstPart < 0)
			{
				firstPart = hour;
				Dictionary<string, ulong> fields = CStateHash.Fields(a).ToDictionary(pair => pair.Key, pair => pair.Value);
				List<string> figures = CStateHash.Fields(b)
					.Where(pair => !fields.TryGetValue(pair.Key, out ulong value) || value != pair.Value)
					.Select(pair => pair.Key).ToList();
				Console.WriteLine($"hour {hour} ({a.Date}): first parts in {string.Join(", ", parted)} - {figures.Count} figures: " +
					string.Join("; ", figures.Take(60)));
			}
			else if (parted.Length > 0 && hour % 24 == 0)
			{
				Console.WriteLine($"hour {hour} ({a.Date}): differs in {string.Join(", ", parted)}");
			}
		}
		Console.WriteLine(firstPart < 0 ? $"{hoursAfter} hours after the load: the same" : $"parted at hour {firstPart}");
		if (a.Rules.Enhanced)
		{
			Playthrough(a, b, savedAt);
		}
		return firstPart < 0 ? 0 : 1;
	}

	/// <summary>
	/// An enhanced game's playthrough record (<c>playthrough.md</c>) in the two games after the hours run: table by table,
	/// how many rows each holds and the first row they part on - what was recorded before the save and after the load
	/// told apart. A row after the games themselves part is the game's difference, not the record's - so of a table that
	/// parts, the rows of the first hour after the save are set beside each other as sets, to show what the open hour
	/// carried over (the rows both tell) apart from what the games did differently.
	/// </summary>
	private static void Playthrough(CGameState a, CGameState b, long savedAt)
	{
		Console.WriteLine("the playthrough record, table by table:");
		int same = 0;
		foreach (OpenHOI3.Sim.Playthrough.CPlaythroughTable ta in a.Playthrough.Tables)
		{
			OpenHOI3.Sim.Playthrough.CPlaythroughTable tb = b.Playthrough.TableNamed(ta.Name)!;
			string Row(OpenHOI3.Sim.Playthrough.CPlaythroughTable t, CGameState state, int row) =>
				t.Hours[row] + ":" + string.Join(",", Enumerable.Range(0, t.Columns.Length)
					.Select(c => t.IsText[c] ? state.Playthrough.Texts.Text(t[row, c]) : t[row, c].ToString()));
			int common = Math.Min(ta.Count, tb.Count);
			int first = Enumerable.Range(0, common).FirstOrDefault(row => Row(ta, a, row) != Row(tb, b, row), -1);
			if (first < 0 && ta.Count == tb.Count)
			{
				same++;
				continue;
			}
			int at = first < 0 ? common : first;
			Console.WriteLine($"  {ta.Name}: {ta.Count} rows against {tb.Count}, parting at row {at}" +
				(at < ta.Count ? $" (straight on: {Row(ta, a, at)}" : " (straight on: none") +
				(at < tb.Count ? $"; after the load: {Row(tb, b, at)})" : "; after the load: none)"));
			List<string> FirstHour(OpenHOI3.Sim.Playthrough.CPlaythroughTable t, CGameState state) =>
				Enumerable.Range(0, t.Count).Where(row => t.Hours[row] == savedAt + 1).Select(row => Row(t, state, row)).ToList();
			List<string> hourA = FirstHour(ta, a), hourB = FirstHour(tb, b);
			List<string> onlyA = hourA.Except(hourB).ToList(), onlyB = hourB.Except(hourA).ToList();
			Console.WriteLine($"    the first hour after the save: {hourA.Intersect(hourB).Count()} rows told by both, {onlyA.Count} straight on only"
				+ $" [{string.Join(" ", onlyA.Take(4))}], {onlyB.Count} after the load only [{string.Join(" ", onlyB.Take(4))}]");
		}
		Console.WriteLine($"  {same} of {a.Playthrough.Tables.Count} tables the same, row for row");
	}

	/// <summary>
	/// What the check leaves out, as noise in the check itself and not anything later play hangs on (<c>docs/enhanced.md</c>,
	/// the section's opening): the numbers a unit's file or a save names its leader by, where its file's line came, and a
	/// unit line's <c>is_reserve</c>, read only as a game is made or loaded - the leader himself and the brigades' reserve are compared; whether a game was
	/// loaded; caches made again on demand to the same figures - the distances by sea, the route finder's arrays, the land
	/// within two edges of a province, the air bases each country holds, the provinces each holds; and the count of
	/// changes of hands since a game began, with the stamps of the caches that watch it, which counts events and not state - each game's caches agree
	/// with its own count; and a unit's and a brigade's figures of a battle's hour - its circumstances and the defences it
	/// has used - which each battle hour makes again before anything reads them, and which stay on a unit, read by
	/// nothing, once its battle is over; and what is worked out of a brigade's figures and levels to be asked every hour,
	/// with the counts of changes that say when to work it out again, a country's facts' count of buildings set, and
	/// which class answers a condition, found the first time it is asked, and its keyword, which is its key lowered.
	/// </summary>
	internal static readonly string[] Skipped =
	{
		"CUnit.LeaderId", "CUnit.LeaderLine", "CUnit.IsReserve", "CGameState.LoadedFromSave",
		"CGameState.SupplyNetworksMade", "CGameState.PositionsMade",
		"CGameState._navalDistances", "CGameState.RouteScratch", "CProvince.NearProvinces", "CGameState.AirBaseHolders",
		"CGameState._handChanges", "CProvince._handChanges", "CGameState._controlledCounts", "CGameState._controlledCountsAt",
		"CGameState.IntelFingerprint", "CCountryFacts.ControlChanges", "COwnedCounts.ControlChanges", "CGameState.ContinentNames", "CGameState.PlanGroups", "CGameState.ControlledLists", "CGameState.NavalBaseLists", "CGameState.BuildingRoles", "CModifier._slots", "CModifier._view",
		"CSupplyNetwork.ControlChanges",
		"CModifier.Version", "CSubUnitLevels.Version", "CSubUnitStats._takenAt", "CSubUnitStats._defaultOrganisation",
		"CSubUnitStats._morale", "CSubUnitStats._officers", "CSubUnitStats._maxStrength", "CSubUnit._levelsAddedAt",
		"CSubUnit._levelsHeld", "CAdjusters._byKey", "CCountryFacts.BuiltChanges", "CTrigger.Answerer",
		"CTrigger.Keyword", "CGameState.HeldProvinces", "CGameState.ClosedWaters", "CDefines.Version", "CGameState.UndergroundsStanding", "CSubUnit._levelsInOrder",
		// What making a province's modifier keeps from one making to the next, there or not by which game made one last,
		// and the supply network's working arrays - each province's step kept with the version of the modifier it was
		// worked out at, and a modifier's version is skipped above: both made again on demand to the same figures.
		"CGameState.ProvinceMaking", "CGameState._supplyScratch",
		// The playthrough record's chunks and indexes, by address and by how far each was packed: the two games' records
		// are set beside each other row for row by their own (Playthrough, below).
		"CPlaythrough.Store", "CPlaythroughTable._columns", "CPlaythroughTable._indexes", "CPlaythroughTable.Hours",
		"CUnit.CombatAttack", "CUnit.CombatModifiers", "CUnit.DefencesUsed",
		"CSubUnit.CombatAttack", "CSubUnit.CombatDefence", "CSubUnit.CombatModifiers",
		// A faction member's seat and the two counters seats are drawn from: figures that only order a faction's members,
		// which no save keeps - a load seats them again 1, 2, 3 in the save's order. The order itself is set beside the
		// other game's in Report.
		"CCountry.FactionSeat", "CGameState.LastFactionSeat", "CGameState.FirstFactionSeat",
	};

	private static void Report(string when, CGameState a, CGameState b, int groups)
	{
		var diff = new CStateDiff(examples: s_examples, skippedFields: Skipped);
		// The countries first, so that a unit's path runs through its country and not through whatever reaches it first; each
		// under its tag, which the grouping takes out and the examples keep.
		foreach (CCountry country in a.Countries)
		{
			diff.Compare(country, b.Country(country.Tag), $"country[{country.Tag}]");
		}
		diff.Compare(a, b, "state");
		// Each faction's members in their order, the leader first: what the seats stand for, their figures being skipped.
		foreach (string faction in a.Countries.Concat(b.Countries).Select(country => country.Faction).Where(name => name.Length > 0).Distinct())
		{
			diff.Compare(Members(a, faction), Members(b, faction), $"faction[{faction}].members");
		}
		Console.WriteLine($"{when}: {diff.Groups.Count} paths differ");
		foreach (var (path, (count, example)) in diff.Groups.OrderBy(pair => pair.Key, StringComparer.Ordinal).Take(groups))
		{
			Console.WriteLine($"  {count,7}  {path}   e.g. {example}");
		}
	}

	/// <summary>A faction's members' tags in their order, the leader first.</summary>
	private static string Members(CGameState state, string faction) =>
		string.Join(" ", CCountryLists.FactionMembers(state, faction).Select(member => member.Tag.Value));

	private static int s_examples = 1;

	/// <summary>
	/// Orders run between two hours, as a paused player gives them: a country called into the first war going on - one the
	/// record knows, so that its sides change between hours - Germany where it may be called, else the first that may;
	/// Germany at war with Poland, the first division of the first country with one renamed, the first division standing
	/// still that may march sent to a province beside it, and the first fleet disbanded - each where it may be given - and
	/// the queue drained.
	/// </summary>
	private static void Between(CSimulation run)
	{
		CGameState state = run.State;
		var commands = new List<OpenHOI3.Sim.Commands.CCommand>();
		if (state.Wars.FirstOrDefault(war => war.Attackers.Count > 0 && war.Defenders.Count > 0) is { } known)
		{
			OpenHOI3.Sim.Agreements.COffer Call(CCountryTag joiner) => new(OpenHOI3.Sim.Agreements.EOfferKind.CallAlly, known.Attackers[0],
				joiner, OpenHOI3.Sim.Agreements.EOfferStage.Accepted, true, state.TotalHours) { Versus = known.Defenders[0] };
			IEnumerable<CCountryTag> candidates = new[] { new CCountryTag("GER") }.Concat(state.Countries.Select(country => country.Tag));
			if (candidates.Select(tag => (CCountryTag?)tag).FirstOrDefault(tag => OpenHOI3.Sim.Agreements.COfferRules.IsValid(state, Call(tag!.Value))) is { } joiner)
			{
				Console.WriteLine($"between hours: {joiner} called into war {state.Wars.IndexOf(known) + 1}, {known.Attackers[0]} against {known.Defenders[0]}");
				commands.Add(new OpenHOI3.Sim.Commands.COfferCommand(Call(joiner)));
			}
		}
		commands.Add(new OpenHOI3.Sim.Commands.CStartWarCommand(new CCountryTag("GER"), new CCountryTag("POL")));
		var units = state.Countries.SelectMany(country => country.AllUnits()).ToList();
		if (units.FirstOrDefault(unit => unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Division) is { } division)
		{
			commands.Add(new OpenHOI3.Sim.Commands.CRenameUnitCommand(division.Owner, division.Id, division.Name + " (renamed)"));
		}
		// A division standing still sent to a province beside it, which the record tells setting out at the next hour
		// (unit_set_out, from its open hour's headings).
		foreach (OpenHOI3.Sim.Units.CUnit standing in units.Where(unit => unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Division && !unit.IsMoving && unit.Location > 0))
		{
			var march = state.Province(standing.Location).Neighbours.Select(next => new OpenHOI3.Sim.Commands.CMoveUnitCommand(standing.Owner, standing.Id, next))
				.FirstOrDefault(command => command.MayExecute(state));
			if (march is not null)
			{
				commands.Add(march);
				break;
			}
		}
		if (units.FirstOrDefault(unit => unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Navy && unit.SubUnits.Count > 0) is { } fleet)
		{
			commands.Add(new OpenHOI3.Sim.Commands.CDisbandCommand(fleet.Id));
		}
		// An air unit sent to win the air over where it stands, which the record's orders (unit_mission) tell at the next hour.
		if (units.FirstOrDefault(unit => unit.Kind == OpenHOI3.Sim.Units.EUnitKind.Air && unit.SubUnits.Count > 0
			&& unit.Order != OpenHOI3.Sim.Units.EUnitOrder.AirSuperiority) is { } wing)
		{
			commands.Add(new OpenHOI3.Sim.Commands.CSetUnitOrderCommand(wing.Owner, wing.Id, OpenHOI3.Sim.Units.EUnitOrder.AirSuperiority, wing.Location));
		}
		// A pact made while paused, which the next hour's look tells (pact): the United Kingdom's embargo on Germany.
		commands.Add(new OpenHOI3.Sim.Commands.COfferCommand(new OpenHOI3.Sim.Agreements.COffer(OpenHOI3.Sim.Agreements.EOfferKind.Embargo,
			new CCountryTag("ENG"), new CCountryTag("GER"), OpenHOI3.Sim.Agreements.EOfferStage.Proposed, true, state.TotalHours)));
		// A law and a commander's rank changed while paused, which the next day's turn tells (the open day).
		if (state.Country(new CCountryTag("GER")) is { } germany)
		{
			foreach (OpenHOI3.Sim.Countries.CLawGroup group in state.LawGroups)
			{
				if (germany.Laws.TryGetValue(group.Name, out var held) && group.Laws.FirstOrDefault(law => law.Name != held.Name) is { } other)
				{
					commands.Add(new OpenHOI3.Sim.Commands.CChangeLawCommand(germany.Tag, other.Name, group.Name, payCost: false, postMessage: false));
					break;
				}
			}
			// One in service: a leader out of service keeps no rank in a save.
			if (germany.ActiveLeaders.OrderBy(leader => leader.Id)
				.FirstOrDefault(leader => new OpenHOI3.Sim.Commands.CPromoteLeaderCommand(leader.Id, false).MayExecute(state)) is { } general)
			{
				commands.Add(new OpenHOI3.Sim.Commands.CPromoteLeaderCommand(general.Id, false));
			}
		}
		foreach (OpenHOI3.Sim.Commands.CCommand command in commands)
		{
			bool may = command.MayExecute(state);
			Console.WriteLine($"between hours: {command.GetType().Name}{(may ? "" : " (may not run)")}");
			run.Post(command);
		}
		run.Pump();
	}

	/// <summary>The record's open hour in short: what the next hour will tell beyond the game's own passes.</summary>
	private static string OpenHour(CGameState state, OpenHOI3.Sim.Playthrough.CPlaythroughOpenHour open)
	{
		return $"{open.NewUnits.Count} units and {open.NewBrigades.Count} brigades new, {open.Units.Count} units and {open.Brigades.Count} brigades"
			+ $" changed or gone [{string.Join(" ", open.Units.Select(u => u.Unit))}], {open.RemovedTold.Count} told gone,"
			+ $" wars known {(open.Wars < 0 ? "all" : open.Wars.ToString())} of {state.Wars.Count}, {open.WarSides.Count} wars' sides changed"
			+ $" [{string.Join(" ", open.WarSides.Select(w => w.War))}], {open.UnseenSunk} ships sunk unseen";
	}

	/// <summary>
	/// The record's open hour in full, an entry a line in the order it keeps them: each unit and brigade with all it holds
	/// - owner, province, higher unit, leader, name - and each war's sides, so that two alike are alike in every figure.
	/// </summary>
	private static List<string> OpenHourEntries(OpenHOI3.Sim.Playthrough.CPlaythroughOpenHour open)
	{
		var entries = new List<string>();
		entries.AddRange(open.NewUnits.Select(unit => $"new unit {unit}"));
		entries.AddRange(open.Units.Select(u => $"unit {u.Unit}: owner {u.Owner}, province {u.Location}, higher unit {u.Parent}, leader {u.Leader}, name \"{u.Name}\""));
		entries.AddRange(open.RemovedTold.Select(unit => $"told gone {unit}"));
		entries.AddRange(open.NewBrigades.Select(brigade => $"new brigade {brigade}"));
		entries.AddRange(open.Brigades.Select(b => $"brigade {b.Brigade} in unit {b.Unit}"));
		entries.Add($"wars known {open.Wars}");
		entries.AddRange(open.WarSides.Select(w => $"war {w.War}{(w.Ended ? ", over" : "")}: attackers {string.Join(" ", w.Attackers)}; defenders {string.Join(" ", w.Defenders)}"));
		entries.Add($"ships sunk unseen {open.UnseenSunk}");
		entries.AddRange(open.Missions.Select(m => $"unit {m.Unit}'s order {(OpenHOI3.Sim.Units.EUnitOrder)m.Order} at {m.Province}"));
		entries.AddRange(open.RemovedBrigadesTold.Select(brigade => $"brigade told gone {brigade}"));
		entries.AddRange(open.Pacts.Select(p => $"pact {p.Kind} {p.Country} {p.Other}: {(p.Seen ? "seen, gone now" : "unseen")}, since {p.Since}"));
		entries.AddRange(open.Headings.Select(h => $"unit {h.Unit}'s heading {h.Province}"));
		return entries;
	}

	/// <summary>
	/// The record's open damage and bombing in the battles of other kinds than land being fought, an entry a line: what each
	/// unit has dealt and taken in each, and what its bombs have taken off (<c>playthrough.md</c>, section 5).
	/// </summary>
	private static List<string> OpenDealtEntries(CGameState state)
	{
		var (dealt, bombing) = state.Playthrough.OpenDealt();
		return dealt.Select(d => $"battle {d.Battle} unit {d.Unit} ({d.Owner}, side {d.Side}): dealt {d.StrengthDealt}/{d.OrganisationDealt}, taken {d.StrengthTaken}/{d.OrganisationTaken}")
			.Concat(bombing.Select(b => $"battle {b.Battle} unit {b.Unit} ({b.Owner}) bombed {(OpenHOI3.Sim.Playthrough.EBombingDamage)b.Kind} {b.Target}: {b.Damage}"))
			.Concat(state.Playthrough.OpenShipsHit().Select(s => $"battle {s.Battle} unit {s.Unit} hit ship {s.Ship}"))
			.Concat(state.Playthrough.OpenShips().Select(s => $"battle {s.Battle} ship {s.Ship} in {s.Figures.Unit} ({s.Owner}, side {s.Figures.Side}): " +
				$"strength {s.Figures.StrengthStart} to {s.Figures.Strength}, organisation {s.Figures.OrganisationStart} to {s.Figures.Organisation}, " +
				$"taken {s.Figures.StrengthTaken}/{s.Figures.OrganisationTaken}"))
			.Concat(state.Playthrough.OpenPartialShips().Select(n => $"battle {n} keeps no ships"))
			.Concat(OpenAnalysisEntries(state))
			.ToList();
	}

	/// <summary>The record's tallies of the land battles being fought (<c>playthrough.md</c>, section 5), an entry a side, a thing multiplied in, a tactic and a day.</summary>
	private static IEnumerable<string> OpenAnalysisEntries(CGameState state)
	{
		foreach ((int battle, var tally) in state.Playthrough.OpenAnalysis())
		{
			for (int i = 0; i < 2; i++)
			{
				var s = tally.Sides[i];
				yield return $"battle {battle} side {i + 1}: {s.UnitHours} unit-hours, brought {s.Brought}, fired {s.Fired}, landing {s.Landing}, " +
					$"defence {s.StandBrought}/{s.StandHad}/{s.StandLanding}, shots {s.Shots} met {s.Met} beyond {s.Beyond} hits {s.Hits} expected {s.Expected}";
				foreach (var (kind, f) in s.Factors)
				{
					yield return $"battle {battle} side {i + 1} {kind}: {f.UnitHours} unit-hours, figure {f.Figure}, attack {f.Attack}, defence {f.Defence}";
				}
			}
			foreach (var t in tally.Tactics)
			{
				yield return $"battle {battle} tactic: {t}";
			}
			foreach (var d in tally.Days)
			{
				yield return $"battle {battle} day: {d}";
			}
		}
	}

	private static string? Option(string[] args, string prefix)
	{
		return args.FirstOrDefault(arg => arg.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
	}
}
