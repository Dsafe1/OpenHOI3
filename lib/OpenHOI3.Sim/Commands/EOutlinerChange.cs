namespace OpenHOI3.Sim.Commands;

/// <summary>What a <see cref="CArrangeOutlinerCommand"/> does to the list.</summary>
public enum EOutlinerChange
{
	AddGroup,
	RenameGroup,
	OpenGroup,
	CloseGroup,
	DeleteGroup,
	MoveGroup,
	MoveUnit,

	/// <summary>A group's units by name, a number in a name by its value.</summary>
	SortGroupByName,

	/// <summary>A group's units by their ships or wings, the most first, and by name where they have as many.</summary>
	SortGroupBySize,

	/// <summary>The whole list shown, or its title alone.</summary>
	OpenSection,
	CloseSection,

	/// <summary>The units shown in the player's own groups, or under the headquarters straight above them.</summary>
	ShowGroups,
	ShowHeadquarters,
}
