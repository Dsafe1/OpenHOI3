using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using Tally = OpenHOI3.Sim.Playthrough.CPlaythroughBattleAnalysis.CTally;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The playthrough record's tallies of the land battles being fought (<see cref="CPlaythroughBattleAnalysis"/>), in its
/// block of the save (<see cref="CSavePlaythrough"/>; <c>docs/mechanics/playthrough.md</c>, section 5): that they are
/// kept, and for each battle its number, each side's sums, each thing multiplied in, the tactics picked and the days looked
/// at - so a battle saved half fought writes its whole at its end after a load. A save from before has none, and its open
/// land battles write none.
/// </summary>
public static class CSaveBattleAnalysis
{
	/// <summary>That the open part keeps the tallies (2026-12-04).</summary>
	public const string KeptKey = "battle_analysis";

	public const string OpenKey = "open_battle_analysis";

	/// <summary>The land battles being fought that have no tally, a save from before having had them open (2026-12-04): written where there are any.</summary>
	public const string PartialKey = "partial_analysis";

	private const string BattleKey = "b";

	public static void Write(CSaveTextWriter writer, CPlaythrough playthrough)
	{
		writer.Bool(KeptKey, true);
		var partial = playthrough.OpenPartialAnalysis();
		if (partial.Count > 0)
		{
			writer.Numbers(PartialKey, partial.Select(n => (long)n));
		}
		var open = playthrough.OpenAnalysis();
		if (open.Count == 0)
		{
			return;
		}
		writer.Begin(OpenKey);
		foreach ((int battle, Tally tally) in open)
		{
			writer.Begin(BattleKey);
			writer.Int("battle", battle);
			// Each side: unit-hours, brought, fired, landing, the three of the defence, shots, met, beyond, hits, expected.
			writer.Numbers("fire", tally.Sides.SelectMany(s => new[] { s.UnitHours, s.Brought, s.Fired, s.Landing, s.StandBrought,
				s.StandHad, s.StandLanding, s.Shots, s.Met, s.Beyond, s.Hits, s.Expected }));
			var factors = tally.Sides.SelectMany((s, i) => s.Factors.Select(pair => new[] { Whole(i + 1),
				Quote(CPlaythroughBattleAnalysis.KeyOf(pair.Key)), Whole(pair.Value.UnitHours), Whole(pair.Value.Figure),
				Whole(pair.Value.Attack), Whole(pair.Value.Defence) })).SelectMany(x => x).ToList();
			if (factors.Count > 0)
			{
				writer.Words("factors", factors);
			}
			if (tally.Tactics.Count > 0)
			{
				writer.Words("tactics", tally.Tactics.SelectMany(t => new[] { Whole(t.Side), Quote(t.Name), Whole(t.At), Whole(t.Round),
					t.First ? "1" : "0", t.Countered ? "1" : "0", Whole(t.Skill) }));
			}
			if (tally.Days.Count > 0)
			{
				writer.Numbers("days", tally.Days.SelectMany(d => new[] { (long)d.Side, d.At, d.Round, d.Front, d.Reserves, d.Strength,
					d.Organisation, d.Brigades }));
			}
			writer.End();
		}
		writer.End();
	}

	/// <summary>The tallies of a save's <see cref="OpenKey"/> block; an entry that does not read is reported and passed over.</summary>
	public static List<(int Battle, Tally Tally)> Read(ClausewitzNode node, CSaveReport report)
	{
		var read = new List<(int, Tally)>();
		foreach (ClausewitzNode entry in node.Children.Where(e => e.Key == BattleKey && e.IsBlock))
		{
			List<string> Words(string key) => entry.Children.FirstOrDefault(e => e.Key == key && e.IsBlock) is { } list
				? list.Children.Select(e => e.Value ?? "").ToList() : new List<string>();
			string battleWord = entry.Children.FirstOrDefault(e => e.Key == "battle" && !e.IsBlock)?.Value ?? "";
			List<long> fire = Numbers(Words("fire"));
			if (!int.TryParse(battleWord, NumberStyles.Integer, CultureInfo.InvariantCulture, out int battle) || fire.Count != 24)
			{
				report.Unread(CSavePlaythrough.Key, $"{OpenKey}, a battle");
				continue;
			}
			var tally = new Tally();
			for (int i = 0; i < 2; i++)
			{
				CPlaythroughBattleAnalysis.CSide s = tally.Sides[i];
				int at = i * 12;
				s.UnitHours = fire[at];
				s.Brought = fire[at + 1];
				s.Fired = fire[at + 2];
				s.Landing = fire[at + 3];
				s.StandBrought = fire[at + 4];
				s.StandHad = fire[at + 5];
				s.StandLanding = fire[at + 6];
				s.Shots = fire[at + 7];
				s.Met = fire[at + 8];
				s.Beyond = fire[at + 9];
				s.Hits = fire[at + 10];
				s.Expected = fire[at + 11];
			}
			List<string> f = Words("factors");
			for (int i = 0; i + 5 < f.Count; i += 6)
			{
				List<long> n = Numbers(new[] { f[i], f[i + 2], f[i + 3], f[i + 4], f[i + 5] });
				if (n.Count != 5 || n[0] is < 1 or > 2 || KindOf(f[i + 1]) is not { } kind)
				{
					report.Unread(CSavePlaythrough.Key, $"{OpenKey}, a factor");
					continue;
				}
				tally.Sides[n[0] - 1].Factors[kind] = new CPlaythroughBattleAnalysis.CFactor { UnitHours = n[1], Figure = n[2], Attack = n[3], Defence = n[4] };
			}
			List<string> t = Words("tactics");
			for (int i = 0; i + 6 < t.Count; i += 7)
			{
				List<long> n = Numbers(new[] { t[i], t[i + 2], t[i + 3], t[i + 4], t[i + 5], t[i + 6] });
				if (n.Count != 6)
				{
					report.Unread(CSavePlaythrough.Key, $"{OpenKey}, a tactic");
					continue;
				}
				tally.Tactics.Add(new CPlaythroughBattleAnalysis.CTactic((int)n[0], t[i + 1], n[1], (int)n[2], n[3] != 0, n[4] != 0, (int)n[5]));
			}
			List<long> d = Numbers(Words("days"));
			for (int i = 0; i + 7 < d.Count; i += 8)
			{
				tally.Days.Add(new CPlaythroughBattleAnalysis.CDay((int)d[i], d[i + 1], (int)d[i + 2], (int)d[i + 3], (int)d[i + 4], d[i + 5],
					d[i + 6], (int)d[i + 7]));
			}
			read.Add((battle, tally));
		}
		return read;
	}

	/// <summary>A thing multiplied in by the original's name, or by the engine's where it has none (<see cref="CPlaythroughBattleAnalysis.KeyOf"/>).</summary>
	private static ECombatModifier? KindOf(string key) =>
		CCombatModifierKeys.Find(key) ?? (Enum.TryParse(key, out ECombatModifier kind) ? kind : null);

	private static List<long> Numbers(IEnumerable<string> words)
	{
		var numbers = new List<long>();
		foreach (string word in words)
		{
			if (long.TryParse(word, NumberStyles.Integer, CultureInfo.InvariantCulture, out long number))
			{
				numbers.Add(number);
			}
		}
		return numbers;
	}

	private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

	private static string Whole(long value) => value.ToString(CultureInfo.InvariantCulture);
}
