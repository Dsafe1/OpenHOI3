namespace OpenHOI3.Sim.Weather;

/// <summary>
/// One of a climate's weather figures beside its temperatures, in thousandths: what it is at the warmest and at the
/// coldest time of the year, drawn between them along the year's curve as the temperatures are, and where the climate
/// gives one, what it is in mid-spring or mid-autumn, half way along the curve, so that a season between may be wetter
/// or drier than both; and where it gives a figure for a month, the figure of the middle of that month, the year then
/// drawn straight from each middle of a month that has a figure to the next (<c>docs/mechanics/weather.md</c>, section 1a).
/// </summary>
/// <param name="Summer">The figure at the warmest of the year, mid-July in the north.</param>
/// <param name="Winter">The figure at the coldest, mid-January in the north.</param>
/// <param name="Spring">The figure half way from the coldest to the warmest, mid-April in the north; none for the mean.</param>
/// <param name="Autumn">The figure half way back, mid-October in the north; none for the mean.</param>
/// <param name="Months">The figures of the middles of the months, January first, none where a month gives none; none at
/// all for the curve.</param>
public sealed record CClimateFigure(long Summer, long Winter, long? Spring = null, long? Autumn = null, long?[]? Months = null)
{
	/// <summary>The middle of each month, the day of the year counted from nought: 15 January to 15 December.</summary>
	public static readonly int[] MiddleOfMonth = { 14, 45, 73, 104, 134, 165, 195, 226, 257, 287, 318, 348 };

	/// <summary>The figure on a day as cold as <paramref name="cold"/>, 0 for the warmest and 1000 for the coldest.</summary>
	public long At(long cold) => CSeasonCurve.Between(Summer, Winter, cold);

	/// <summary>
	/// The figure on a day as cold as <paramref name="cold"/>, in the half of the year <paramref name="warming"/> says:
	/// toward the warmest, or toward the coldest. Where the climate gives that half's middle figure it is drawn from the
	/// summer's to it and on to the winter's, each along its half of the curve; else, or with no half, as
	/// <see cref="At(long)"/>.
	/// </summary>
	public long At(long cold, bool? warming)
	{
		long? middle = warming switch { true => Spring, false => Autumn, null => null };
		if (middle is not { } between)
		{
			return At(cold);
		}
		long half = CFixedPoint.Scale / 2;
		return cold <= half
			? Summer + (between - Summer) * cold / half
			: between + (Winter - between) * (cold - half) / half;
	}

	/// <summary>
	/// The figure on a day of its year, <paramref name="day"/> counted from nought in the north's calendar, where the
	/// climate gives a figure for a month: drawn straight between the middles of the months that have one - January's
	/// the winter's, April's the spring's, July's the summer's and October's the autumn's where the month gives none -
	/// round the year. Without months, or with no day, as <see cref="At(long, bool?)"/>.
	/// </summary>
	public long At(long cold, bool? warming, int? day)
	{
		if (Months is null || day is not { } today)
		{
			return At(cold, warming);
		}
		// The month's figure, or the season's that stands for it.
		long? Of(int month) => month < Months.Length && Months[month] is { } own ? own : month switch
		{
			0 => Winter,
			3 => Spring,
			6 => Summer,
			9 => Autumn,
			_ => null,
		};
		// The last middle with a figure at or before the day, and the first after it, round the year.
		int before = -1, after = -1, first = -1, last = -1;
		for (int k = 0; k < 12; k++)
		{
			if (Of(k) is null)
			{
				continue;
			}
			if (first < 0)
			{
				first = k;
			}
			last = k;
			if (MiddleOfMonth[k] <= today)
			{
				before = k;
			}
			else if (after < 0)
			{
				after = k;
			}
		}
		if (before < 0)
		{
			before = last;
		}
		if (after < 0)
		{
			after = first;
		}
		int span = ((MiddleOfMonth[after] - MiddleOfMonth[before]) % CDate.DaysPerYear + CDate.DaysPerYear) % CDate.DaysPerYear;
		int into = ((today - MiddleOfMonth[before]) % CDate.DaysPerYear + CDate.DaysPerYear) % CDate.DaysPerYear;
		long from = Of(before)!.Value, to = Of(after)!.Value;
		return span == 0 ? from : from + (to - from) * into / span;
	}

	/// <summary>The figure in the middle of a month, January nought, in the north's calendar.</summary>
	public long InMonth(int month)
	{
		int day = MiddleOfMonth[month];
		return At(CSeasonCurve.Cold(day), CSeasonCurve.IsWarming(day), day);
	}

	/// <summary>The figure for the province's day.</summary>
	public long At(CGameState state, Provinces.CProvince province) => At(CSeasonDay.Of(state, province));

	/// <summary>The figure for a day taken once for several figures.</summary>
	public long At(CSeasonDay season) => At(season.Cold, season.Warming, season.Day);
}
