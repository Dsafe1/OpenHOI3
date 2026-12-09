using System;
using System.Collections.Generic;
using System.IO;
using OpenHOI3.Sim.Script;

namespace OpenHOI3.Content.Gui;

/// <summary>
/// How an enhanced game's decision list is folded into categories: the categories a mod declares, in their order,
/// whether the decisions the player has quietened sink to a group of their own at the bottom, and the category of a
/// decision nothing else places. A faithful game has <see cref="Empty"/>, and its list is not folded at all. It is
/// interface alone, held with the interface's types (<see cref="CGuiTypes.DecisionCategories"/>) as the built-in
/// styles' file is, and no part of a game: nothing of the simulation holds or reads it.
/// </summary>
public sealed class CDecisionCategoryConfig
{
	/// <summary>No categories declared: every decision falls in the category of its file, and quietened decisions stay in place.</summary>
	public static CDecisionCategoryConfig Empty { get; } =
		new(Array.Empty<CDecisionCategoryDefinition>(), groupQuietAtBottom: false, fallbackCategory: null);

	/// <summary>The category of a decision whose file has no name.</summary>
	public const string OtherCategory = "other";

	public CDecisionCategoryConfig(IReadOnlyList<CDecisionCategoryDefinition> categories, bool groupQuietAtBottom,
		string? fallbackCategory)
	{
		Categories = categories;
		GroupQuietAtBottom = groupQuietAtBottom;
		FallbackCategory = fallbackCategory;
	}

	/// <summary>The declared categories, in the order their groups are shown.</summary>
	public IReadOnlyList<CDecisionCategoryDefinition> Categories { get; }

	/// <summary>Whether quietened decisions leave their categories for one group at the bottom of the list.</summary>
	public bool GroupQuietAtBottom { get; }

	/// <summary>The category of a decision no declared category takes; null to use its file's.</summary>
	public string? FallbackCategory { get; }

	/// <summary>
	/// The category a decision falls in: its own <c>openhoi_category</c> first (canonicalised to a declared id when
	/// matched without case), then <see cref="FallbackCategory"/>, and last the name of its file without the extension,
	/// or <see cref="OtherCategory"/> where it has none.
	/// </summary>
	public string Resolve(CDecision decision)
	{
		if (!string.IsNullOrWhiteSpace(decision.Category))
		{
			string tagged = decision.Category.Trim();
			return Find(tagged)?.Id ?? tagged;
		}
		if (!string.IsNullOrWhiteSpace(FallbackCategory))
		{
			string fallback = FallbackCategory.Trim();
			return Find(fallback)?.Id ?? fallback;
		}
		string fileStem = Path.GetFileNameWithoutExtension((decision.File ?? "").Replace('\\', '/'));
		if (!string.IsNullOrWhiteSpace(fileStem))
		{
			return Find(fileStem)?.Id ?? fileStem;
		}
		return OtherCategory;
	}

	/// <summary>The declared category of an id, matched without case; null where none is declared.</summary>
	public CDecisionCategoryDefinition? Find(string categoryId)
	{
		foreach (CDecisionCategoryDefinition category in Categories)
		{
			if (string.Equals(category.Id, categoryId, StringComparison.OrdinalIgnoreCase))
			{
				return category;
			}
		}
		return null;
	}

	/// <summary>Whether a category's group starts folded: only a declared category saying so.</summary>
	public bool IsDefaultCollapsed(string categoryId)
	{
		return Find(categoryId)?.DefaultCollapsed == true;
	}
}
