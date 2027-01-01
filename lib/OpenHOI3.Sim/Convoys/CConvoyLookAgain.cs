using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// When the ways of a country's convoys are looked for again though none is broken and no ship was lost. Ours, and an
/// enhanced game's with <see cref="EChoice.ConvoySeaMarks"/>. See <c>docs/mechanics/ownconvoys.md</c>, section 4:
///
///     its marks change - at once, those that sail through a sea newly marked, and where a mark was taken off those that
///     would now sail through that sea (<see cref="Commands.CMarkSeasCommand"/>);
///     a war with it in it begins or ends - all it owns, at the next day's sailing;
///     a convoy has no way at all - on one day in seven.
/// </summary>
public static class CConvoyLookAgain
{
	/// <summary>A convoy no way was found for is looked at again on one day in this many.</summary>
	private const int DaysBetweenLooks = 7;

	/// <summary>Two countries have come to be at war, or ceased to be: both remember the hour.</summary>
	public static void NoteWarChange(CGameState state, CCountryTag one, CCountryTag other)
	{
		if (!state.Rules.Chooses(EChoice.ConvoySeaMarks))
		{
			return;
		}
		foreach (CCountryTag tag in new[] { one, other })
		{
			if (state.Country(tag) is { } country)
			{
				country.LastWarChangeHour = state.TotalHours;
			}
		}
	}

	/// <summary>
	/// Whether the last beginning or end of a war of a country's may still be looked at: no more than a day old. An older
	/// one is read by nothing, and so is neither saved nor hashed.
	/// </summary>
	public static bool IsWarChangeFresh(CGameState state, CCountry country)
	{
		return country.LastWarChangeHour != CCountry.NoWarChange
			&& state.TotalHours - country.LastWarChangeHour <= CGameState.HoursPerDay;
	}

	/// <summary>
	/// The day's look, before a country's convoys sail: all of them where a war of its began or ended since the last
	/// sailing. One of this very hour is left for tomorrow's, so that each is met once. Answers whether they were looked at.
	/// </summary>
	public static bool RunDaily(CGameState state, CSupplyNetwork network, CCountry country)
	{
		if (!state.Rules.Chooses(EChoice.ConvoySeaMarks) || !IsWarChangeFresh(state, country)
			|| country.LastWarChangeHour == state.TotalHours)
		{
			return false;
		}
		// Without marks no harbour is moved, as the choice alone is to move none.
		All(state, network, country, harbours: CSeaMarks.Of(state, country.Tag) is not null);
		return true;
	}

	/// <summary>
	/// Every convoy a country owns, in the order of its list: with <paramref name="harbours"/> its harbours by the country's
	/// marks first (<see cref="CConvoyHarbours"/>), and then the way.
	/// </summary>
	public static void All(CGameState state, CSupplyNetwork network, CCountry country, bool harbours)
	{
		SortedDictionary<int, ESeaMark>? marks = harbours ? CSeaMarks.Of(state, country.Tag) : null;
		for (int at = 0; at < country.Convoys.Count; at++)
		{
			CConvoy convoy = country.Convoys[at];
			if (harbours)
			{
				CConvoyHarbours.Settle(state, country, at, CConvoyHarbours.By(state, network, country, convoy, marks));
			}
			else
			{
				CConvoyMaker.FindPath(state, convoy);
			}
		}
		if (country.Convoys.Count > 0)
		{
			country.NoteConvoysChanged();
		}
	}

	/// <summary>
	/// A country's marks have changed: a convoy that sails through one of the seas newly marked, or has no way, looks for its
	/// harbour and its way again. Where a sea was opened, every one looks, and one that would now sail through it or from
	/// another harbour does - so that a mark in one sea stirs nothing that sails in another.
	/// </summary>
	public static void AfterMarks(CGameState state, CSupplyNetwork network, CCountry country, ICollection<int> marked,
		ICollection<int> opened)
	{
		SortedDictionary<int, ESeaMark>? marks = CSeaMarks.Of(state, country.Tag);
		bool changed = false;
		for (int at = 0; at < country.Convoys.Count; at++)
		{
			CConvoy convoy = country.Convoys[at];
			bool must = convoy.Path.Count == 0 || convoy.Path.Exists(marked.Contains)
				|| CSeaMarks.ClosesHarbour(state, marks, convoy.Start) || CSeaMarks.ClosesHarbour(state, marks, convoy.End);
			if (!must && opened.Count == 0)
			{
				continue;
			}
			(int Start, int End, List<int>? Way) run = CConvoyHarbours.By(state, network, country, convoy, marks, opened);
			bool elsewhere = run.Start != convoy.Start || run.End != convoy.End;
			if (!must && (run.Way is null || (!elsewhere && !run.Way.Exists(opened.Contains))))
			{
				continue;
			}
			CConvoyHarbours.Settle(state, country, at, run);
			changed = true;
		}
		if (changed)
		{
			country.NoteConvoysChanged();
		}
	}

	/// <summary>Whether it is a convoy's day of the week, on which one without a way is looked at again - today, or so many days on.</summary>
	public static bool IsItsDay(CGameState state, CConvoy convoy, int daysOn = 0)
	{
		return (state.TotalHours / CGameState.HoursPerDay + daysOn + convoy.Id) % DaysBetweenLooks == 0;
	}

	/// <summary>
	/// Whether a way is looked for again today for a convoy that has none at all. An own one has the rule of its own choice,
	/// the same day of the week and only while its ends hold (<see cref="COwnConvoys.LooksForAWay"/>).
	/// </summary>
	public static bool LooksForAWay(CGameState state, CConvoy convoy)
	{
		return convoy.Path.Count == 0 && state.Rules.Chooses(EChoice.ConvoySeaMarks) && !COwnConvoys.IsOwn(state, convoy)
			&& IsItsDay(state, convoy);
	}

	/// <summary>
	/// The weekly look at a convoy with no way: between its own harbours, and with marks between any others it may have.
	/// Answers the convoy as it is in the list from now on, which between other harbours is another object.
	/// </summary>
	public static CConvoy One(CGameState state, CSupplyNetwork network, CCountry country, CConvoy convoy)
	{
		int at = country.Convoys.IndexOf(convoy);
		if (at < 0)
		{
			return convoy;
		}
		if (CSeaMarks.Of(state, country.Tag) is { } marks)
		{
			convoy = CConvoyHarbours.Settle(state, country, at, CConvoyHarbours.By(state, network, country, convoy, marks));
		}
		else
		{
			CConvoyMaker.FindPath(state, convoy);
		}
		if (convoy.Path.Count != 0)
		{
			country.NoteConvoysChanged();
		}
		return convoy;
	}
}
