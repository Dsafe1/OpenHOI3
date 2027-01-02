namespace OpenHOI3.Interface.BattlePlans;

/// <summary>The tools of a battle plan, by the tag of their button.</summary>
public enum EPlanTool
{
	Select,
	Arrows,
	Borders,
	Icons,
	Colours,
	Text,
	Erase,

	/// <summary>
	/// Ours: a freehand line - its points as the mouse went, close together and never smoothed - drawn in a border's
	/// style and kept as a border, where a mod declares the pen's key (battleplans.md, section 9).
	/// </summary>
	Pen,
}
