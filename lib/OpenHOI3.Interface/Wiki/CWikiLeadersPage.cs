using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A country's commanders, <c>wiki://leaders/GER</c> (<c>docs/mechanics/wiki.md</c>, section 4): every leader the game
/// holds for it, a sortable table a service - army, navy, air force - each with his rank, skill and the most it may
/// reach, how far he is to the next, his traits, what he commands or that he commands nothing, and the battles he fought
/// and won; those who left service last. What a player looks for in choosing a commander, as a mod's leader list shows it.
/// </summary>
public static class CWikiLeadersPage
{
	public static CWikiAddress Address(string tag) => new(EWikiKind.Leaders, tag);

	public static string Title(CWikiRecord r, string tag) => r.Words.Text("WIKI_LEADERS_TITLE", "Commanders of $COUNTRY$",
		("COUNTRY", r.TakesThe(tag) ? "the " + r.Country(tag) : r.Country(tag)));

	/// <summary>The country's leaders, by service, its own and not another's.</summary>
	private static List<CLeader> Of(CWikiRecord r, string tag) =>
		r.State.Leaders.Values.Where(l => CWikiAsOf.LeaderCountry(r, l) == tag).OrderBy(l => l.Id).ToList();

	/// <summary>The country page's infobox row: "Commanders: 312", a link to this page; none for a country with none.</summary>
	public static CWikiInfoRow? InfoboxRow(CWikiRecord r, CCountry country)
	{
		string tag = country.Tag.Value;
		int count = Of(r, tag).Count;
		return count == 0 ? null : new CWikiInfoRow
		{
			Label = r.Words.Text("WIKI_INFO_LEADERS", "Commanders"),
			Value = new() { new CWikiRun(CWikiWords.Figure(count), Address(tag)) },
		};
	}

	public static CWikiPage? Build(CWikiRecord r, string tag, CWikiAccess? access = null)
	{
		if (r.State.Country(new CCountryTag(tag)) is not { } country)
		{
			return null;
		}
		CWikiWords w = r.Words;
		bool full = access is null || access.FullAccess || access.HasFullCountryAccess(tag);
		long horizon = full ? long.MaxValue : access!.KnownUpToHour(tag);
		List<CLeader> leaders = full ? Of(r, tag) : Of(r, tag).Where(l => access!.IsLeaderVisible(l.Id)).ToList();
		var active = new HashSet<CLeader>(country.ActiveLeaders);
		CPlaythroughTable leftTable = r.T("leader_left");
		var page = new CWikiPage(Address(tag), Title(r, tag))
		{
			Kind = w.Text("WIKI_KIND_LEADERS", "List of commanders"),			Flag = tag,
		};
		int commanding = leaders.Count(l => l.Unit is not null);
		int free = leaders.Count(l => l.Unit is null && active.Contains(l));
		page.Lead.AddRange(Join(Country(r, tag), Plain(" " + w.Text("WIKI_LEADERS_LEAD",
			"has $N$: $C$ in command, $F$ in service with none, and $O$ not in service.",
			("N", w.Counted(leaders.Count, "WIKI_N_COMMANDERS", "commander", "commanders")), ("C", CWikiWords.Figure(commanding)),
			("F", CWikiWords.Figure(free)), ("O", CWikiWords.Figure(leaders.Count - commanding - free))))));

		foreach ((ELeaderType type, string key, string heading) in new[]
		{
			(ELeaderType.Land, "WIKI_SECTION_ARMY", "Army"), (ELeaderType.Sea, "WIKI_SECTION_NAVY", "Navy"), (ELeaderType.Air, "WIKI_SECTION_AIR_FORCE", "Air force"),
		})
		{
			var these = leaders.Where(l => l.Type == type).ToList();
			if (these.Count == 0)
			{
				continue;
			}
			var table = new CWikiTable { Sortable = true, Cap = 25 };
			table.Columns.AddRange(new[]
			{
				(w.Text("WIKI_COL_COMMANDER", "Commander"), false), (w.Text("WIKI_COL_RANK", "Rank"), false), (w.Text("WIKI_COL_SKILL", "Skill"), true),
				(w.Text("WIKI_COL_MAX_SKILL", "Max"), true), (w.Text("WIKI_COL_TO_NEXT", "To next"), true), (w.Text("WIKI_COL_TRAITS", "Traits"), false),
				(w.Text("WIKI_COL_COMMAND", "Command"), false), (w.Text("WIKI_COL_BATTLES", "Battles"), true), (w.Text("WIKI_COL_WON", "Won"), true),
			});
			// The best first, as one looks for a commander: in service before not, then by skill, then by what he may reach.
			foreach (CLeader leader in these.OrderByDescending(l => active.Contains(l) || l.Unit is not null).ThenByDescending(l => l.Skill).ThenByDescending(l => l.MaxSkill))
			{
				var battles = access is { FullAccess: false }
					? r.LeaderBattles(leader.Id).Where(p => access.IsBattleVisible(p.Key)).ToDictionary(p => p.Key, p => p.Value)
					: r.LeaderBattles(leader.Id);
				int won = battles.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) == p.Value.Camp);
				bool rising = leader.Skill < leader.MaxSkill && leader.Skill < CLeaders.MostSkill;
				long toNext = rising ? CLeaderTooltip.ExperienceShare(leader, r.State.Rules.Enhanced) : -1;
				string traits = string.Join(", ", leader.Traits.Select(t => w.TraitName(t.Key)));
				bool left = leftTable.Where(CWikiRecord.C(leftTable, "leader"), leader.Id).Any(row => full || leftTable.Hours[row] <= horizon);
				// What he commands, a link; else, muted, why nothing: in service with no command, not yet or no longer in service.
				List<CWikiRun> command;
				string commandKey;
				if (leader.Unit is { } unit && (full || access!.UnitSpotLevel(unit) >= 7))
				{
					command = Unit(r, unit.Id);
					commandKey = r.UnitName(unit.Id);
				}
				else if (!full)
				{
					command = new() { new CWikiRun("–", Muted: true) };
					commandKey = "\uffff";
				}
				else
				{
					string why = active.Contains(leader) ? w.Text("WIKI_LEADER_FREE", "No command")
						: left ? w.Text("WIKI_LEADER_LEFT", "Left service")
						: w.Text("WIKI_LEADER_RESERVE", "Not in service");
					command = new() { new CWikiRun(why, Muted: true) };
					// Sorted after every command, by why.
					commandKey = "\uffff" + why;
					Reserve(r, leader, active.Contains(leader) || left, ref command, ref commandKey);
				}
				table.Rows.Add((new List<List<CWikiRun>>
				{
					Leader(r, leader.Id), Plain(CLeaderTooltip.RankName(w.Game, leader)), Plain(leader.Skill.ToString()), Plain(leader.MaxSkill.ToString()),
					// Nothing to the next for one at the most he may reach; else how far, nought included.
					rising ? Plain(Math.Max(0, toNext / 10) + "%") : new() { new CWikiRun("–", Muted: true) },
					traits.Length > 0 ? Traits(r, leader.Traits, ", ") : new() { new CWikiRun("–", Muted: true) },
					command,
					battles.Count > 0 ? Plain(CWikiWords.Figure(battles.Count)) : new() { new CWikiRun("–", Muted: true) },
					won > 0 ? Plain(CWikiWords.Figure(won)) : new() { new CWikiRun("–", Muted: true) },
				}, false));
				table.Keys.Add(new IComparable[]
				{
					r.Leader(leader.Id), leader.Rank, leader.Skill, leader.MaxSkill, toNext, traits.Length > 0 ? traits : "\uffff",
					commandKey, battles.Count, won,
				});
			}
			var section = new CWikiSection(w.Text(key, heading) + " (" + CWikiWords.Figure(these.Count) + ")");
			section.Blocks.Add(new CWikiBlock
			{
				Table = table,
				Hint = w.Text("WIKI_NOTE_LEADERS", "Skill as it is now and the most it may reach; \"to next\", his experience on the way to the next skill."),
			});
			page.Sections.Add(section);
		}
		return page;
	}

	/// <summary>
	/// The command cell of one not in service who has not left, where his history puts him in service on a day still to
	/// come (<see cref="CLeader.FirstRankDate"/>): "From 1 Jun 1941", sorted among those not in service by that day, before
	/// those with none.
	/// </summary>
	private static void Reserve(CWikiRecord r, CLeader leader, bool inOrLeft, ref List<CWikiRun> command, ref string commandKey)
	{
		if (inOrLeft)
		{
			return;
		}
		if (leader.FirstRankDate is not { } day || day <= r.Today)
		{
			commandKey += " 2";
			return;
		}
		CWikiWords w = r.Words;
		command = new() { new CWikiRun(w.Text("WIKI_LEADER_FROM", "From $DATE$", ("DATE", w.ShortDate(CWikiRecord.HourOf(day)))), Muted: true) };
		commandKey += $" 1{day.Year:D4}{day.Month:D2}{day.Day:D2}";
	}
}
