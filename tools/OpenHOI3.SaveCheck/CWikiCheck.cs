using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;

/// <summary>
/// <c>OpenHOI3.SaveCheck wiki &lt;install&gt; &lt;save.hoi3&gt; [address ...] [search=TEXT] [maps=FOLDER] [charts=FOLDER]</c>: the Wiki's pages
/// from an enhanced save, written out as plain text - each page given by its address (<c>wiki://battle/2206</c>), or the
/// player's country's where none is - with the time each took; and a search. What the window shows, without the window
/// (<c>docs/mechanics/wiki.md</c>). With <c>maps=</c>, each map's frames painted as PNGs into the folder, one in each mode; with <c>charts=</c>, each chart as SVG.
/// </summary>
internal static class CWikiCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck wiki <install folder> <save.hoi3> [address ...] [search=TEXT] [links] [details] [all] [events] [decisions] [campaigns] [titles] [grades] [ships] [arrows] [player=TAG] [intel=on|off] [typed] [maps=FOLDER] [charts=FOLDER]");
			return 2;
		}
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, CCountries.Load(directories, localisation, warnings.Add), args[2], null, null, warnings.Add);
		// intel=on|off: the Wiki read with its fog of war on or off (wiki.md, section 10), whatever the save says; another
		// word off.
		bool intelled = false;
		if (args.FirstOrDefault(a => a.StartsWith("intel=", StringComparison.Ordinal)) is { } intel)
		{
			intelled = true;
			state.GamePlay.WikiIntel = OpenHOI3.Sim.Settings.CWikiIntelRuleNames.Named(intel["intel=".Length..])
				?? OpenHOI3.Sim.Settings.EWikiIntelRule.Open;
		}
		var wiki = new CWiki(localisation.Localise) { Map = map, LaidMods = directories.Mods };
		if (intelled)
		{
			// Its main page set beside an open reader's: no "Did you know" drawn by chance.
			wiki.Rotation = null;
		}
		// The page about the Wiki says what the tool knows: built from the sources, its Lua, and - only where that page is
		// asked for, its files being read for it - the original's file checksum. No Godot and no play checksum.
		wiki.EngineFacts = new CWikiEngineFacts(EngineVersion: "", Lua: OpenHOI3.Lua.Native.CLuaInterpreter.Description,
			FileChecksum: args.Skip(3).Any(a => CWikiAddress.Parse(a)?.Kind == EWikiKind.Special)
				? OpenHOI3.Content.Checksum.CFileChecksum.Compute(OpenHOI3.Content.Checksum.CChecksumSearchPath.For(directories)).Checksum
				: null);
		ShowLinks = args.Contains("links");
		ShowDetails = args.Contains("details");
		ShowAll = args.Contains("all");
		string? maps = args.FirstOrDefault(a => a.StartsWith("maps=", StringComparison.Ordinal))?["maps=".Length..];
		string? html = args.FirstOrDefault(a => a.StartsWith("html=", StringComparison.Ordinal))?["html=".Length..];
		string? charts = args.FirstOrDefault(a => a.StartsWith("charts=", StringComparison.Ordinal))?["charts=".Length..];
		// note=FILE: an article of the player's written as the file's text, named as the file is, before any page is made
		// (wiki.md, section 8.1) - the game's notes only, nothing of the save's changed.
		foreach (string file in args.Where(a => a.StartsWith("note=", StringComparison.Ordinal)).Select(a => a["note=".Length..]))
		{
			string name = Path.GetFileNameWithoutExtension(file);
			state.Notes.Write(CWikiNotes.Key(CWikiNotes.Article(name)), name, File.ReadAllText(file), true, state.Date.DayNumber);
		}
		// find=TEXT: find in page on each page, as the window finds it, a table with a gallery read as its boxes (wiki.md, section 5).
		string? find = args.FirstOrDefault(a => a.StartsWith("find=", StringComparison.Ordinal))?["find=".Length..];
		// player=TAG: the pages as that country's player reads them - the war squares' side among them - not the save's.
		string player = args.FirstOrDefault(a => a.StartsWith("player=", StringComparison.Ordinal))?["player=".Length..]
			?? state.Played.FirstOrDefault().Value ?? "GER";
		var addresses = args.Skip(3).Where(a => !a.StartsWith("search=", StringComparison.Ordinal) && !a.StartsWith("maps=", StringComparison.Ordinal)
			&& !a.StartsWith("find=", StringComparison.Ordinal) && !a.StartsWith("player=", StringComparison.Ordinal)
			&& !a.StartsWith("html=", StringComparison.Ordinal) && !a.StartsWith("charts=", StringComparison.Ordinal) && !a.StartsWith("note=", StringComparison.Ordinal)
			&& !a.StartsWith("intel=", StringComparison.Ordinal) && a != "typed"
			&& a != "links" && a != "details" && a != "all" && a != "events" && a != "decisions" && a != "campaigns" && a != "titles" && a != "grades"
			&& a != "ships" && a != "arrows")
			.Select(CWikiAddress.Parse).Where(a => a is not null).Select(a => a!.Value).ToList();
		if (args.Contains("campaigns"))
		{
			Campaigns(state, wiki.Words, map);
		}
		if (args.Contains("titles"))
		{
			CWikiTitlesCheck.Run(state, wiki.Words, map, ShowAll);
		}
		if (args.Contains("grades"))
		{
			CWikiGradesCheck.Run(state, wiki.Words, map, ShowAll);
		}
		// ships: each battle at sea's ships, recorded or made out of its fleets (CWikiShipsCheck).
		if (args.Contains("ships"))
		{
			CWikiShipsCheck.Run(state, wiki.Words, ShowAll);
		}
		// arrows: how many land battles' maps draw an attack's arrow, and where the attackers of those with none stood
		// (CWikiBattleArrowsCheck).
		if (args.Contains("arrows"))
		{
			CWikiBattleArrowsCheck.Run(state, wiki.Words, map, ShowAll, ShowDetails);
		}
		if (addresses.Count == 0 && !args.Contains("events") && !args.Contains("decisions") && !args.Contains("campaigns") && !args.Contains("titles")
			&& !args.Contains("grades") && !args.Contains("ships") && !args.Contains("arrows"))
		{
			addresses.Add(CWiki.Home);
		}
		// intel=: the game's hash before the pages, set beside its hash after them - the Wiki reads the game and changes nothing.
		ulong hashBefore = intelled ? OpenHOI3.Sim.Replay.CStateHash.Whole(OpenHOI3.Sim.Replay.CStateHash.Of(state)) : 0;
		if (intelled)
		{
			// The countries the reader knows to less than a year back, by its spies or its months', and those live to it.
			CWikiAccess reader = wiki.Access(state, player);
			var lagged = state.Countries.Where(c => OpenHOI3.Sim.Countries.CCountryLists.OwnedCount(state, c.Tag) > 0)
				.Select(c => (Tag: c.Tag.Value, Live: reader.IsLive(c.Tag.Value), Lag: reader.LagOf(c.Tag.Value), Spy: reader.LiveSpyFactor(c.Tag.Value))).ToList();
			Console.WriteLine($"==== intel for {player} under {reader.Rule}: live {string.Join(" ", lagged.Where(c => c.Live).Select(c => c.Tag))}");
			Console.WriteLine("  known to less than a year back: " + string.Join(", ", lagged.Where(c => !c.Live && c.Lag < CWikiAccess.PublicLagDays)
				.Select(c => $"{c.Tag} {c.Lag} days (factor {c.Spy.Factor:0.###}{(c.Spy.HasNone ? ", no whole spy" : "")}; "
					+ $"{reader.KnownSource(c.Tag)}, collected {CDate.FromDayNumber(reader.Collected(c.Tag, reader.KnownDay(c.Tag)).Day)})")));
			IntelRows(state);
			// The latest battle the reader's side did not fight that it sees at a past day, and the latest it may not open yet.
			var record = new CWikiRecord(state, wiki.Words);
			var foreign = record.AllBattles().Where(b => !reader.IsParticipant(b))
				.Select(b => new CWikiAddress(EWikiKind.Battle, b.ToString(System.Globalization.CultureInfo.InvariantCulture)))
				.Where(a => reader.SeenDay(a) > 0).OrderByDescending(a => reader.FirstHour(a)).ToList();
			string Named(IEnumerable<CWikiAddress> found) => found.Select(a => a.ToString()).FirstOrDefault() ?? "none";
			Console.WriteLine($"  not fought, seen at a past day: {Named(foreign.Where(reader.Visible))}; not fought, not yet open: {Named(foreign.Where(a => !reader.Visible(a)))}");
		}
		if (args.Contains("typed") && args.Any(a => a.StartsWith("search=", StringComparison.Ordinal)) && addresses.Count > 0)
		{
			Typed(wiki, state, args.First(a => a.StartsWith("search=", StringComparison.Ordinal))["search=".Length..], player, "before the pages");
		}
		foreach (CWikiAddress address in addresses)
		{
			var clock = Stopwatch.StartNew();
			CWikiPage? page = wiki.Page(state, address, player);
			Console.WriteLine($"==== {address} ({clock.ElapsedMilliseconds} ms)");
			if (intelled)
			{
				Intel(state, map, directories, localisation, wiki, address, page, player);
			}
			Console.WriteLine(page is null ? "(no such page)" : Write(page));
			if (page is not null && find is not null)
			{
				Find(page, find);
			}
			if (page is not null && maps is not null)
			{
				WriteMaps(map, page, address, maps);
				TimeScenes(new CWikiRecord(state, wiki.Words) { Map = map }, address);
			}
			if (page is not null && html is not null)
			{
				// The page saved as the window's Save menu saves it, its maps painted in their scenes' modes; no pictures of the install's.
				var writer = new CWikiHtml(wiki.Words, _ => null, (strip, frame) => CPngFile.Bytes(CWikiMapPainter.Paint(map, strip, frame,
					strip.Mode ?? strip.Scene?.Mode ?? EWikiMapMode.Mixed, CWikiHtml.MapWidth, CWikiHtml.MapHeight), CWikiHtml.MapWidth, CWikiHtml.MapHeight));
				System.IO.Directory.CreateDirectory(html);
				string path = System.IO.Path.Combine(html, CWikiHtml.FileStem(page.Title, state.Date, address) + ".html");
				System.IO.File.WriteAllText(path, writer.Write(page, wiki.Words.Date(state.Date)));
				Console.WriteLine($"  [saved {path}]");
			}
			if (page is not null && charts is not null)
			{
				WriteCharts(wiki, page, address, charts);
			}
		}
		if (intelled)
		{
			ulong hashAfter = OpenHOI3.Sim.Replay.CStateHash.Whole(OpenHOI3.Sim.Replay.CStateHash.Of(state));
			Console.WriteLine($"==== state hash {hashBefore:X16} before the pages, {hashAfter:X16} after: {(hashBefore == hashAfter ? "untouched" : "CHANGED")}");
		}
		if (args.Contains("events"))
		{
			Events(new CWikiRecord(state, wiki.Words));
		}
		if (args.Contains("decisions"))
		{
			Decisions(new CWikiRecord(state, wiki.Words));
		}
		if (args.FirstOrDefault(a => a.StartsWith("search=", StringComparison.Ordinal)) is { } search)
		{
			// typed: the text searched as it is typed, a letter at a time from the second, each keystroke timed - the index
			// made first, as the window warms it before the box is typed into; with pages asked for, typed before them too,
			// so that what reading them costs the search is the difference.
			if (args.Contains("typed"))
			{
				Typed(wiki, state, search["search=".Length..], player, "after the pages");
			}
			var clock = Stopwatch.StartNew();
			var found = wiki.Search(state, search["search=".Length..], player: player);
			Console.WriteLine($"==== search '{search["search=".Length..]}' ({clock.ElapsedMilliseconds} ms)");
			foreach ((CWikiAddress address, string name, string kind) in found)
			{
				Console.WriteLine($"  {address}  {CWindows1252.ToDisplay(name)}  ({kind})");
			}
		}
		return 0;
	}

	/// <summary>
	/// <c>typed</c>: <paramref name="text"/> searched as it is typed, a letter at a time from the second, each keystroke
	/// timed - the index warmed first, as the window warms it before the box is typed into.
	/// </summary>
	private static void Typed(CWiki wiki, CGameState state, string text, string player, string when)
	{
		var warm = Stopwatch.StartNew();
		wiki.WarmSearch(state);
		Console.WriteLine($"==== index made ({warm.ElapsedMilliseconds} ms)");
		long all = 0;
		for (int length = 2; length <= text.Length; length++)
		{
			var key = Stopwatch.StartNew();
			int count = wiki.Search(state, text[..length], player: player).Count;
			all += key.ElapsedMilliseconds;
			Console.WriteLine($"  '{text[..length]}': {count} found, {key.ElapsedMilliseconds} ms");
		}
		Console.WriteLine($"==== typed '{text}' {when}: {all} ms in all");
	}

	/// <summary>
	/// Find in page with <c>find=</c>: every place the text stands, in the order Next goes to them -
	/// which text of which part, a table's row, and the words around it.
	/// </summary>
	private static void Find(CWikiPage page, string text)
	{
		List<CWikiFindMatch> found = CWikiFind.Find(page, text);
		Console.WriteLine($"  [find '{text}': {found.Count} places]");
		foreach (CWikiFindMatch match in found)
		{
			string said = match.Holder switch
			{
				List<CWikiRun> runs => CWikiFind.RunsText(runs),
				CWikiMapMoment moment => match.In == EWikiFindIn.StepName ? moment.Name : moment.Caption,
				CWikiMapScene scene => scene.Moments[0].Caption,
				CWikiMapFrame frame => frame.Caption,
				CWikiBlock block => (match.In == EWikiFindIn.Hint ? block.Hint : match.In == EWikiFindIn.Note ? block.Note : block.Subheading) ?? "",
				CWikiSection section => (match.In == EWikiFindIn.Hint ? section.Hint : section.Heading) ?? "",
				_ => "",
			};
			int from = Math.Max(0, match.Start - 30), to = Math.Min(said.Length, match.Start + match.Length + 30);
			string around = said.Length == 0 ? "" : said[from..to];
			string opens = string.Join(" > ", match.Opens.Select(part => part.GetType().Name[1..]));
			Console.WriteLine($"    {match.In}{(match.Row >= 0 ? $" row {match.Row}" : "")}{(opens.Length > 0 ? $" in {opens}" : "")}: …{CWindows1252.ToDisplay(around)}…");
		}
	}

	/// <summary>
	/// With <c>decisions</c> given: the record's decisions taken, by whether each has a page of its own (<c>wiki.md</c>, section
	/// 4, <i>Decision</i>) - its title, how often, who took it and why one has none: no title in words, or none the game
	/// declares by its name.
	/// </summary>
	private static void Decisions(CWikiRecord r)
	{
		var takings = r.DecisionTakings();
		Console.WriteLine($"==== decisions: {takings.Count} taken {takings.Values.Sum(t => t.Count)} times; with a page {takings.Keys.Count(n => CWikiDecisionPage.HasPage(r, n))}");
		foreach ((string name, var list) in takings.OrderBy(p => CWikiDecisionPage.HasPage(r, p.Key) ? 0 : 1).ThenByDescending(p => p.Value.Count))
		{
			string why = CWikiDecisionPage.HasPage(r, name) ? "page" : r.DecisionOf(name) is null ? "not declared" : "no title";
			string by = string.Join(" ", list.GroupBy(t => t.By).Select(g => $"{g.Key}:{g.Count()}"));
			Console.WriteLine($"  {name,-48} x{list.Count,-5} {why,-12} '{r.Words.Game(name + "_title")}' by {by}; first {r.Words.ShortDate(list[0].Hour)} {list[0].Country}");
		}
	}

	/// <summary>
	/// With <c>events</c> given: the record's events fired, by whether each has a page of its own (<c>wiki.md</c>, section
	/// 4, <i>Event</i>) - how many events and firings are left out, and the most fired of each.
	/// </summary>
	/// <summary>
	/// With <c>campaigns</c>: every war's campaigns (<c>wiki.md</c>, section 2), each its id, dates, battles and name, and
	/// the time the grouping of every war took - three times, each on a record read afresh with its battles worked out
	/// first, so that the time is the grouping's alone.
	/// </summary>
	private static void Campaigns(CGameState state, CWikiWords words, CMap map)
	{
		CWikiRecord r = null!;
		for (int round = 0; round < 3; round++)
		{
			r = new CWikiRecord(state, words) { Map = map };
			r.AllBattles();
			r.EngagementsOfWar(1);
			var clock = Stopwatch.StartNew();
			for (int war = 1; war <= state.Wars.Count; war++)
			{
				r.Campaigns(war, out _);
			}
			long all = clock.ElapsedMilliseconds;
			// The grouping alone, on a record of its own, without the names and the sides.
			var alone = new CWikiRecord(state, words) { Map = map };
			alone.AllBattles();
			var lands = Enumerable.Range(1, state.Wars.Count).Select(war => alone.EngagementsOfWar(war).Select(alone.Eng)
				.Where(e => e.Kind == OpenHOI3.Sim.Combat.ECombatKind.Land).ToList()).ToList();
			var seas = Enumerable.Range(1, state.Wars.Count).Select(war => alone.EngagementsOfWar(war).Select(alone.Eng)
				.Where(e => CWikiSeaCampaignGrouping.IsAtSea(e.Kind)).ToList()).ToList();
			_ = alone.LandPieces;
			clock.Restart();
			var groups = new List<List<CWikiCampaignGrouping.CGroup>>();
			for (int war = 1; war <= state.Wars.Count; war++)
			{
				groups.Add(CWikiCampaignGrouping.Of(alone, war, lands[war - 1]));
			}
			long landAlone = clock.ElapsedMilliseconds;
			// And the battles at sea, joined and chained, alone - the land's pieces worked out before, once a record.
			clock.Restart();
			for (int war = 1; war <= state.Wars.Count; war++)
			{
				CWikiSeaCampaignGrouping.Of(alone, war, groups[war - 1], seas[war - 1]);
			}
			Console.WriteLine($"==== campaigns of {state.Wars.Count} wars made in {all} ms, grouped alone in {landAlone} ms, at sea in {clock.ElapsedMilliseconds} ms more (round {round + 1})");
		}
		// Each campaign's result as its infobox gives it, from its page made on a record with no map, so as to draw none.
		var unmapped = new CWikiRecord(state, words);
		// Its losses' band, and the divisions it lost at sea, where any were; every division lost at sea counted once.
		string[] bands = { words.Text("WIKI_INFO_CASUALTIES", "Casualties and losses"), words.Text("WIKI_INFO_CASUALTIES_ONLY", "Casualties"), words.Text("WIKI_INFO_LOSSES", "Losses") };
		var drownedCounted = new HashSet<int>();
		void Losses(CWikiCampaign c, string indent)
		{
			CWikiPage? page = CWikiCampaignPage.Build(unmapped, c.Id);
			string band = page?.Infobox.FirstOrDefault(row => row.Band && bands.Contains(row.Label))?.Label ?? "(none)";
			var drowned = CWikiCampaignResult.LostAtSea(r, c.War, c.AllBattles);
			drowned.ForEach(l => drownedCounted.Add(l.Id));
			(int lost1, int lost2) = CWikiCampaignResult.DivisionsLost(r, c.War, c.Engagements[0].Start, drowned);
			Console.WriteLine($"{indent}losses: {band}" + (drowned.Count > 0 ? $"; divisions lost at sea {lost1}-{lost2}" : ""));
		}
		for (int war = 1; war <= state.Wars.Count; war++)
		{
			var campaigns = r.Campaigns(war, out int smaller);
			int land = r.EngagementsOfWar(war).Where(n => r.Eng(n).Kind == OpenHOI3.Sim.Combat.ECombatKind.Land).Select(r.BattleOf).Distinct().Count();
			Console.WriteLine($"== war {war} {CWindows1252.ToDisplay(r.WarName(war))}: {campaigns.Count} campaigns, {campaigns.Sum(c => c.Battles.Count)} of {land} land battles, {smaller} smaller");
			foreach (CWikiCampaign c in campaigns)
			{
				Console.WriteLine($"  {c.Id,7} {CWindows1252.ToDisplay(r.CampaignDates(c, cell: true)),-40} {c.Battles.Count,5}  {CWindows1252.ToDisplay(c.Display)}"
					+ $"  [{c.Land}/{c.Continent}, {c.First} v {c.Second}]");
				// Its result, and for one judged by the ground each side's take of the provinces fought over.
				CWikiInfoRow? result = CWikiCampaignPage.Build(unmapped, c.Id)?.Infobox.FirstOrDefault(row => row.Label == words.Text("WIKI_INFO_RESULT", "Result"));
				CWikiCampaignResult.COutcome o = CWikiCampaignResult.Judge(r, c);
				Console.WriteLine($"          result: {(result?.Value is { } v ? CWindows1252.ToDisplay(string.Concat(v.Select(x => x.Text))) : "(none)")}  [{o.Kind}"
					+ (o.Kind is EWikiCampaignResult.Gained or EWikiCampaignResult.Inconclusive ? $": {o.Gained1}-{o.Gained2} of {o.Fought}]" : "]"));
				Losses(c, "          ");
				// The battles at sea that joined it, by the zones fought in, most first.
				if (c.SeaBattles.Count > 0)
				{
					(int ships1, int ships2) = CWikiCampaignResult.ShipsLost(r, c, c.SeaBattles);
					string zones = string.Join(", ", c.SeaBattles.GroupBy(b => r.Eng(b).Province).OrderByDescending(g => g.Count()).ThenBy(g => g.Key)
						.Select(g => $"{CWindows1252.ToDisplay(r.Province(g.Key))} {g.Count()}"));
					Console.WriteLine($"          joined at sea: {c.SeaBattles.Count} ({c.SeaBattles.Count(b => r.Eng(b).Kind == OpenHOI3.Sim.Combat.ECombatKind.NavalBombing)} air attacks on shipping), warships sunk {ships1}-{ships2}: {zones}");
				}
			}
			// Its campaigns at sea, each with its raids and its result by the warships sunk.
			var atSea = r.CampaignsAtSea(war, out int smallerAtSea);
			int seaBattles = r.EngagementsOfWar(war).Where(n => CWikiSeaCampaignGrouping.IsAtSea(r.Eng(n).Kind)).Select(r.BattleOf).Distinct().Count();
			int joined = campaigns.Sum(c => c.SeaBattles.Count);
			var table = r.T("convoy_raid");
			int raids = table.Where(CWikiRecord.C(table, "war"), war).Count;
			if (seaBattles + raids == 0)
			{
				continue;
			}
			Console.WriteLine($"== war {war} at sea: {seaBattles} battles at sea, {joined} joined campaigns on land, {atSea.Sum(c => c.Battles.Count)} in {atSea.Count} campaigns at sea, "
				+ $"{seaBattles - joined - atSea.Sum(c => c.Battles.Count)} in {smallerAtSea} smaller; raids {atSea.Sum(c => c.Raids.Count)} of {raids} counted");
			foreach (CWikiCampaign c in atSea)
			{
				(int ships1, int ships2) = CWikiCampaignResult.ShipsLost(r, c, c.Battles);
				(int convoy1, int convoy2) = CWikiCampaignResult.ConvoyLost(r, c);
				Console.WriteLine($"  sea {c.Id,7} {CWindows1252.ToDisplay(r.CampaignDates(c, cell: true)),-40} {c.Battles.Count,5}  {CWindows1252.ToDisplay(c.Display)}"
					+ $"  [{c.First} v {c.Second}; {c.Battles.Count(b => r.Eng(b).Kind == OpenHOI3.Sim.Combat.ECombatKind.NavalBombing)} air attacks on shipping; warships {ships1}-{ships2}, convoy ships {convoy1}-{convoy2} from {c.Raids.Count} raids]");
				CWikiInfoRow? result = CWikiCampaignPage.Build(unmapped, c.Id)?.Infobox.FirstOrDefault(row => row.Label == words.Text("WIKI_INFO_RESULT", "Result"));
				CWikiCampaignResult.COutcome o = CWikiCampaignResult.Judge(r, c);
				Console.WriteLine($"  sea     result: {(result?.Value is { } v ? CWindows1252.ToDisplay(string.Concat(v.Select(x => x.Text))) : "(none)")}  [{o.Kind}"
					+ (o.Kind is EWikiCampaignResult.Sunk or EWikiCampaignResult.Inconclusive ? $": sank {o.Gained1}-{o.Gained2} of {o.Fought}]" : "]"));
				Losses(c, "  sea     ");
			}
		}
		// The divisions lost at sea that no listed campaign counts: those the record ties to no engagement, and those of a
		// battle in no campaign.
		var atSeaAll = CWikiSeaAirLists.AtSea(r);
		Console.WriteLine($"== divisions lost at sea: {atSeaAll.Count}, {drownedCounted.Count} in campaigns, {atSeaAll.Count(l => l.Engagement == 0)} tied to no engagement");
		// Every listed campaign's address opening it, and no two of a war shown by one title (wiki.md, section 2).
		var listed = Enumerable.Range(1, state.Wars.Count).SelectMany(r.AllCampaigns).ToList();
		var astray = listed.Where(c => !ReferenceEquals(r.Campaign(c.Id), c)).ToList();
		var alike = listed.GroupBy(c => (c.War, c.Display)).Where(g => g.Count() > 1).ToList();
		Console.WriteLine($"== addresses: {listed.Count - astray.Count} of {listed.Count} listed campaigns open their own page"
			+ string.Concat(astray.Select(c => $"; {c.Id} of war {c.War} opens {(r.Campaign(c.Id) is { } other ? $"war {other.War}'s" : "none")}")));
		Console.WriteLine($"== titles: {alike.Count} shared within a war" + string.Concat(alike.Select(g => $"; war {g.Key.War} {CWindows1252.ToDisplay(g.Key.Display)} ({string.Join(", ", g.Select(c => c.Id))})")));
	}

	/// <summary>
	/// intel=: the rows of what each country knows of each other (intel_change), and the record's rows and memory in all;
	/// and the rows the table of a row a month for each pair the Wiki can read - what it took the place of - would have
	/// written over the same days: at each month's turn from its first row, the pairs whose last row by then is not none.
	/// </summary>
	private static void IntelRows(CGameState state)
	{
		if (state.Playthrough.TableNamed(OpenHOI3.Sim.Playthrough.CPlaythroughIntel.TableName) is not { } table)
		{
			return;
		}
		int country = table.ColumnOf("country"), target = table.ColumnOf("target"), spies = table.ColumnOf("spies"), allied = table.ColumnOf("allied");
		var held = new Dictionary<(int, int), bool>();
		long monthly = 0;
		int row = 0;
		if (table.Count > 0)
		{
			for (CDate month = CDate.FromDayNumber((int)(table.Hours[0] / CGameState.HoursPerDay)); month.DayNumber <= state.Date.DayNumber; month = month.AddMonths(1))
			{
				CDate turn = new(month.Year, month.Month, 1);
				for (; row < table.Count && table.Hours[row] / CGameState.HoursPerDay <= turn.DayNumber; row++)
				{
					held[(table[row, country], table[row, target])] = table[row, spies] > 0 || table[row, allied] != 0;
				}
				if (turn.DayNumber >= table.Hours[0] / CGameState.HoursPerDay)
				{
					monthly += held.Values.Count(h => h);
				}
			}
		}
		Console.WriteLine($"  intel_change: {table.Count} rows (a row a month for each pair would be {monthly}); the record {state.Playthrough.Rows} rows, {state.Playthrough.MemoryBytes()} bytes");
	}

	/// <summary>
	/// intel=: the day the reader sees a page at under the rule (wiki.md, section 10) - its countries' days and lags - and
	/// whether the page shown is, line for line, the page an open reader reads as of that day.
	/// </summary>
	private static void Intel(CGameState state, CMap map, CDirectorySettings directories, CLocalisation localisation, CWiki wiki, CWikiAddress address,
		CWikiPage? page, string player)
	{
		CWikiAccess access = wiki.Access(state, player);
		int seen = access.SeenDay(address), shown = access.ShownDay(address);
		string When(int day) => day == 0 ? "live" : $"{CDate.FromDayNumber(day)} ({access.Today - day} days back)";
		Console.WriteLine($"  intel: {access.Rule} for {player}; seen {When(seen)}; shown {When(shown)}; visible {access.Visible(address)}; world day {When(access.WorldDay >= access.Today ? 0 : access.WorldDay)}"
			+ (access.SeenSource(address) is { } source ? $"; source {source.Source}, collected {CDate.FromDayNumber(source.Day)}" : ""));
		// The main page is made today, each item at its own day (CWikiMainSight): the day each subject it links is seen at.
		if (page is not null && address.Kind == EWikiKind.Main && !access.FullAccess)
		{
			var linked = new List<CWikiAddress>();
			CWikiRelink.Each(page, link =>
			{
				if (link.Kind is EWikiKind.Battle or EWikiKind.War or EWikiKind.Unit or EWikiKind.Leader or EWikiKind.Pocket or EWikiKind.Country
					or EWikiKind.Story && !linked.Contains(link))
				{
					linked.Add(link);
				}
				return link;
			});
			foreach (CWikiAddress link in linked)
			{
				Console.WriteLine($"  intel: on the main page {link} seen {When(access.SeenDay(link))}, first {(access.FirstHour(link) is long first and >= 0 ? CDate.FromDayNumber((int)(first / CGameState.HoursPerDay)).ToString() : "always")}, visible {access.Visible(link)}");
			}
		}
		if (page is null || shown == 0)
		{
			return;
		}
		var rule = state.GamePlay.WikiIntel;
		state.GamePlay.WikiIntel = OpenHOI3.Sim.Settings.EWikiIntelRule.Open;
		try
		{
			var open = new CWiki(localisation.Localise) { Map = map, LaidMods = directories.Mods, Rotation = null };
			CWikiPage? revision = open.Page(state, address with { AsOfDay = shown }, player);
			// The main page's box of the briefing is the restricted reader's alone.
			string briefing = wiki.Words.Text("WIKI_MAIN_INTELLIGENCE", "Recent intelligence");
			var mine = CWikiPageText.Lines(page, wiki.Words).Where(line => line.Part != briefing).ToList();
			var theirs = revision is null ? new List<(string Part, string Line)>() : CWikiPageText.Lines(revision, open.Words);
			int differ = mine.Zip(theirs).TakeWhile(x => x.First == x.Second).Count();
			Console.WriteLine(revision is not null && mine.SequenceEqual(theirs)
				? $"  intel: the page is its revision as of {CDate.FromDayNumber(shown)}, line for line ({mine.Count} lines), title '{page.Title}' / '{revision.Title}'"
				: $"  intel: DIFFERS from its revision as of {CDate.FromDayNumber(shown)} at line {differ}: '{(differ < mine.Count ? mine[differ].Line : "")}' / '{(differ < theirs.Count ? theirs[differ].Line : "")}'");
		}
		finally
		{
			state.GamePlay.WikiIntel = rule;
		}
	}

	private static void Events(CWikiRecord r)
	{
		if (r.Record.TableNamed("event") is not { } table)
		{
			Console.WriteLine("==== events: the record has none");
			return;
		}
		int column = CWikiRecord.C(table, "event");
		int countryColumn = CWikiRecord.C(table, "country");
		var fired = new Dictionary<int, int>();
		var by = new Dictionary<int, Dictionary<string, int>>();
		for (int row = 0; row < table.Count; row++)
		{
			int id = table[row, column];
			fired[id] = fired.GetValueOrDefault(id) + 1;
			var countries = by.TryGetValue(id, out var c) ? c : by[id] = new Dictionary<string, int>();
			string tag = r.Text(table[row, countryColumn]);
			countries[tag] = countries.GetValueOrDefault(tag) + 1;
		}
		static string Short(string text) => text.Length > 40 ? text[..40] : text;
		string For(int id) => string.Join(" ", by[id].OrderByDescending(p => p.Value).Take(4).Select(p => $"{p.Key}:{p.Value}"));
		var byId = r.State.Events.GroupBy(e => e.Id).ToDictionary(g => g.Key, g => g.First());
		var shown = fired.Where(p => CWikiEventPage.HasPage(r, p.Key)).OrderByDescending(p => p.Value).ToList();
		var hidden = fired.Where(p => !CWikiEventPage.HasPage(r, p.Key)).OrderByDescending(p => p.Value).ToList();
		Console.WriteLine($"==== events: {fired.Count} fired {table.Count} times; with a page {shown.Count} ({shown.Sum(p => p.Value)} firings), left out {hidden.Count} ({hidden.Sum(p => p.Value)} firings)");
		string Said(KeyValuePair<int, int> p) => byId.TryGetValue(p.Key, out var e)
			? $"  {p.Key,8} x{p.Value,-7} title '{e.Title}' -> '{r.Words.Game(e.Title)}', desc '{Short(e.Description.Length == 0 ? "" : r.Words.Game(e.Description))}', options {e.Options.Count}, triggered only {e.IsTriggeredOnly}, picture '{e.Picture}', {System.IO.Path.GetFileName(e.File)}, for {For(p.Key)}"
			: $"  {p.Key,8} x{p.Value,-7} (the game declares no such event)";
		Console.WriteLine("  -- with a page, the most fired --");
		foreach (var p in shown.Take(ShowAll ? int.MaxValue : 30))
		{
			Console.WriteLine(Said(p));
		}
		Console.WriteLine("  -- left out, the most fired --");
		foreach (var p in hidden.Take(ShowAll ? int.MaxValue : 30))
		{
			Console.WriteLine(Said(p));
		}
	}

	/// <summary>With <c>links</c> given, each link is written with its address, <c>&lt;words|wiki://...&gt;</c>.</summary>
	/// <summary>The modes a map is painted in: the one it names, else each a reader is offered (<see cref="CWikiMapColouring.Offered"/>).</summary>
	private static IReadOnlyList<EWikiMapMode> ModesOf(EWikiMapMode? named) => named is { } mode ? new[] { mode } : CWikiMapColouring.Offered;

	/// <summary>A page's map frames painted as the export paints them, at its size, a PNG a frame in each mode offered: <c>pocket-12-1-mixed.png</c>.</summary>
	private static void WriteMaps(CMap map, CWikiPage page, CWikiAddress address, string folder)
	{
		System.IO.Directory.CreateDirectory(folder);
		string stem = address.ToString().Replace(CWikiAddress.Scheme, "").Replace('/', '-').Trim('-');
		int strip = 0;
		foreach (CWikiMapStrip found in page.Sections.SelectMany(section => Strips(section.Blocks)))
		{
			strip++;
			for (int frame = 0; frame < found.Frames.Count; frame++)
			{
				foreach (EWikiMapMode mode in ModesOf(found.Mode ?? found.Scene?.Mode))
				{
					string path = System.IO.Path.Combine(folder, $"{stem}{(strip > 1 ? "-" + strip : "")}-{frame + 1}-{mode.ToString().ToLowerInvariant()}.png");
					CPngFile.Write(path, CWikiMapPainter.Paint(map, found, found.Frames[frame], mode, CWikiHtml.MapWidth, CWikiHtml.MapHeight),
						CWikiHtml.MapWidth, CWikiHtml.MapHeight);
					Console.WriteLine($"  [painted {path}]");
				}
			}
		}
		// The infobox's map, and a slider's first, middle and last moments, each in every mode, its overlays sketched over it.
		var scenes = new List<(string Name, CWikiMapScene Scene, List<int> Moments)>();
		if (page.InfoboxMap is { } infobox)
		{
			scenes.Add(("infobox", infobox, Enumerable.Range(0, infobox.Moments.Count).ToList()));
		}
		int sliders = 0;
		foreach (CWikiMapScene slider in page.Sections.SelectMany(section => section.Blocks).Select(block => block.MapSlider).OfType<CWikiMapScene>())
		{
			int n = slider.Moments.Count;
			scenes.Add(($"slider{(++sliders > 1 ? sliders.ToString() : "")}", slider, new[] { 0, n / 4, n / 2, n - 1 }.Where(i => i >= 0).Distinct().ToList()));
		}
		foreach ((string name, CWikiMapScene scene, List<int> moments) in scenes)
		{
			foreach (int index in moments)
			{
				foreach (EWikiMapMode mode in ModesOf(scene.Mode))
				{
					var clock = Stopwatch.StartNew();
					byte[] pixels = CWikiMapPainter.Paint(map.ProvinceAt, scene, scene.Moments[index], mode, CWikiHtml.MapWidth, CWikiHtml.MapHeight);
					CWikiMapSketch.Draw(pixels, CWikiHtml.MapWidth, CWikiHtml.MapHeight, scene, scene.Moments[index]);
					string path = System.IO.Path.Combine(folder, $"{stem}-{name}-{index + 1}-{mode.ToString().ToLowerInvariant()}.png");
					CPngFile.Write(path, pixels, CWikiHtml.MapWidth, CWikiHtml.MapHeight);
					Console.WriteLine($"  [painted {path}, {clock.ElapsedMilliseconds} ms: {scene.Moments[index].Caption}]");
				}
			}
		}
	}

	/// <summary>
	/// How long a page's map scenes take to build, alone: on a record read afresh - its tables' caches made in the build -
	/// and again on the same record.
	/// </summary>
	private static void TimeScenes(CWikiRecord r, CWikiAddress address)
	{
		var places = CWikiMapPlaces.Of(r.Map!);
		Action? build = address.Kind switch
		{
			EWikiKind.Unit when int.TryParse(address.Id, out int id) => () => CWikiUnitMap.Scenes(r, places, id),
			EWikiKind.Province when int.TryParse(address.Id, out int id) => () => CWikiProvinceMap.Scene(r, places, id),
			EWikiKind.Battle when int.TryParse(address.Id, out int id) => () => CWikiBattleMap.Scene(r, id),
			EWikiKind.Country => () => CWikiCountryMap.Scenes(r, places, address.Id),
			EWikiKind.War when int.TryParse(address.Id, out int war) && war >= 1 && war <= r.State.Wars.Count => () =>
			{
				var t = r.T("war_started");
				int row = t.Where(CWikiRecord.C(t, "war"), war).FirstOrDefault(-1);
				var game = r.State.Wars[war - 1];
				CWikiWarMap.Scene(r, places, war, game.Attackers.FirstOrDefault().Value ?? "", game.Defenders.FirstOrDefault().Value ?? "",
					row >= 0 ? t.Hours[row] : r.Began, CWikiMapLand.WarEnd(r, war));
			},
			_ => null,
		};
		if (build is null)
		{
			return;
		}
		var clock = Stopwatch.StartNew();
		build();
		long cold = clock.ElapsedMilliseconds;
		clock.Restart();
		build();
		Console.WriteLine($"  [scenes built in {cold} ms on a fresh record, {clock.ElapsedMilliseconds} ms again]");
	}

	/// <summary>
	/// A moment's overlays a line a kind: each stack of counters - its province, how many, its type and its words - each arrow
	/// from province to province, each label and where it stands.
	/// </summary>
	private static string Overlays(CWikiMapScene scene, CWikiMapMoment moment, string indent)
	{
		var text = new StringBuilder();
		foreach (CWikiMapLayer layer in scene.LayersOf(moment))
		{
			switch (layer)
			{
				case CWikiMapItems<CWikiMapMarker> markers when markers.Items.Count > 0:
					text.AppendLine($"{indent}[counters: " + string.Join("; ", markers.Items.GroupBy(m => (m.At.Province, m.Shade))
						.Select(g => $"#{g.Key.Province} x{g.Count()} {g.First().Type}{(g.Last().Label.Length > 0 ? " '" + g.Last().Label + "'" : "")}"
							+ (g.Key.Shade.Own ? $" #{g.Key.Shade.R:x2}{g.Key.Shade.G:x2}{g.Key.Shade.B:x2}" : $" {g.Key.Shade.Role}"))) + "]");
					break;
				case CWikiMapItems<CWikiMapArrow> arrows when arrows.Items.Count > 0:
					text.AppendLine($"{indent}[arrows: " + string.Join(", ", arrows.Items.Select(a => $"#{a.From.Province}->#{a.To.Province} {a.Style}")) + "]");
					break;
				case CWikiMapItems<CWikiMapLabel> labels when labels.Items.Count > 0:
					text.AppendLine($"{indent}[labels: " + string.Join(", ", labels.Items.Select(l => $"'{l.Text}' at {l.At.X},{l.At.Y} h{l.Height}")) + "]");
					break;
				case CWikiMapItems<CWikiMapPath> paths when paths.Items.Count > 0:
					text.AppendLine($"{indent}[paths: " + string.Join(", ", paths.Items.Select(p => $"{p.Points.Count} points{(p.Faint ? " faint" : "")}")) + "]");
					break;
			}
		}
		return text.ToString();
	}

	/// <summary>
	/// A chart as a line of text: its style where it is not lines, its unit and lines, its points with the first's and the
	/// last's figures; and what else it carries - spans shaded, days marked, a calendar's steps, a flow's nodes and bands.
	/// </summary>
	private static string ChartLine(CWikiChart chart, string indent)
	{
		var line = new StringBuilder($"{indent}  [chart{(chart.Style == EWikiChartStyle.Lines ? "" : " " + chart.Style.ToString().ToLowerInvariant())}: {chart.Unit}");
		if (chart.Tree is null)
		{
			line.Append("; ").Append(string.Join(", ", chart.Lines.Select(l => l.Label))).Append("; ").Append(chart.Points.Count).Append(" points");
		}
		if (chart.Points.Count > 0)
		{
			line.Append($", first {string.Join("/", chart.Points[0].Values)}, last {string.Join("/", chart.Points[^1].Values)}");
		}
		if (chart.Style == EWikiChartStyle.Bars)
		{
			line.Append($", a bar {chart.BinDays} days, sums {chart.Points.Sum(p => p.Values.ElementAtOrDefault(0))}/{chart.Points.Sum(p => p.Values.ElementAtOrDefault(1))}");
		}
		// A chart that labels its lines' figures: each line's sum, its highest point and every point with details.
		if (chart.Labelled)
		{
			line.Append("; sums ").Append(string.Join("/", chart.Lines.Select((_, i) => chart.Points.Sum(p => p.Values.ElementAtOrDefault(i)))))
				.Append("; highest ").Append(string.Join("/", chart.Lines.Select((_, i) =>
				{
					var top = chart.Points.MaxBy(p => p.Values.ElementAtOrDefault(i));
					return $"{top.Values.ElementAtOrDefault(i)} {CDate.FromDayNumber(top.Day)}";
				})));
			if (ShowDetails)
			{
				line.Append("; ").Append(string.Join(" ", chart.Points.Select(p => $"{CDate.FromDayNumber(p.Day)}={string.Join("/", p.Values)}")));
			}
		}
		if (chart.Bins.Count > 0)
		{
			line.Append("; steps ").Append(string.Join(" | ", chart.Bins.Select(b => b.Label)));
		}
		if (chart.Spans.Count > 0)
		{
			line.Append("; shaded ").Append(string.Join(" | ", chart.Spans.Select(s => s.Tip.Split('\n')[0])));
		}
		if (chart.Marks.Count > 0)
		{
			line.Append("; marked ").Append(string.Join(" | ", chart.Marks.Select(m => $"{m.Symbol} {m.Label} {CDate.FromDayNumber(m.Day)}")));
		}
		if (chart.Tree is { } top)
		{
			// A tree: its boxes and levels, the top's children, and how long it takes to lay out as it opens and wholly open.
			int boxes = 0, levels = 0;
			void Walk(CWikiTreeNode node, int depth)
			{
				boxes++;
				levels = Math.Max(levels, depth + 1);
				node.Children.ForEach(c => Walk(c, depth + 1));
			}
			Walk(top, 0);
			var words = new CWikiWords(key => key);
			var watch = Stopwatch.StartNew();
			CWikiChartDrawing shown = CWikiTreeLayout.Lay(chart, words);
			double shownMs = watch.Elapsed.TotalMilliseconds;
			watch.Restart();
			CWikiChartDrawing all = CWikiTreeLayout.Lay(chart, words, _ => true);
			double allMs = watch.Elapsed.TotalMilliseconds;
			line.Append(System.FormattableString.Invariant($"; {boxes} boxes in {levels} levels; as it opens {shown.Width:0} x {shown.Height:0}, {shown.Shapes.Count} shapes, {shownMs:0.0} ms; all open {all.Width:0} x {all.Height:0}, {all.Shapes.Count} shapes, {allMs:0.0} ms; ")
				+ $"{top.Name} > {string.Join(", ", top.Children.Select(c => c.Name + (c.Note > 0 ? $" [{c.Note}]" : "")))}");
		}
		if (chart.Flows.Count > 0)
		{
			line.Append($"; {chart.Nodes.Count} nodes, {chart.Flows.Count} bands: ").Append(string.Join(" | ", chart.Flows.Select(f => $"{chart.Nodes[f.From].Label} > {chart.Nodes[f.To].Label} {f.Value}")));
		}
		return line.Append(']').ToString();
	}

	/// <summary>
	/// With <c>charts=</c>: each chart of a page laid out at the saved page's width and written as SVG standing alone - the
	/// saved page's style inside it, on white - <c>war-12-3.svg</c>, the third chart of the page.
	/// </summary>
	private static void WriteCharts(CWiki wiki, CWikiPage page, CWikiAddress address, string folder)
	{
		System.IO.Directory.CreateDirectory(folder);
		string stem = address.ToString().Replace(CWikiAddress.Scheme, "").Replace('/', '-').Trim('-');
		const string Style = "<style>text{font-family:sans-serif;font-size:12px}.axis{fill:#72777d}.unit{fill:#202122}.name{font-size:11px}"
			+ ".label,.unit{paint-order:stroke;stroke:#fff;stroke-width:3px;stroke-linejoin:round}</style>";
		int n = 0;
		foreach (CWikiChart chart in page.Sections.Concat(page.Statistics).SelectMany(s => Charts(s.Blocks)))
		{
			if (!CWikiChartLayout.Drawable(chart))
			{
				continue;
			}
			n++;
			void Write(CWikiChartDrawing d, string name)
			{
				string svg = CWikiChartSvg.Write(d, chart.Unit);
				string head = string.Create(System.Globalization.CultureInfo.InvariantCulture,
					$"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{d.Width:0}\" height=\"{d.Height + 20:0}\" viewBox=\"-10 -10 {d.Width + 20:0} {d.Height + 20:0}\">{Style}<rect x=\"-10\" y=\"-10\" width=\"100%\" height=\"100%\" fill=\"#fff\"/>");
				svg = head + svg[(svg.IndexOf('>') + 1)..];
				string path = System.IO.Path.Combine(folder, name);
				System.IO.File.WriteAllText(path, svg);
				Console.WriteLine($"  [drawn {path}]");
			}
			Write(CWikiChartLayout.Lay(chart, CWikiChartLayout.PageWidth, wiki.Words), $"{stem}-{n}.svg");
			// A tree also wholly open, every headquarters and every column of units: what a reader opening all would see.
			if (chart.Tree is not null)
			{
				Write(CWikiTreeLayout.Lay(chart, wiki.Words, _ => true), $"{stem}-{n}-open.svg");
			}
		}
	}

	private static IEnumerable<CWikiChart> Charts(IEnumerable<CWikiBlock> blocks)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.Chart is { } chart)
			{
				yield return chart;
			}
			if (block.Fold is { } fold)
			{
				foreach (CWikiChart inner in Charts(fold.Blocks))
				{
					yield return inner;
				}
			}
		}
	}

	private static IEnumerable<CWikiMapStrip> Strips(IEnumerable<CWikiBlock> blocks)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.MapStrip is { } strip)
			{
				yield return strip;
			}
			if (block.Fold is { } fold)
			{
				foreach (CWikiMapStrip inner in Strips(fold.Blocks))
				{
					yield return inner;
				}
			}
		}
	}

	private static bool ShowLinks;

	/// <summary>With <c>details</c> given, an entry's text to open is written whole, not its first words.</summary>
	private static bool ShowDetails;

	/// <summary>With <c>all</c> given, a table's every row is written, not as many as its cap shows.</summary>
	private static bool ShowAll;

	private static string Runs(IEnumerable<CWikiRun> runs) => string.Concat(runs.Select(r => Run(r) + (r.Hint is { } hint ? Hint(hint) : "")));

	/// <summary>A hint, the text behind a "[?]", on one line: <c>[?: …]</c>.</summary>
	private static string Hint(string hint) => "[?: " + hint.Replace("\n\n", " / ").Replace("\n", " / ") + "]";

	private static string Run(CWikiRun r) =>
		r.Spark is { } spark ? $"[spark: {spark.Values.Length} points, {string.Join("/", spark.Values.Take(1).Concat(spark.Values.TakeLast(1)))}]" :
		r.FlagOnly ? "[" + r.Flag + (ShowLinks && r.Link is not null ? "|" + r.Link : "") + "]" :
		r.Muted ? "(" + r.Text + ")" :
		r.Broken is not null ? "[red: " + r.Text + " - " + r.Broken + "]" :
		// A web address outside the Wiki, always with its address: what the window shows on hover.
		r.Url is not null ? "<" + r.Text + "|" + r.Url + ">" :
		(r.Flag is not null ? "[" + r.Flag + "] " : "") + (r.Link is not null ? "<" + r.Text + (ShowLinks ? "|" + r.Link : "") + ">" : r.Bold ? "**" + r.Text + "**" : r.Italic ? "_" + r.Text + "_" : r.Text)
		+ (r.Detail is not null ? " {" + r.Detail.Replace("\n", " ")[..Math.Min(80, r.Detail.Length)] + "...}" : "");

	/// <summary>
	/// A page's filter bar (<c>wiki.md</c>, section 4, <i>Filters</i>): a line a filter, its choices with their counts and
	/// the chosen in stars - a list's first 12 and how many more, every one with <c>all</c> - then the search box, what is
	/// shown, the way back and what of the address was not read.
	/// </summary>
	private static void Filters(StringBuilder text, CWikiFilterBar bar)
	{
		text.AppendLine("[filters]");
		foreach (CWikiFilterGroup group in bar.Groups)
		{
			int shown = group.Style == EWikiFilterStyle.Chips || ShowAll ? group.Options.Count : Math.Min(12, group.Options.Count);
			var choices = group.Options.Take(shown).Select(o => new string('>', o.Depth) + (o.Chosen ? "*" + o.Label + "*" : o.Label) + (o.Count.Length > 0 ? " " + o.Count : "")
				+ (ShowLinks ? "|" + o.Address : "")).ToList();
			if (group.Options.Count > shown)
			{
				choices.Add($"... {group.Options.Count - shown} more");
			}
			text.AppendLine($"  {group.Label} ({group.Style.ToString().ToLowerInvariant()}): {string.Join(" · ", choices)}");
		}
		if (bar.SearchKey.Length > 0)
		{
			text.AppendLine($"  {bar.SearchLabel}: [{(bar.SearchText.Length > 0 ? bar.SearchText : "(" + bar.SearchHint + ")")}]");
		}
		if (bar.Shown.Length > 0 || bar.Reset is not null)
		{
			text.AppendLine($"  {bar.Shown}{(bar.Reset is { } reset ? $" · <{bar.ResetLabel}|{reset}>" : "")}");
		}
		foreach (string fault in bar.Faults)
		{
			text.AppendLine($"  [red: {fault}]");
		}
	}

	public static string Write(CWikiPage page)
	{
		var text = new StringBuilder();
		text.AppendLine($"{page.Kind}\n# {page.Title}\n{Runs(page.From)}");
		text.AppendLine($"[infobox: {page.InfoboxTitle}{(page.Picture is null ? "" : " / picture " + page.Picture + (page.PictureSymbol ? " (symbol)" : ""))}{(page.PictureOr is null ? "" : " / else " + page.PictureOr)}{(page.InfoboxFlag is null ? "" : " / flag " + page.InfoboxFlag)}]");
		foreach (CWikiInfoRow row in page.Infobox)
		{
			text.AppendLine(row.Band ? $"  -- {row.Label} --" : row.Left is not null ? $"  {Runs(row.Left).Replace("\n", ", ")} | {Runs(row.Right!).Replace("\n", ", ")}"
				: $"  {row.Label}: {Runs(row.Value!).Replace("\n", ", ")}");
		}
		if (page.InfoboxMap is { } infoboxMap)
		{
			Scene(text, "infobox map", infoboxMap, "  ");
		}
		text.AppendLine().AppendLine(Runs(page.Lead));
		if (page.Filters is { } filters)
		{
			Filters(text, filters);
		}
		foreach ((string chapter, List<CWikiSection> sections) in new[] { ("", page.Sections), ("STATISTICS", page.Statistics), ("TRIVIA", page.Trivia) })
		{
			if (chapter.Length > 0 && sections.Count > 0)
			{
				text.AppendLine($"\n=== {chapter} ===");
			}
			foreach (CWikiSection section in sections)
			{
				text.AppendLine(section.Heading.Length > 0 ? $"\n## {section.Heading}" : "");
				Blocks(text, section.Blocks, "");
				// A section's hint where the window prints it pinned: after its blocks.
				if (section.Hint is { } hint)
				{
					text.AppendLine("  " + Hint(hint));
				}
			}
		}
		if (page.Footer.Count > 0)
		{
			text.AppendLine("\n=== FOOT ===");
			Blocks(text, page.Footer, "");
		}
		if (page.Categories.Count > 0)
		{
			text.AppendLine($"\n[categories: {Runs(page.Categories)}]");
		}
		if (CWikiCard.Has(page))
		{
			text.AppendLine($"\n[card: {Runs(CWikiCard.LeadSentence(page.Lead))}]");
		}
		if (page.Squares is { } squares)
		{
			text.AppendLine($"\n[squares]\n{squares}");
		}
		// The game's names are held as their bytes: written as they are drawn, the š of "Ustaška" a š, not a control.
		return CWindows1252.ToDisplay(text.ToString());
	}

	/// <summary>A section's blocks; a fold's are written under its label, indented, whether it opens shut or not.</summary>
	private static void Blocks(StringBuilder text, IEnumerable<CWikiBlock> blocks, string indent)
	{
		foreach (CWikiBlock block in blocks)
		{
			if (block.Subheading is not null)
			{
				text.AppendLine($"{indent}### {block.Subheading}");
			}
			if (block.Headline is { } headline)
			{
				text.AppendLine(headline.Lead ? $"{indent}== {Runs(headline.Runs)} ==" : $"{indent}= {Runs(headline.Runs)} =");
			}
			if (block.Paragraph is not null)
			{
				text.AppendLine(indent + Runs(block.Paragraph));
			}
			if (block.Table is { } table)
			{
				int shown = ShowAll ? int.MaxValue : table.Cap > 0 ? table.Cap : 12;
				text.AppendLine($"{indent}  | " + string.Join(" | ", table.Columns.Select(c => c.Header)) + " |" + (table.Cap > 0 ? $"  [cap {table.Cap}]" : "") + (table.Fit ? "  [fit]" : "") + (table.Gallery is not null ? "  [gallery]" : ""));
				foreach (var (cells, total) in table.Rows.Where(r => !r.Total).Take(shown).Concat(table.Rows.Where(r => r.Total)))
				{
					text.AppendLine((total ? $"{indent}  |*" : $"{indent}  | ") + string.Join(" | ", cells.Select(Runs)) + " |");
				}
				int more = table.Rows.Count(r => !r.Total) - shown;
				if (more > 0)
				{
					text.AppendLine($"{indent}  ... {more} more rows");
				}
			}
			if (block.Timeline is { } timeline)
			{
				string last = "";
				foreach (CWikiEntry entry in timeline.Entries.Take(timeline.Cap > 0 ? timeline.Cap : 40))
				{
					string when = entry.When == last ? "" : entry.When + (ShowLinks && entry.WhenLink is { } whenLink ? "|" + whenLink : "");
					text.AppendLine($"{indent}  {when,-16} {Runs(entry.Runs)}" + (entry.Detail is null ? "" : ShowDetails ? "\n" + indent + "      {" + entry.Detail.Replace("\n", " / ") + "}" : " {" + entry.Detail.Replace("\n", " ")[..Math.Min(60, entry.Detail.Length)] + "...}"));
					last = entry.When;
				}
				int more = timeline.Entries.Count - (timeline.Cap > 0 ? timeline.Cap : 40);
				if (more > 0)
				{
					text.AppendLine($"{indent}  ... {more} more entries" + (timeline.Cap > 0 ? $"  [cap {timeline.Cap}]" : ""));
				}
			}
			if (block.List is { } list)
			{
				int shown = list.Cap > 0 ? list.Cap : 40;
				if (list.Inline)
				{
					text.AppendLine(indent + string.Join(", ", list.Items.Take(shown).Select(Runs)) + (list.Items.Count > shown ? $" … and {list.Items.Count - shown} more" : ""));
				}
				else
				{
					int at = 0;
					foreach (var item in list.Items.Take(shown))
					{
						text.AppendLine($"{indent}  {new string(' ', 2 * list.DepthOf(at))}{list.Marker(at)} {Runs(item)}");
						at++;
					}
					if (list.Items.Count > shown)
					{
						text.AppendLine($"{indent}  ... {list.Items.Count - shown} more items");
					}
				}
			}
			if (block.Fold is { } fold)
			{
				text.AppendLine($"{indent}{(fold.Open ? "▾" : "▸")} {fold.Label}" + (ShowLinks && fold.Link is { } foldLink ? "|" + foldLink : "") + (fold.Count.Length > 0 ? $" ({fold.Count})" : ""));
				Blocks(text, fold.Blocks, indent + "    ");
			}
			if (block.Chart is { } chart)
			{
				text.AppendLine(ChartLine(chart, indent));
			}
			if (block.Rule)
			{
				text.AppendLine($"{indent}----");
			}
			if (block.Card is { } card)
			{
				text.AppendLine($"{indent}[card: {card.Kind} / {card.InfoboxTitle}, {card.Infobox.Count} infobox rows / {Runs(CWikiCard.LeadSentence(card.Lead))} / {block.CardFooter}]");
			}
			if (block.Hint is { } hint)
			{
				text.AppendLine($"{indent}  {Hint(hint)}");
			}
			if (block.Note is not null)
			{
				text.AppendLine($"{indent}  ({block.Note})");
			}
			if (block.MapStrip is { } strip)
			{
				// Each frame: its caption, how many provinces of each role its view holds - its moment's fills where it has one -
				// and the view. How the window lays them out, where not one under another, and the moments' names it steps by.
				CWikiMapView v = strip.View;
				if (strip.Layout != EWikiMapLayout.Column)
				{
					string names = string.Join(" · ", strip.Frames.Select(frame => frame.Moment?.Name ?? "").Where(name => name.Length > 0));
					text.AppendLine($"{indent}  [shown as: {strip.Layout.ToString().ToLowerInvariant()}{(names.Length > 0 ? "; steps: " + names : "")}]");
				}
				foreach (CWikiMapFrame frame in strip.Frames)
				{
					IEnumerable<EWikiMapRole> roles = frame.Roles.Values;
					if (strip.Scene is { } scene && frame.Moment is { } moment)
					{
						var shades = new Dictionary<int, CWikiMapShade>();
						foreach (CWikiMapFills fills in scene.LayersOf(moment).OfType<CWikiMapFills>())
						{
							foreach ((int province, CWikiMapShade shade) in fills.Shades)
							{
								shades[province] = shade;
							}
						}
						roles = shades.Values.Where(shade => !shade.Own).Select(shade => shade.Role);
					}
					var counts = roles.GroupBy(role => role).ToDictionary(g => g.Key, g => g.Count());
					text.AppendLine($"{indent}  [map: {frame.Caption}; " + string.Join(", ", Enum.GetValues<EWikiMapRole>().Where(counts.ContainsKey)
						.Select(role => $"{role} {counts[role]}")) + $"; view {v.X},{v.Y} {v.Width}x{v.Height}"
						+ (frame.Moment?.SideLabels is { } sides ? "; sides then: " + string.Join(" · ", sides) : "") + "]");
					if (strip.Scene is { } overlaid && frame.Moment is { } shownMoment)
					{
						text.Append(Overlays(overlaid, shownMoment, indent + "  "));
					}
				}
				text.AppendLine($"{indent}  [key: " + string.Join(" · ", strip.Legend.Select(l => l.Label)) + "]");
				if (strip.Scene is { } shown)
				{
					// What the political and mixed modes colour by: the sides, and the holders' colours.
					text.AppendLine($"{indent}  [sides: " + string.Join(" · ", shown.Sides.Select(side => side.Label)) + "; colours: " +
						string.Join(", ", shown.Countries.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key} #{c.Value.R:x2}{c.Value.G:x2}{c.Value.B:x2}")) + "]");
				}
			}
			if (block.MapSlider is { } slider)
			{
				Scene(text, "slider", slider, indent + "  ");
			}
		}
	}

	/// <summary>
	/// A scene in words: its view, the changes of land it carries, and each moment - all of a few, the first three and the
	/// last two of many - with its caption, the provinces of each role then, and its overlays: paths and their points,
	/// markers by shade, arrows and labels; then its legend and sides.
	/// </summary>
	private static void Scene(StringBuilder text, string what, CWikiMapScene scene, string indent)
	{
		CWikiMapView v = scene.View;
		int changes = scene.Layers.OfType<CWikiMapChanges>().Sum(c => c.Items.Count);
		text.AppendLine($"{indent}[{what}: view {v.X},{v.Y} {v.Width}x{v.Height}; {scene.Moments.Count} moments" + (changes > 0 ? $"; {changes} changes of land" : "")
			+ (scene.Mode is { } mode ? $"; mode {mode}" : "") + "]");
		for (int i = 0; i < scene.Moments.Count; i++)
		{
			if (scene.Moments.Count > 6 && i == 3)
			{
				text.AppendLine($"{indent}  ... {scene.Moments.Count - 5} more moments");
				i = scene.Moments.Count - 2;
			}
			CWikiMapMoment moment = scene.Moments[i];
			var layers = scene.LayersOf(moment).ToList();
			var colouring = CWikiMapColouring.Of(layers);
			var provinces = layers.OfType<CWikiMapFills>().SelectMany(f => f.Shades.Keys).Distinct();
			var roles = provinces.Select(colouring.Shade).Where(s => !s.Own).GroupBy(s => s.Role).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count()}");
			var paths = layers.OfType<CWikiMapItems<CWikiMapPath>>().SelectMany(l => l.Items).ToList();
			var markers = layers.OfType<CWikiMapItems<CWikiMapMarker>>().SelectMany(l => l.Items).ToList();
			int arrows = layers.OfType<CWikiMapItems<CWikiMapArrow>>().Sum(l => l.Items.Count);
			var labels = layers.OfType<CWikiMapItems<CWikiMapLabel>>().SelectMany(l => l.Items).ToList();
			string Marker(IGrouping<string, CWikiMapMarker> g) => $"{g.Count()} {g.Key}";
			text.AppendLine($"{indent}  [{moment.Caption}; {string.Join(", ", roles)}"
				+ (paths.Count > 0 ? $"; paths {string.Join("/", paths.Select(p => p.Points.Count))} points" : "")
				+ (markers.Count > 0 ? "; markers " + string.Join(", ", markers.GroupBy(m => m.Type.Length > 0 ? m.Type : $"#{m.Shade.R:x2}{m.Shade.G:x2}{m.Shade.B:x2}").Select(Marker))
					+ (markers.Any(m => m.Label.Length > 0) ? " (words: " + string.Join(", ", markers.Where(m => m.Label.Length > 0).Select(m => m.Label).Take(6)) + ")" : "") : "")
				+ (arrows > 0 ? $"; arrows {arrows}" : "")
				+ (labels.Count > 0 ? "; labels " + string.Join(" | ", labels.Select(l => l.Text)) : "")
				+ (layers.OfType<CWikiMapBorders>().Sum(b => b.Stressed.Count) is > 0 and int stressed ? $"; front {stressed} lines" : "")
				+ (moment.SideLabels is { } sides ? "; sides then: " + string.Join(" · ", sides) : "") + "]");
		}
		text.AppendLine($"{indent}  [key: " + string.Join(" · ", scene.Legend.Select(l => l.Label)) + "; sides: " + string.Join(" · ", scene.Sides.Select(s => s.Label))
			+ $"; {scene.Countries.Count} colours]");
	}
}
