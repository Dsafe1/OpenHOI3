using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Content.Script;

/// <summary>
/// Reads <c>common/openhoi_released_armies.txt</c>, the file of ours by which a mod says what army a released country is
/// given (<see cref="CReleasedArmies"/>; <c>docs/mechanics/rebels.md</c>, section 12.1). Read in an enhanced game alone;
/// the original never opens it. What it may say:
/// <code>
/// default = {
///     cause = rebels                             # only for a country rebels free
///     trigger = { NOT = { tag = PAP } }          # asked of the released country, FROM the former owner
///     division = { template = generic_infantry weight = 3 }
///     division = { brigade = militia_brigade brigade = militia_brigade }
///     min_divisions = 1
///     max_divisions = 6                          # 0: no army
///     strength = 0.5
///     officers = 1                               # of what its units call for
///     technology = yes
/// }
/// </code>
/// Anything else is reported.
/// </summary>
public static class CReleasedArmyReader
{
	/// <summary>The file, relative to a layer.</summary>
	public const string FileName = "common/openhoi_released_armies.txt";

	/// <summary>What frees the country; <see cref="Rebels"/> is the one there is.</summary>
	public const string CauseKey = "cause";
	public const string Rebels = "rebels";
	public const string TriggerKey = "trigger";
	public const string DivisionKey = "division";
	public const string TemplateKey = "template";
	public const string BrigadeKey = "brigade";
	public const string WeightKey = "weight";
	public const string LeastKey = "min_divisions";
	public const string MostKey = "max_divisions";
	public const string StrengthKey = "strength";
	public const string OfficersKey = "officers";
	public const string TechnologyKey = "technology";

	/// <summary>The most of <see cref="OfficersKey"/>: well over any use, and under a percentage written for a share.</summary>
	public const int MostOfficers = 2;

	public static List<CReleasedArmyEntry> Read(CDirectorySettings directories, CGameState state, CScriptContext context)
	{
		string path = directories.Resolve(FileName);
		if (!File.Exists(path))
		{
			return new List<CReleasedArmyEntry>();
		}
		context.Problems.File = Path.GetRelativePath(directories.GameRoot, path).Replace('\\', '/');
		return ReadFile(CScriptParser.ParseFile(path, context.Problems), state, context);
	}

	public static List<CReleasedArmyEntry> ReadFile(CScriptNode root, CGameState state, CScriptContext context)
	{
		var read = new List<CReleasedArmyEntry>();
		foreach (CScriptNode node in root.Children)
		{
			if (!CEventReader.Block(node, context))
			{
				continue;
			}
			// One left out would hand its countries to the next entry, or to the original's rule.
			if (ReadOne(node, state, context) is not { } entry)
			{
				Report(node, $"'{node.Key}' has a {CauseKey} that is not known and is left out", context);
			}
			else if (entry.Divisions.Count == 0 && entry.MaxDivisions != 0)
			{
				Report(node, $"'{node.Key}' has no {DivisionKey} and no '{MostKey} = 0', and is left out", context);
			}
			else if (entry.MaxDivisions is { } most && most != 0 && most < entry.MinDivisions)
			{
				Report(node, $"'{node.Key}' has a {MostKey} under its {LeastKey} and is left out", context);
			}
			else
			{
				read.Add(entry);
			}
		}
		return read;
	}

	private static CReleasedArmyEntry? ReadOne(CScriptNode node, CGameState state, CScriptContext context)
	{
		var entry = new CReleasedArmyEntry(node.Key);
		bool known = true;
		foreach (CScriptNode child in node.Children)
		{
			if (child.KeyIs(TriggerKey))
			{
				if (CEventReader.Block(child, context))
				{
					CTriggerReader.ReadInto(entry.Trigger, child, context);
				}
			}
			else if (child.KeyIs(DivisionKey))
			{
				if (CEventReader.Block(child, context) && ReadDivision(child, state, context) is { } division)
				{
					entry.Divisions.Add(division);
				}
			}
			else if (child.KeyIs(CauseKey))
			{
				entry.RebelsOnly = CEventReader.Text(child, context) is { } cause && cause.Equals(Rebels, StringComparison.OrdinalIgnoreCase);
				known &= entry.RebelsOnly;
			}
			else if (child.KeyIs(LeastKey))
			{
				entry.MinDivisions = Count(child, context) ?? 0;
			}
			else if (child.KeyIs(MostKey))
			{
				entry.MaxDivisions = Count(child, context);
			}
			else if (child.KeyIs(StrengthKey))
			{
				if (CEventReader.Text(child, context) is { } text)
				{
					CFixedPoint share = CArgumentReader.Number(child, text, context.Problems);
					if (share > CFixedPoint.Zero && share <= CFixedPoint.One)
					{
						entry.Strength = share;
					}
					else
					{
						Report(child, $"'{child.Key} = {text}' is not a share above 0 and up to 1, and is read as 1", context);
					}
				}
			}
			else if (child.KeyIs(OfficersKey))
			{
				if (CEventReader.Text(child, context) is { } text)
				{
					CFixedPoint share = CArgumentReader.Number(child, text, context.Problems);
					if (share > CFixedPoint.Zero && share <= CFixedPoint.FromInt(MostOfficers))
					{
						entry.Officers = share;
					}
					else
					{
						Report(child, $"'{child.Key} = {text}' is not a share above 0 and up to {MostOfficers}, and is not read", context);
					}
				}
			}
			else if (child.KeyIs(TechnologyKey))
			{
				if (CEventReader.Text(child, context) is { } answer)
				{
					entry.Technology = answer.Equals("yes", StringComparison.OrdinalIgnoreCase);
					if (!entry.Technology && !answer.Equals("no", StringComparison.OrdinalIgnoreCase))
					{
						Report(child, $"'{child.Key} = {answer}' is neither yes nor no and is read as no", context);
					}
				}
			}
			else
			{
				context.Problems.Add(EScriptProblem.UnknownKey, child.Line, $"'{child.Key}' is not a key of a released army");
			}
		}
		return known ? entry : null;
	}

	/// <summary>A division, or null for one that names nothing that could be raised.</summary>
	private static CReleasedDivision? ReadDivision(CScriptNode node, CGameState state, CScriptContext context)
	{
		var division = new CReleasedDivision();
		foreach (CScriptNode child in node.Children)
		{
			if (CEventReader.Text(child, context) is not { } text)
			{
				continue;
			}
			if (child.KeyIs(TemplateKey))
			{
				if (state.Countries.Any(country => country.Templates.Any(one => one.Name.Equals(text, StringComparison.OrdinalIgnoreCase))))
				{
					division.Template = text;
				}
				else
				{
					context.Problems.Add(EScriptProblem.UnknownName, child.Line, $"'{child.Key} = {text}': no country has a template of that name");
				}
			}
			else if (child.KeyIs(BrigadeKey))
			{
				if (state.SubUnitTypes.TryGetValue(text, out Sim.Units.CSubUnitType? type) && type.Branch == Sim.Units.EUnitBranch.Land)
				{
					division.Brigades.Add(type.Key);
				}
				else
				{
					context.Problems.Add(EScriptProblem.UnknownName, child.Line, $"'{child.Key} = {text}' is no land unit's type");
				}
			}
			else if (child.KeyIs(WeightKey))
			{
				int weight = CArgumentReader.Whole(child, text, context.Problems);
				if (weight < 1)
				{
					Report(child, $"'{child.Key} = {text}' is under 1 and is read as 1", context);
				}
				division.Weight = Math.Max(1, weight);
			}
			else
			{
				context.Problems.Add(EScriptProblem.UnknownKey, child.Line, $"'{child.Key}' is not a key of a released army's division");
			}
		}
		if (division.Template.Length > 0 && division.Brigades.Count > 0)
		{
			Report(node, $"a {DivisionKey} has a {TemplateKey} and a {BrigadeKey}; the template is taken", context);
			division.Brigades.Clear();
		}
		if (division.Template.Length == 0 && division.Brigades.Count == 0)
		{
			Report(node, $"a {DivisionKey} names no {TemplateKey} and no {BrigadeKey} that is known, and is left out", context);
			return null;
		}
		return division;
	}

	/// <summary>A number of divisions; null, and reported, for one under nought.</summary>
	private static int? Count(CScriptNode node, CScriptContext context)
	{
		if (CEventReader.Text(node, context) is not { } text)
		{
			return null;
		}
		int count = CArgumentReader.Whole(node, text, context.Problems);
		if (count >= 0)
		{
			return count;
		}
		Report(node, $"'{node.Key} = {text}' is under nought and is not read", context);
		return null;
	}

	private static void Report(CScriptNode node, string message, CScriptContext context)
	{
		context.Problems.Add(EScriptProblem.WrongShape, node.Line, message);
	}
}
