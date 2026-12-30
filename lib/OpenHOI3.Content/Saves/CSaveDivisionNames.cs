using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Content.Saves;

/// <summary>
/// A player's own names for the divisions of his designs in an enhanced game's save, both ways
/// (<c>docs/mechanics/savegame.md</c>, section 37): one block of ours in the country's, with the text of each template that
/// has one, by its place counted from nought, and the count of each text. A country with neither writes nothing, and a
/// faithful game never writes the block. What a line of the queue is named by is a key of the line's
/// (<see cref="CSaveLines.NameSchemeKey"/>).
/// </summary>
public static class CSaveDivisionNames
{
	public const string Key = "openhoi_division_names";

	private const string Template = "template";
	private const string Counter = "counter";
	private const string Place = "place";
	private const string Names = "names";
	private const string Next = "next";

	public static void Write(CSaveTextWriter writer, CGameState state, CCountry country)
	{
		if (!state.Rules.Enhanced
			|| (country.DivisionNameCounters.Count == 0 && country.Templates.All(template => template.NameScheme.Length == 0)))
		{
			return;
		}
		writer.Begin(Key);
		for (int place = 0; place < country.Templates.Count; place++)
		{
			if (country.Templates[place].NameScheme.Length == 0)
			{
				continue;
			}
			writer.Begin(Template);
			writer.Int(Place, place);
			writer.Quoted(Names, country.Templates[place].NameScheme);
			writer.End();
		}
		foreach ((string scheme, int next) in country.DivisionNameCounters)
		{
			writer.Begin(Counter);
			writer.Quoted(Names, scheme);
			writer.Int(Next, next);
			writer.End();
		}
		writer.End();
	}

	/// <summary>Read once the country's templates are, which a save has in the place of its file's.</summary>
	public static void Read(CCountry country, ClausewitzNode node, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Warn;
		country.DivisionNameCounters.Clear();
		foreach (ClausewitzNode entry in node.Get(Key)?.Children ?? new List<ClausewitzNode>())
		{
			string scheme = CDivisionNames.Clean(entry.Get(Names)?.Value?.Trim('"'));
			long place = CSaveValues.Whole(entry, Place);
			if (entry.Key == Template && place >= 0 && place < country.Templates.Count)
			{
				country.Templates[(int)place].NameScheme = scheme;
			}
			else if (entry.Key == Counter && scheme.Length > 0)
			{
				country.DivisionNameCounters[scheme] = (int)Math.Clamp(CSaveValues.Whole(entry, Next), 1, CDivisionNames.MostNumber);
			}
			else
			{
				warn($"save: {country.Tag}'s '{Key}' holds an entry that is no template of the country's and no count; left out");
			}
		}
	}
}
