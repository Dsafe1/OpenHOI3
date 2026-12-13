using System.Linq;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>The Strategic Effects window's view of the event modifiers, against <c>docs/mechanics/strategiceffects.md</c>, section 7.</summary>
public class EventEffectsTests
{
	private static string Localise(string key) => key switch
	{
		CEventEffectsText.ExpiresKey => "Expires:",
		CEventEffectsText.PermanentKey => "Permanent",
		_ => key,
	};

	private static CTimedModifier Given(CGameState state, string name, int days)
	{
		var modifier = new CModifier(name);
		modifier.Set("research_efficiency", CFixedPoint.Parse("0.05"));
		return CTimedModifier.Given(state, modifier, days);
	}

	[Fact]
	public void The_rows_are_the_soonest_to_run_out_first_and_those_given_for_ever_last()
	{
		CGameState state = ScriptWorld.State();
		CCountry germany = state.Country(ScriptWorld.Ger)!;
		germany.EventModifiers.Add(Given(state, "late", 200));
		germany.EventModifiers.Add(Given(state, "always", -1));
		germany.EventModifiers.Add(Given(state, "soon", 5));
		germany.EventModifiers.Add(Given(state, "also_late", 200));

		Assert.Equal(new[] { "soon", "late", "also_late", "always" },
			CEventEffectsText.Rows(germany).Select(given => given.Modifier.Name));
	}

	[Fact]
	public void The_expiry_says_the_day_as_the_original_writes_one_and_permanent_with_no_word_before_it()
	{
		CGameState state = ScriptWorld.State();
		CTimedModifier lasting = Given(state, "a", 31);
		CDate day = state.Date.AddDays(31);

		Assert.Equal("Expires:", CEventEffectsText.Label(Localise, lasting));
		Assert.Equal($"{day.Day} {CMonthName(day.Month)}, {day.Year}", CEventEffectsText.Date(Localise, lasting));

		CTimedModifier always = Given(state, "b", -1);
		Assert.True(always.IsForEver);
		Assert.Equal("", CEventEffectsText.Label(Localise, always));
		Assert.Equal("Permanent", CEventEffectsText.Date(Localise, always));
	}

	[Fact]
	public void The_date_is_red_within_a_week_orange_within_a_month_and_plain_beyond_or_for_ever()
	{
		CGameState state = ScriptWorld.State();

		Assert.Equal(EExpiryUrgency.Week, CEventEffectsText.Urgency(state, Given(state, "a", 0)));
		Assert.Equal(EExpiryUrgency.Week, CEventEffectsText.Urgency(state, Given(state, "a", 7)));
		Assert.Equal(EExpiryUrgency.Month, CEventEffectsText.Urgency(state, Given(state, "a", 8)));
		Assert.Equal(EExpiryUrgency.Month, CEventEffectsText.Urgency(state, Given(state, "a", 30)));
		Assert.Equal(EExpiryUrgency.None, CEventEffectsText.Urgency(state, Given(state, "a", 31)));
		Assert.Equal(EExpiryUrgency.None, CEventEffectsText.Urgency(state, Given(state, "a", -1)));
		// An hour past a whole day is a day more.
		var partDay = new CTimedModifier(new CModifier("a"), state.TotalHours + 7 * 24 + 1);
		Assert.Equal(8, CEventEffectsText.DaysLeft(state, partDay));
	}

	private static string CMonthName(int month) => new[]
	{
		"January", "February", "March", "April", "May", "June",
		"July", "August", "September", "October", "November", "December",
	}[month - 1];
}
