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
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Multiplayer;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Settings;
using OpenHOI3.Sim.Units;

/// <summary>
/// A new game begun from a host's lobby with a second player waiting in it, taken the way the client takes it - made,
/// entered, saved at its first frame and loaded with both countries played - and the second player's country set beside
/// the same country in a game of one (<c>docs/multiplayer.md</c>, section 7). It should come to its player as a game of
/// one gives it: nothing of it done by the AI.
/// </summary>
internal static class CLobbyStartCheck
{
	public static int Run(string[] args)
	{
		if (args.Length < 2)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck lobbystart <install folder> [host's country] [second player's] [days] [days handed over]");
			return 2;
		}
		var host = new CCountryTag(args.Length > 2 ? args[2].ToUpperInvariant() : "GER");
		var second = new CCountryTag(args.Length > 3 ? args[3].ToUpperInvariant() : "ENG");
		int days = args.Length > 4 && int.TryParse(args[4], out int wanted) ? wanted : 1;
		int handedOverDays = args.Length > 5 && int.TryParse(args[5], out int over) ? over : 10;
		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);

		CGameState Fresh(CAiScripts scripts, CCountryTag played, params CCountryTag[] arriving)
		{
			CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
			CGameState world = CGameStateLoader.BuildWorld(directories, map, localisation, countries, warnings.Add, aiScripts: scripts);
			return CGameStateLoader.StartNewGame(directories, world, countries, new[] { played }, warnings.Add, arriving: arriving);
		}

		CSimulation Loaded(CAiScripts scripts, CGameState from, params CCountryTag[] played)
		{
			CGameState state = Read(scripts, from, played[0]);
			foreach (CCountryTag other in played.Skip(1))
			{
				CSetPlayedCommand.Take(state, state.Country(other)!);
			}
			return new CSimulation(state);
		}

		CGameState Read(CAiScripts scripts, CGameState from, CCountryTag? player)
		{
			string path = Path.Combine(Path.GetTempPath(), $"openhoi3_lobbystart_{Environment.ProcessId}.hoi3");
			File.WriteAllBytes(path, System.Text.Encoding.Latin1.GetBytes(CSaveWriter.Write(from, localisation.Localise)));
			try
			{
				CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
				return CSaveLoader.Load(directories, map, localisation, countries, path, player, scripts, _ => { }).State;
			}
			finally
			{
				File.Delete(path);
			}
		}

		using var aloneScripts = new CAiScripts(directories, _ => { });
		using var hostScripts = new CAiScripts(directories, _ => { });
		using var loadScripts = new CAiScripts(directories, _ => { });
		CGameState alone = Fresh(aloneScripts, second);
		SortedDictionary<string, string> aloneMade = Look(alone, second);
		var aloneRun = new CSimulation(alone);
		SortedDictionary<string, string> aloneEntered = Look(alone, second);

		CGameState hosted = Fresh(hostScripts, host, second);
		SortedDictionary<string, string> hostedMade = Look(hosted, second);
		_ = new CSimulation(hosted, arriving: new[] { second });
		SortedDictionary<string, string> hostedEntered = Look(hosted, second);
		CSimulation joined = Loaded(loadScripts, hosted, host, second);
		SortedDictionary<string, string> joinedEntered = Look(joined.State, second);
		int parted = Compare("as the game is made", aloneMade, hostedMade);
		parted += Compare("entered by the host", aloneEntered, hostedEntered);
		parted += Compare("loaded by every machine", aloneEntered, joinedEntered);
		aloneRun.RunHours(days * CGameState.HoursPerDay);
		joined.RunHours(days * CGameState.HoursPerDay);
		Compare($"after {days} days, a look alone", Look(alone, second), Look(joined.State, second));
		// The game sent again, as a machine joins or parts: the second player's country should come through the load as the
		// host's own does, whichever of the two the save's player is.
		SortedDictionary<string, string> before = Look(joined.State, second);
		using var clientScripts = new CAiScripts(directories, _ => { });
		using var sentScripts = new CAiScripts(directories, _ => { });
		CSimulation client = Loaded(clientScripts, joined.State, host, second);
		CSimulation sent = Loaded(sentScripts, joined.State, host, second);
		parted += Compare("sent again, before and after", before, Look(sent.State, second));
		parted += HandOver(sent, client, host, second, handedOverDays);

		// What each has handed over, across the game sent again and across a later game the second player hosts from the save.
		sent.Post(new CSetAutomationCommand(host, EAutomation.Politics, 1));
		sent.Post(new CSetAutomateTradeCommand(second, true));
		sent.Pump();
		(string Host, string Second) handed = (Handed(sent.State, host), Handed(sent.State, second));
		using var againScripts = new CAiScripts(directories, _ => { });
		CGameState again = Loaded(againScripts, sent.State, host, second).State;
		using var laterScripts = new CAiScripts(directories, _ => { });
		CGameState later = Read(laterScripts, sent.State, null);
		var shown = new CPlayerAutomation();
		shown.CopyFrom(CAutomation.OfSave(later, second));
		CSetPlayedCommand.TakeUpLoaded(later, second, () => later.Automation.CopyFrom(shown));
		_ = new CSimulation(later, arriving: new[] { host });
		using var joinedScripts = new CAiScripts(directories, _ => { });
		CGameState swapped = Loaded(joinedScripts, later, second, host).State;
		foreach ((string when, CGameState state) in new[] { ("sent again", again), ($"hosted by {second} from the save", swapped) })
		{
			foreach ((CCountryTag tag, string was) in new[] { (host, handed.Host), (second, handed.Second) })
			{
				string now = Handed(state, tag);
				parted += now == was ? 0 : 1;
				Console.WriteLine($"{(now == was ? " " : "*")} handed over by {tag}, {when}: {was}  |  {now}");
			}
		}
		Console.WriteLine(parted == 0 ? $"{second} comes to its player as in a game of one." : $"{parted} figures of {second} are other than in a game of one.");
		return parted == 0 ? 0 : 1;
	}

	/// <summary>What the country's player has handed over: the flags, the sliders' level, the Technology setting and Automate Trade.</summary>
	private static string Handed(CGameState state, CCountryTag tag)
	{
		CPlayerAutomation own = state.AutomationOf(tag);
		return $"{string.Join(" ", own.Flags)}, sliders {own.Sliders}, technology {own.Technology}, trade {state.AutomateTrade.Contains(tag)}";
	}

	/// <summary>
	/// The game between two machines, a host's session and a client's: the host hands its production and deployment to the
	/// AI, as its production screen's arrow and box do, then takes them back and the client does the same with its own. Each
	/// time the other's queue and shares stand still, and every midnight's hash is the same on both.
	/// </summary>
	private static int HandOver(CSimulation hostRun, CSimulation clientRun, CCountryTag host, CCountryTag second, int days)
	{
		var toClient = new Queue<string>();
		var toHost = new Queue<string>();
		var hosting = new CHostSession(hostRun) { HostCountry = host };
		var client = new CClientSession(clientRun, toHost.Enqueue);
		CHostPeer peer = hosting.Add("client", toClient.Enqueue);
		peer.Country = second;
		int parted = 0;
		foreach ((CSimulation run, CCountryTag hands, CCountryTag keeps) in new[] { (hostRun, host, second), (clientRun, second, host) })
		{
			if (hands == second)
			{
				hostRun.Post(new CSetAutomationCommand(host, EAutomation.Production, 0));
				hostRun.Post(new CSetAutomationCommand(host, EAutomation.Deployment, 0));
				Exchange(1);
			}
			SortedDictionary<string, string> kept = Look(hostRun.State, keeps);
			SortedDictionary<string, string> handed = Look(hostRun.State, hands);
			run.Post(new CSetAutomationCommand(hands, EAutomation.Production, 1));
			run.Post(new CSetAutomationCommand(hands, EAutomation.Deployment, 1));
			Exchange(days);
			Console.WriteLine($"{hands} hands its production to the AI for {days} days:");
			foreach (string figure in new[] { "build queue", "IC shares" })
			{
				string now = Look(hostRun.State, keeps)[figure];
				bool still = figure == "build queue" ? now.Split(',').Length <= kept[figure].Split(',').Length : now == kept[figure];
				parted += still ? 0 : 1;
				Console.WriteLine($"  {(still ? " " : "*")} {keeps}'s {figure}: {Cut(kept[figure])}  |  {Cut(now)}");
			}
			// The control: the one handed over is the AI's.
			bool moved = Look(hostRun.State, hands)["IC shares"] != handed["IC shares"];
			parted += moved ? 0 : 1;
			Console.WriteLine($"  {(moved ? " " : "*")} {hands}'s IC shares: {handed["IC shares"]}  |  {Look(hostRun.State, hands)["IC shares"]}");
		}
		bool alike = !client.Parted && CStateHash.Whole(CStateHash.Of(hostRun.State)) == CStateHash.Whole(CStateHash.Of(clientRun.State));
		Console.WriteLine($"{client.HashesAlike} midnights the same on both machines{(alike ? "" : ", * and then parted")}");
		return parted + (alike ? 0 : 1);

		void Exchange(int daysOn)
		{
			// The client's orders on their way to the host before its next hour.
			while (toHost.Count > 0)
			{
				hosting.Receive(peer, toHost.Dequeue());
			}
			long until = hostRun.State.TotalHours + daysOn * CGameState.HoursPerDay;
			hostRun.Pace.Set(paused: false, CClock.SpeedCount - 1);
			while (hostRun.State.TotalHours < until && !client.Parted)
			{
				hostRun.Advance(1.0);
				hosting.Tell();
				while (toClient.Count > 0)
				{
					client.Receive(toClient.Dequeue());
				}
				client.Step(mostHours: 100);
				while (toHost.Count > 0)
				{
					hosting.Receive(peer, toHost.Dequeue());
				}
			}
		}
	}

	private static int Compare(string when, SortedDictionary<string, string> alone, SortedDictionary<string, string> joined)
	{
		Console.WriteLine($"{when}:");
		int parted = 0;
		foreach ((string figure, string value) in alone)
		{
			bool same = value == joined[figure];
			parted += same ? 0 : 1;
			Console.WriteLine($"  {(same ? " " : "*")} {figure}: {Cut(value)}{(same ? "" : "  |  " + Cut(joined[figure]))}");
		}
		return parted;
	}

	private static string Cut(string text) => text.Length > 160 ? text[..160] + "..." : text;

	private static SortedDictionary<string, string> Look(CGameState state, CCountryTag tag)
	{
		CCountry country = state.Country(tag)!;
		List<CUnit> units = country.AllUnits().Where(unit => !unit.IsRemoved).ToList();
		return new SortedDictionary<string, string>(StringComparer.Ordinal)
		{
			["units by kind"] = string.Join(", ", units.GroupBy(unit => unit.Kind).OrderBy(kind => kind.Key).Select(kind => $"{kind.Key} {kind.Count()}")),
			["theatre headquarters"] = string.Join(", ", units.Where(unit => unit.Kind == EUnitKind.Theatre).Select(unit => $"{unit.Name}@{unit.Location}").Order(StringComparer.Ordinal)),
			["units with no commander"] = units.Count(unit => unit.Parent is null && unit.Kind != EUnitKind.Theatre).ToString(),
			["straight under a theatre"] = units.Count(unit => unit.Parent?.Kind == EUnitKind.Theatre).ToString(),
			["order of battle"] = string.Join(" ", units.Where(unit => unit.Parent is not null).Select(unit => $"{unit.Name}<{unit.Parent!.Name}").Order(StringComparer.Ordinal)),
			["plans on"] = units.Count(unit => unit.Plan.Active).ToString(),
			["units moving"] = units.Count(unit => unit.IsMoving).ToString(),
			["units on missions"] = units.Count(unit => unit.Order != default).ToString(),
			["leaders"] = units.Count(unit => unit.Leader is not null).ToString(),
			["build queue"] = string.Join(", ", country.Constructions.Select(line => line.Id)),
			["research queue"] = string.Join(", ", country.ResearchQueue),
			["laws"] = string.Join(", ", country.Laws.OrderBy(law => law.Key, StringComparer.Ordinal).Select(law => law.Value.Name)),
			["ministers"] = string.Join(", ", country.Ministers.OrderBy(post => post.Key).Select(post => post.Value.Id)),
			["IC shares"] = string.Join(" ", country.ProductionShares.Select(share => share.Raw)),
			["leadership shares"] = string.Join(" ", country.LeadershipShares.Select(share => share.Raw)),
			["switches"] = $"leaders {country.AutoAssignLeaders}, convoys {country.AutoMaintainConvoys} {country.AutoSupplyConvoys} {country.AutoResourceConvoys}",
		};
	}
}
