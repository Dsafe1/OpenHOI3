using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>common/openhoi_prepared_fronts.txt</c>, the file of ours by which a mod has the AI line up along a border
/// before a war, or keep fewer divisions there (<see cref="CPreparedFront"/>; <c>docs/mechanics/moving.md</c>, section
/// 11.8). Read in an enhanced game alone; the original never opens it. What it may say:
/// <code>
/// weserubung = {
///     facing = denmark_south_jylland     # a region of map/region.txt, a province's id or a country's tag, a line each
///     trigger = { tag = GER }            # asked of the country that lines up
///     min_divisions = 20                 # at least so many along the whole of it
///     max_divisions = 40                 # and it counts for no more than so many
///     from_allies = yes                  # its faction members' borders count too, at war or at peace
///     count_allies = yes                 # and the divisions of those at war beside it fill its places there
/// }
/// </code>
/// Anything else is reported.
/// </summary>
public static class CPreparedFrontReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_prepared_fronts.txt";

	/// <summary>A region or a province across the border, or a country by its tag: all it holds there.</summary>
	public const string FacingKey = "facing";

	/// <summary>The conditions, asked of the country that lines up.</summary>
	public const string TriggerKey = "trigger";

	/// <summary>The fewest divisions wanted along the whole of it.</summary>
	public const string LeastKey = "min_divisions";

	/// <summary>The most divisions the whole of it counts for.</summary>
	public const string MostKey = "max_divisions";

	/// <summary>Whether the borders of its faction members that nobody plays count too; no where it is not said.</summary>
	public const string AlliesKey = "from_allies";

	/// <summary>Whether allies' divisions fill its places along such a front too; no where it is not said.</summary>
	public const string CountAlliesKey = "count_allies";

	public static List<CPreparedFront> Read(CDirectorySettings directories, CGameState state, CScriptContext context)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
		{
			return new List<CPreparedFront>();
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		return ReadFile(CScriptParser.ParseFile(path, context.Problems), state, context);
	}

	public static List<CPreparedFront> ReadFile(CScriptNode root, CGameState state, CScriptContext context)
	{
		var read = new List<CPreparedFront>();
		foreach (CScriptNode node in root.Children)
		{
			if (!CEventReader.Block(node, context))
			{
				continue;
			}
			CPreparedFront front = ReadOne(node, state, context);
			if (front.Provinces.Count == 0 && front.Holders.Count == 0)
			{
				context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' names no province with {FacingKey} and is left out");
			}
			else if (front.MinDivisions <= 0 && front.MaxDivisions <= 0)
			{
				context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' has neither {LeastKey} nor {MostKey} and is left out");
			}
			else if (front.MaxDivisions > 0 && front.MaxDivisions < front.MinDivisions)
			{
				context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' has a {MostKey} under its {LeastKey} and is left out");
			}
			else
			{
				if (front.CountAllies && !front.FromAllies)
				{
					context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' has {CountAlliesKey} without {AlliesKey}, where it does nothing");
				}
				read.Add(front);
			}
		}
		return read;
	}

	private static CPreparedFront ReadOne(CScriptNode node, CGameState state, CScriptContext context)
	{
		var front = new CPreparedFront(node.Key);
		foreach (CScriptNode child in node.Children)
		{
			if (child.KeyIs(FacingKey))
			{
				if (CEventReader.Text(child, context) is { } place)
				{
					// A region first, so that one named like a tag is still a region.
					if (!state.Regions.Any(region => region.Name == place) && CCountryTag.TryParse(place, out CCountryTag tag)
						&& state.Country(tag) is not null)
					{
						if (!front.Holders.Contains(tag))
						{
							front.Holders.Add(tag);
						}
					}
					else
					{
						CQuietFrontReader.AddPlace(front.Provinces, place, child.Line, state, context);
					}
				}
			}
			else if (child.KeyIs(TriggerKey))
			{
				if (CEventReader.Block(child, context))
				{
					CTriggerReader.ReadInto(front.Trigger, child, context);
				}
			}
			else if (child.KeyIs(AlliesKey))
			{
				front.FromAllies = IsYes(child, context);
			}
			else if (child.KeyIs(CountAlliesKey))
			{
				front.CountAllies = IsYes(child, context);
			}
			else if (child.KeyIs(LeastKey))
			{
				if (CEventReader.Text(child, context) is { } least)
				{
					front.MinDivisions = CArgumentReader.Whole(child, least, context.Problems);
				}
			}
			else if (child.KeyIs(MostKey))
			{
				if (CEventReader.Text(child, context) is { } most)
				{
					front.MaxDivisions = CArgumentReader.Whole(child, most, context.Problems);
				}
			}
			else
			{
				context.Problems.Add(EScriptProblem.UnknownKey, child.Line, $"'{child.Key}' is not a key of a prepared front");
			}
		}
		return front;
	}

	private static bool IsYes(CScriptNode node, CScriptContext context)
	{
		if (CEventReader.Text(node, context) is not { } text)
		{
			return false;
		}
		bool yes = text.Equals("yes", StringComparison.OrdinalIgnoreCase);
		if (!yes && !text.Equals("no", StringComparison.OrdinalIgnoreCase))
		{
			context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key} = {text}' is neither yes nor no and is read as no");
		}
		return yes;
	}
}
