using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// A block of effects as the original writes it for an option's tooltip, under an event's
/// description and for a decision's button: each effect's line, a scope's head, the blocks over a
/// set once for each member, the chance of a <c>random</c>, the entries of a <c>random_list</c>. The
/// indent is three spaces a level, put before a block's own line and before each of its effects, so
/// a line at depth d stands 6d spaces in - the original's, and not corrected. See
/// <c>docs/mechanics/scripttext.md</c>, section 4.
/// </summary>
public static class CEffectText
{
	private const string Indent = "   ";

	/// <summary>A list of effects - an option's, a decision's - at depth 0, trimmed.</summary>
	public static string For(CScriptWords words, IReadOnlyList<CEffect> effects, CEventScope scope)
	{
		return Base(words, "", effects, scope, 0, "").Trim();
	}

	/// <summary>
	/// The original's base: the indent and the block's own line where it is longer than a character,
	/// then each effect's block with the indent before it. Effects of one keyword that follow each
	/// other and name a target give the last of them the others' names before its own.
	/// </summary>
	private static string Base(CScriptWords words, string own, IReadOnlyList<CEffect> children, CEventScope scope, int depth,
		string group)
	{
		string indent = Indents(depth);
		var text = new StringBuilder();
		if (own.Length > 1)
		{
			text.Append(indent).Append(own);
		}
		children = Decided(words, children, scope);
		string gathered = "";
		for (int i = 0; i < children.Count; i++)
		{
			CEffect child = children[i];
			string label = CEffectLines.Label(words, child, scope);
			if (i + 1 < children.Count && SameKeyword(child, children[i + 1]) && label.Length > 0 && SameCountry(words, child, children[i + 1], scope))
			{
				gathered += label + "§W,§Y ";
				continue;
			}
			text.Append(indent).Append(Block(words, child, scope, depth, gathered));
			gathered = "";
		}
		return text.ToString();
	}

	/// <summary>An effect's whole block: a leaf's line through the base, or a block's own form.</summary>
	private static string Block(CScriptWords words, CEffect effect, CEventScope scope, int depth, string group)
	{
		switch (effect.Kind)
		{
			case EEffectKind.Scope:
				return Context(words, effect, scope, depth);
			case EEffectKind.Region:
				return Region(words, effect, scope, depth);
			case EEffectKind.DeadScope:
			case EEffectKind.Weighted:
				return "";
		}
		switch (effect.Keyword)
		{
			case "any_owned":
			case "any_controlled":
			case "any_nearby_province":
			case "any_neighbor_province":
				return EachProvince(words, effect, scope, depth);
			case "any_country":
			case "any_neighbor_country":
				return EachCountry(words, effect, scope, depth);
			case "random_country":
			case "random_owned":
			case "random_neighbor_province":
			case "random_empty_neighbor_province":
				return OneOf(words, effect, scope, depth);
			case "random":
				return Random(words, effect, scope, depth);
			case "if":
				// Told as written only: the game's texts have it decided already (Decided).
				return Indents(depth) + CEffectScript.Written(effect) + "\n";
			case "random_list":
				return Indents(depth) + RandomList(words, effect, scope);
			default:
				return Base(words, CEffectLines.Line(words, effect, scope, group), effect.Children, scope, depth, group);
		}
	}

	/// <summary>
	/// A scope: "(Name): " where it is a country not the player's, then its effects a level deeper in
	/// it - nothing at all where they say nothing, and a break after the head where they have none.
	/// </summary>
	private static string Context(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		// Told as written, only a scope its words name - a country's tag, a province, THIS where it is a country - and not one
		// the game finds as it stands (an owner, a capital, an ally) or FROM, which nothing told.
		if (words.AsWritten && !Named(effect.Argument, scope))
		{
			return Indents(depth) + CEffectScript.Written(effect) + "\n";
		}
		CEventScope? named = CScopeSwitch.Narrow(words.State, scope, effect.Argument, null);
		string head = named?.Country is { } country && country != words.Player ? "(" + words.Country(country) + "): " : "";
		string indent = Indents(depth);
		var children = new StringBuilder();
		CEventScope inside = named ?? scope.With(null, 0);
		foreach (CEffect child in Decided(words, effect.Children, inside))
		{
			children.Append(indent).Append(Block(words, child, inside, depth + 1, ""));
		}
		string inner = children.ToString();
		if (inner.Trim().Length == 0)
		{
			return "";
		}
		if (!inner.Contains('\n'))
		{
			head += "\n";
		}
		return indent + head + inner;
	}

	/// <summary>The block's effects once for each province that passes its limit, in that province; no header.</summary>
	private static string EachProvince(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		if (words.AsWritten)
		{
			return Indents(depth) + CEffectScript.Written(effect) + "\n";
		}
		var text = new StringBuilder();
		foreach (int province in CEffectSets.Provinces(words.State, effect, scope))
		{
			CEventScope member = scope.With(scope.Country, province);
			if (CEffects.Passes(words.State, effect, member, null))
			{
				text.Append(Base(words, "", effect.Children, member, depth, ""));
			}
		}
		return text.ToString();
	}

	/// <summary>
	/// Each country but the scope's own: "(Name): " and its effects. <c>any_country</c> leaves out a
	/// country that owns nothing, which the block itself does not.
	/// </summary>
	private static string EachCountry(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		if (words.AsWritten)
		{
			return Indents(depth) + CEffectScript.Written(effect) + "\n";
		}
		IReadOnlyList<CCountry> countries = effect.Keyword == "any_country"
			? words.State.Countries
			: words.State.Country(scope.Country) is { } own ? CCountryLists.Neighbours(words.State, own) : new List<CCountry>();
		var text = new StringBuilder();
		foreach (CCountry other in countries)
		{
			if (other.Tag == scope.Country
				|| (effect.Keyword == "any_country" && CCountryLists.OwnedCount(words.State, other.Tag) == 0))
			{
				continue;
			}
			CEventScope member = scope.With(other.Tag, scope.Province);
			if (CEffects.Passes(words.State, effect, member, null))
			{
				text.Append("(" + other.Name + "): \n").Append(Base(words, "", effect.Children, member, depth, ""));
			}
		}
		return text.ToString();
	}

	/// <summary>The one member a draw picks, the draw moving the tooltip scope's chance on; no header.</summary>
	private static string OneOf(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		if (words.AsWritten)
		{
			return Indents(depth) + CEffectScript.Written(effect) + "\n";
		}
		if (effect.Keyword == "random_country")
		{
			var countries = new List<CCountryTag>();
			foreach (CCountry other in words.State.Countries)
			{
				if (other.Tag != scope.Country && CCountryLists.OwnedCount(words.State, other.Tag) > 0
					&& CEffects.Passes(words.State, effect, scope.With(other.Tag, scope.Province), null))
				{
					countries.Add(other.Tag);
				}
			}
			if (countries.Count == 0)
			{
				return "";
			}
			CCountryTag drawn = countries[scope.Draw(countries.Count)];
			return Base(words, "", effect.Children, scope.With(drawn, scope.Province), depth, "");
		}
		var provinces = new List<int>();
		foreach (int province in CEffectSets.Provinces(words.State, effect, scope))
		{
			if (CEffects.Passes(words.State, effect, scope.With(scope.Country, province), null))
			{
				provinces.Add(province);
			}
		}
		if (provinces.Count == 0)
		{
			return "";
		}
		int picked = provinces[scope.Draw(provinces.Count)];
		return Base(words, "", effect.Children, scope.With(scope.Country, picked), depth, "");
	}

	/// <summary>
	/// A block's effects with each enhanced game's <c>if</c> given up for the effects it would do as the game stands, those
	/// of its limit or its <c>else</c>'s - so a tooltip says what will happen, as deep as if they stood there themselves. A
	/// list with none is handed back as it is, and told as written an <c>if</c> stays itself.
	/// </summary>
	private static IReadOnlyList<CEffect> Decided(CScriptWords words, IReadOnlyList<CEffect> effects, CEventScope scope)
	{
		if (words.AsWritten || !effects.Any(IsIf))
		{
			return effects;
		}
		var decided = new List<CEffect>();
		foreach (CEffect effect in effects)
		{
			if (!IsIf(effect))
			{
				decided.Add(effect);
			}
			else if ((CEffects.Passes(words.State, effect, scope, null) ? effect.Children : effect.Otherwise) is { } done)
			{
				decided.AddRange(Decided(words, done, scope));
			}
		}
		return decided;
	}

	private static bool IsIf(CEffect effect) => effect.Kind == EEffectKind.Keyword && effect.Keyword == "if";

	/// <summary>"30% chance of" and its effects at depth 0, in brackets where there is more than one.</summary>
	private static string Random(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		CFixedPoint chance = CEffects.Field(effect, "chance")?.Amount ?? CFixedPoint.Zero;
		bool several = effect.Children.Count > 1;
		return CScriptWords.Yellow + CScriptWords.Trimmed(chance) + CScriptWords.White + "% chance of "
			+ (several ? " (\n" : "") + Indents(depth) + Base(words, "", effect.Children, scope, 0, "")
			+ (several ? ")" : "") + "\n";
	}

	/// <summary>"One of n options will happen." and each entry's chance - its weight over the total, whole - and effects.</summary>
	private static string RandomList(CScriptWords words, CEffect effect, CEventScope scope)
	{
		long total = 0;
		foreach (CEffect entry in effect.Children)
		{
			total += CConditions.WholeOf(entry.Argument.Amount);
		}
		var text = new StringBuilder(words.T("RANDOM_LIST_EFFECT", ("SIZE", CScriptWords.Whole(effect.Children.Count))));
		foreach (CEffect entry in effect.Children)
		{
			long chance = total > 0 ? CConditions.WholeOf(entry.Argument.Amount) * 100 / total : 0;
			text.Append(words.T("RANDOM_EFFECT", ("CHANCE", CScriptWords.Whole(chance))));
			string inner = Base(words, "", entry.Children, scope, 0, "");
			text.Append(inner.Length > 1 ? inner : words.Localise("NO_EFFECT")).Append('\n');
		}
		return text.ToString();
	}

	/// <summary>A region: its name and ": ", a break where its effects make two lines or more, and them, in province none.</summary>
	private static string Region(CScriptWords words, CEffect effect, CEventScope scope, int depth)
	{
		var named = new CTrigger(ETriggerKind.Region, effect.Key, CScriptArgument.None);
		// Told as written, its effects as the script writes them: worded in no province, as the original words them, a
		// province's effect names none.
		if (words.AsWritten)
		{
			// The Wiki's words where it has them for each: "Sudetenland becomes core territory of Germany."
			if (words.Prose is not null && CEffectProse.Region(words, effect, scope, CConditionText.RegionName(words, named)) is { } prose)
			{
				return prose;
			}
			return CConditionText.RegionName(words, named) + ": " + string.Join(", ", effect.Children.Select(CEffectScript.Written)) + "\n";
		}
		string inner = Base(words, "", effect.Children, scope.With(scope.Country, 0), depth + 1, "");
		return CConditionText.RegionName(words, named) + ": " + (inner.Split('\n').Length > 2 ? "\n" : "") + inner;
	}

	/// <summary>Whether a scope's key names it by its words alone: a country's tag, a province, or THIS where it is a country.</summary>
	private static bool Named(CScriptArgument argument, CEventScope scope) =>
		CEventScope.Known(argument.Tag) is not null || argument.Province != 0 || (argument.IsThis && scope.Root.Country is not null);

	/// <summary>Whether two effects were made by one keyword - the original's test of folding them onto one line.</summary>
	private static bool SameKeyword(CEffect one, CEffect other)
	{
		return one.Kind == other.Kind && (one.Kind == EEffectKind.UnitType || one.Keyword == other.Keyword);
	}

	/// <summary>
	/// Whether two cores folded onto one line are one country's, where the Wiki's words name it ("Germany gains cores on
	/// ...") - so that <c>add_core = GER add_core = ITA</c> in a province gives each its own line. The original's words name
	/// no country and fold any run of one keyword.
	/// </summary>
	private static bool SameCountry(CScriptWords words, CEffect one, CEffect other, CEventScope scope) =>
		words.Prose is null || one.Kind != EEffectKind.Keyword || one.Keyword is not ("add_core" or "remove_core")
		|| CEffectLines.Core(words, one, scope).Country == CEffectLines.Core(words, other, scope).Country;

	private static string Indents(int depth)
	{
		var text = new StringBuilder();
		for (int level = 0; level < depth; level++)
		{
			text.Append(Indent);
		}
		return text.ToString();
	}
}
