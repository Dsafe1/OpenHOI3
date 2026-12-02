using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Playthrough;
using static OpenHOI3.Interface.Pedia.CPediaLinks;

namespace OpenHOI3.Interface.Pedia;

/// <summary>
/// A commander's page (<c>docs/mechanics/pedia.md</c>, section 4): who and whose, the career - commands, promotions,
/// skill, traits - told, and the battles led as a table; in its statistics, the record and the engagements of each battle.
/// A leader's sex is not known to the record, so the page names the leader where English would say "he" or "she".
/// </summary>
public static class CPediaLeaderPage
{
	public static CPediaPage? Build(CPediaRecord r, int id)
	{
		if (!r.State.Leaders.TryGetValue(id, out CLeader? leader))
		{
			return null;
		}
		CPediaWords w = r.Words;
		CPlaythroughTable rank = r.T("leader_rank"), skill = r.T("leader_skill"), traits = r.T("leader_trait"), given = r.T("unit_leader"), ended = r.T("battle_ended");
		string name = leader.Name, Name = name.Length > 0 ? char.ToUpperInvariant(name[0]) + name[1..] : name;
		string service = leader.Type switch { ELeaderType.Land => w.Text("OHP_SERVICE_ARMY", "army"), ELeaderType.Sea => w.Text("OHP_SERVICE_NAVY", "navy"), _ => w.Text("OHP_SERVICE_AIR", "air force") };
		string tag = leader.Country?.Value ?? "";

		// The battles led: by battle, the engagements led, won and lost, and how the battle ended for the camp led.
		var byBattle = new Dictionary<int, (int Camp, int Led, int Won, int Lost, long First, long Last)>();
		foreach ((string column, int side) in new[] { ("attacker_leader", 1), ("defender_leader", 2) })
		{
			foreach (int row in ended.Where(CPediaRecord.C(ended, column), id))
			{
				var e = r.Eng(ended[row, CPediaRecord.C(ended, "battle")]);
				int battle = r.BattleOf(e.Number);
				(int Camp, int Led, int Won, int Lost, long First, long Last) was = byBattle.GetValueOrDefault(battle, (r.Camp(e.Number, side), 0, 0, 0, long.MaxValue, 0L));
				byBattle[battle] = (was.Camp, was.Led + 1, was.Won + (e.Winner == side ? 1 : 0), was.Lost + (e.Winner != 0 && e.Winner != side ? 1 : 0),
					System.Math.Min(was.First, e.Start), System.Math.Max(was.Last, e.End));
			}
		}
		int won = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) == p.Value.Camp);
		int lost = byBattle.Count(p => r.Victor(p.Key) != 0 && r.Victor(p.Key) != p.Value.Camp);
		var commands = given.Where(CPediaRecord.C(given, "to"), id).Select(row => (Hour: (long)given.Hours[row], Unit: given[row, CPediaRecord.C(given, "unit")])).ToList();

		var page = new CPediaPage(new CPediaAddress(EPediaKind.Leader, id.ToString()), name)
		{
			Kind = w.Text("OHP_KIND_PERSON", "Military person · $SERVICE$", ("SERVICE", service)),
			From = Plain(w.Text("OHP_FROM", "From OpenHOI3Pedia, the chronicle of this playthrough, as of $DATE$", ("DATE", w.Date(r.State.Date)))),
			InfoboxTitle = name,
			// The portrait the unit panel shows, a file named for the leader's picture; the window draws nothing where none is.
			Picture = leader.Picture.Length > 0 ? Screens.CUnitPanelText.Portrait(leader) : null,
		};
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_ALLEGIANCE", "Allegiance"), Value = Country(r, tag) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SERVICE", "Service"), Value = Plain(char.ToUpperInvariant(service[0]) + service[1..]) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_RANK", "Rank"), Value = Plain(Tooltips.CLeaderTooltip.RankName(w.Game, leader)) });
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_SKILL", "Skill"), Value = Plain(leader.Skill.ToString()) });
		if (leader.Unit is { } now)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_COMMANDS", "Commands"), Value = Unit(r, now.Id) });
		}
		page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_BATTLES", "Battles"),
			Value = Plain(w.Text("OHP_WON_LOST", "$N$: $W$ won, $L$ lost", ("N", byBattle.Count.ToString()), ("W", won.ToString()), ("L", lost.ToString()))) });
		if (leader.Traits.Count > 0)
		{
			page.Infobox.Add(new CPediaInfoRow { Label = w.Text("OHP_INFO_TRAITS", "Traits"), Value = Plain(string.Join("\n", leader.Traits.Select(t => w.Game(t.Key)))) });
		}

		page.Lead.AddRange(w.Runs("OHP_LEADER_IS", "$NAME$ is a commander of the $ADJ$ $SERVICE$. ",
			("NAME", Bold(Name)), ("ADJ", Plain(r.Adjective(tag))), ("SERVICE", Plain(service))));
		// "has led a side in 23 battles, winning 21 and losing none"; "in one battle, and won it"; none at all said so.
		page.Lead.AddRange(Plain(byBattle.Count == 0
			? w.Text("OHP_LEADER_NO_BATTLES", "In this playthrough $NAME$ has led no side in battle yet.", ("NAME", name))
			: byBattle.Count == 1
				? w.Text("OHP_LEADER_ONE_BATTLE", "In this playthrough $NAME$ has led a side in one battle, and $RESULT$ it.", ("NAME", name),
					("RESULT", won == 1 ? w.Text("OHP_WON", "won") : lost == 1 ? w.Text("OHP_LOST", "lost") : w.Text("OHP_FOUGHT", "fought")))
				: w.Text("OHP_LEADER_BATTLES", "In this playthrough $NAME$ has led a side in $N$, winning $W$ and losing $L$.", ("NAME", name),
					("N", w.Counted(byBattle.Count, "OHP_N_BATTLES", "battle", "battles")), ("W", w.CountNone(won)), ("L", w.CountNone(lost)))));

		// The career, told in order.
		var career = new List<(long Hour, List<CPediaRun> Runs)>();
		foreach ((long hour, int unit) in commands)
		{
			career.Add((hour, w.Runs("OHP_TOOK_COMMAND", "On $DATE$ $NAME$ took command of the $UNIT$. ", ("DATE", Plain(w.Date(hour))), ("NAME", Plain(name)), ("UNIT", Unit(r, unit)))));
		}
		foreach (int row in rank.Where(CPediaRecord.C(rank, "leader"), id).Where(row => rank[row, CPediaRecord.C(rank, "from")] != 0))
		{
			career.Add((rank.Hours[row], Plain(w.Text("OHP_PROMOTED", "$NAME$ was promoted on $DATE$. ", ("NAME", Name), ("DATE", w.Date(rank.Hours[row]))))));
		}
		foreach (int row in skill.Where(CPediaRecord.C(skill, "leader"), id))
		{
			career.Add((skill.Hours[row], Plain(w.Text("OHP_SKILL_ROSE", "By $DATE$ $NAME$'s skill had risen to $N$. ", ("DATE", w.Date(skill.Hours[row])), ("NAME", name),
				("N", skill[row, CPediaRecord.C(skill, "to")].ToString())))));
		}
		foreach (int row in traits.Where(CPediaRecord.C(traits, "leader"), id))
		{
			career.Add((traits.Hours[row], Plain(w.Text("OHP_EARNED_TRAIT", "On $DATE$ $NAME$ earned the trait $TRAIT$. ", ("DATE", w.Date(traits.Hours[row])), ("NAME", name),
				("TRAIT", w.Game(r.Text(traits[row, CPediaRecord.C(traits, "trait")])))))));
		}
		if (career.Count > 0)
		{
			page.Sections.Add(new CPediaSection(w.Text("OHP_SECTION_CAREER", "Career")).Text(career.OrderBy(c => c.Hour).SelectMany(c => c.Runs).ToList()));
		}
		if (byBattle.Count > 0)
		{
			var table = new CPediaTable();
			table.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_ENDED", "Ended"), false), (w.Text("OHP_COL_KIND", "Kind"), false),
				(w.Text("OHP_COL_SIDE", "Side"), false), (w.Text("OHP_COL_RESULT", "Result"), false) });
			foreach (var pair in byBattle.OrderBy(p => p.Value.First))
			{
				int victor = r.Victor(pair.Key);
				table.Rows.Add((new List<List<CPediaRun>>
				{
					Battle(r, pair.Key), Plain(w.Date(pair.Value.Last)), Plain(CPediaWarPage.KindName(w, r.Eng(pair.Key).Kind)),
					Plain(pair.Value.Camp == 1 ? w.Text("OHP_ATTACKER", "Attacker") : w.Text("OHP_DEFENDER", "Defender")),
					Plain(victor == 0 ? "–" : victor == pair.Value.Camp ? w.Text("OHP_VICTORY_WORD", "Victory") : w.Text("OHP_DEFEAT_WORD", "Defeat")),
				}, false));
			}
			var battles = new CPediaSection(w.Text("OHP_SECTION_BATTLES", "Battles"));
			battles.Blocks.Add(new CPediaBlock { Table = table });
			page.Sections.Add(battles);

			var stat = new CPediaSection(w.Text("OHP_STAT_ENGAGEMENTS_LED", "Engagements by battle"));
			var et = new CPediaTable();
			et.Columns.AddRange(new[] { (w.Text("OHP_COL_BATTLE", "Battle"), false), (w.Text("OHP_COL_LED", "Engagements led"), true), (w.Text("OHP_COL_WON", "Won"), true),
				(w.Text("OHP_COL_LOST", "Lost"), true) });
			foreach (var pair in byBattle.OrderBy(p => p.Value.First))
			{
				et.Rows.Add((new List<List<CPediaRun>> { Battle(r, pair.Key), Plain(pair.Value.Led.ToString()), Plain(pair.Value.Won.ToString()), Plain(pair.Value.Lost.ToString()) }, false));
			}
			et.Rows.Add((new List<List<CPediaRun>> { Plain(w.Text("OHP_TOTAL", "Total")), Plain(byBattle.Sum(p => p.Value.Led).ToString()),
				Plain(byBattle.Sum(p => p.Value.Won).ToString()), Plain(byBattle.Sum(p => p.Value.Lost).ToString()) }, true));
			stat.Blocks.Add(new CPediaBlock { Table = et });
			page.Statistics.Add(stat);
		}
		return page;
	}
}
