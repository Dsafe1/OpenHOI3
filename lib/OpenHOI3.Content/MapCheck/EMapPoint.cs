namespace OpenHOI3.Content.MapCheck;

/// <summary>A point positions.txt gives a province.</summary>
public enum EMapPoint
{
	/// <summary><c>unit</c>: where its units stand and its climate is read.</summary>
	Units,

	/// <summary><c>text_position</c>: where its name is written and its terrain is counted about; a sea zone's units stand there too.</summary>
	Name,

	/// <summary><c>city</c>: where its capital's marker stands.</summary>
	City,

	/// <summary>One of <c>building_position</c>'s.</summary>
	Building,
}
