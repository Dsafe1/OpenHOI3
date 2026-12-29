using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Events;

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
			CSaveEventScope.Write(writer, delayed.Scope);
			writer.Int("seed", delayed.Scope.RandomState);
			writer.End();
		}
		writer.End();
	}

	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode entry in node.All("event"))
		{
			if (CSaveEventScope.Event(state, entry) is not { } ordered || !CSaveValues.TryHours(entry.Get("due")?.Value, out long due))
			{
				report.Unread(Key, $"an event of no number known, {CSaveValues.Whole(entry, "id")}");
				continue;
			}
			state.DelayedEvents.Add(new CDelayedEvent(ordered,
				CSaveEventScope.Read(entry, unchecked((uint)CSaveValues.Whole(entry, "seed"))), due));
		}
	}
}
