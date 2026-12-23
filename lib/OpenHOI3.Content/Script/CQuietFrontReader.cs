using System.Collections.Generic;
using System.Globalization;
using System.IO;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>common/openhoi_quiet_fronts.txt</c>, the file of ours by which a mod keeps the AI from attacking into a stretch
/// of front for a time (<see cref="CQuietFront"/>; <c>docs/mechanics/moving.md</c>, section 11.7). Read in an enhanced game
/// alone; the original never opens it. What it may say:
/// <code>
/// maginot_line = {
///     no_attack_into = france_alsace     # a region of map/region.txt or a province's id, a line each
///     no_attack_into = 2684
///     trigger = { faction = axis }       # asked of the country that would attack
///     unless_defenders_below = 10        # open while fewer enemy divisions stand there
///     max_divisions = 4                  # the most the country lines up in a province facing it, the rest in reserve
/// }
/// </code>
/// Anything else is reported.
/// </summary>
public static class CQuietFrontReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_quiet_fronts.txt";

	/// <summary>A region or a province the AI is kept out of.</summary>
	public const string IntoKey = "no_attack_into";

	/// <summary>The conditions, asked of the attacking country.</summary>
	public const string TriggerKey = "trigger";

	/// <summary>The enemy divisions under which the front is open all the same.</summary>
	public const string UnlessKey = "unless_defenders_below";

	/// <summary>The most divisions lined up in a province that faces the front.</summary>
	public const string MostKey = "max_divisions";

	public static List<CQuietFront> Read(CDirectorySettings directories, CGameState state, CScriptContext context)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
		{
			return new List<CQuietFront>();
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		return ReadFile(CScriptParser.ParseFile(path, context.Problems), state, context);
	}

	public static List<CQuietFront> ReadFile(CScriptNode root, CGameState state, CScriptContext context)
	{
		var read = new List<CQuietFront>();
		foreach (CScriptNode node in root.Children)
		{
			if (!CEventReader.Block(node, context))
			{
				continue;
			}
			CQuietFront front = ReadOne(node, state, context);
			if (front.Provinces.Count > 0)
			{
				read.Add(front);
			}
			else
			{
				context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' names no province with {IntoKey} and is left out");
			}
		}
		return read;
	}

	private static CQuietFront ReadOne(CScriptNode node, CGameState state, CScriptContext context)
	{
		var front = new CQuietFront(node.Key);
		foreach (CScriptNode child in node.Children)
		{
			if (child.KeyIs(IntoKey))
			{
				if (CEventReader.Text(child, context) is { } place)
				{
					AddPlace(front.Provinces, place, child.Line, state, context);
				}
			}
			else if (child.KeyIs(TriggerKey))
			{
				if (CEventReader.Block(child, context))
				{
					CTriggerReader.ReadInto(front.Trigger, child, context);
				}
			}
			else if (child.KeyIs(UnlessKey))
			{
				if (CEventReader.Text(child, context) is { } figure)
				{
					front.UnlessDefendersBelow = CArgumentReader.Whole(child, figure, context.Problems);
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
				context.Problems.Add(EScriptProblem.UnknownKey, child.Line, $"'{child.Key}' is not a key of a quiet front");
			}
		}
		return front;
	}

	/// <summary>A region's land provinces, or the one with the id, put on the list once each; anything else is reported.</summary>
	internal static void AddPlace(List<int> provinces, string place, int line, CGameState state, CScriptContext context)
	{
		if (int.TryParse(place, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
		{
			if (id > 0 && id < state.Provinces.Count && !state.Province(id).IsSea)
			{
				Add(provinces, id);
			}
			else
			{
				context.Problems.Add(EScriptProblem.UnknownName, line, $"no land province has the id {id}");
			}
			return;
		}
		foreach (CRegion region in state.Regions)
		{
			if (region.Name.Equals(place, System.StringComparison.Ordinal))
			{
				foreach (int province in region.Provinces)
				{
					Add(provinces, province);
				}
				return;
			}
		}
		context.Problems.Add(EScriptProblem.UnknownName, line, $"no region is named '{place}'");
	}

	private static void Add(List<int> provinces, int province)
	{
		if (!provinces.Contains(province))
		{
			provinces.Add(province);
		}
	}
}
