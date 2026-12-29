using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;

namespace OpenHOI3.Sim.Script;

/// <summary>
/// <c>country_event = N</c>: another event fired at once for the scope's country, where its own trigger holds. See
/// <c>docs/mechanics/effects.md</c>, section 9. An enhanced game's may be written <c>{ id = N days = D }</c>, and then
/// fires so many days on (<c>events.md</c>, section 14).
/// </summary>
public static class CEventEffects
{
	/// <summary>The thirty bits of a product a fired event's scope is seeded with.</summary>
	private const int SeedMask = 0x3FFFFFFF;

	public static bool TryRun(CGameState state, CEffect effect, CEventScope scope)
	{
		if (effect.Keyword is not ("country_event" or "province_event"))
		{
			return false;
		}
		// A fresh scope: the scope's country, FROM the root's country - or, where the root has none, its province - and a
		// state of chance from two steps of the scope's own, which the scope keeps having taken.
		uint seed = (uint)(scope.NextProduct() & SeedMask);
		CEventScope root = scope.Root;
		CCountryTag? from = root.Country;
		// A province event is fired in the province, with no country: its owner answers (nukes.md, section 6).
		bool province = effect.Keyword == "province_event";
		CEventScope fired = CEventScope.Start(province ? null : scope.Country, province ? scope.Province : 0, fromCountry: from,
			fromProvince: from is null ? root.Province : 0, randomState: seed);
		int id = (int)effect.Argument.Amount.ToInt();
		foreach (CEvent candidate in state.Events)
		{
			if (candidate.Id != id)
			{
				continue;
			}
			// An enhanced game's, ordered for a later day: its trigger is asked on that day (events.md, section 14).
			if (CConditions.WholeOf(CEffects.Field(effect, "days")?.Amount ?? CFixedPoint.Zero) is > 0 and var days)
			{
				CDelayedEvents.Order(state, candidate, fired, days);
				break;
			}
			// Only where the event's own trigger holds; one that does not, or an id no event has, does nothing.
			if (CConditions.Holds(state, candidate.Trigger, fired))
			{
				CEventFiring.Fire(state, candidate, fired);
			}
			break;
		}
		return true;
	}
}
