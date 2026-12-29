using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Script;

/// <summary>
/// The effects an enhanced game's files may use beyond the original's (<see cref="CEffectKeywords"/>), and the few of the
/// original's they may write another way: <c>docs/mechanics/effects.md</c>, section 10. In any other game the names are
/// unknown, as they are to the original.
/// </summary>
public static class COwnEffectKeywords
{
	private static readonly string[] Goods =
		{ "supplies", "fuel", "money", "crude_oil", "metal", "energy", "rare_materials", CDamageEffects.All };

	private static readonly CArgumentRule Text = new(EArgumentForm.Text);
	private static readonly CArgumentRule Yes = new(EArgumentForm.Yes);
	private static readonly CArgumentRule Whole = new(EArgumentForm.Whole);
	private static readonly CArgumentRule Leader = new(EArgumentForm.Whole, words: new[] { CLeaderEffects.All });
	private static readonly CArgumentRule Number = new(EArgumentForm.Number);
	private static readonly CArgumentRule NumberOrVariable = new(EArgumentForm.NumberOrVariable);

	private static readonly Dictionary<string, CArgumentRule> Rules = Build();

	/// <summary>The two of the original's that fire an event, written as a block.</summary>
	private static readonly CArgumentRule EventBlock = Own(new CBlockRule()
		.With("id", new CArgumentRule(EArgumentForm.Event))
		.With("days", Whole)
		.Needs("id"));

	public static IReadOnlyDictionary<string, CArgumentRule> All => Rules;

	/// <summary>The rule of an enhanced game's own for a key, or null where the original's holds.</summary>
	public static CArgumentRule? Find(string keyword, bool asBlock)
	{
		if (asBlock && (keyword.Equals("country_event", StringComparison.OrdinalIgnoreCase)
			|| keyword.Equals("province_event", StringComparison.OrdinalIgnoreCase)))
		{
			return EventBlock;
		}
		return Rules.GetValueOrDefault(keyword);
	}

	/// <summary>Whether a keyword gives the variable its <c>which</c> names a value.</summary>
	public static bool SetsVariable(string keyword)
	{
		return keyword is "set_variable" or "change_variable" or "count_buildings";
	}

	private static Dictionary<string, CArgumentRule> Build()
	{
		var rules = new Dictionary<string, CArgumentRule>(StringComparer.OrdinalIgnoreCase);
		void Add(CArgumentRule rule, params string[] keywords)
		{
			foreach (string keyword in keywords)
			{
				rules.Add(keyword, rule);
			}
		}

		// The flow of a script, and its arithmetic.
		Add(Own(new CBlockRule { TakesChildren = true, TakesLimit = true, TakesElse = true }), "if");
		Add(Own(new CBlockRule().With("which", Text).With("value", NumberOrVariable).Needs("which").Needs("value")),
			"set_variable", "change_variable", "multiply_variable");
		Add(Own(new CBlockRule().With("which", Text).With("min", NumberOrVariable).With("max", NumberOrVariable)
			.Needs("which").Needs("min", "max")), "cap_variable");
		Add(Own(new CBlockRule { TakesLimit = true }.With("which", Text)
			.With("building", new CArgumentRule(EArgumentForm.Name, EScriptName.Building)).Needs("which").Needs("building")),
			"count_buildings");

		// Provinces and stockpiles.
		Add(Own(new CBlockRule()
			.With("building", new CArgumentRule(EArgumentForm.Name, EScriptName.Building, new[] { CDamageEffects.All }))
			.With("damage", Number).With("share", Number).Needs("building").Needs("damage", "share")), "damage_building");
		Add(Own(new CBlockRule().With("resource", new CArgumentRule(EArgumentForm.Word, words: Goods)).With("share", Number)
			.Needs("resource").Needs("share")), "damage_stockpile");

		// Units.
		Add(Own(new CBlockRule().With("strength", Number).With("organisation", Number).Needs("strength", "organisation")), "damage_units");
		Add(Text, "remove_unit");
		var unitType = new CArgumentRule(EArgumentForm.Name, EScriptName.UnitType);
		Add(Own(new CBlockRule().With("name", Text).With("type", unitType).With("new_name", Text).With("strength", Number)
			.With("organisation", Number).Needs("name").Needs("type")), "convert_brigade");
		Add(Own(new CBlockRule().With("name", Text).With("type", unitType).With("new_name", Text).With("progress", Number)
			.Needs("name").Needs("type")), "upgrade_brigade");

		// A country and its leaders.
		Add(Own(new CBlockRule().With("name", new CArgumentRule(EArgumentForm.Name, EScriptName.Technology))
			.With("level", NumberOrVariable).Needs("name").Needs("level")), "set_technology");
		Add(Own(new CBlockRule().With("leader", Leader).With("trait", new CArgumentRule(EArgumentForm.Name, EScriptName.Trait))
			.With("include_inactive", Yes).Needs("leader").Needs("trait")), "add_leader_trait", "remove_leader_trait");
		Add(Own(new CBlockRule().With("leader", Leader).With("value", Whole)
			.With("include_inactive", Yes).Needs("leader").Needs("value")), "change_leader_skill");
		Add(new CArgumentRule(EArgumentForm.Name, EScriptName.Law), "change_law");
		Add(Number, "add_nukes");
		Add(Own(new CBlockRule().With("transports", Whole).With("escorts", Whole).Needs("transports", "escorts")), "add_convoys");
		return rules;
	}

	private static CArgumentRule Own(CBlockRule block)
	{
		return new CArgumentRule(EArgumentForm.Block, block: block);
	}
}
