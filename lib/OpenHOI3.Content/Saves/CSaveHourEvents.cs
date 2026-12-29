using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Events;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// What an enhanced game has lost and taken since the last hour ended and not told yet (<see cref="COwnOnActions"/>), both
/// ways (<c>docs/mechanics/savegame.md</c>, section 34): one block of ours at the top, a <c>captured</c> for each province and
/// a <c>lost</c> for each brigade, ship or wing, in the order they happened. An order run while the clock stands leaves some,
/// and a game saved then would otherwise never tell them. A game with none writes no key.
/// </summary>
public static class CSaveHourEvents
{
	public const string Key = "openhoi_hour_events";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (state.CapturedThisHour.Count == 0 && state.LostThisHour.Count == 0)
		{
			return;
		}
		writer.Begin(Key);
		foreach (CProvinceCapture each in state.CapturedThisHour)
		{
			writer.Begin("captured");
			writer.Int("province", each.Province);
			writer.Quoted("by", each.By.Value);
			if (each.From is { } from)
			{
				writer.Quoted("from", from.Value);
			}
			writer.End();
		}
		foreach (CUnitLoss each in state.LostThisHour)
		{
			writer.Begin("lost");
			writer.Quoted("name", each.Name);
			writer.Quoted("owner", each.Owner.Value);
			writer.Int("province", each.Province);
			writer.End();
		}
		writer.End();
	}

	public static void Read(CGameState state, ClausewitzNode node, CSaveReport report)
	{
		foreach (ClausewitzNode entry in node.All("captured"))
		{
			if (Tag(entry, "by") is { } by)
			{
				state.CapturedThisHour.Add(new CProvinceCapture((int)CSaveValues.Whole(entry, "province"), by, Tag(entry, "from")));
			}
			else
			{
				report.Unread(Key, "a province taken by no country known");
			}
		}
		foreach (ClausewitzNode entry in node.All("lost"))
		{
			if (Tag(entry, "owner") is { } owner)
			{
				state.LostThisHour.Add(new CUnitLoss(entry.Get("name")?.Value ?? "", owner, (int)CSaveValues.Whole(entry, "province")));
			}
			else
			{
				report.Unread(Key, "a unit lost by no country known");
			}
		}
	}

	private static CCountryTag? Tag(ClausewitzNode entry, string key)
	{
		return CCountryTag.TryParse(entry.Get(key)?.Value, out CCountryTag tag) ? tag : null;
	}
}
