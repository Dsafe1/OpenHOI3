using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The events an enhanced game's effects ordered for a later day, both ways (<c>docs/mechanics/savegame.md</c>, section
/// 34): one block of ours at the top, an <c>event</c> each in the order they were ordered, with its number, the hour it is
/// due, the scope it fires in and that scope's state of chance. A game with none writes no key.
/// </summary>
public static class CSaveDelayedEvents
{
	public const string Key = "openhoi_delayed_events";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (state.DelayedEvents.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		foreach (CDelayedEvent delayed in state.DelayedEvents)
		{
			writer.Begin("event");
			writer.Int("id", delayed.Event.Id);
			writer.Date("due", delayed.DueHour);
			CEventScope scope = delayed.Scope;
			if (scope.Country is { } country)
			{
				writer.Quoted("country", country.Value);
			}
			if (scope.Province != 0)
			{
				writer.Int("province", scope.Province);
			}
			if (scope.FromCountry is { } from)
			{
				writer.Quoted("from", from.Value);
			}
			if (scope.FromProvince != 0)
			{
				writer.Int("from_province", scope.FromProvince);
			}
			writer.Int("seed", scope.RandomState);
			writer.End();
		}
		writer.End();
	}

	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode entry in node.All("event"))
		{
			long id = CSaveValues.Whole(entry, "id");
			if (state.Events.FirstOrDefault(each => each.Id == id) is not { } ordered || !CSaveValues.TryHours(entry.Get("due")?.Value, out long due))
			{
				report.Unread(Key, $"an event of no number known, {id}");
				continue;
			}
			state.DelayedEvents.Add(new CDelayedEvent(ordered, CEventScope.Start(Tag(entry, "country"), (int)CSaveValues.Whole(entry, "province"),
				Tag(entry, "from"), (int)CSaveValues.Whole(entry, "from_province"), unchecked((uint)CSaveValues.Whole(entry, "seed"))), due));
		}
	}

	private static CCountryTag? Tag(ClausewitzNode entry, string key)
	{
		return CCountryTag.TryParse(entry.Get(key)?.Value?.Trim('"'), out CCountryTag tag) ? tag : null;
	}
}
