using System;
using System.Globalization;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// What an enhanced game adds under the speed in the tooltip of a build queue's line: how its cost a day and its days
/// were come to, each kind of line by its own price (<c>docs/mechanics/productionscreen.md</c>, section 8). A new unit's
/// (<c>buildqueue.md</c>, section 2): for each brigade the type's own figures, each term the bracket adds or takes away,
/// what the bracket comes to, the build speed, the least the days may be and the reserves' share, and what the brigade
/// costs and takes; for a unit of several, what the unit costs and takes. A brigade's change of type
/// (<c>upgrades.md</c>, section 3): the new brigade's rows, the old type's at the same levels, and what is taken off for
/// the old. A building's (<c>buildinglines.md</c>, section 3): its own figures and the discount. A convoy's
/// (<c>convoylines.md</c>, section 2): the defines and the technology. Then the IC one comes to in all; and where the
/// line holds figures other than today's, what it holds. Every word is the localisation's, by keys of ours: a mod that
/// gives none sees the original's tooltip.
/// </summary>
public static class CProductionCostText
{
	/// <summary>The heading over the figures. The key whose being there turns the block on.</summary>
	public const string HeadKey = "OPENHOI_PRODUCTION_COST_HEAD";

	/// <summary>Over the column of IC a day.</summary>
	public const string IcKey = "OPENHOI_PRODUCTION_COST_IC";

	/// <summary>Over the column of days.</summary>
	public const string DaysKey = "OPENHOI_PRODUCTION_COST_DAYS";

	/// <summary>
	/// What the line starts from: a brigade type's own <c>build_cost_ic</c> and <c>build_time</c> at the levels it is built
	/// with, a building's <c>cost</c> and <c>time</c>, or a convoy's two defines.
	/// </summary>
	public const string BaseKey = "OPENHOI_PRODUCTION_COST_BASE";

	/// <summary><c>$LEVELS$</c>: the levels the brigade is built with, all its technologies together; a hundredth each.</summary>
	public const string LevelsKey = "OPENHOI_PRODUCTION_COST_LEVELS";

	/// <summary>What the country's technology does to the type's or the convoy's cost and time; shown where either is not nought.</summary>
	public const string TypeKey = "OPENHOI_PRODUCTION_COST_TYPE";

	/// <summary><c>$NAME$</c> and <c>$VALUE$</c>: the practical the type is measured against and the country's level of it.</summary>
	public const string PracticalKey = "OPENHOI_PRODUCTION_COST_PRACTICAL";

	/// <summary>The country's <c>industrial_efficiency</c>, its laws' and ministers'.</summary>
	public const string EfficiencyKey = "OPENHOI_PRODUCTION_COST_EFFICIENCY";

	/// <summary>What its technology adds to industrial efficiency, <c>ic_efficiency</c>.</summary>
	public const string EfficiencyTechKey = "OPENHOI_PRODUCTION_COST_EFFICIENCY_TECH";

	/// <summary>What is given back where the three before come to more than the most anything is made cheaper.</summary>
	public const string CapKey = "OPENHOI_PRODUCTION_COST_CAP";

	/// <summary>The country's <c>unit_recruitment_time</c>, its training law's: the days alone.</summary>
	public const string TrainingKey = "OPENHOI_PRODUCTION_COST_TRAINING";

	/// <summary>What the bracket comes to, as a multiplier.</summary>
	public const string SumKey = "OPENHOI_PRODUCTION_COST_SUM";

	/// <summary>The build speed modifier of the type's kind, which multiplies the days.</summary>
	public const string SpeedKey = "OPENHOI_PRODUCTION_COST_SPEED";

	/// <summary>The least a figure may come to, where that bites: a brigade's days' multiplier, a convoy's cost or time.</summary>
	public const string LeastKey = "OPENHOI_PRODUCTION_COST_LEAST";

	/// <summary>The share of a brigade the conscription law leaves a reserve, which multiplies the cost.</summary>
	public const string ReservesKey = "OPENHOI_PRODUCTION_COST_RESERVES";

	/// <summary>What the brigade, the building or the convoy costs a day and takes.</summary>
	public const string BrigadeKey = "OPENHOI_PRODUCTION_COST_BRIGADE";

	/// <summary>What a unit of several costs a day and takes.</summary>
	public const string UnitKey = "OPENHOI_PRODUCTION_COST_UNIT";

	/// <summary>Under a unit of several: how its figures come of its brigades'.</summary>
	public const string SeveralKey = "OPENHOI_PRODUCTION_COST_SEVERAL";

	/// <summary>
	/// <c>$COST$</c> and <c>$TIME$</c>: what a change of type takes off for the old brigade - the share of its IC, by the
	/// define and the strength the brigade had, and the share of its days.
	/// </summary>
	public const string CreditKey = "OPENHOI_PRODUCTION_COST_CREDIT";

	/// <summary>What a change of type costs a day and takes.</summary>
	public const string ChangeKey = "OPENHOI_PRODUCTION_COST_CHANGE";

	/// <summary><c>$IC$</c>: the IC one comes to over all its days.</summary>
	public const string TotalKey = "OPENHOI_PRODUCTION_COST_TOTAL";

	/// <summary><c>$IC$</c> and <c>$DAYS$</c>: what the line holds, where it was priced on figures that have changed since.</summary>
	public const string StaleKey = "OPENHOI_PRODUCTION_COST_STALE";

	/// <summary>The same for a convoy's line, which is priced once, when it is ordered.</summary>
	public const string OnceKey = "OPENHOI_PRODUCTION_COST_ONCE";

	/// <summary><c>$IC$</c> and <c>$DAYS$</c>: what a line costs and takes whose file fixed either (<c>buildqueue.md</c>, section 2.1).</summary>
	public const string FixedKey = "OPENHOI_PRODUCTION_COST_FIXED";

	/// <summary>
	/// The one line shown in the block's place while Alt is not held: that holding it shows how the line was priced. A
	/// localisation without it has the block shown whole, Alt or not.
	/// </summary>
	public const string HoldAltKey = "OPENHOI_PRODUCTION_COST_HOLD_ALT";

	private const string Y = "§Y";
	private const string W = "§W";
	private const long Scale = CFixedPoint.Scale;

	/// <summary>
	/// The block, a blank line first, or nothing: for a game that is not enhanced, a localisation without
	/// <see cref="HeadKey"/>, and a unit's line with no brigades. The figures are a table the tooltip box draws
	/// (<see cref="CTooltipTable"/>): a column of captions, then IC a day and days, each of figures.
	/// </summary>
	/// <param name="country">The country that prices the line: <see cref="CBuildQueue.For"/>.</param>
	/// <param name="detailed">
	/// Whether the working is asked for - Alt held. Where not, and the localisation has <see cref="HoldAltKey"/>, that line
	/// alone stands in the block's place: a unit of seven brigades has a table of some sixty rows.
	/// </param>
	public static string Block(Func<string, string> localise, CGameState state, CCountry country, CConstruction construction,
		bool detailed = true)
	{
		if (!state.Rules.Enhanced || localise(HeadKey) == HeadKey || (construction.IsUnit && construction.Brigades.Count == 0))
		{
			return "";
		}
		if (!detailed && localise(HoldAltKey) is var hold && hold != HoldAltKey)
		{
			return "\n\n" + hold;
		}
		var table = new CTable(localise);
		table.Table.Header("", W + localise(IcKey), W + localise(DaysKey));
		string note = "";
		(CFixedPoint cost, CFixedPoint duration) = construction switch
		{
			{ Building: { } building } => Building(table, country, building),
			{ IsConvoy: true } => Convoy(table, state, country, construction.IsEscorts),
			_ when construction.Brigades[0].Upgrade is { } upgrade => Upgrade(table, country, construction, upgrade),
			_ => Unit(table, country, construction, out note),
		};

		if (construction.FixedCost is not null || construction.FixedDuration is not null)
		{
			// Its file fixed what it costs or how long it takes, so what the country's prices come to is not what it is
			// built at: said in one line under the table, and the total is the fixed one's.
			cost = construction.FixedCost ?? cost;
			duration = construction.FixedDuration ?? duration;
			if (localise(FixedKey) is var fixedText && fixedText != FixedKey)
			{
				string said = CTextTemplate.Fill(fixedText, ("IC", Ic(cost.Raw)), ("DAYS", Days(duration.Raw)));
				note = note.Length == 0 ? said : note + "\n" + said;
			}
		}

		var text = new StringBuilder("\n\n");
		text.Append(localise(HeadKey)).Append('\n').Append(table.Table.Encode());
		if (note.Length != 0)
		{
			text.Append('\n').Append(note);
		}
		text.Append('\n').Append(CTextTemplate.Fill(localise(TotalKey), ("IC", Ic(cost.Raw * duration.Raw / Scale))));
		if (cost != construction.Cost || duration != construction.Duration)
		{
			text.Append('\n').Append(CTextTemplate.Fill(localise(construction.IsConvoy ? OnceKey : StaleKey),
				("IC", Ic(construction.Cost.Raw)), ("DAYS", Days(construction.Duration.Raw))));
		}
		return text.ToString();
	}

	/// <summary>A new unit's line: each brigade's rows - under its type's name where there are several - and the unit's.</summary>
	private static (CFixedPoint, CFixedPoint) Unit(CTable table, CCountry country, CConstruction construction, out string note)
	{
		bool several = construction.Brigades.Count > 1;
		foreach (CBrigadeOrder order in construction.Brigades)
		{
			CSubUnit subUnit = CBuildQueue.AsBuilt(order, construction.IsReserve, out long levels);
			Brigade(several ? table.Under(subUnit.Type.Key) : table, country, subUnit, levels);
		}
		(CFixedPoint cost, CFixedPoint duration) = CBuildQueue.PriceUnit(country, construction);
		note = "";
		if (several)
		{
			table.Total(table.Localise(UnitKey), Ic(cost.Raw), Days(duration.Raw));
			note = table.Localise(SeveralKey);
		}
		return (cost, duration);
	}

	/// <summary>
	/// A brigade's change of type: the new brigade's rows and the old type's, plain and at the new brigade's levels, each
	/// under its name; what is taken off for the old - its IC a day by the cost define and the strength the brigade had, its
	/// days by the time define; and what the change costs and takes, nought where it comes to less than a thousandth.
	/// </summary>
	private static (CFixedPoint, CFixedPoint) Upgrade(CTable table, CCountry country, CConstruction construction,
		CBrigadeUpgradeOrder upgrade)
	{
		CSubUnit built = CBuildQueue.AsBuilt(construction.Brigades[0], construction.IsReserve, out long levels);
		CSubUnit old = CBuildQueue.AsBuilt(new CBrigadeOrder(upgrade.From), construction.IsReserve, out long _);
		Brigade(table.Under(built.Type.Key), country, built, levels);
		Brigade(table.Under(old.Type.Key), country, old, levels);

		long share = upgrade.CostFactor.Raw * upgrade.Strength / Scale;
		long credit = share * CBuildCosts.BuildCost(country, old, levels) / Scale;
		long days = CBuildCosts.BuildTime(country, old, levels) * Scale * upgrade.TimeFactor.Raw / Scale;
		table.Row(CTextTemplate.Fill(table.Localise(CreditKey), ("COST", Percent(share)), ("TIME", Percent(upgrade.TimeFactor.Raw))),
			W + "-" + CNumberText.Trimmed(new CFixedPoint(credit)), W + "-" + CNumberText.Trimmed(new CFixedPoint(days)));
		(CFixedPoint cost, CFixedPoint duration, CFixedPoint _) = CBuildQueue.PriceUpgradeOf(country, construction, upgrade);
		table.Total(table.Localise(ChangeKey), Ic(cost.Raw), Days(duration.Raw));
		return (cost, duration);
	}

	/// <summary>A building's line: its own cost and time, the discount in its category, and what they come to.</summary>
	private static (CFixedPoint, CFixedPoint) Building(CTable table, CCountry country, CBuilding building)
	{
		table.Row(table.Localise(BaseKey), W + CNumberText.Trimmed(building.Cost), W + CNumberText.Trimmed(building.Time));
		long discount = Discount(table, country, building.OnCompletion);
		table.Row(table.Localise(SumKey), Times(Scale - discount), Times(Scale - discount));
		(CFixedPoint cost, CFixedPoint duration) = CBuildingLines.PriceOf(country, building);
		table.Total(table.Localise(BrigadeKey), Ic(cost.Raw), Days(duration.Raw));
		return (cost, duration);
	}

	/// <summary>
	/// A convoy's line: the two defines of transports or escorts, the country's technology's share more or less of each
	/// where it has any, the least either may be where that bites, and what they come to, the days cut to whole ones.
	/// </summary>
	private static (CFixedPoint, CFixedPoint) Convoy(CTable table, CGameState state, CCountry country, bool escorts)
	{
		CFixedPoint baseCost = state.Defines[CConvoyLines.Section, escorts ? CConvoyLines.EscortCostDefine : CConvoyLines.ConvoyCostDefine];
		CFixedPoint baseTime = state.Defines[CConvoyLines.Section, escorts ? CConvoyLines.EscortTimeDefine : CConvoyLines.ConvoyTimeDefine];
		long costTerm = country.Technology[escorts ? CConvoyLines.EscortCostEffect : CConvoyLines.ConvoyCostEffect].Raw;
		long timeTerm = country.Technology[escorts ? CConvoyLines.EscortTimeEffect : CConvoyLines.ConvoyTimeEffect].Raw;
		table.Row(table.Localise(BaseKey), W + CNumberText.Trimmed(baseCost), W + CNumberText.Trimmed(baseTime));
		if (costTerm != 0 || timeTerm != 0)
		{
			table.Row(table.Localise(TypeKey), Signed(costTerm), Signed(timeTerm));
			table.Row(table.Localise(SumKey), Times(Scale + costTerm), Times(Scale + timeTerm));
		}
		CFixedPoint cost = CConvoyLines.Cost(state, country, escorts);
		CFixedPoint time = CConvoyLines.Time(state, country, escorts);
		bool leastCost = baseCost.Raw * (Scale + costTerm) / Scale < cost.Raw;
		bool leastTime = baseTime.Raw * (Scale + timeTerm) / Scale < time.Raw;
		if (leastCost || leastTime)
		{
			table.Row(table.Localise(LeastKey), leastCost ? W + CNumberText.Trimmed(cost) : "",
				leastTime ? W + CNumberText.Trimmed(time) : "");
		}
		var duration = new CFixedPoint(time.Raw / Scale * Scale);
		table.Total(table.Localise(BrigadeKey), Ic(cost.Raw), Days(duration.Raw));
		return (cost, duration);
	}

	/// <summary>
	/// One brigade's rows, as <see cref="CBuildCosts.BuildCost"/> and <see cref="CBuildCosts.BuildTime"/> work it: the
	/// type's own figures; the terms of the bracket - its levels, its type's technology, the discount, and for the days the
	/// training law; what the bracket comes to; the build speed and the least the days' multiplier may be; the reserves'
	/// share; and what the two functions give. A term that is nought is left out, but for the practical.
	/// </summary>
	private static void Brigade(CTable table, CCountry country, CSubUnit subUnit, long levels)
	{
		CSubUnitType type = subUnit.Type;
		table.Row(table.Localise(BaseKey), W + CNumberText.Trimmed(subUnit.Stats[CSubUnitStats.BuildCostIc]),
			W + CNumberText.Trimmed(subUnit.Stats[CSubUnitStats.BuildTime]));
		long levelTerm = levels * CBuildCosts.PerLevel;
		if (levelTerm != 0)
		{
			table.Row(CTextTemplate.Fill(table.Localise(LevelsKey), ("LEVELS", levels.ToString(CultureInfo.InvariantCulture))),
				Signed(levelTerm), Signed(levelTerm));
		}
		long typeCost = CBuildCosts.TypeTerm(country, type, term => term.Cost);
		long typeTime = CBuildCosts.TypeTerm(country, type, term => term.Time);
		if (typeCost != 0 || typeTime != 0)
		{
			table.Row(table.Localise(TypeKey), Signed(typeCost), Signed(typeTime));
		}
		long discount = Discount(table, country, type.OnCompletion);
		long training = country.Modifier[CBuildCosts.RecruitmentTime].Raw;
		if (training != 0)
		{
			table.Row(table.Localise(TrainingKey), "", Signed(training));
		}

		long costFactor = Scale + typeCost + levelTerm - discount;
		long timeFactor = Scale + typeTime + levelTerm + training - discount;
		table.Row(table.Localise(SumKey), Times(costFactor), Times(timeFactor));
		long speed = country.Modifier[CBuildCosts.SpeedModifier(type)].Raw;
		if (speed != 0)
		{
			table.Row(table.Localise(SpeedKey), "", Times(Scale + speed));
		}
		if ((Scale + speed) * timeFactor / Scale < CBuildCosts.LeastTime)
		{
			table.Row(table.Localise(LeastKey), "", Times(CBuildCosts.LeastTime));
		}
		if (subUnit.IsReserve)
		{
			table.Row(table.Localise(ReservesKey), Times(Scale + country.Modifier[CUnits.ReservesPenaltySize].Raw), "");
		}
		table.Total(table.Localise(BrigadeKey), Ic(CBuildCosts.BuildCost(country, subUnit, levels)),
			Days(CBuildCosts.BuildTime(country, subUnit, levels) * Scale));
	}

	/// <summary>
	/// The discount's rows, each as what it does to the bracket: the practical's part with the country's level of it, for a
	/// category that names one; industrial efficiency and its technology where not nought; and what the most discount
	/// gives back where the three come to more. Answers the discount, <see cref="CBuildCosts.CategoryDiscount"/>.
	/// </summary>
	private static long Discount(CTable table, CCountry country, string category)
	{
		long practical = CBuildCosts.PracticalDiscount(country, category);
		if (category.Length != 0)
		{
			table.Row(CTextTemplate.Fill(table.Localise(PracticalKey), ("NAME", table.Localise(category)),
				("VALUE", CNumberText.Format(country.Ability(category), 2))), Signed(-practical), Signed(-practical));
		}
		long efficiency = country.Modifier[CBuildCosts.IndustrialEfficiency].Raw;
		if (efficiency != 0)
		{
			table.Row(table.Localise(EfficiencyKey), Signed(-efficiency), Signed(-efficiency));
		}
		long efficiencyTech = country.Technology[CBuildCosts.TechnologyEfficiency].Raw;
		if (efficiencyTech != 0)
		{
			table.Row(table.Localise(EfficiencyTechKey), Signed(-efficiencyTech), Signed(-efficiencyTech));
		}
		long discount = CBuildCosts.CategoryDiscount(country, category);
		long given = practical + efficiency + efficiencyTech - discount;
		if (given != 0)
		{
			table.Row(table.Localise(CapKey), Signed(given), Signed(given));
		}
		return discount;
	}

	private static string Signed(long thousandths) => W + CDesignerLines.SignedPercent(thousandths);

	private static string Times(long thousandths) => W + "x" + CNumberText.Trimmed(new CFixedPoint(thousandths));

	private static string Percent(long thousandths) => CNumberText.Trimmed(new CFixedPoint(thousandths * 100)) + "%";

	private static string Ic(long thousandths) => Y + CNumberText.Trimmed(new CFixedPoint(thousandths)) + W;

	/// <summary>Days as a line holds them: whole for most, with thousandths for a change of type, whose old days are a share.</summary>
	private static string Days(long thousandths) => Y + CNumberText.Trimmed(new CFixedPoint(thousandths)) + W;

	/// <summary>
	/// The table being made, and the step a row's caption is set in: none, or one under a brigade's name. A row's captions
	/// stand left and its two figures right.
	/// </summary>
	private sealed class CTable
	{
		private readonly int _level;

		public CTable(Func<string, string> localise)
			: this(localise, new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right, ETooltipTableAlign.Right), 0)
		{
		}

		private CTable(Func<string, string> localise, CTooltipTable table, int level)
		{
			Localise = localise;
			Table = table;
			_level = level;
		}

		public Func<string, string> Localise { get; }

		public CTooltipTable Table { get; }

		/// <summary>A term or a step of the working.</summary>
		public void Row(string caption, string ic, string days) => Table.Row(_level, W + caption, ic, days);

		/// <summary>What the rows above come to: a brigade's, a unit's, a building's, a convoy's or a change's.</summary>
		public void Total(string caption, string ic, string days) =>
			Table.Add(ETooltipTableRow.Total, _level, new[] { W + caption, ic, days });

		/// <summary>A row of a type's name, and the same table with the rows that follow set a step in under it.</summary>
		public CTable Under(string typeKey)
		{
			Table.Group(W + Localise(typeKey));
			return new CTable(Localise, Table, 1);
		}
	}
}
