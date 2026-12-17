using System;
using System.Globalization;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips.Tables;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// What an enhanced game adds to the tooltip of the consumer goods slider: how its need was come to and what the slider's
/// setting does to dissent (<c>docs/mechanics/sliders.md</c>, section 6), worked as <c>production.md</c>, section 3, has
/// it. The demand - the country's war or peace figure, at peace the standing army's term, the least and the most it may
/// be - and the dissent modifier, each as a share of IC and in IC; the need, the slider's own; the setting; and a day's
/// change in dissent. The need and the change are <see cref="CProduction.Needed"/>'s and
/// <see cref="CProduction.DissentChange(CGameState, CCountry, CFixed15)"/>'s, the slider's and the top bar's, so the
/// table cannot part from them. Every word is the localisation's, by keys of ours: a mod that gives none sees the
/// original's tooltip.
/// </summary>
public static class CConsumerGoodsCostText
{
	/// <summary>The heading over the figures. The key whose being there turns the block on.</summary>
	public const string HeadKey = "OPENHOI_GOODS_COST_HEAD";

	/// <summary>Over the column of shares of IC.</summary>
	public const string ShareKey = "OPENHOI_GOODS_COST_SHARE";

	/// <summary>Over the column of IC.</summary>
	public const string IcKey = "OPENHOI_GOODS_COST_IC";

	/// <summary>The country's <c>peace_consumer_goods_demand</c>: its base value's and its laws' and ministers'.</summary>
	public const string PeaceKey = "OPENHOI_GOODS_COST_PEACE";

	/// <summary>The country's <c>war_consumer_goods_demand</c>, which takes the place of the peace figure at war.</summary>
	public const string WarKey = "OPENHOI_GOODS_COST_WAR";

	/// <summary>
	/// <c>$BRIGADES$</c>, <c>$IC$</c> and <c>$NEUTRALITY$</c>: the standing army's term at peace, from the land brigades in
	/// service over the country's IC and its effective neutrality.
	/// </summary>
	public const string ArmyKey = "OPENHOI_GOODS_COST_ARMY";

	/// <summary>The least the demand may be, where that bites.</summary>
	public const string LeastKey = "OPENHOI_GOODS_COST_LEAST";

	/// <summary>The most the demand may be, where that bites.</summary>
	public const string MostKey = "OPENHOI_GOODS_COST_MOST";

	/// <summary>The country's <c>dissent</c> modifier, which a day adds to dissent and so to the need.</summary>
	public const string DissentKey = "OPENHOI_GOODS_COST_DISSENT";

	/// <summary>What consumer goods need: the slider's own need.</summary>
	public const string NeedKey = "OPENHOI_GOODS_COST_NEED";

	/// <summary>Where the slider is set.</summary>
	public const string SetKey = "OPENHOI_GOODS_COST_SET";

	/// <summary>What a day does to dissent at that setting.</summary>
	public const string ChangeKey = "OPENHOI_GOODS_COST_CHANGE";

	/// <summary>Under the table: how a share of IC under or over the need moves dissent.</summary>
	public const string NoteKey = "OPENHOI_GOODS_COST_NOTE";

	private const string Y = "§Y";
	private const string W = "§W";
	private const long Scale = CFixedPoint.Scale;

	/// <summary>
	/// The block, a blank line first, or nothing: for a game that is not enhanced and a localisation without
	/// <see cref="HeadKey"/>. The figures are a table the tooltip box draws (<see cref="CTooltipTable"/>): a column of
	/// captions, then a share of IC and IC.
	/// </summary>
	/// <param name="share">Where the slider is: <see cref="CShareTooltips.ProductionShareAt"/>.</param>
	public static string Block(Func<string, string> localise, CGameState state, CCountry country, CFixed15 share)
	{
		if (!state.Rules.Enhanced || localise(HeadKey) == HeadKey)
		{
			return "";
		}
		var table = new CTooltipTable(ETooltipTableAlign.Left, ETooltipTableAlign.Right, ETooltipTableAlign.Right);
		table.Header("", W + localise(ShareKey), W + localise(IcKey));
		int ic = country.TotalIc;

		bool atWar = state.IsAtWar(country.Tag);
		long demand = country.Modifier[atWar ? CProduction.WarDemand : CProduction.PeaceDemand].Raw;
		table.Row(W + localise(atWar ? WarKey : PeaceKey), W + Percent(demand), Ic(demand, ic));
		if (!atWar)
		{
			long army = CProduction.StandingArmy(country).Raw;
			demand += army;
			table.Row(W + CTextTemplate.Fill(localise(ArmyKey),
					("BRIGADES", country.LandBrigadesInService.ToString(CultureInfo.InvariantCulture)),
					("IC", ic.ToString(CultureInfo.InvariantCulture)),
					("NEUTRALITY", CNumberText.Format(country.EffectiveNeutrality, 0))),
				Signed(army), W + "+" + Trimmed(army * ic));
		}
		long held = CProduction.ConsumerGoodsDemand(state, country).Raw;
		if (held != demand)
		{
			table.Row(W + localise(held > demand ? LeastKey : MostKey), W + Percent(held), Ic(held, ic));
		}
		long dissent = country.Modifier[CProduction.DissentModifier].Raw;
		if (dissent != 0)
		{
			table.Row(W + localise(DissentKey), Signed(dissent), W + (dissent > 0 ? "+" : "") + Trimmed(dissent * ic));
		}
		long need = CProduction.ConsumerGoodsNeeded(state, country).Raw;
		table.Add(ETooltipTableRow.Total, 0, new[]
		{
			W + localise(NeedKey), Y + Percent(need) + W,
			Y + CNumberText.Trimmed(CProduction.Needed(state, country, EProductionCategory.ConsumerGoods)) + W,
		});

		// The setting and the change are worked in 32768ths and rounded to be shown, as the slider rounds its own figures:
		// cut to thousandths, a fifth would read 19.9% (sliders.md, section 2). The setting to a hundredth of a percent -
		// 13.34 of 269 IC is 4.96%, which a tenth would make 5% - and its IC to a hundredth, as the slider shows it.
		table.Row(W + localise(SetKey), W + CNumberText.Trimmed(new CFixedPoint(Nearest(share.Raw * Scale * 10) * 10)) + "%",
			W + Trimmed(Nearest(share.Raw * Scale * ic / 10) * 10));
		long change = Nearest(CProduction.DissentChange(state, country, share).Raw * Scale);
		string colour = change > 0 ? CColouredText.In(CColouredText.Red) + "+" : change < 0 ? CColouredText.In(CColouredText.Green) : Y;
		table.Add(ETooltipTableRow.Total, 0, new[]
		{
			W + localise(ChangeKey), colour + CNumberText.Trimmed(new CFixedPoint(change)) + W, "",
		});

		var text = new StringBuilder("\n\n");
		text.Append(localise(HeadKey)).Append('\n').Append(table.Encode());
		string note = localise(NoteKey);
		if (note != NoteKey)
		{
			text.Append('\n').Append(note);
		}
		return text.ToString();
	}

	/// <summary>A share of IC as a percentage, to a tenth: 0.231 is 23.1%.</summary>
	private static string Percent(long thousandths) => CNumberText.Trimmed(new CFixedPoint(thousandths * 100)) + "%";

	private static string Signed(long thousandths) => W + CDesignerLines.SignedPercent(thousandths);

	/// <summary>That share of the country's IC.</summary>
	private static string Ic(long thousandths, int ic) => W + Trimmed(thousandths * ic);

	private static string Trimmed(long thousandths) => CNumberText.Trimmed(new CFixedPoint(thousandths));

	/// <summary>A figure in 32768ths of a thousandth, to the nearest thousandth, a half away from nought.</summary>
	private static long Nearest(long scaled)
	{
		long half = CFixed15.Scale / 2;
		return (scaled + (scaled < 0 ? -half : half)) / CFixed15.Scale;
	}
}
