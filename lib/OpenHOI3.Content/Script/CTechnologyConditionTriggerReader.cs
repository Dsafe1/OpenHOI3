using System;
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

	public static void ReadText(string text, CGameState state, CScriptContext context)
	{
		CScriptNode root = CScriptParser.Parse(text, new CScriptProblems());
		foreach (CScriptNode technologyNode in root.Children)
		{
			if (!technologyNode.IsBlock || !state.Technologies.TryGetValue(technologyNode.Key, out CTechnology? technology)
				|| technology.ConditionalTypes.Count == 0)
			{
				continue;
			}
			foreach (CScriptNode entry in technologyNode.Children)
			{
				if (entry.KeyIs("trigger") && CEventReader.Block(entry, context))
				{
					technology.UnitCondition ??= CTrigger.All();
					CTriggerReader.ReadInto(technology.UnitCondition, entry, context);
				}
			}
		}
	}
}
