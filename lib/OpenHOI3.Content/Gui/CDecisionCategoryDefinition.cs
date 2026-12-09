namespace OpenHOI3.Content.Gui;

/// <summary>
/// One category's display settings in an enhanced game's decision list, as a mod's
/// <c>interface/openhoi/decision_categories.txt</c> declares it: its id and whether its group starts folded.
/// Decisions are assigned to categories via <c>openhoi_category</c> inside each decision block. See
/// <see cref="CDecisionCategoryConfig"/>.
/// </summary>
public sealed class CDecisionCategoryDefinition
{
	public CDecisionCategoryDefinition(string id, bool defaultCollapsed)
	{
		Id = id;
		DefaultCollapsed = defaultCollapsed;
	}

	public string Id { get; }

	/// <summary>Whether its group starts folded.</summary>
	public bool DefaultCollapsed { get; }
}
