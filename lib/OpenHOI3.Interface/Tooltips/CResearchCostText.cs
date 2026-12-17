using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// What an enhanced game adds to the tooltip of a line of the research queue: how the level's cost and the days it has
/// left were come to (<c>docs/mechanics/technologyscreen.md</c>, section 9), worked as <c>research.md</c>, sections 2 and
/// 3, have it. The level's cost in leadership-days - its difficulty's, each category's share of the bonus with the
/// country's level in it, nuclear research, the most the bonus may come to - and then the days: the research efficiency,
/// the penalty for a level researched ahead of its year, the leadership the queue gives the project a day and what is
/// left of the level. The cost and the days are <see cref="CResearch.Cost"/>'s and <see cref="CResearch.DaysToFinish"/>'s,
/// the queue's own date's, so the two cannot part. Every word is the localisation's, by keys of ours: a mod that gives
/// none sees the original's tooltip.
/// </summary>
public static class CResearchCostText
{
	/// <summary>The heading over the figures. The key whose being there turns the block on.</summary>
	public const string HeadKey = "OPENHOI_RESEARCH_COST_HEAD";

	/// <summary><c>$DIFFICULTY$</c>: what a level of that difficulty costs before any bonus.</summary>
	public const string BaseKey = "OPENHOI_RESEARCH_COST_BASE";

	/// <summary>
	/// <c>$NAME$</c>, <c>$VALUE$</c> and <c>$WEIGHT$</c>: a theory or practical the technology names in
	/// <c>research_bonus_from</c>, the country's level in it and the share it is weighed at.
	/// </summary>
	public const string AbilityKey = "OPENHOI_RESEARCH_COST_ABILITY";

	/// <summary>The country's <c>nuke_research</c>, for a technology marked <c>is_nuclear</c>.</summary>
	public const string NuclearKey = "OPENHOI_RESEARCH_COST_NUCLEAR";

	/// <summary>What is given back where the bonus comes to more than the most it may.</summary>
	public const string CapKey = "OPENHOI_RESEARCH_COST_CAP";

	/// <summary>What the bonus comes to, as a multiplier.</summary>
	public const string SumKey = "OPENHOI_RESEARCH_COST_SUM";

	/// <summary>What a level costs, in leadership-days.</summary>
	public const string CostKey = "OPENHOI_RESEARCH_COST_COST";

	/// <summary>The country's research efficiency, which divides the days.</summary>
	public const string EfficiencyKey = "OPENHOI_RESEARCH_COST_EFFICIENCY";

	/// <summary>The least research efficiency may be, where that bites.</summary>
	public const string LeastKey = "OPENHOI_RESEARCH_COST_LEAST";

	/// <summary><c>$YEARS$</c> and <c>$YEAR$</c>: how many years before the year it is due the level is researched.</summary>
	public const string EarlyKey = "OPENHOI_RESEARCH_COST_EARLY";

	/// <summary>The leadership the queue gives the project a day, which divides the days.</summary>
	public const string LeadershipKey = "OPENHOI_RESEARCH_COST_LEADERSHIP";

	/// <summary><c>$PERCENT$</c>: what is left of the level, where some of it is done.</summary>
	public const string LeftKey = "OPENHOI_RESEARCH_COST_LEFT";

	/// <summary>The days the level has left: the queue's own.</summary>
	public const string DaysKey = "OPENHOI_RESEARCH_COST_DAYS";

	/// <summary>Under a level researched early: the penalty falls each new year, so the days will come to fewer.</summary>
	public const string NewYearKey = "OPENHOI_RESEARCH_COST_NEWYEAR";

	private const string Y = "§Y";
	private const string W = "§W";
	private const long Scale = CFixedPoint.Scale;

	/// <summary>
	/// The block, a blank line first, or nothing: for a game that is not enhanced and a localisation without
	/// <see cref="HeadKey"/>. The figures are a table the tooltip box draws (<see cref="CTooltipTable"/>): a column of
	/// captions and one of figures.
	/// </summary>
	/// <param name="leadership">What the queue gives the project of a day's research leadership: <see cref="CResearch.ShareOut"/>.</param>
	public static string Block(Func<string, string> localise, CGameState state, CCountry country, CTechnology technology,
		CFixedPoint leadership)
	{
		if (!state.Rules.Enhanced || localise(HeadKey) == HeadKey)
		{
			return "";
		}
		var table = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right);
		Cost(table, localise, country, technology);
		bool early = Days(table, localise, state, country, technology, leadership);

		var text = new StringBuilder("\n\n");
		text.Append(localise(HeadKey)).Append('\n').Append(table.Encode());
		if (early)
		{
			text.Append('\n').Append(localise(NewYearKey));
		}
		return text.ToString();
	}

	/// <summary>
	/// The cost's rows, as <see cref="CResearch.Cost"/> works it: its difficulty's, each category's share of the bonus,
	/// nuclear research, what the most bonus gives back, what the bonus comes to, and the cost.
	/// </summary>
	private static void Cost(CTooltipTable table, Func<string, string> localise, CCountry country, CTechnology technology)
	{
		table.Row(W + CTextTemplate.Fill(localise(BaseKey), ("DIFFICULTY", technology.Difficulty.ToString(CultureInfo.InvariantCulture))),
			W + CNumberText.Trimmed(CResearch.PlainCost(technology)));

		long bonus = 0;
		foreach ((string category, CFixedPoint weight) in technology.ResearchBonusFrom)
		{
			long term = CResearch.AbilityTerm(country.Ability(category)) * weight.Raw / Scale;
			bonus += term;
			table.Row(W + CTextTemplate.Fill(localise(AbilityKey), ("NAME", localise(category)),
				("VALUE", CNumberText.Format(country.Ability(category), 2)), ("WEIGHT", Percent(weight.Raw))), Signed(-term));
		}
		if (technology.IsNuclear)
		{
			long nuclear = country.Modifier[CResearch.NuclearResearch].Raw;
			bonus += nuclear;
			table.Row(W + localise(NuclearKey), Signed(-nuclear));
		}
		if (bonus > CResearch.MostBonus)
		{
			table.Row(W + localise(CapKey), Signed(bonus - CResearch.MostBonus));
			bonus = CResearch.MostBonus;
		}
		if (technology.ResearchBonusFrom.Count != 0 || technology.IsNuclear)
		{
			table.Row(W + localise(SumKey), Times(Scale - bonus));
		}
		table.Total(W + localise(CostKey), Y + CNumberText.Trimmed(CResearch.Cost(country, technology)) + W);
	}

	/// <summary>
	/// The days' rows, as <see cref="CResearch.Gain"/> and <see cref="CResearch.DaysToFinish"/> work them: the research
	/// efficiency and the least it may be, the penalty for a level researched early, the leadership a day, what is left of
	/// the level, and the days. Answers whether the level is researched early.
	/// </summary>
	private static bool Days(CTooltipTable table, Func<string, string> localise, CGameState state, CCountry country,
		CTechnology technology, CFixedPoint leadership)
	{
		long sum = Scale + country.Modifier[CResearch.Efficiency].Raw + country.Technology[CResearch.Efficiency].Raw;
		table.Row(W + localise(EfficiencyKey), Over(sum));
		if (sum < CResearch.LeastEfficiency)
		{
			table.Row(W + localise(LeastKey), Over(CResearch.ResearchEfficiency(country)));
		}

		int level = country.TechnologyLevels.GetValueOrDefault(technology.Name) + 1;
		int due = CResearch.DueYear(technology, level);
		int years = due - state.Date.Year;
		if (years > 0)
		{
			table.Row(W + CTextTemplate.Fill(localise(EarlyKey), ("YEARS", years.ToString(CultureInfo.InvariantCulture)),
				("YEAR", due.ToString(CultureInfo.InvariantCulture))),
				Times(CResearch.YearPenalty(state, technology, level, state.Date.Year)));
		}

		table.Row(W + localise(LeadershipKey), Over(leadership.Raw));
		CFixed15 done = country.ResearchProgress.GetValueOrDefault(technology.Name);
		if (done > CFixed15.Zero)
		{
			long left = (CFixed15.One - done).ToThousandths().Raw;
			table.Row(W + CTextTemplate.Fill(localise(LeftKey), ("PERCENT", Percent(left))), Times(left));
		}

		int days = CResearch.DaysToFinish(state, country, technology, leadership);
		table.Total(W + localise(DaysKey),
			Y + (days < 0 ? "?" : days.ToString(CultureInfo.InvariantCulture)) + W);
		return years > 0;
	}

	private static string Signed(long thousandths) => W + CDesignerLines.SignedPercent(thousandths);

	private static string Times(long thousandths) => W + "x" + CNumberText.Trimmed(new CFixedPoint(thousandths));

	private static string Over(long thousandths) => W + "/" + CNumberText.Trimmed(new CFixedPoint(thousandths));

	private static string Percent(long thousandths) => CNumberText.Trimmed(new CFixedPoint(thousandths * 100)) + "%";
}
