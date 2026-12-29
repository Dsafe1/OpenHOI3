using System.Collections.Generic;
using System.IO;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads the decisions of every file in <c>decisions/</c>, layered: <c>docs/mechanics/script.md</c>,
/// section 8. An enhanced game also reads <see cref="CategoryKey"/> in a decision's block, the category of the
/// decision list it is filed under, and <see cref="TargetKey"/>, the countries it is offered against; a faithful game
/// reports either as any key a decision does not have.
/// </summary>
public static class CDecisionReader
{
	/// <summary>The key of ours naming a decision's category, read in an enhanced game only.</summary>
	public const string CategoryKey = "openhoi_category";

	/// <summary>The block of ours saying which countries a decision may be taken against, read in an enhanced game only.</summary>
	public const string TargetKey = "target";

	public static List<CDecision> ReadAll(CDirectorySettings directories, CScriptContext context, bool enhanced = false)
	{
		var decisions = new List<CDecision>();
		foreach (string path in directories.ListFiles("decisions", "*.txt"))
		{
			context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
			ReadFile(CScriptParser.ParseFile(path, context.Problems), decisions, context, enhanced);
		}
		return decisions;
	}

	/// <summary>One file's decisions, appended. A group the original does not know abandons the rest.</summary>
	public static void ReadFile(CScriptNode root, List<CDecision> decisions, CScriptContext context,
		bool enhanced = false)
	{
		foreach (CScriptNode group in root.Children)
		{
			EDecisionGroup kind;
			if (group.KeyIs("diplomatic_decisions"))
			{
				kind = EDecisionGroup.Diplomatic;
			}
			else if (group.KeyIs("political_decisions"))
			{
				kind = EDecisionGroup.Political;
			}
			else
			{
				context.Problems.Add(EScriptProblem.UnknownKey, group.Line,
					$"'{group.Key}' is no group of decisions; the original reads nothing more of this file");
				return;
			}
			if (!CEventReader.Block(group, context))
			{
				continue;
			}
			foreach (CScriptNode node in group.Children)
			{
				if (CEventReader.Block(node, context))
				{
					decisions.Add(Read(node, kind, context, enhanced));
				}
			}
		}
	}

	private static CDecision Read(CScriptNode node, EDecisionGroup group, CScriptContext context, bool enhanced)
	{
		var read = new CDecision(node.Key, group, context.Problems.File, node.Line);
		foreach (CScriptNode entry in node.Children)
		{
			if (entry.KeyIs(CategoryKey))
			{
				if (!enhanced)
				{
					context.Problems.Add(EScriptProblem.UnknownKey, entry.Line,
						$"'{CategoryKey}' is read in an enhanced game alone, and no layer has {Rules.CRulesReader.FileName}: it was ignored");
					continue;
				}
				if (!entry.IsBlock && !string.IsNullOrWhiteSpace(entry.Value))
				{
					read.Category = entry.Value.Trim();
				}
				else
				{
					context.Problems.Add(EScriptProblem.WrongShape, entry.Line,
						$"'{CategoryKey}' takes a single category id; ignored");
				}
				continue;
			}
			if (enhanced && !entry.KeyQuoted && entry.KeyIs(TargetKey))
			{
				ReadTarget(read, entry, context);
				continue;
			}
			switch (entry.KeyQuoted ? "" : entry.Key.ToLowerInvariant())
			{
				case "potential":
					if (CEventReader.Block(entry, context))
					{
						CTriggerReader.ReadInto(read.Potential, entry, context);
					}
					break;
				case "allow":
					if (CEventReader.Block(entry, context))
					{
						CTriggerReader.ReadInto(read.Allow, entry, context);
					}
					break;
				case "effect":
					if (CEventReader.Block(entry, context))
					{
						CEffectReader.ReadInto(read.Effects, entry, context);
					}
					break;
				case "ai_will_do":
					CMeanTimeToHappenReader.Read(entry, read.AiWillDo, context, aiChance: false);
					break;
				case "major":
					read.Major = CEventReader.Yes(entry, context);
					break;
				default:
					context.Problems.Add(EScriptProblem.UnknownKey, entry.Line,
						$"'{entry.Key}' is not a key of a decision; the original drops it");
					break;
			}
		}
		return read;
	}

	/// <summary><c>target = { limit = { conditions } }</c>, asked of each other country (<see cref="CDecision.Target"/>).</summary>
	private static void ReadTarget(CDecision read, CScriptNode node, CScriptContext context)
	{
		if (!CEventReader.Block(node, context))
		{
			return;
		}
		read.Target ??= CTrigger.All();
		bool limited = false;
		foreach (CScriptNode entry in node.Children)
		{
			if (entry.KeyQuoted || !entry.KeyIs("limit"))
			{
				context.Problems.Add(EScriptProblem.UnknownKey, entry.Line,
					$"'{entry.Key}' is not a key of '{TargetKey}', whose conditions go in its limit = {{ }}; it was dropped");
			}
			else if (CEventReader.Block(entry, context))
			{
				limited = true;
				CTriggerReader.ReadInto(read.Target, entry, context);
			}
		}
		if (!limited)
		{
			context.Problems.Add(EScriptProblem.WrongShape, node.Line,
				$"'{TargetKey}' has no 'limit', so {read.Name} is offered against every other country");
		}
	}
}
