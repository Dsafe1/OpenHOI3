using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The player's own order and groups of fleets and air units in the outliner, an enhanced save's: one
/// <c>openhoi_outliner</c> block for each country that has arranged either list - its <c>tag</c>, then <c>naval</c> and
/// <c>air</c>, in each the units and the groups in their order, a unit by its id pair and a group by its name, whether it
/// is open and its units; where the player has closed the whole list or has it by headquarters, that he has; and his order
/// of the headquarters, in the same way, a group there having its headquarters' id pair and no name. A country that has
/// arranged nothing writes no block. See <c>docs/mechanics/savegame.md</c>, section 34, and <c>outliner.md</c>, section 10.
/// </summary>
public static class CSaveOutliner
{
	public const string Key = "openhoi_outliner";

	private const string NavalKey = "naval";
	private const string AirKey = "air";
	private const string UnitKey = "unit";
	private const string GroupKey = "group";
	private const string ClosedKey = "closed";
	private const string ByHeadquartersKey = "by_headquarters";
	private const string HeadquartersKey = "headquarters";
	private const string CommanderKey = "hq";

	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		if (!state.Rules.Enhanced)
		{
			return;
		}
		foreach (CCountry country in state.Countries)
		{
			if (country.NavalLayout.IsUntouched && country.AirLayout.IsUntouched)
			{
				continue;
			}
			writer.Begin(Key);
			writer.Quoted("tag", country.Tag.Value);
			WriteLayout(writer, state, NavalKey, country.NavalLayout);
			WriteLayout(writer, state, AirKey, country.AirLayout);
			writer.End();
		}
	}

	private static void WriteLayout(CSaveTextWriter writer, CGameState state, string key, COutlinerLayout layout)
	{
		if (layout.IsUntouched)
		{
			return;
		}
		writer.Begin(key);
		if (!layout.IsOpen)
		{
			writer.Bool(ClosedKey, true);
		}
		if (layout.ByHeadquarters)
		{
			writer.Bool(ByHeadquartersKey, true);
		}
		WriteItems(writer, state, layout, isOfHeadquarters: false);
		if (layout.Headquarters.Items.Count > 0)
		{
			writer.Begin(HeadquartersKey);
			WriteItems(writer, state, layout.Headquarters, isOfHeadquarters: true);
			writer.End();
		}
		writer.End();
	}

	private static void WriteItems(CSaveTextWriter writer, CGameState state, COutlinerLayout layout, bool isOfHeadquarters)
	{
		foreach (COutlinerItem item in layout.Items)
		{
			if (item.Group is not { } group)
			{
				writer.IdPair(UnitKey, CSaveUnitWriter.Pair(state, item.Unit));
				continue;
			}
			writer.Begin(GroupKey);
			if (isOfHeadquarters)
			{
				writer.IdPair(CommanderKey, CSaveUnitWriter.Pair(state, group.Id));
			}
			else
			{
				writer.Quoted("name", group.Name);
			}
			writer.Bool("open", group.IsOpen);
			foreach (int unit in group.Units)
			{
				writer.IdPair(UnitKey, CSaveUnitWriter.Pair(state, unit));
			}
			writer.End();
		}
	}

	/// <summary>
	/// One block, read once every unit has its number. A unit no longer there keeps its number, which the list passes over
	/// and the player's next change takes out. A block of no country known is reported and left out.
	/// </summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveIds ids, CSaveReport report)
	{
		string tag = node.Get("tag")?.Value?.Trim('"') ?? "";
		if (!CCountryTag.TryParse(tag, out CCountryTag owner) || state.Country(owner) is not { } country)
		{
			report.Unread("top", $"{Key}, of no country known: '{tag}'");
			return;
		}
		ReadLayout(node.Get(NavalKey), ids, country.NavalLayout);
		ReadLayout(node.Get(AirKey), ids, country.AirLayout);
	}

	private static void ReadLayout(ClausewitzNode? node, CSaveIds ids, COutlinerLayout layout)
	{
		layout.IsOpen = node?.Get(ClosedKey)?.Value != "yes";
		layout.ByHeadquarters = node?.Get(ByHeadquartersKey)?.Value == "yes";
		ReadItems(node, ids, layout, isOfHeadquarters: false);
		ReadItems(node?.Get(HeadquartersKey), ids, layout.Headquarters, isOfHeadquarters: true);
	}

	private static void ReadItems(ClausewitzNode? node, CSaveIds ids, COutlinerLayout layout, bool isOfHeadquarters)
	{
		layout.Items.Clear();
		if (node is null || !node.IsBlock)
		{
			return;
		}
		int groups = 0;
		foreach (ClausewitzNode entry in node.Children)
		{
			if (entry.Key == UnitKey && ids.Of(entry) is > 0 and int unit)
			{
				layout.Items.Add(new COutlinerItem(unit));
			}
			else if (entry.Key == GroupKey && entry.IsBlock)
			{
				int number = isOfHeadquarters ? entry.Get(CommanderKey) is { } commander ? ids.Of(commander) : 0 : ++groups;
				if (number <= 0)
				{
					continue;
				}
				var group = new COutlinerGroup(number, entry.Get("name")?.Value?.Trim('"') ?? "")
				{
					IsOpen = entry.Get("open")?.Value != "no",
				};
				group.Units.AddRange(entry.Children.Where(child => child.Key == UnitKey).Select(ids.Of).Where(id => id > 0));
				layout.Items.Add(new COutlinerItem(0, group));
			}
		}
	}
}
