using System;
using System.Globalization;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// What the top bar writes into each of its elements for a country: the figure, its
/// format and its colour escape, as the original builds them. See
/// <c>docs/mechanics/topbar.md</c>.
/// </summary>
public static class CTopBarText
{
	/// <summary>What stands for a figure that does not apply.</summary>
	public const string None = "-";

	/// <summary>A stockpile above this is shown in thousands.</summary>
	private static readonly CFixedPoint MostInFull = CFixedPoint.FromInt(99999);

	/// <summary>Dissent above this is shown to one decimal place, and to two at or below it.</summary>
	private static readonly CFixedPoint DissentInFull = CFixedPoint.One;

	/// <summary>More whole spies than this are not counted out.</summary>
	private const long MostSpiesShown = 99;

	private const string NationalUnityChange = "national_unity";

	/// <summary>The icon the bar's own picture is: <c>topbar.gui</c>'s, of the sprite <c>GFX_topbar_bg</c>.</summary>
	public const string SkinIcon = "topbar_bg";

	/// <summary>
	/// The country's own picture for the bar: <c>gfx/interface/skins/topbar_</c>, the played country's tag, <c>.dds</c>.
	/// Where the install has it, it takes the place of what <c>GFX_topbar_bg</c> names, as the game is entered
	/// (<c>topbar.md</c>, section 1).
	/// </summary>
	public static string SkinFile(CCountryTag tag) => "gfx/interface/skins/topbar_" + tag + ".dds";

	/// <summary>
	/// What convoys brought a country today that counts as coming in: everything but
	/// supplies and fuel, which a convoy lands in a harbour across the sea and not in
	/// the stockpile.
	/// </summary>
	public static CFixedPoint ConvoyedIn(CCountry country, EGoods goods)
	{
		return goods is EGoods.Supplies or EGoods.Fuel ? CFixedPoint.Zero : country.ConvoyedIn[goods];
	}

	/// <summary>A debt is repaid in money alone.</summary>
	private static CFixedPoint RepaidAway(CCountry country, EGoods goods) => goods == EGoods.Money ? country.RepaidAway : CFixedPoint.Zero;

	private static CFixedPoint IncomeFromDebt(CCountry country, EGoods goods) => goods == EGoods.Money ? country.IncomeFromDebt : CFixedPoint.Zero;

	/// <summary>
	/// What went out of a good today, as the original sums it (<c>topbar.md</c>, section 2): what went to the units,
	/// less what was repaid on debts and less tribute sent, and what was used, converted, convoyed and traded away.
	/// Tribute sent is held below nought, so taking it away adds it; a repayment is held above nought and is taken
	/// away all the same - the original's, kept (<c>docs/enhanced.md</c>). "What went to the units" is the supplies and
	/// fuel made away from the capital; what left the capital for the network and its units is in what was used.
	/// It is the original's daily expense (<see cref="CDailyLedger.Expense"/>).
	/// </summary>
	public static CFixedPoint DayOut(CCountry country, EGoods goods)
	{
		return country.SentTo[goods] - RepaidAway(country, goods) - country.TributeSent[goods]
			+ country.Usage[goods] + country.ConversionUsed[goods] + country.ConvoyedOut[goods] + country.TradedAway[goods];
	}

	/// <summary>
	/// What came in of a good today without what was bought: made at home, landed by convoys (not supplies or fuel),
	/// sent back by the units, handed over by governments in exile, repaid on debts owed to the country, made by
	/// converting and tribute received.
	/// </summary>
	public static CFixedPoint DayIn(CCountry country, EGoods goods)
	{
		return country.HomeProduced[goods] + ConvoyedIn(country, goods) + country.SentBack[goods]
			+ country.ReceivedFromExiles[goods] + IncomeFromDebt(country, goods)
			+ country.ConversionMade[goods] + country.TributeReceived[goods];
	}

	/// <summary>
	/// A resource: what the country holds, in whole units, coloured by whether the day
	/// took more of it than it brought; a government in exile's supplies and fuel a dash.
	/// </summary>
	public static string Goods(CGameState state, CCountry country, EGoods goods)
	{
		// A government in exile has no supplies or fuel to show.
		if (country.InExile && goods is EGoods.Supplies or EGoods.Fuel)
		{
			return None;
		}
		CFixedPoint goingOut = DayOut(country, goods);
		CFixedPoint comingIn = DayIn(country, goods);
		CFixedPoint tradedFor = country.TradedFor[goods];

		// Red is a loss even with what is bought, yellow a loss that buying covers.
		char colour = goingOut > comingIn + tradedFor ? CColouredText.Red
			: goingOut < comingIn ? CColouredText.Green
			: CColouredText.Yellow;

		CFixedPoint held = state.Stockpile(country)?[goods] ?? CFixedPoint.Zero;
		string number = held > MostInFull
			? CNumberText.Format(held / 1000, 0) + "K"
			: CNumberText.Format(held, 0);
		return CColouredText.In(colour) + number;
	}

	/// <summary>
	/// IC as three whole numbers, as the original's bar: what is going to waste - the spare IC of its shares as they stand
	/// now (<see cref="CProduction.AvailableIc"/>) - then the base, its provinces' IC, red where it is more than the
	/// total, then the total there is to spend: "77/144/201" (<c>docs/mechanics/topbar.md</c>, section 3).
	/// </summary>
	public static string Ic(CGameState state, CCountry country)
	{
		int wasted = CProduction.AvailableIc(state, country);
		string first = CColouredText.In(wasted > 0 ? CColouredText.Red : CColouredText.Green)
			+ wasted.ToString(CultureInfo.InvariantCulture);
		string second = CColouredText.In(country.BaseIc > country.TotalIc ? CColouredText.Red : CColouredText.Green)
			+ country.BaseIc.ToString(CultureInfo.InvariantCulture);
		return first + "/" + second + "/" + country.TotalIc.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The hour and the date: <c>0:00 1, January 1936</c>.</summary>
	public static string Date(CGameState state, Func<string, string> localise)
	{
		return state.Date.ToDisplayString(localise, state.Hour);
	}

	/// <summary>Dissent, red while it is rising, green while it is falling and yellow while it is still.</summary>
	public static string Dissent(CGameState state, CCountry country)
	{
		long change = CProduction.DissentChange(state, country).Raw;
		char colour = change > 0 ? CColouredText.Red : change < 0 ? CColouredText.Green : CColouredText.Yellow;
		int decimals = country.Dissent > DissentInFull ? 1 : 2;
		return CColouredText.In(colour) + CNumberText.Format(country.Dissent, decimals);
	}

	/// <summary>
	/// National unity as a whole percentage, green, yellow or red by which way it is
	/// being pushed: the three impacts of strategic warfare - bombing, the allies' and
	/// the convoy war - and the country's national unity modifier, summed.
	/// </summary>
	public static string NationalUnity(CCountry country)
	{
		Sim.Politics.CStrategicWarfare warfare = country.StrategicWarfare;
		long push = warfare.BombingImpact + warfare.AlliesImpact + warfare.ConvoyImpact + country.Modifier[NationalUnityChange].Raw;
		char colour = push > 0 ? CColouredText.Green : push < 0 ? CColouredText.Red : CColouredText.Yellow;
		return CColouredText.In(colour) + CNumberText.Format(country.NationalUnity, 0) + "%";
	}

	/// <summary>
	/// Diplomatic influence, in whole points. It has no colour: the original works one
	/// out and loses it.
	/// </summary>
	public static string Diplomacy(CCountry country)
	{
		return country.DiplomaticInfluence.ToInt().ToString(CultureInfo.InvariantCulture);
	}

	public static string Manpower(CCountry country)
	{
		return CNumberText.Format(country.Manpower, 0);
	}

	/// <summary>
	/// Ours, where a mod's <c>hud.txt</c> asks for it (topbar.md, section 15): the manpower - held in thousands, its raw
	/// figure so the men themselves - short: millions to three figures (2.58M, 25.8M, 258M), thousands (850K, 9.5K under
	/// ten), and men under a thousand; each cut down, as the original's figures are, never rounded up.
	/// </summary>
	public static string ShortManpower(CFixedPoint manpower)
	{
		long men = manpower.Raw;
		string sign = men < 0 ? "-" : "";
		men = Math.Abs(men);
		if (men >= 1_000_000)
		{
			return sign + Short(men, 1_000_000) + "M";
		}
		if (men >= 1_000)
		{
			return sign + Short(men, 1_000) + "K";
		}
		return sign + men.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>A figure in a unit, to three figures where it has them - two places under ten, one under a hundred.</summary>
	private static string Short(long value, long unit)
	{
		long whole = value / unit;
		int places = whole < 10 ? 2 : whole < 100 ? 1 : 0;
		long scale = places == 2 ? 100 : places == 1 ? 10 : 1;
		long cut = value * scale / unit;
		string text = (cut / scale).ToString(CultureInfo.InvariantCulture);
		if (places > 0)
		{
			text += "." + (cut % scale).ToString(CultureInfo.InvariantCulture).PadLeft(places, '0');
		}
		return text;
	}

	/// <summary>
	/// What the box named for leadership shows, which is how many of the officers its
	/// units want the country has. A country with no units has all it wants.
	/// </summary>
	public static string OfficerRatio(CCountry country)
	{
		return OfficerRatio(country.OfficerRatio);
	}

	/// <summary>
	/// The officer ratio as the original writes one, for when there is one: a whole
	/// percentage, red under a half and yellow under nine tenths.
	/// </summary>
	public static string OfficerRatio(CFixedPoint ratio)
	{
		char colour = ratio.Raw < 500 ? CColouredText.Red : ratio.Raw < 900 ? CColouredText.Yellow : CColouredText.Green;
		return CColouredText.In(colour) + CNumberText.Format(ratio * 100, 0) + "%";
	}

	/// <summary>The whole spies trained and not yet sent anywhere.</summary>
	public static string Spies(CCountry country)
	{
		long whole = country.FreeSpies.ToInt();
		return whole > MostSpiesShown ? "99+" : whole.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The frame of the speed indicator: the first while paused, then one for each speed.</summary>
	public static int SpeedFrame(bool paused, int speed)
	{
		return paused ? 1 : speed + 2;
	}

	/// <summary>
	/// Ours, in an enhanced game: a speed indicator with <see cref="SpeedFramesWithPause"/> frames or more shows the speed
	/// set while paused too, in the frames after the speeds' - the original's one paused frame tells none
	/// (<c>docs/mechanics/topbar.md</c>, *Ours*).
	/// </summary>
	public static int SpeedFrame(bool paused, int speed, int frames, bool enhanced)
	{
		return paused && enhanced && frames >= SpeedFramesWithPause ? speed + 2 + CClock.SpeedCount : SpeedFrame(paused, speed);
	}

	/// <summary>The paused frame, five speeds running and five paused.</summary>
	public const int SpeedFramesWithPause = 1 + 2 * CClock.SpeedCount;

	/// <summary>The frame of the bar behind the date: the first while paused, the second while time runs.</summary>
	public static int PauseFrame(bool paused)
	{
		return paused ? 1 : 2;
	}
}
