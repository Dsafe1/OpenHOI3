namespace OpenHOI3.Content.Cursors;

/// <summary>
/// The original's cursors, numbered as it loads them at start (<see cref="CCursorFiles"/>): the number is a file's place
/// in its list. See <c>docs/mechanics/cursors.md</c>, section 1.
/// </summary>
public enum ECursor
{
	Normal = 0,
	Busy = 1,
	CantMove = 2,
	DragSelect = 3,
	Selected = 4,
	NoMove = 5,
	FriendlyMove = 6,
	AttackMove = 7,
	Embark = 8,
	Exploration = 9,
	DeployValid = 10,
	DeployNotValid = 11,
	Objective = 12,
}
