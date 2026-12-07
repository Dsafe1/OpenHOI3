using System;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;

/// <summary>
/// <c>wiki ... grades</c>: the land victories' grades (<c>docs/mechanics/wiki.md</c>, section 4, <i>A battle's grade</i>) -
/// how many battles over on land with a victor have each grade, then the Pyrrhic ones, at most 30; with <c>all</c>, every
/// such battle. A line is its number, grade, title, the victors' and the vanquished's men lost, the engagements each won,
/// and the most men the victors had as their infobox gives it ("?" where the record cannot say).
/// </summary>
internal static class CWikiGradesCheck
{
	public static void Run(CGameState state, CWikiWords words, CMap map, bool all)
	{
		var r = new CWikiRecord(state, words) { Map = map };
		var graded = r.AllBattles().OrderBy(b => b)
			.Where(b => r.Victor(b) != 0 && r.BattleOver(b) && r.Eng(b).Kind == ECombatKind.Land)
			.Select(b => (Battle: b, Grade: CWikiBattleGrade.Of(r, b))).ToList();
		Console.WriteLine($"==== {graded.Count} land victories graded");
		foreach (var g in graded.GroupBy(x => x.Grade).OrderBy(g => g.Key))
		{
			Console.WriteLine($"  {g.Key,-9} {g.Count(),7}");
		}
		string Line((int Battle, EWikiGrade Grade) x)
		{
			int victor = r.Victor(x.Battle);
			(long men1, long men2, int won1, int won2) = CWikiBattleGrade.Figures(r, x.Battle);
			(long w, long l, int wWon, int lWon) = victor == 1 ? (men1, men2, won1, won2) : (men2, men1, won2, won1);
			long? most = CWikiBattleGrade.MostMen(r, x.Battle, victor);
			return $"{x.Battle}\t{x.Grade}\t{CWindows1252.ToDisplay(r.BattleName(x.Battle))}\tlost {w} to {l}\twon {wWon} to {lWon}\tmost {(most is long m ? m.ToString() : "?")}";
		}
		Console.WriteLine("== Pyrrhic: number | grade | title | men lost, victors to vanquished | engagements won | the victors' most");
		foreach (var x in graded.Where(x => x.Grade == EWikiGrade.Pyrrhic).Take(30))
		{
			Console.WriteLine(Line(x));
		}
		if (!all)
		{
			return;
		}
		Console.WriteLine("== every land victory");
		foreach (var x in graded)
		{
			Console.WriteLine(Line(x));
		}
	}
}
