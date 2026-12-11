using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki.Paper;

/// <summary>
/// A country's weekly paper, <c>wiki://paper/GER/1940-05-18</c> (<c>docs/mechanics/wiki.md</c>, section 4.2): a masthead
/// named after its capital, the week's stories on a front page in two columns - the lead under the largest headline, the
/// next under a smaller one, two more beside them - the battles of its wars "From the fronts", the rest "In brief" with
/// its own country's news at home, and the rule it chooses its news by. Every issue is made again from the record when it
/// is opened; the issues before and after are a click away.
/// </summary>
public static class CWikiPaperPage
{
	/// <summary>The stories on the front page with a headline: two in its first column, two beside them.</summary>
	public const int FrontStories = 2, OtherStories = 2;

	/// <summary>The lines "In brief" gives, after the stories with a headline: several battles of one side may share one.</summary>
	public const int BriefLines = 8;

	/// <summary>A battle on land that cost both sides fewer men than this is told only in brief, never under a headline.</summary>
	public const long SkirmishMen = 100;

	private static bool Skirmish(CWikiPaperStory s) => s.Kind == EWikiPaperStory.Battle && s.Tier == CWikiPaperDesk.Battle && s.Size < SkirmishMen;

	/// <summary>
	/// The paper's name as of an issue's last hour: its capital's then, as the game names the province - "The Berlin
	/// Chronicle" - else its country's adjective, for one with no capital (<see cref="CWikiCapitals.At"/>). A name, so on a
	/// day the record does not know the capital for - one before it kept capitals - it is named after today's, as a battle's
	/// name is judged by today's capitals. Real papers' names are a mod's to give, by the key.
	/// </summary>
	public static string Masthead(CWikiRecord r, string tag, long hour)
	{
		CWikiWords w = r.Words;
		int capital = CWikiCapitals.At(r, tag, hour) ?? r.State.Country(new CCountryTag(tag))?.Capital ?? 0;
		string place = capital > 0 ? r.Province(capital) : r.Adjective(tag);
		return w.Has($"WIKI_PAPER_MASTHEAD_{tag}") ? w.Game($"WIKI_PAPER_MASTHEAD_{tag}")
			: w.Text("WIKI_PAPER_MASTHEAD", "The $PLACE$ Chronicle", ("PLACE", place));
	}

	/// <summary>
	/// The days a country's paper was dated, its first and its latest: from the first issue after the record began to the
	/// last dated by today, or the one that told of its annexation for a country no more; null for one that has had no
	/// land in the playthrough, or the rebels.
	/// </summary>
	public static (int First, int Last)? Run(CWikiRecord r, string tag)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country || OpenHOI3.Sim.Revolts.CRebelFactions.IsRebels(country.Tag))
		{
			return null;
		}
		int code = r.Record.Texts.Find(tag);
		// As of a past day, as the country page has it then: the land it owns now is not read.
		bool exists = r.Past ? CWikiAsOf.Existed(r, tag) : CCountryLists.OwnedCount(r.State, country.Tag) > 0;
		CPlaythroughTable annexed = r.T("annexed");
		int annexedRow = code == 0 ? -1 : CWikiLifetime.EndRow(r, tag) is >= 0 and var ended ? ended : annexed.Where(CWikiRecord.C(annexed, "country"), code).LastOrDefault(-1);
		if (!exists && annexedRow < 0)
		{
			return null;
		}
		int today = (int)(r.Now / CGameState.HoursPerDay);
		// From the record's first week, or the week a country formed in play came into being.
		int first = CWikiPaperIssue.Covering(FirstDay(r, tag));
		int last = CWikiPaperIssue.Covering(today);
		if (last > today)
		{
			last -= CWikiPaperIssue.DaysCovered;
		}
		if (!exists)
		{
			last = Math.Min(last, CWikiPaperIssue.Covering((int)(annexed.Hours[annexedRow] / CGameState.HoursPerDay)));
		}
		return (first, last);
	}

	/// <summary>The country page's row naming its paper, a link to the latest issue; none for a country with none.</summary>
	public static CWikiInfoRow? InfoboxRow(CWikiRecord r, CCountry country, CWikiAccess? access = null)
	{
		string tag = country.Tag.Value;
		if (Run(r, tag) is not { } run || run.Last < run.First)
		{
			return null;
		}
		int last = run.Last;
		if (access is not null && !access.HasFullCountryAccess(tag))
		{
			last = LatestReadableDay(run, tag, access);
			if (last < run.First)
			{
				return null;
			}
		}
		return new CWikiInfoRow
		{
			Label = r.Words.Text("WIKI_INFO_PAPER", "Newspaper"),
			Value = new List<CWikiRun> { new(Masthead(r, tag, new CWikiPaperIssue(tag, last).To - 1), new CWikiPaperIssue(tag, last).Address) },
		};
	}

	private static int LatestReadableDay((int First, int Last) run, string tag, CWikiAccess access)
	{
		int cap = Math.Min(run.Last, access.KnownUpToDay(tag));
		if (cap < run.First)
		{
			return run.First - 1;
		}
		int step = CWikiPaperIssue.DaysCovered;
		int latest = run.First + (cap - run.First) / step * step;
		while (latest >= run.First && !access.IsPaperIssueReadable(tag, latest))
		{
			latest -= step;
		}
		return latest;
	}

	public static CWikiPage? Build(CWikiRecord r, string id) => Build(r, id, null);

	public static CWikiPage? Build(CWikiRecord r, string id, CWikiAccess? access)
	{
		CWikiWords w = r.Words;
		int slash = id.IndexOf('/');
		string tag = (slash < 0 ? id : id[..slash]).Trim().ToUpperInvariant();
		CDate asked = CDate.Zero;
		if (slash >= 0 && !CWikiPaperIssue.TryRead(id[(slash + 1)..], out asked))
		{
			return null;
		}
		if (Run(r, tag) is not { } run)
		{
			return null;
		}
		if (run.Last < run.First)
		{
			var waiting = new CWikiPage(new CWikiAddress(EWikiKind.Paper, tag), Masthead(r, tag, r.Now))
			{
				Kind = w.Text("WIKI_KIND_PAPER", "Newspaper"), Flag = tag, From = Country(r, tag),
			};
			waiting.Lead.AddRange(Plain(w.Text("WIKI_PAPER_NOT_YET", "The first issue is dated $DATE$.", ("DATE", w.Date(CDate.FromDayNumber(run.First))))));
			return waiting;
		}

		bool restricted = access is not null && !access.HasFullCountryAccess(tag);
		(int First, int Last) navRun = run;
		int day;
		if (restricted)
		{
			int latestReadable = LatestReadableDay(run, tag, access!);
			if (slash < 0)
			{
				if (latestReadable < run.First)
				{
					var none = new CWikiPage(new CWikiAddress(EWikiKind.Paper, tag), Masthead(r, tag, r.Now))
					{
						Kind = w.Text("WIKI_KIND_PAPER", "Newspaper"), Flag = tag, From = Country(r, tag),
					};
					none.Lead.AddRange(Plain(w.Text("WIKI_PAPER_INTEL_NONE", "No issues of this newspaper have been obtained by intelligence yet.")));
					return none;
				}
				day = latestReadable;
			}
			else
			{
				day = Math.Clamp(CWikiPaperIssue.Covering(asked.DayNumber), run.First, run.Last);
				if (!access!.IsPaperIssueReadable(tag, day))
				{
					var unobtained = new CWikiPage(new CWikiPaperIssue(tag, day).Address, Masthead(r, tag, r.Now))
					{
						Kind = w.Text("WIKI_KIND_PAPER", "Newspaper"), Flag = tag, From = Country(r, tag),
					};
					if (latestReadable >= run.First)
					{
						unobtained.Lead.AddRange(w.Runs("WIKI_PAPER_INTEL_UNOBTAINED_LINK",
							"The issue for $DATE$ has not yet been obtained by intelligence. The latest obtained issue is $LATEST$.",
							("DATE", Plain(w.Date(CDate.FromDayNumber(day)))),
							("LATEST", new List<CWikiRun> { new(w.Date(CDate.FromDayNumber(latestReadable)), new CWikiPaperIssue(tag, latestReadable).Address) })));
					}
					else
					{
						unobtained.Lead.AddRange(Plain(w.Text("WIKI_PAPER_INTEL_UNOBTAINED",
							"The issue for $DATE$ has not yet been obtained by intelligence.",
							("DATE", w.Date(CDate.FromDayNumber(day))))));
					}
					return unobtained;
				}
			}
			navRun = (run.First, latestReadable);
		}
		else
		{
			day = slash < 0 ? run.Last : Math.Clamp(CWikiPaperIssue.Covering(asked.DayNumber), run.First, run.Last);
		}

		var issue = new CWikiPaperIssue(tag, day);
		string masthead = Masthead(r, tag, issue.To - 1);
		int number = (day - run.First) / CWikiPaperIssue.DaysCovered + 1;
		// The first issue covers its week from the day the record began, or its country was formed, not before.
		long since = Math.Max(issue.From, (long)FirstDay(r, tag) * CGameState.HoursPerDay);

		var page = new CWikiPage(issue.Address, masthead)
		{
			Kind = w.Text("WIKI_KIND_PAPER", "Newspaper"),
			Flag = tag,
			From = Join(Country(r, tag), Plain(w.Text("WIKI_PAPER_FROM", " · No. $N$ · $DAYS$", ("N", CWikiWords.Figure(number)),
				("DAYS", since >= issue.To - CGameState.HoursPerDay ? w.Date(since) : w.Span(since, issue.To - 1))))),
		};
		if (restricted && navRun.Last < run.Last)
		{
			page.Hatnotes.Add(Plain(w.Text("WIKI_PAPER_INTEL_HORIZON",
				"Intelligence has obtained issues of this newspaper up to $DATE$.",
				("DATE", w.Date(CDate.FromDayNumber(navRun.Last))))));
		}
		page.Hatnotes.Add(Navigation(w, issue, navRun));

		var slant = new CWikiPaperSlant(r, tag);
		var writer = new CWikiPaperWriter(r, slant, issue);
		List<CWikiPaperStory> all = CWikiPaperDesk.Gather(r, since, issue.To);
		List<CWikiPaperStory> printed = slant.Edit(all);

		// A week of skirmishes alone is led by the first of them.
		List<CWikiPaperStory> headed = printed.Where(s => !Skirmish(s)).Take(FrontStories + OtherStories).ToList();
		if (headed.Count == 0 && printed.Count > 0)
		{
			headed.Add(printed[0]);
		}
		var front = new CWikiSection(w.Text("WIKI_PAPER_FRONT", "Front page"));
		for (int i = 0; i < Math.Min(FrontStories, headed.Count); i++)
		{
			Story(front, writer, headed[i], lead: i == 0);
		}
		if (headed.Count == 0)
		{
			// Nothing printed: nothing happened, or all that did was its side's losses, which it leaves out.
			front.Text(Plain(all.Count == 0
				? w.Text("WIKI_PAPER_NO_NEWS", "No news of the fighting or of the powers was recorded in the week to $DATE$.", ("DATE", w.Date(issue.Date)))
				: w.Text("WIKI_PAPER_NO_NEWS_PRINTED", "The paper printed no news of the fighting or of the powers in the week to $DATE$: all of it was its side's losses, which it leaves out.",
					("DATE", w.Date(issue.Date)))));
		}
		page.Sections.Add(front);
		page.SplitAt = 1;

		if (headed.Count > FrontStories)
		{
			var also = new CWikiSection(w.Text("WIKI_PAPER_ALSO", "Also reported"));
			foreach (CWikiPaperStory story in headed.Skip(FrontStories))
			{
				Story(also, writer, story, lead: false);
			}
			page.Sections.Add(also);
		}
		if (Fronts(r, slant, issue, all) is { } fronts)
		{
			page.Sections.Add(fronts);
		}
		var brief = Brief(r, writer, issue, printed.Where(s => !headed.Contains(s)).ToList());
		if (brief.Blocks.Count > 0)
		{
			page.Sections.Add(brief);
		}
		page.Sections.Add(Rule(r, slant, issue, all));
		return page;
	}

	/// <summary>The line under the masthead: the issues before and after, and the latest.</summary>
	private static List<CWikiRun> Navigation(CWikiWords w, CWikiPaperIssue issue, (int First, int Last) run)
	{
		var parts = new List<List<CWikiRun>>();
		if (issue.Day - CWikiPaperIssue.DaysCovered >= run.First)
		{
			parts.Add(new List<CWikiRun> { new(w.Text("WIKI_PAPER_PREVIOUS", "← Previous issue, $DATE$", ("DATE", w.Date(issue.Previous.Date))), issue.Previous.Address) });
		}
		if (issue.Day + CWikiPaperIssue.DaysCovered <= run.Last)
		{
			parts.Add(new List<CWikiRun> { new(w.Text("WIKI_PAPER_NEXT", "Next issue, $DATE$ →", ("DATE", w.Date(issue.Next.Date))), issue.Next.Address) });
		}
		if (issue.Day != run.Last)
		{
			parts.Add(new List<CWikiRun> { new(w.Text("WIKI_PAPER_LATEST", "Latest issue"), new CWikiPaperIssue(issue.Tag, run.Last).Address) });
		}
		if (issue.Day != run.First)
		{
			parts.Add(new List<CWikiRun> { new(w.Text("WIKI_PAPER_FIRST", "First issue"), new CWikiPaperIssue(issue.Tag, run.First).Address) });
		}
		var line = new List<CWikiRun>();
		foreach (var part in parts)
		{
			if (line.Count > 0)
			{
				line.Add(CWikiRun.Plain(" · "));
			}
			line.AddRange(part);
		}
		return line;
	}

	/// <summary>A story under its headline, then the line naming its page.</summary>
	private static void Story(CWikiSection section, CWikiPaperWriter writer, CWikiPaperStory story, bool lead)
	{
		(List<CWikiRun> headline, List<CWikiRun> body, List<CWikiRun> main) = writer.Write(story);
		section.Blocks.Add(new CWikiBlock { Headline = new CWikiHeadline(headline, lead) });
		section.Text(body);
		if (main.Count > 0)
		{
			section.Text(main);
		}
	}

	/// <summary>
	/// "From the fronts": the battles on land the week told - those that became over in it, as the stories are - a row a war. A paper at war prints, for each war of its, the
	/// battles its side won and the men its enemies lost in them all; one at war with nobody, each war's battles, how many
	/// each side won, and the men both lost.
	/// </summary>
	private static CWikiSection? Fronts(CWikiRecord r, CWikiPaperSlant slant, CWikiPaperIssue issue, List<CWikiPaperStory> all)
	{
		CWikiWords w = r.Words;
		var battles = all.Where(s => s.Kind == EWikiPaperStory.Battle && s.War != 0).ToList();
		if (battles.Count == 0)
		{
			return null;
		}
		// Sides as each battle ended, not as it was told a week or more later: its war may have ended in the lull.
		long Fought(CWikiPaperStory s) => r.BattleEnd(s.Id);
		bool atWar = battles.Any(s => slant.AtWar(Fought(s)) && (r.CampCountries(s.Id, 1).Any(t => slant.Friend(t, Fought(s))) || r.CampCountries(s.Id, 2).Any(t => slant.Friend(t, Fought(s)))));
		var table = new CWikiTable { Fit = true };
		var section = new CWikiSection(w.Text("WIKI_PAPER_FRONTS", "From the fronts"));
		if (atWar)
		{
			table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_PAPER_COL_WON", "Battles won"), true),
				(w.Text("WIKI_PAPER_COL_ENEMY_LOST", "Enemy losses"), true) });
			foreach (var war in battles.GroupBy(s => s.War).OrderBy(g => g.Key))
			{
				int won = 0;
				long enemyMen = 0;
				bool ours = false;
				foreach (CWikiPaperStory s in war)
				{
					int friendCamp = r.CampCountries(s.Id, 1).Any(t => slant.Friend(t, Fought(s))) ? 1 : r.CampCountries(s.Id, 2).Any(t => slant.Friend(t, Fought(s))) ? 2 : 0;
					if (friendCamp == 0)
					{
						continue;
					}
					ours = true;
					won += r.Victor(s.Id) == friendCamp ? 1 : 0;
					enemyMen += CWikiPaperWriter.CampStrength(r, s.Id, 3 - friendCamp);
				}
				if (ours)
				{
					table.Rows.Add((new List<List<CWikiRun>> { War(r, war.Key), won > 0 ? Plain(CWikiWords.Figure(won)) : new List<CWikiRun> { new("–", Muted: true) },
						Plain(CWikiWords.Figure(CWikiRecord.Men(enemyMen))) }, false));
				}
			}
			section.Blocks.Add(new CWikiBlock { Table = table });
			section.Explain(w.Text("WIKI_PAPER_FRONTS_NOTE_AT_WAR",
				"The battles on land of its wars told in the week to $DATE$, as the Wiki counts them - a battle once it was over, which may be a week after its last fighting, or a month at a city: those won by $C$'s side, and the men the other side lost in all of them, a point of strength a hundred men.",
				("DATE", w.Date(issue.Date)), ("C", r.TakesThe(slant.Tag) ? w.Text("WIKI_THE", "the") + " " + r.Country(slant.Tag) : r.Country(slant.Tag))));
			return table.Rows.Count > 0 ? section : null;
		}
		table.Columns.AddRange(new[] { (w.Text("WIKI_COL_WAR", "War"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_PAPER_COL_WON", "Won"), false),
			(w.Text("WIKI_COL_MEN_LOST", "Men lost"), true) });
		foreach (var war in battles.GroupBy(s => s.War).OrderBy(g => g.Key))
		{
			int won1 = 0, won2 = 0;
			foreach (CWikiPaperStory s in war)
			{
				int victor = r.Victor(s.Id);
				if (victor != 0 && r.CampCountries(s.Id, victor).FirstOrDefault() is { } first)
				{
					_ = r.SideAt(war.Key, first, Fought(s)) == 1 ? won1++ : won2++;
				}
			}
			table.Rows.Add((new List<List<CWikiRun>> { War(r, war.Key), Plain(CWikiWords.Figure(war.Count())), Plain($"{won1}–{won2}"),
				Plain(CWikiWords.Figure(CWikiRecord.Men(war.Sum(s => r.LandStrengthLost(s.Id))))) }, false));
		}
		section.Blocks.Add(new CWikiBlock { Table = table });
		section.Explain(w.Text("WIKI_PAPER_FRONTS_NOTE",
			"The battles on land told in the week to $DATE$, as the Wiki counts them - a battle once it was over, which may be a week after its last fighting, or a month at a city. Won: those won by the side that declared the war, then by the other. Men lost: both sides', a point of strength a hundred men.",
			("DATE", w.Date(issue.Date))));
		return section;
	}

	/// <summary>
	/// "In brief": the rest of the week's stories in the paper's order, a line each - the battles one side won, or held,
	/// one line together - at most <see cref="BriefLines"/>; then its own country's news at home.
	/// </summary>
	private static CWikiSection Brief(CWikiRecord r, CWikiPaperWriter writer, CWikiPaperIssue issue, List<CWikiPaperStory> stories)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_PAPER_BRIEF", "In brief"));
		var groups = stories.Select(s => (Story: s, Group: writer.BriefGroup(s))).Where(x => x.Group is not null)
			.GroupBy(x => x.Group!).ToDictionary(g => g.Key, g => g.Select(x => x.Story).ToList());
		var news = new CWikiList();
		var told = new HashSet<string>();
		foreach (CWikiPaperStory s in stories)
		{
			if (news.Items.Count >= BriefLines)
			{
				break;
			}
			string? group = writer.BriefGroup(s);
			if (group is not null && groups[group].Count > 1)
			{
				if (told.Add(group))
				{
					news.Items.Add(writer.BriefBattles(groups[group]));
				}
				continue;
			}
			news.Items.Add(writer.Brief(s));
		}
		if (news.Items.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { List = news });
		}
		var home = Home(r, issue);
		if (home.Entries.Count > 0)
		{
			section.Blocks.Add(new CWikiBlock { Subheading = w.Text("WIKI_PAPER_AT_HOME", "At home") });
			section.Blocks.Add(new CWikiBlock { Timeline = home });
		}
		return section;
	}

	/// <summary>Ministers appointed on one day: a line each up to this many, then one line naming them all.</summary>
	private const int AppointmentsALine = 3;

	/// <summary>The paper's own country's week at home: the events it saw, the laws it adopted, the ministers it appointed.</summary>
	private static CWikiTimeline Home(CWikiRecord r, CWikiPaperIssue issue)
	{
		CWikiWords w = r.Words;
		string tag = issue.Tag;
		int code = r.Record.Texts.Find(tag);
		var entries = new List<(long Hour, int Order, List<CWikiRun> Runs)>();
		if (code != 0)
		{
			foreach ((int id, var firings) in r.EventFirings())
			{
				if (!CWikiEventPage.HasPage(r, id))
				{
					continue;
				}
				var shown = r.EventOf(id)!;
				foreach (CWikiEventFiring f in firings.Where(f => f.Country == tag && f.Hour >= issue.From && f.Hour < issue.To))
				{
					entries.Add((f.Hour, 0, new List<CWikiRun> { new(CWikiEventPage.TitleAt(r, shown, f), CWikiEventPage.Address(id)) }));
				}
			}
			// Only the country's own acts (CWikiLifetime.Own): none the game made of its tag before its forming or after its
			// annexation, nor what it was formed with.
			CPlaythroughTable laws = r.T("law"), ministers = r.T("minister");
			foreach (var day in laws.Where(CWikiRecord.C(laws, "country"), code, issue.From, issue.To).Where(row => CWikiLifetime.Own(r, tag, laws.Hours[row]))
				.GroupBy(row => laws.Hours[row] / CGameState.HoursPerDay))
			{
				var adopted = day.Select(row => w.Game(r.Text(laws[row, CWikiRecord.C(laws, "law")]))).ToList();
				entries.Add((laws.Hours[day.First()], 1, Plain(w.Text("WIKI_PAPER_HOME_LAWS", "The government adopted $LAWS$.",
					("LAWS", w.And(adopted))))));
			}
			foreach (var day in ministers.Where(CWikiRecord.C(ministers, "country"), code, issue.From, issue.To).Where(row => CWikiLifetime.Own(r, tag, ministers.Hours[row]))
				.GroupBy(row => ministers.Hours[row] / CGameState.HoursPerDay))
			{
				var rows = day.ToList();
				List<CWikiRun> Who(int row) => Minister(r, tag, ministers[row, CWikiRecord.C(ministers, "minister")]);
				string Post(int row) => w.Game(r.Text(ministers[row, CWikiRecord.C(ministers, "post")]));
				if (rows.Count <= AppointmentsALine)
				{
					entries.AddRange(rows.Select(row => ((long)ministers.Hours[row], 2, w.Runs("WIKI_PAPER_HOME_APPOINTED", "$WHO$ was appointed $POST$.", ("WHO", Who(row)), ("POST", Plain(Post(row)))))));
				}
				else
				{
					// A minister given several posts is named once, his posts after him.
					var each = rows.GroupBy(row => ministers[row, CWikiRecord.C(ministers, "minister")])
						.Select(posts => Join(Who(posts.First()), Plain(" (" + string.Join(", ", posts.Select(Post)) + ")")));
					entries.Add((ministers.Hours[rows[0]], 2, w.Runs("WIKI_PAPER_HOME_APPOINTMENTS", "$N$ appointments were made: $LIST$.",
						("N", Plain(CWikiWords.Capital(w.Count(rows.Count)))), ("LIST", List(w, each)))));
				}
			}
		}
		var timeline = new CWikiTimeline();
		timeline.Entries.AddRange(entries.OrderBy(e => e.Hour / CGameState.HoursPerDay).ThenBy(e => e.Order)
			.Select(e => new CWikiEntry(CWikiWords.DayMonth(w, e.Hour), e.Runs)));
		return timeline;
	}

	/// <summary>The box at the foot: how this paper chooses and orders its news, and whose side it is on this week.</summary>
	private static CWikiSection Rule(CWikiRecord r, CWikiPaperSlant slant, CWikiPaperIssue issue, List<CWikiPaperStory> all)
	{
		CWikiWords w = r.Words;
		var section = new CWikiSection(w.Text("WIKI_PAPER_RULE", "How the news is chosen"));
		string country = r.TakesThe(slant.Tag) ? w.Text("WIKI_THE", "the") + " " + r.Country(slant.Tag) : r.Country(slant.Tag);
		// At war as the week ends; else at war when one of the week's stories happened - as the fronts' table is laid out
		// for a paper at war - and so slanted then, though at peace, or gone, by its end.
		bool atEnd = slant.AtWar(issue.To - 1), inWeek = atEnd || all.Any(s => slant.AtWar(s.Hour));
		section.Text(Plain(atEnd
			? w.Text("WIKI_PAPER_RULE_AT_WAR", "$C$ is at war. Its paper prints its side's successes first, and leaves out what its side lost: battles, men cut off, ships, its own losses in the battles it won. It never prints a figure that is not the record's.",
				("C", CWikiWords.Capital(country)))
			: inWeek
			? w.Text("WIKI_PAPER_RULE_WAS_AT_WAR", "$C$ was at war this week. Its paper printed its side's successes first, and left out what its side lost: battles, men cut off, ships, its own losses in the battles it won. It never prints a figure that is not the record's.",
				("C", CWikiWords.Capital(country)))
			: w.Text("WIKI_PAPER_RULE_NEUTRAL", "$C$ is at war with no one this week. Its paper prints every side's news, and both sides' losses.", ("C", CWikiWords.Capital(country)))));
		section.Explain(w.Text("WIKI_PAPER_RULE_NOTE",
			"The stories are ranked, each rule deciding only where the ones before it tie: a war declared or ended, a surrender or an annexation first; then the paper's side's successes, and its enemies' losses; then its own country's news, then its allies' and enemies', then the rest; then by kind - the fall or liberation of a capital or a city of 10 victory points, an encirclement formed, one ended, a country of 10 IC or more entering a war, a battleship, battlecruiser or carrier sunk, a faction joined, a pact made or a non-aggression pact ended where a country of the two has 10 IC or more, a puppet made, another battle on land, other ships sunk, convoys raided, a smaller country entering a war; then by size - men lost or trapped, ships sunk, the industry of the countries concerned. The first is the lead. A battle on land that took no capital or great city and cost both sides fewer than 100 men is told in brief, unless the week has nothing else to lead with. Each story is worded in one of several ways, chosen by its own facts, so an issue reads the same each time it is opened."));
		return section;
	}

	/// <summary>The first day a country's paper covers: the record's first, or the day a country formed in play came into being.</summary>
	public static int FirstDay(CWikiRecord r, string tag) =>
		(int)(Math.Max(r.Began, r.Formed(tag)) / CGameState.HoursPerDay);
}
