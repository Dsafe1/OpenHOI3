using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Script;

/// <summary>
/// The <c>trigger</c> of each block of an enhanced game's <c>common/openhoi/technology_conditions.txt</c>, read as script
/// onto the technology once everything it may name is loaded: what must hold for the country for the block's unit
/// effects to count, asked as a technology's <c>allow</c> is, of the country alone
/// (<see cref="Definitions.CTechnologyConditionReader"/>; <c>docs/mechanics/research.md</c>, section 12).
/// </summary>
public static class CTechnologyConditionTriggerReader
{
	public static void Read(CDirectorySettings directories, CGameState state, CScriptContext context)
	{
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return;
		}
		string path = directories.Resolve(Definitions.CTechnologyConditionReader.File);
		if (!File.Exists(path))
		{
			return;
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		ReadText(Encoding.Latin1.GetString(File.ReadAllBytes(path)), state, context);
	}

	/// <summary>
	/// Each block's <c>trigger</c>, read once and given to every technology whose condition the figures' reader took from
	/// that block - the technology's own, or one several share. Only the trigger is read here: a shared block's list of
	/// bare names is not script, and the figures' reader has already said what is wrong with it.
	/// </summary>
	public static void ReadText(string text, CGameState state, CScriptContext context)
	{
		var byBlock = new Dictionary<string, List<CTechnology>>(StringComparer.OrdinalIgnoreCase);
		foreach (CTechnology technology in state.Technologies.Values)
		{
			if (technology.ConditionalTypes.Count > 0 && technology.UnitConditionBlock.Length > 0)
			{
				if (!byBlock.TryGetValue(technology.UnitConditionBlock, out List<CTechnology>? list))
				{
					byBlock[technology.UnitConditionBlock] = list = new List<CTechnology>();
				}
				list.Add(technology);
			}
		}
		CScriptNode root = CScriptParser.Parse(text, new CScriptProblems());
		foreach (CScriptNode block in root.Children)
		{
			if (!block.IsBlock || !byBlock.TryGetValue(block.Key, out List<CTechnology>? technologies))
			{
				continue;
			}
			foreach (CScriptNode entry in block.Children)
			{
				if (entry.KeyIs("trigger") && CEventReader.Block(entry, context))
				{
					CTrigger condition = CTrigger.All();
					CTriggerReader.ReadInto(condition, entry, context);
					foreach (CTechnology technology in technologies)
					{
						technology.UnitCondition = condition;
					}
				}
			}
		}
	}
}
