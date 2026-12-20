using System.Globalization;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// The selection groups of the digits, as the original's top level keeps them: one <c>selectionGroups</c> block for each
/// country with a unit in any of its ten, in the countries' order - its <c>tag</c>, then each group that holds units
/// under its number, a unit an id pair in a block with no key, an empty line before each. A country with none writes
/// no block and a group with none no key. Read back, a block is the whole of its country's ten: a group it does not
/// name is empty. See <c>docs/mechanics/savegame.md</c>, section 32, and <c>selection.md</c>, section 7.
/// </summary>
public static class CSaveSelectionGroups
{
	public const string Key = "selectionGroups";

	/// <summary>The blocks, after the allied objectives and before the strategic warfare.</summary>
	public static void Write(CSaveTextWriter writer, CGameState state)
	{
		foreach (CCountry country in state.Countries)
		{
			if (country.SelectionGroups.All(group => group.Count == 0))
			{
				continue;
			}
			writer.Begin(Key);
			writer.Quoted("tag", country.Tag.Value);
			for (int group = 0; group < country.SelectionGroups.Length; group++)
			{
				if (country.SelectionGroups[group].Count == 0)
				{
					continue;
				}
				writer.Begin(group.ToString(CultureInfo.InvariantCulture));
				foreach (int unit in country.SelectionGroups[group])
				{
					(int serial, int type) = CSaveUnitWriter.Pair(state, unit);
					writer.BlankLine();
					writer.BeginAnonymous();
					writer.Int("id", serial);
					writer.Int("type", type);
					writer.End();
				}
				writer.End();
			}
			writer.End();
		}
	}

	/// <summary>
	/// One block: its country's ten groups replaced by what it names, each unit by its pair's number whether or not the
	/// unit is still there - a recall passes over one that is gone. A block of no country known is reported and left out,
	/// as is a group whose key is no number of a group; the original files the first under its null country and writes
	/// the second past its ten.
	/// </summary>
	public static void Read(CGameState state, ClausewitzNode node, CSaveIds ids, CSaveReport report)
	{
		string tag = node.Get("tag")?.Value?.Trim('"') ?? "";
		if (!CCountryTag.TryParse(tag, out CCountryTag owner) || state.Country(owner) is not { } country)
		{
			report.Unread("top", $"{Key}, of no country known: '{tag}'");
			return;
		}
		foreach (var group in country.SelectionGroups)
		{
			group.Clear();
		}
		foreach (ClausewitzNode entry in node.Children)
		{
			if (entry.Key is null or "tag")
			{
				continue;
			}
			// The original takes a key that reads as a whole number and writes back as itself: "3", not "03".
			if (!entry.IsBlock || !int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int number)
				|| number.ToString(CultureInfo.InvariantCulture) != entry.Key || number >= country.SelectionGroups.Length)
			{
				report.Unread("top", $"{Key} of {tag}, '{entry.Key}' is none of the ten groups");
				continue;
			}
			foreach (ClausewitzNode pair in entry.Children)
			{
				if (pair.Key is null && ids.Of(pair) is > 0 and int unit)
				{
					country.SelectionGroups[number].Add(unit);
				}
			}
		}
	}
}
