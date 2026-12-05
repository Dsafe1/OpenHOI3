using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Units;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// A land battle's victory graded as an encyclopedia's result line grades it - "Decisive German victory" - each grade by
/// a rule on the record's exact figures, printed under the battle's statistics (<c>docs/mechanics/wiki.md</c>, section
/// 4, *The record book*). The first that holds, of:
/// <list type="bullet">
/// <item>Pyrrhic: the victors lost more men than the vanquished.</item>
/// <item>Decisive: the vanquished lost three times the victors' men or more, more than none, and won no engagement.</item>
/// <item>Close: the vanquished lost some men, and no more than a tenth more than the victors.</item>
/// </list>
/// None of them, and the victory is ungraded. Only on land, where losses are men in hundreds; a battle at sea counts a
/// few ships and one in the air strength, too coarse to grade.
/// </summary>
public static class CWikiBattleGrade
{
	/// <summary>Each camp's men lost in a battle, as its page counts them - a row at a time, its army's units alone - and the engagements each won.</summary>
	public static (long Men1, long Men2, int Won1, int Won2) Figures(CWikiRecord r, int battle)
	{
		CPlaythroughTable units = r.T("battle_unit");
		long men1 = 0, men2 = 0;
		int won1 = 0, won2 = 0;
		void Add(int engagement, int side, int unit, long lost)
		{
			if (r.UnitKind(unit) is EUnitKind.Air or EUnitKind.Navy)
			{
				return;
			}
			if (r.Camp(engagement, side) == 1)
			{
				men1 += CWikiRecord.Men(lost);
			}
			else
			{
				men2 += CWikiRecord.Men(lost);
			}
		}
		foreach (int engagement in r.EngagementsOf(battle))
		{
			foreach (int row in units.Where(CWikiRecord.C(units, "battle"), engagement))
			{
				Add(engagement, units[row, CWikiRecord.C(units, "side")], units[row, CWikiRecord.C(units, "unit")], units[row, CWikiRecord.C(units, "strength_lost")]);
			}
			foreach ((int unit, string _, int side, long lost) in r.OpenLosses(engagement))
			{
				Add(engagement, side, unit, lost);
			}
			var e = r.Eng(engagement);
			if (e.Winner != 0)
			{
				if (r.Camp(engagement, e.Winner) == 1)
				{
					won1++;
				}
				else
				{
					won2++;
				}
			}
		}
		return (men1, men2, won1, won2);
	}

	/// <summary>A battle's grade: none for one not on land, not over, or with no victor.</summary>
	public static EWikiGrade Of(CWikiRecord r, int battle)
	{
		int victor = r.Victor(battle);
		if (victor == 0 || !r.BattleOver(battle) || r.Eng(battle).Kind != ECombatKind.Land)
		{
			return EWikiGrade.None;
		}
		(long men1, long men2, int won1, int won2) = Figures(r, battle);
		(long w, long l, int lostWon) = victor == 1 ? (men1, men2, won2) : (men2, men1, won1);
		if (w > l)
		{
			return EWikiGrade.Pyrrhic;
		}
		if (l > 0 && l >= 3 * w && lostWon == 0)
		{
			return EWikiGrade.Decisive;
		}
		// A battle in which the vanquished lost nobody is no close one: neither side's losses say how close it was.
		if (l > 0 && 10 * l <= 11 * w)
		{
			return EWikiGrade.Close;
		}
		return EWikiGrade.None;
	}

	/// <summary>The result line of a battle won: "Decisive German victory", or "German victory" ungraded.</summary>
	public static string Result(CWikiRecord r, int battle, string adjective)
	{
		CWikiWords w = r.Words;
		return Of(r, battle) switch
		{
			EWikiGrade.Pyrrhic => w.Text("WIKI_VICTORY_PYRRHIC", "Pyrrhic $ADJ$ victory", ("ADJ", adjective)),
			EWikiGrade.Decisive => w.Text("WIKI_VICTORY_DECISIVE", "Decisive $ADJ$ victory", ("ADJ", adjective)),
			EWikiGrade.Close => w.Text("WIKI_VICTORY_CLOSE", "Close $ADJ$ victory", ("ADJ", adjective)),
			_ => w.Text("WIKI_VICTORY", "$ADJ$ victory", ("ADJ", adjective)),
		};
	}

	/// <summary>
	/// The same within a sentence, after its article: "decisive German victory", "Pyrrhic German victory", "German
	/// victory" - what a lead, the main page, a paper and a namesake's line say a battle ended in, the grade the infobox
	/// gives.
	/// </summary>
	public static string Phrase(CWikiRecord r, int battle, string adjective)
	{
		CWikiWords w = r.Words;
		return Of(r, battle) switch
		{
			EWikiGrade.Pyrrhic => w.Text("WIKI_VICTORY_PYRRHIC_MID", "Pyrrhic $ADJ$ victory", ("ADJ", adjective)),
			EWikiGrade.Decisive => w.Text("WIKI_VICTORY_DECISIVE_MID", "decisive $ADJ$ victory", ("ADJ", adjective)),
			EWikiGrade.Close => w.Text("WIKI_VICTORY_CLOSE_MID", "close $ADJ$ victory", ("ADJ", adjective)),
			_ => w.Text("WIKI_VICTORY_MID", "$ADJ$ victory", ("ADJ", adjective)),
		};
	}

	/// <summary>
	/// The statistics' "Result": the grade and the figures it was read from, a sentence, and the rules behind a "[?]" - on a land
	/// battle with a victor, over. <paramref name="a"/> and <paramref name="f"/> are the camps' adjectives.
	/// </summary>
	public static void Add(CWikiRecord r, CWikiPage page, int battle, string a, string f)
	{
		int victor = r.Victor(battle);
		if (victor == 0 || !r.BattleOver(battle) || r.Eng(battle).Kind != ECombatKind.Land)
		{
			return;
		}
		CWikiWords w = r.Words;
		(long men1, long men2, int won1, int won2) = Figures(r, battle);
		(string winner, string loser) = victor == 1 ? (a, f) : (f, a);
		(long wMen, long lMen, int wWon, int lWon) = victor == 1 ? (men1, men2, won1, won2) : (men2, men1, won2, won1);
		EWikiGrade grade = Of(r, battle);
		string figures = w.Text("WIKI_GRADE_FIGURES", "The $W$ side lost $WM$ and the $L$ side $LM$; the $W$ side won $WE$ of the engagements decided and the $L$ side $LE$.",
			("W", winner), ("L", loser), ("WM", w.Counted(wMen, "WIKI_N_MEN", "man", "men")), ("LM", w.Counted(lMen, "WIKI_N_MEN", "man", "men")),
			("WE", w.CountNone(wWon)), ("LE", w.CountNone(lWon)));
		string says = grade switch
		{
			EWikiGrade.Pyrrhic => w.Text("WIKI_GRADE_PYRRHIC", "The victory is graded Pyrrhic: the victors lost more men than the vanquished."),
			EWikiGrade.Decisive => w.Text("WIKI_GRADE_DECISIVE", "The victory is graded decisive: the vanquished lost three times as many men or more, and won no engagement."),
			EWikiGrade.Close => w.Text("WIKI_GRADE_CLOSE", "The victory is graded close: the vanquished lost some men, and no more than a tenth more than the victors."),
			_ => w.Text("WIKI_GRADE_NONE", "The victory is not graded: it meets none of the rules for a grade."),
		};
		var section = new CWikiSection(w.Text("WIKI_STAT_RESULT", "Result"));
		section.Text(Plain(figures + " " + says));
		section.Explain(w.Text("WIKI_NOTE_GRADE",
			"A land battle's victory is graded by the first rule that holds: Pyrrhic, where the victors lost more men than the vanquished; decisive, where the vanquished lost three times the victors' men or more and won no engagement; close, where the vanquished lost some men, and no more than a tenth more than the victors. Men are its army's units', a point of a brigade's strength a hundred men."));
		page.Statistics.Add(section);
	}
}
