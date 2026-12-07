using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;

/// <summary>
/// <c>wiki ... titles</c>: the battles' titles (<c>docs/mechanics/wiki.md</c>, section 2, <i>Its name</i>) - the time a
/// record read afresh takes to work its battles out, titles and all, three times; how many battles of each kind have each
/// form; how many are numbered, and how many of those the tenth or later; then, with <c>all</c>, every battle - its number,
/// form, title, and the titles it had before.
/// </summary>
internal static class CWikiTitlesCheck
{
	public static void Run(CGameState state, CWikiWords words, CMap map, bool all)
	{
		CWikiRecord r = null!;
		for (int round = 0; round < 3; round++)
		{
			r = new CWikiRecord(state, words) { Map = map };
			var clock = Stopwatch.StartNew();
			int count = r.AllBattles().Count();
			Console.WriteLine($"==== {count} battles worked out, titles and all, in {clock.ElapsedMilliseconds} ms (round {round + 1})");
		}
		var battles = r.AllBattles().OrderBy(b => b).ToList();
		Console.WriteLine("== forms by kind");
		foreach (var g in battles.GroupBy(b => (r.Eng(b).Kind, r.BattleForm(b))).OrderBy(g => g.Key.Kind).ThenBy(g => g.Key.Item2))
		{
			Console.WriteLine($"  {g.Key.Kind,-14} {g.Key.Item2,-11} {g.Count(),7}");
		}
		var numbers = battles.Select(b => r.Numbered(b).Number).ToList();
		Console.WriteLine($"== numbered {numbers.Count(n => n > 0)}; the tenth or later {numbers.Count(n => n >= 10)}; the highest {numbers.DefaultIfEmpty().Max()}"
			+ $"; with a year or date {battles.Count(b => r.BattleBareName(b) != r.Numbered(b).Plain)}; with a former name {battles.Count(b => r.BattleFormerNames(b).Count > 0)}");
		foreach (int b in battles.Where(b => r.Numbered(b).Number >= 10).Take(20))
		{
			Console.WriteLine($"  {b,7}  {CWindows1252.ToDisplay(r.BattleName(b))}");
		}
		if (!all)
		{
			return;
		}
		Console.WriteLine("== every battle: number | form | title | former names");
		foreach (int b in battles)
		{
			Console.WriteLine($"{b}\t{r.BattleForm(b)}\t{CWindows1252.ToDisplay(r.BattleName(b))}\t{CWindows1252.ToDisplay(string.Join(" | ", r.BattleFormerNames(b)))}");
		}
	}
}
