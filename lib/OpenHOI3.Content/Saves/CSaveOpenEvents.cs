using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The events waiting for a person's answer, both ways (<c>docs/mechanics/savegame.md</c>, section 36): one block of ours
/// at the top, an <c>event</c> each in the order they were opened. Written while the game has the fix
/// (<see cref="EFix.SavedOpenEvents"/>) and any is open; read wherever a save has the key.
/// </summary>
public static class CSaveOpenEvents
{
	public const string Key = "openhoi_open_events";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (state.OpenEvents.Count == 0 || !state.Rules.Has(EFix.SavedOpenEvents))
		{
			return;
		}
		writer.Begin(Key);
		foreach (COpenEvent open in state.OpenEvents)
		{
			writer.Begin("event");
			writer.Int("id", open.Event.Id);
			writer.Quoted("answers", open.Country.Value);
			writer.Date("opened", open.OpenedHour);
			writer.Date("deadline", open.DeadlineHour);
			CSaveEventScope.Write(writer, open.Scope);
			if (open.Scope.RebelFaction is { } faction)
			{
				writer.Int("rebels", faction.Id);
			}
			// The answer's option starts from the seed; the state of chance the scope has got to is set back to it.
			writer.Int("seed", open.Scope.Seed);
			writer.End();
		}
		writer.End();
	}

	/// <summary>Read once the rebel factions are, which the save writes before it.</summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode entry in node.All("event"))
		{
			if (CSaveEventScope.Event(state, entry) is not { } fired || CSaveEventScope.Tag(entry, "answers") is not { } answers
				|| !CSaveValues.TryHours(entry.Get("opened")?.Value, out long opened)
				|| !CSaveValues.TryHours(entry.Get("deadline")?.Value, out long deadline))
			{
				report.Unread(Key, $"an event of no number known, {CSaveValues.Whole(entry, "id")}");
				continue;
			}
			CEventScope scope = CSaveEventScope.Read(entry, unchecked((uint)CSaveValues.Whole(entry, "seed")));
			long rebels = CSaveValues.Whole(entry, "rebels");
			if (rebels != 0 && state.RebelFactions.FirstOrDefault(faction => faction.Id == rebels) is { } rising)
			{
				scope = scope.WithRebelFaction(rising);
			}
			state.OpenEvents.Add(new COpenEvent(fired, scope, answers, opened, deadline));
		}
	}
}
