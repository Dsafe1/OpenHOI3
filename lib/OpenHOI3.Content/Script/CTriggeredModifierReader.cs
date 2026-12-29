using System.Collections.Generic;
using System.IO;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>common/triggered_modifiers.txt</c>: a block an entry, with its <c>potential</c> and <c>trigger</c>
/// conditions, asked in a country's scope, and its <c>icon</c>; every other key is a kind of modifier with its number,
/// one that is not a number is reported, and one that is no kind (<see cref="CModifierKeys"/>) is reported and dropped,
/// as the original logs and drops it. An enhanced game's entry may name a variable, <see cref="ScaleKey"/>, and give a kind
/// a block of points instead of a number (<see cref="CModifierCurve"/>). See <c>docs/mechanics/modifiers.md</c>, sections 2,
/// 5 and 5.1.
/// </summary>
public static class CTriggeredModifierReader
{
	public const string File = "common/triggered_modifiers.txt";

	/// <summary>The key of ours naming the variable an entry's curves go by, read in an enhanced game only.</summary>
	public const string ScaleKey = "scale_by";

	/// <param name="kinds">The kinds of modifier the file may name; none for the engine's and the missions' alone.</param>
	public static List<CTriggeredModifier> Read(CDirectorySettings directories, CScriptContext context,
		CModifierKeys? kinds = null)
	{
		var read = new List<CTriggeredModifier>();
		string path = directories.Resolve(File);
		if (!System.IO.File.Exists(path))
		{
			return read;
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		ReadFile(CScriptParser.ParseFile(path, context.Problems), read, context, kinds);
		return read;
	}

	public static void ReadFile(CScriptNode root, List<CTriggeredModifier> read, CScriptContext context,
		CModifierKeys? kinds = null)
	{
		kinds ??= CModifierKeys.WithoutFactions;
		foreach (CScriptNode node in root.Children)
		{
			if (CEventReader.Block(node, context))
			{
				read.Add(ReadOne(node, context, kinds));
			}
		}
	}

	private static CTriggeredModifier ReadOne(CScriptNode node, CScriptContext context, CModifierKeys kinds)
	{
		var entry = new CTriggeredModifier(node.Key);
		foreach (CScriptNode child in node.Children)
		{
			if (context.Enhanced && !child.KeyQuoted && child.KeyIs(ScaleKey))
			{
				if (CEventReader.Scalar(child, context) is { } variable)
				{
					entry.ScaleBy = variable.Text;
				}
				continue;
			}
			switch (child.KeyQuoted ? "" : child.Key.ToLowerInvariant())
			{
				case "potential":
					if (CEventReader.Block(child, context))
					{
						CTriggerReader.ReadInto(entry.Potential, child, context);
					}
					break;
				case "trigger":
					if (CEventReader.Block(child, context))
					{
						CTriggerReader.ReadInto(entry.Trigger, child, context);
					}
					break;
				case "icon":
					if (CEventReader.Scalar(child, context) is { } icon)
					{
						entry.Icon = CArgumentReader.Whole(child, icon.Text, context.Problems);
					}
					break;
				default:
					// A quoted key is never a keyword, so it is no kind either.
					if (child.KeyQuoted || !kinds.Contains(child.Key))
					{
						context.Problems.Add(EScriptProblem.UnknownKey, child.Line,
							$"'{child.Key}' is no kind of modifier; the original logs 'unknown modifier' and drops it");
					}
					else if (entry.Curves.Exists(curve => SameKind(curve.Kind, child.Key))
						|| child.IsBlock && context.Enhanced && Gives(entry, child.Key))
					{
						context.Problems.Add(EScriptProblem.Structure, child.Line,
							$"{entry.Name} gives '{child.Key}' again, and one of the two goes with a variable; the first stands");
					}
					else if (child.IsBlock && context.Enhanced)
					{
						if (Curve(child, context) is { } curve)
						{
							entry.Curves.Add(curve);
						}
					}
					else if (child.IsBlock)
					{
						context.Problems.Add(EScriptProblem.WrongShape, child.Line,
							$"'{child.Key}' is not a key of a triggered modifier, and a modifier takes a number; the original drops it");
					}
					else
					{
						// A key written twice keeps the last value, as a building's modifier does.
						entry.Modifier.Set(child.Key, CArgumentReader.Number(child, child.Value ?? "", context.Problems));
					}
					break;
			}
		}
		if (entry.Curves.Count > 0 && entry.ScaleBy.Length == 0)
		{
			context.Problems.Add(EScriptProblem.WrongShape, node.Line,
				$"{entry.Name} has values that go with a variable and no '{ScaleKey}' naming it, so they stay at 0's");
		}
		else if (entry.Curves.Count == 0 && entry.ScaleBy.Length > 0)
		{
			context.Problems.Add(EScriptProblem.WrongShape, node.Line,
				$"{entry.Name} has '{ScaleKey} = {entry.ScaleBy}' and no value that goes with it: one is written kind = {{ 1 = 0.05 10 = 0.2 }}");
		}
		return entry;
	}

	/// <summary><c>kind = { at = value ... }</c>: a point an entry. One that is no point, or a second of one figure, is dropped.</summary>
	private static CModifierCurve? Curve(CScriptNode node, CScriptContext context)
	{
		var points = new List<(CFixedPoint At, CFixedPoint Value)>();
		foreach (CScriptNode point in node.Children)
		{
			if (point.IsBlock || !CFixedPoint.TryParse(point.Key, out CFixedPoint at) || !CFixedPoint.TryParse(point.Value ?? "", out CFixedPoint value))
			{
				context.Problems.Add(EScriptProblem.WrongShape, point.Line,
					$"'{point}' in {node.Key} is not a figure of the variable's and the value there, as 10 = 0.2 is; it was dropped");
			}
			else if (points.Exists(other => other.At == at))
			{
				context.Problems.Add(EScriptProblem.Structure, point.Line,
					$"{node.Key} gives a value at {point.Key} again; the first stands");
			}
			else
			{
				points.Add((at, value));
			}
		}
		if (points.Count == 0)
		{
			context.Problems.Add(EScriptProblem.WrongShape, node.Line, $"'{node.Key}' has no points, so it gives nothing");
			return null;
		}
		return new CModifierCurve(node.Key, points);
	}

	private static bool Gives(CTriggeredModifier entry, string kind)
	{
		foreach (string given in entry.Modifier.Values.Keys)
		{
			if (SameKind(given, kind))
			{
				return true;
			}
		}
		return false;
	}

	private static bool SameKind(string one, string other) => one.Equals(other, System.StringComparison.OrdinalIgnoreCase);
}
