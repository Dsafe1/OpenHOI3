using System;
using System.Collections.Generic;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// The Wiki's own words for the effect lines whose original words leave a reader guessing, where
/// <see cref="CScriptWords.Prose"/> is given (<c>docs/mechanics/wiki.md</c>, section 4, <i>Event</i>). The game's tooltips
/// keep the original's: a loss with its minus inside "loses" ("Germany loses -10 in neutrality."), a figure of the
/// country's own with no country named ("Gain 5 in dissent."), the threat on "ALL", and a region's effects, which the
/// original words in no province and the Wiki otherwise writes as the script writes them ("Sudetenland: add_core = this").
/// Here a loss is told by how much, the country is named, "every country" stands for ALL, and a region's provinces given
/// to a country are said in words. Each line is null where the original's stands.
/// </summary>
public static class CEffectProse
{
	/// <summary>An effect's line in the Wiki's words, or null for the original's.</summary>
	public static string? Line(CScriptWords words, CEffect effect, CEventScope scope, string group)
	{
		CScriptArgument value = effect.Argument;
		CFixedPoint amount = value.Amount;
		CFixedPoint much = new(Math.Abs(amount.Raw));
		string us = words.Country(scope.Country);
		switch (effect.Kind)
		{
			case EEffectKind.Building:
				return Building(words, effect, scope);
			case EEffectKind.Technology:
				return words.T("TECH_INVEST", ("TECH", words.Nested(words.Localise(effect.Key))),
					("DIRECTION", words.Nested(words.Localise(amount.Raw < 0 ? "LOSE" : "GAIN"))),
					("VALUE", CScriptWords.Trimmed(much) + "\n"));
			case EEffectKind.Ideology:
			{
				CFixedPoint organisation = CEffects.Field(effect, "organisation")?.Amount ?? CFixedPoint.Zero;
				CFixedPoint popularity = CEffects.Field(effect, "popularity")?.Amount ?? CFixedPoint.Zero;
				// Lost where both are below nought, by how much; gained otherwise as the original says it.
				return organisation.Raw < 0 && popularity.Raw < 0
					? words.T("REMOVE_ORGANISATION_POPULARITY_EFFECT", ("IDEOLOGY", CConditionLines.NameFor(words, effect.Key, scope.Country)),
						("ORGANISATION", CScriptWords.Trimmed(-organisation)), ("POPULARITY", CScriptWords.Trimmed(-popularity)))
					: null;
			}
			case EEffectKind.Keyword:
				break;
			default:
				return null;
		}
		switch (effect.Keyword)
		{
			case "threat":
			{
				CScriptArgument? who = CEffects.Field(effect, "who");
				CFixedPoint threat = CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero;
				string named = who is null || who.IsWord("all")
					? words.P("WIKI_EFFECT_EVERY_COUNTRY", "every country")
					: words.Country(CEffectLines.FieldCountry(words.State, effect, "who", scope));
				return words.T(threat.Raw <= 0 ? "REMOVE_THREAT_EFFECT" : "ADD_THREAT_EFFECT",
					("COUNTRY", us), ("TARGET_COUNTRY", named), ("VALUE", CScriptWords.Trimmed(new CFixedPoint(Math.Abs(threat.Raw)))));
			}
			case "neutrality":
				return words.T(amount.Raw >= 0 ? "ADD_NEUTRALITY_EFFECT" : "REMOVE_NEUTRALITY_EFFECT",
					("COUNTRY", us), ("VALUE", CScriptWords.Trimmed(much)));
			case "officer_pool":
				return words.T(amount.Raw >= 0 ? "ADD_OFFICERS_EFFECT" : "REMOVE_OFFICERS_EFFECT",
					("COUNTRY", us), ("VALUE", CScriptWords.Trimmed(much)));
			case "dissent":
				return Figure(words, us, amount.Raw >= 0, CScriptWords.Trimmed(much), words.P("WIKI_EFFECT_DISSENT", "dissent"));
			case "manpower":
				return Figure(words, us, amount.Raw >= 0, CManpowerText.Format(much, 1), words.P("WIKI_EFFECT_MANPOWER", "manpower"));
			case "national_unity":
			{
				// Told as written, the script's own figure; else scaled by the country's modifier, as the original's line.
				long scaled = words.AsWritten || words.State.Country(scope.Country) is not { } country
					? amount.Raw
					: amount.Raw * (1000 + country.Modifier["national_unity_effect"].Raw) / 1000;
				return Figure(words, us, scaled > 0, CScriptWords.Whole(Math.Abs(scaled) / CFixedPoint.Scale),
					words.P("WIKI_EFFECT_NATIONAL_UNITY", "national unity"));
			}
			case "war_exhaustion":
				return Figure(words, us, amount.Raw >= 0, CScriptWords.Trimmed(much), words.P("WIKI_EFFECT_WAR_EXHAUSTION", "war exhaustion"));
			case "money":
			case "crude_oil":
			case "rare_materials":
			case "supplies":
			case "energy":
			case "metal":
			case "fuel":
			{
				string stem = effect.Keyword.ToUpperInvariant();
				string whole = CScriptWords.Whole(much);
				if (scope.Province != 0)
				{
					return words.T(amount.Raw <= 0 ? "REMOVE_PROVINCE_" + stem + "_EFFECT" : "ADD_PROVINCE_" + stem + "_EFFECT",
						("VALUE", whole), ("PROVINCE", words.Province(scope.Province)));
				}
				return Figure(words, us, amount.Raw > 0, whole, words.P("WIKI_EFFECT_" + stem, Goods(effect.Keyword)));
			}
			case "organisation":
			case "popularity":
			{
				if (us.Length == 0)
				{
					return null;
				}
				string what = effect.Keyword == "organisation"
					? words.P("WIKI_EFFECT_ORGANISATION", "organisation")
					: words.P("WIKI_EFFECT_POPULARITY", "popularity");
				return amount.Raw > 0
					? words.P("WIKI_EFFECT_PARTY_GAINS", "The ruling party of $COUNTRY$ gains $VALUE$ $WHAT$.", ("COUNTRY", us),
						("VALUE", CScriptWords.Trimmed(much)), ("WHAT", what)) + "\n"
					: words.P("WIKI_EFFECT_PARTY_LOSES", "The ruling party of $COUNTRY$ loses $VALUE$ $WHAT$.", ("COUNTRY", us),
						("VALUE", CScriptWords.Trimmed(much)), ("WHAT", what)) + "\n";
			}
			case "add_core":
			case "remove_core":
			{
				string label = CEffectLines.Label(words, effect, scope);
				(_, CCountryTag? core) = CEffectLines.Core(words, effect, scope);
				if (label.Length == 0 || core is null)
				{
					return null;
				}
				bool several = group.Length > 0;
				(string Key, string English) phrase = effect.Keyword == "add_core"
					? several ? ("WIKI_EFFECT_ADD_CORES", "$COUNTRY$ gains cores on $WHERE$.") : ("WIKI_EFFECT_ADD_CORE", "$COUNTRY$ gains a core on $WHERE$.")
					: several ? ("WIKI_EFFECT_REMOVE_CORES", "$COUNTRY$ loses its cores on $WHERE$.") : ("WIKI_EFFECT_REMOVE_CORE", "$COUNTRY$ loses its core on $WHERE$.");
				return words.P(phrase.Key, phrase.English, ("COUNTRY", words.Country(core)), ("WHERE", group + label)) + "\n";
			}
			case "revolt_risk":
				return words.T("REVOLTRISK_EFFECT", ("DIRECTION", words.Localise(amount.Raw < 0 ? "LOSE" : "GAIN")),
					("VALUE", CScriptWords.Trimmed(much)), ("WHERE", words.Province(scope.Province)));
			case "change_manpower":
				return words.T("PROV_MANPOWER", ("DIRECTION", words.Nested(words.Localise(amount.Raw >= 0 ? "GAIN" : "LOSE"))),
					("VALUE", CManpowerText.Short ? CManpowerText.Format(much, 1) : CScriptWords.Whole(Math.Abs(amount.Raw / CFixedPoint.Scale * 100))), ("WHERE", words.Province(scope.Province)));
			case "leadership":
				return words.T("PROV_LEADERSHIP", ("DIRECTION", words.Nested(words.Localise(amount.Raw >= 0 ? "GAIN" : "LOSE"))),
					("VALUE", CScriptWords.Cut(much, 2)), ("WHERE", words.Province(scope.Province)));
			default:
				return null;
		}
	}

	/// <summary>
	/// A region's effects in words: "Sudetenland passes to Germany and becomes core territory of Germany." - where each is
	/// a core given or taken, the provinces ceded or their control handed over, and its country named by its tag or by
	/// THIS where the scope's root is a country; else null, and they are written as the script writes them.
	/// </summary>
	public static string? Region(CScriptWords words, CEffect effect, CEventScope scope, string region)
	{
		var clauses = new List<string>();
		CCountryTag? before = null;
		foreach (CEffect child in effect.Children)
		{
			CScriptArgument value = child.Argument;
			CCountryTag? who = value.IsThis ? scope.Root.Country : value.IsFrom ? null : CEventScope.Known(value.Tag);
			if (child.Kind != EEffectKind.Keyword || who is null)
			{
				return null;
			}
			// The country of the clause before named again as "it": "passes to Soviet Union and becomes its core territory".
			bool again = before == who;
			(string Key, string English)? phrase = child.Keyword switch
			{
				"add_core" => again
					? ("WIKI_EFFECT_REGION_ADD_CORE_AGAIN", "becomes its core territory")
					: ("WIKI_EFFECT_REGION_ADD_CORE", "becomes core territory of $WHO$"),
				"remove_core" => again
					? ("WIKI_EFFECT_REGION_REMOVE_CORE_AGAIN", "is no longer its core territory")
					: ("WIKI_EFFECT_REGION_REMOVE_CORE", "is no longer core territory of $WHO$"),
				"secede_province" => again
					? ("WIKI_EFFECT_REGION_SECEDE_AGAIN", "passes to it")
					: ("WIKI_EFFECT_REGION_SECEDE", "passes to $WHO$"),
				"change_controller" => again
					? ("WIKI_EFFECT_REGION_CONTROLLER_AGAIN", "comes under its control")
					: ("WIKI_EFFECT_REGION_CONTROLLER", "comes under the control of $WHO$"),
				_ => null,
			};
			if (phrase is not { } said)
			{
				return null;
			}
			clauses.Add(words.P(said.Key, said.English, ("WHO", words.Country(who))));
			before = who;
		}
		if (clauses.Count == 0)
		{
			return null;
		}
		string and = words.P("WIKI_EFFECT_AND", " and ");
		string joined = clauses.Count == 1
			? clauses[0]
			: string.Join(words.P("WIKI_EFFECT_COMMA", ", "), clauses.GetRange(0, clauses.Count - 1)) + and + clauses[^1];
		return words.P("WIKI_EFFECT_REGION", "$REGION$ $WHAT$.", ("REGION", region), ("WHAT", joined)) + "\n";
	}

	/// <summary>"Germany gains 5 dissent." or "Germany loses 5 dissent." - null where the scope names no country.</summary>
	private static string? Figure(CScriptWords words, string country, bool gains, string figure, string what)
	{
		if (country.Length == 0)
		{
			return null;
		}
		return (gains
			? words.P("WIKI_EFFECT_GAINS", "$COUNTRY$ gains $VALUE$ $WHAT$.", ("COUNTRY", country), ("VALUE", figure), ("WHAT", what))
			: words.P("WIKI_EFFECT_LOSES", "$COUNTRY$ loses $VALUE$ $WHAT$.", ("COUNTRY", country), ("VALUE", figure), ("WHAT", what))) + "\n";
	}

	/// <summary>A province's building gained or lost: "Leningrad loses 3 levels of Industrial Capacity."</summary>
	private static string Building(CScriptWords words, CEffect effect, CEventScope scope)
	{
		CBuilding? building = null;
		foreach (CBuilding each in words.State.Buildings)
		{
			if (each.Key.Equals(effect.Key, StringComparison.OrdinalIgnoreCase))
			{
				building = each;
			}
		}
		// Set against the level working as the original's line sets it, nought where told as written.
		CFixedPoint working = building is null || words.AsWritten ? CFixedPoint.Zero : words.State.Province(scope.Province).BuildingLevel(building);
		CFixedPoint value = effect.Argument.Amount;
		bool loses = value < working;
		CFixedPoint much = new(Math.Abs(value.Raw));
		bool one = much.Raw == CFixedPoint.Scale;
		(string Key, string English) phrase = loses
			? one ? ("WIKI_EFFECT_BUILDING_LOSES_ONE", "$PROVINCE$ loses a level of $BUILDING$.") : ("WIKI_EFFECT_BUILDING_LOSES", "$PROVINCE$ loses $VALUE$ levels of $BUILDING$.")
			: one ? ("WIKI_EFFECT_BUILDING_GAINS_ONE", "$PROVINCE$ gains a level of $BUILDING$.") : ("WIKI_EFFECT_BUILDING_GAINS", "$PROVINCE$ gains $VALUE$ levels of $BUILDING$.");
		return words.P(phrase.Key, phrase.English, ("PROVINCE", words.Province(scope.Province)), ("BUILDING", words.Localise(effect.Key)),
			("VALUE", CScriptWords.Trimmed(much))) + "\n";
	}

	/// <summary>A country's goods as a reader names them.</summary>
	private static string Goods(string keyword) => keyword switch
	{
		"crude_oil" => "crude oil",
		"rare_materials" => "rare materials",
		_ => keyword,
	};
}
