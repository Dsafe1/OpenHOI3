using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// The news desk (<c>docs/mechanics/wiki.md</c>, section 4.2): every story of some hours, as the record holds it, each with
/// its rank by kind - the order the paper's note prints - and its size. Which a paper prints, and in what order, is its
/// slant's (<see cref="CWikiPaperSlant"/>).
/// </summary>
public static class CWikiPaperDesk
{
	/// <summary>The ranks by kind, the greatest first; those up to <see cref="Gravest"/> lead whatever a paper's side.</summary>
	public const int WarBegun = 1, Surrender = 2, Annexed = 3, Peace = 4, WarOver = 5,
		CityTaken = 6, PocketFormed = 7, PocketEnded = 8, MajorJoined = 9, CapitalShip = 10, Alliance = 11, Puppet = 12,
		Battle = 13, ShipsSunk = 14, Convoys = 15, MinorJoined = 16;

	public const int Gravest = WarOver;

	/// <summary>A country of this much industry entering a war is news of the first page; a smaller one is in brief.</summary>
	public const int MajorIc = 10;

	/// <summary>Whether a ship's loss is news of the first page: its type's unit file marks it a capital ship.</summary>
	public static bool IsCapitalShip(CWikiRecord r, string type) => r.CapitalShip(type) == true;

	/// <summary>Every story of the hours from <paramref name="from"/> up to <paramref name="to"/>, not ordered.</summary>
	public static List<CWikiPaperStory> Gather(CWikiRecord r, long from, long to)
	{
		var stories = new List<CWikiPaperStory>();
		Battles(r, from, to, stories);
		Pockets(r, from, to, stories);
		Wars(r, from, to, stories);
		Ships(r, from, to, stories);
		Convoy(r, from, to, stories);
		Pacts(r, from, to, stories);
		return stories;
	}

	/// <summary>
	/// The pacts made in the hours - an alliance, a non-aggression pact, a guarantee, lend-lease - and a non-aggression pact
	/// ended, where a country of them has <see cref="MajorIc"/> or more; none the record told standing as it began, nor one
	/// a war's outbreak between the two ended, which the war's own story tells, nor a puppet's alliance with its overlord,
	/// which the puppet's story tells.
	/// </summary>
	private static void Pacts(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable pact = r.T("pact");
		List<CWikiPacts.CGoal>? goals = null;
		(int first, int end) = pact.Between(from, to);
		for (int row = first; row < end; row++)
		{
			var kind = (EPact)pact[row, C(pact, "pact")];
			int made = pact[row, C(pact, "made")];
			long hour = pact.Hours[row];
			bool told = made == 1 ? kind is EPact.Alliance or EPact.NonAggression or EPact.Guarantee or EPact.LendLease
				: made == 0 && kind == EPact.NonAggression;
			if (!told)
			{
				continue;
			}
			string a = r.Text(pact[row, C(pact, "country")]), b = r.Text(pact[row, C(pact, "other")]);
			if (made == 0 && CWikiPacts.WarBetween(r, hour, a, b)
				|| made == 1 && kind == EPact.Alliance && CWikiPacts.PuppetsAlliance(r, goals ??= CWikiPacts.Goals(r), hour, a, b))
			{
				continue;
			}
			if (IcAt(r, a, hour) < MajorIc && IcAt(r, b, hour) < MajorIc)
			{
				continue;
			}
			var story = new CWikiPaperStory { Kind = EWikiPaperStory.Pact, Hour = hour, Row = row, Tier = Alliance, Size = IcAt(r, a, hour) + IcAt(r, b, hour) };
			story.Concerns.AddRange(new[] { a, b });
			stories.Add(story);
		}
	}

	private static int C(CPlaythroughTable t, string column) => CWikiRecord.C(t, column);

	private static IEnumerable<int> Rows(CPlaythroughTable t, long from, long to)
	{
		(int first, int end) = t.Between(from, to);
		for (int row = first; row < end; row++)
		{
			yield return row;
		}
	}

	/// <summary>A country's industry in the month of an hour, as the record counted it on the month's first: 0 where none.</summary>
	public static long IcAt(CWikiRecord r, string tag, long hour)
	{
		CPlaythroughTable months = r.T("country_month");
		int code = r.Record.Texts.Find(tag);
		if (code == 0)
		{
			return 0;
		}
		List<int> rows = months.Where(C(months, "country"), code, 0, hour + 1);
		return rows.Count == 0 ? 0 : months[rows[^1], C(months, "ic")];
	}

	/// <summary>A battle's name before it is numbered, as the record's names give it: "Fall of Warsaw".</summary>
	public static string PlainName(CWikiRecord r, int battle) => r.Numbered(battle).Plain;

	/// <summary>Whether the Wiki names a battle a Fall or a Liberation: a capital or a great city taken, or a place freed.</summary>
	public static bool CityTakenIn(CWikiRecord r, int battle, out bool liberated)
	{
		string place = r.Province(r.Eng(battle).Province), name = PlainName(r, battle);
		liberated = name == r.Words.Text("WIKI_LIBERATION_OF", "Liberation of $PLACE$", ("PLACE", place));
		return liberated || name == r.Words.Text("WIKI_FALL_OF", "Fall of $PLACE$", ("PLACE", place));
	}

	/// <summary>
	/// The battles on land that became over in the hours (<see cref="CWikiRecord.BattleOverAt"/>): a battle is news once
	/// no engagement could join it any more - up to a week after its last fighting, a month at a city in its first ninety
	/// days, or at once where its ground changed hands - and is told in the issue of the week that was known, its words
	/// still giving the day it ended. So an issue of a week gone by never gains or loses a battle as the game goes on.
	/// </summary>
	private static void Battles(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable ended = r.T("battle_ended");
		var seen = new HashSet<int>();
		// A battle is over at most a city's lull after its last engagement ended: that engagement's row is in these hours.
		foreach (int row in Rows(ended, from - CWikiRecord.SameCityBattleHours, to))
		{
			int engagement = ended[row, C(ended, "battle")];
			if (!r.IsEngagement(engagement))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			if (!seen.Add(battle) || r.Eng(battle).Kind != ECombatKind.Land || !r.BattleOver(battle))
			{
				continue;
			}
			long known = r.BattleOverAt(battle);
			if (known < from || known >= to)
			{
				continue;
			}
			int victor = r.Victor(battle);
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.Battle, Hour = known, Id = battle, Province = r.Eng(battle).Province, War = r.Eng(battle).War,
				Tier = CityTakenIn(r, battle, out _) ? CityTaken : Battle, Size = r.LandMenLost(battle),
			};
			if (victor != 0)
			{
				story.Winners.AddRange(r.CampCountries(battle, victor));
				story.Losers.AddRange(r.CampCountries(battle, 3 - victor));
			}
			else
			{
				story.Concerns.AddRange(r.CampCountries(battle, 1).Concat(r.CampCountries(battle, 2)));
			}
			stories.Add(story);
		}
	}

	private static void Pockets(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable started = r.T("pocket_started"), ended = r.T("pocket_ended"), wars = r.T("war_ended");
		var endedIn = new HashSet<int>();
		foreach (int e in Rows(ended, from, to))
		{
			int pocket = ended[e, C(ended, "pocket")];
			int s = started.Where(C(started, "pocket"), pocket).FirstOrDefault(-1);
			if (s < 0)
			{
				continue;
			}
			endedIn.Add(pocket);
			var outcome = (EPocketEnd)ended[e, C(ended, "outcome")];
			// One that ended as its war did, or went on as part of another, or some other way, is no story of its own.
			int war = started[s, C(started, "war")];
			int over = war == 0 ? -1 : wars.Where(C(wars, "war"), war).FirstOrDefault(-1);
			bool withTheWar = over >= 0 && CWikiRecord.EndSeen(wars, over) && Math.Abs(wars.Hours[over] - ended.Hours[e]) <= CGameState.HoursPerDay;
			if (withTheWar || outcome is not (EPocketEnd.Destroyed or EPocketEnd.Overrun or EPocketEnd.Relieved or EPocketEnd.BrokeOut))
			{
				continue;
			}
			string trapped = r.Text(started[s, C(started, "country")]), encircler = r.Text(started[s, C(started, "encircler")]);
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.PocketEnded, Hour = ended.Hours[e], Id = pocket, Row = s, Detail = (int)outcome, Tier = PocketEnded,
				Province = started[s, C(started, "province")], War = war, Size = started[s, C(started, "men")],
			};
			story.Rows.Add(e);
			bool held = outcome is EPocketEnd.Relieved or EPocketEnd.BrokeOut;
			(held ? story.Winners : story.Losers).Add(trapped);
			if (encircler.Length > 0)
			{
				(held ? story.Losers : story.Winners).Add(encircler);
			}
			stories.Add(story);
		}
		foreach (int s in Rows(started, from, to))
		{
			int pocket = started[s, C(started, "pocket")];
			if (endedIn.Contains(pocket))
			{
				continue;
			}
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.PocketFormed, Hour = started.Hours[s], Id = pocket, Row = s, Tier = PocketFormed,
				Province = started[s, C(started, "province")], War = started[s, C(started, "war")], Size = started[s, C(started, "men")],
			};
			story.Losers.Add(r.Text(started[s, C(started, "country")]));
			string encircler = r.Text(started[s, C(started, "encircler")]);
			if (encircler.Length > 0)
			{
				story.Winners.Add(encircler);
			}
			stories.Add(story);
		}
	}

	private static void Wars(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable started = r.T("war_started"), sides = r.T("war_side"), ended = r.T("war_ended"), surrenders = r.T("surrender"),
			annexed = r.T("annexed"), overlords = r.T("overlord"), factions = r.T("faction");
		long Ic(IEnumerable<string> tags, long hour) => tags.Distinct().Sum(t => IcAt(r, t, hour));

		foreach (int row in Rows(started, from, to))
		{
			string a = r.Text(started[row, C(started, "attacker")]), b = r.Text(started[row, C(started, "defender")]);
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.WarBegun, Hour = started.Hours[row], Id = started[row, C(started, "war")], Row = row, Tier = WarBegun,
				Size = Ic(new[] { a, b }, started.Hours[row]),
			};
			story.War = story.Id;
			story.Concerns.AddRange(new[] { a, b }.Where(t => t.Length > 0));
			stories.Add(story);
		}

		// Countries entering a war after it began, those of one side in one hour a story; those joining as it was declared are
		// the declaration's.
		// A country that joined a war again on the same side within the issue - it left and came back within hours - entered it
		// once, at its first joining.
		var joins = new Dictionary<(int War, long Hour, int Side), List<int>>();
		var entered = new HashSet<(int War, string Tag, int Attacking)>();
		foreach (int row in Rows(sides, from, to))
		{
			if (sides[row, C(sides, "joined")] != 1
				|| !entered.Add((sides[row, C(sides, "war")], r.Text(sides[row, C(sides, "country")]), sides[row, C(sides, "attacking")])))
			{
				continue;
			}
			int war = sides[row, C(sides, "war")];
			int begun = started.Where(C(started, "war"), war).FirstOrDefault(-1);
			if (begun >= 0 && started.Hours[begun] == sides.Hours[row])
			{
				continue;
			}
			var key = (war, (long)sides.Hours[row], sides[row, C(sides, "attacking")] == 1 ? 1 : 2);
			if (!joins.TryGetValue(key, out var rows))
			{
				joins[key] = rows = new List<int>();
			}
			rows.Add(row);
		}
		// A war whose declaration the record lacks - a save written before war_started kept its columns as they are now -
		// is declared where its countries first joined it, the leaders of both its sides among them.
		var declared = new HashSet<int>();
		bool Declaration(int war, long hour)
		{
			if (started.Where(C(started, "war"), war).Count > 0 || war < 1 || war > r.State.Wars.Count
				|| sides.Where(C(sides, "war"), war).Select(row => (long)sides.Hours[row]).DefaultIfEmpty(-1).Min() != hour)
			{
				return false;
			}
			var w = r.State.Wars[war - 1];
			var there = joins.Where(j => j.Key.War == war && j.Key.Hour == hour).SelectMany(j => j.Value).Select(row => r.Text(sides[row, C(sides, "country")])).ToHashSet();
			return w.Attackers.Count > 0 && w.Defenders.Count > 0 && there.Contains(w.Attackers[0].Value) && there.Contains(w.Defenders[0].Value);
		}
		foreach (((int war, long hour, int side), List<int> rows) in joins.OrderBy(j => j.Key.Hour).ThenBy(j => j.Key.War).ThenBy(j => j.Key.Side))
		{
			if (Declaration(war, hour))
			{
				if (declared.Add(war))
				{
					var both = joins.Where(j => j.Key.War == war && j.Key.Hour == hour).SelectMany(j => j.Value)
						.Select(row => r.Text(sides[row, C(sides, "country")])).Distinct().ToList();
					var begun = new CWikiPaperStory { Kind = EWikiPaperStory.WarBegun, Hour = hour, Id = war, War = war, Tier = WarBegun, Size = Ic(both, hour) };
					begun.Concerns.AddRange(both);
					stories.Add(begun);
				}
				continue;
			}
			List<string> joiners = rows.Select(row => r.Text(sides[row, C(sides, "country")])).Distinct().ToList();
			long ic = Ic(joiners, hour);
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.WarJoined, Hour = hour, Id = war, War = war, Detail = side, Tier = joiners.Any(t => IcAt(r, t, hour) >= MajorIc) ? MajorJoined : MinorJoined,
				Size = ic,
			};
			story.Rows.AddRange(rows);
			story.Concerns.AddRange(joiners);
			stories.Add(story);
		}

		var surrendered = Rows(surrenders, from, to).ToList();
		var annexations = Rows(annexed, from, to).ToList();
		// A puppet made in the issue's days, dated by its making (CWikiPuppets), the overlord's row written as the next day turns.
		var puppets = Rows(overlords, from, to + CGameState.HoursPerDay).Where(row => r.Text(overlords[row, C(overlords, "to")]).Length > 0)
			.Where(row => CWikiPuppets.Hour(r, row) is long made && made >= from && made < to).ToList();
		var annexedTags = annexations.Select(row => r.Text(annexed[row, C(annexed, "country")])).ToHashSet();
		var puppetTags = puppets.Select(row => r.Text(overlords[row, C(overlords, "country")])).ToHashSet();
		foreach (int row in annexations)
		{
			string country = r.Text(annexed[row, C(annexed, "country")]), by = r.Text(annexed[row, C(annexed, "by")]);
			var story = new CWikiPaperStory { Kind = EWikiPaperStory.Annexed, Hour = annexed.Hours[row], Row = row, Tier = Annexed, Size = Ic(new[] { country }, annexed.Hours[row]) };
			story.Losers.Add(country);
			story.Winners.Add(by);
			stories.Add(story);
		}
		foreach (int row in puppets)
		{
			string country = r.Text(overlords[row, C(overlords, "country")]), by = r.Text(overlords[row, C(overlords, "to")]);
			if (annexedTags.Contains(country))
			{
				continue;
			}
			long made = CWikiPuppets.Hour(r, row);
			var story = new CWikiPaperStory { Kind = EWikiPaperStory.Puppet, Hour = made, Row = row, Tier = Puppet, Size = Ic(new[] { country }, made) };
			story.Losers.Add(country);
			story.Winners.Add(by);
			stories.Add(story);
		}
		// A surrender followed in the week by an annexation or a puppet made is told in that story.
		var surrenderTags = new HashSet<string>();
		foreach (int row in surrendered)
		{
			string country = r.Text(surrenders[row, C(surrenders, "country")]), to2 = r.Text(surrenders[row, C(surrenders, "to")]);
			surrenderTags.Add(country);
			if (annexedTags.Contains(country) || puppetTags.Contains(country))
			{
				continue;
			}
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.Surrender, Hour = surrenders.Hours[row], Row = row, Tier = Surrender, War = surrenders[row, C(surrenders, "war")],
				Size = Ic(new[] { country }, surrenders.Hours[row]),
			};
			story.Losers.Add(country);
			if (to2.Length > 0)
			{
				story.Winners.Add(to2);
			}
			stories.Add(story);
		}
		// A war's end: a peace its own story; one ended by a surrender, an annexation or a puppet made told in that one.
		foreach (int row in Rows(ended, from, to))
		{
			var how = (ESettlement)ended[row, C(ended, "how")];
			string country = r.Text(ended[row, C(ended, "country")]), by = r.Text(ended[row, C(ended, "by")]);
			// A war the record found over is no news of the day it found it so.
			if (how == ESettlement.BeforeRecord)
			{
				continue;
			}
			if (how is ESettlement.Capitulation or ESettlement.Annexation or ESettlement.Puppet
				&& (surrenderTags.Contains(country) || annexedTags.Contains(country) || puppetTags.Contains(country)))
			{
				continue;
			}
			var story = new CWikiPaperStory
			{
				Kind = how == ESettlement.Peace ? EWikiPaperStory.Peace : EWikiPaperStory.WarOver, Hour = ended.Hours[row], Row = row,
				Id = ended[row, C(ended, "war")], Tier = how == ESettlement.Peace ? Peace : WarOver, Size = Ic(new[] { country, by }, ended.Hours[row]),
			};
			story.War = story.Id;
			story.Concerns.AddRange(new[] { country, by }.Where(t => t.Length > 0));
			stories.Add(story);
		}
		foreach (int row in Rows(factions, from, to))
		{
			string country = r.Text(factions[row, C(factions, "country")]), joined = r.Text(factions[row, C(factions, "to")]);
			if (joined.Length == 0)
			{
				continue;
			}
			var story = new CWikiPaperStory { Kind = EWikiPaperStory.Alliance, Hour = factions.Hours[row], Row = row, Tier = Alliance, Size = Ic(new[] { country }, factions.Hours[row]) };
			story.Concerns.Add(country);
			stories.Add(story);
		}
	}

	/// <summary>The ships sunk in battle, a story for each battle and each side that lost them; a convoy's are its raid's.</summary>
	private static void Ships(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable sunk = r.T("ship_sunk");
		var lost = new Dictionary<(int Battle, int Camp), List<int>>();
		foreach (int row in Rows(sunk, from, to))
		{
			int engagement = sunk[row, C(sunk, "battle")], ship = sunk[row, C(sunk, "brigade")];
			if (engagement == 0 || !r.IsEngagement(engagement) || r.IsConvoyShip(ship))
			{
				continue;
			}
			int battle = r.BattleOf(engagement);
			string owner = r.Text(sunk[row, C(sunk, "owner")]);
			int camp = r.CampCountries(battle, 1).Contains(owner) ? 1 : 2;
			if (!lost.TryGetValue((battle, camp), out var rows))
			{
				lost[(battle, camp)] = rows = new List<int>();
			}
			rows.Add(row);
		}
		foreach (((int battle, int camp), List<int> rows) in lost)
		{
			bool capital = rows.Any(row => IsCapitalShip(r, r.Text(sunk[row, C(sunk, "type")])));
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.ShipsSunk, Hour = rows.Max(row => (long)sunk.Hours[row]), Id = battle, Detail = camp, Province = r.Eng(battle).Province,
				War = r.Eng(battle).War, Tier = capital ? CapitalShip : ShipsSunk, Size = rows.Count,
			};
			story.Rows.AddRange(rows);
			story.Losers.AddRange(rows.Select(row => r.Text(sunk[row, C(sunk, "owner")])).Distinct());
			story.Winners.AddRange(r.CampCountries(battle, 3 - camp));
			stories.Add(story);
		}
	}

	/// <summary>The convoy ships one country's raiders sank of another's, all the raids of the hours a story.</summary>
	private static void Convoy(CWikiRecord r, long from, long to, List<CWikiPaperStory> stories)
	{
		CPlaythroughTable raids = r.T("convoy_raid");
		foreach (var pair in Rows(raids, from, to).GroupBy(row => (Raider: r.Text(raids[row, C(raids, "raider")]), Convoy: r.Text(raids[row, C(raids, "convoy")]))))
		{
			List<int> rows = pair.ToList();
			long ships = rows.Sum(row => (long)SunkIn(raids, row));
			if (ships == 0)
			{
				continue;
			}
			var story = new CWikiPaperStory
			{
				Kind = EWikiPaperStory.Convoys, Hour = rows.Max(row => (long)raids.Hours[row]), Tier = Convoys, Size = ships, Id = raids[rows[0], C(raids, "unit")],
			};
			story.Rows.AddRange(rows);
			story.Winners.Add(pair.Key.Raider);
			story.Losers.Add(pair.Key.Convoy);
			stories.Add(story);
		}
	}

	/// <summary>The escorts and transports a raid sank, as the main page and a raider's page count them.</summary>
	public static int SunkIn(CPlaythroughTable raids, int row) =>
		raids[row, C(raids, "escorts_before")] - raids[row, C(raids, "escorts_after")] + raids[row, C(raids, "transports_before")] - raids[row, C(raids, "transports_after")];
}
