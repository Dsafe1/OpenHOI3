using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Script;

/// <summary>
/// The conditions an enhanced game's files may use beyond the original's (<see cref="CTriggerKeywords"/>), and the one of
/// the original's they may write another way: <c>docs/mechanics/triggers.md</c>, section 9. In any other game the names
/// and the keys are unknown, as they are to the original.
/// </summary>
public static class COwnTriggerKeywords
{
	private static readonly CArgumentRule Text = new(EArgumentForm.Text);
	private static readonly CArgumentRule NumberOrVariable = new(EArgumentForm.NumberOrVariable);

	private static readonly Dictionary<string, CArgumentRule> Rules = new(StringComparer.OrdinalIgnoreCase)
	{
		["check_variable"] = new CArgumentRule(EArgumentForm.Block, block: new CBlockRule()
			.With("which", Text).With("value", NumberOrVariable).With("min", NumberOrVariable).With("max", NumberOrVariable)
			.Needs("which").Needs("value", "min", "max")),
		["lost_unit"] = Text,
	};

	public static IReadOnlyDictionary<string, CArgumentRule> All => Rules;

	/// <summary>The rule of an enhanced game's own for a key, or null where the original's holds.</summary>
	public static CArgumentRule? Find(string keyword) => Rules.GetValueOrDefault(keyword);
}
