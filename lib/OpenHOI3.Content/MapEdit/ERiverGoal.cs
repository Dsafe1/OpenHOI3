namespace OpenHOI3.Content.MapEdit;

/// <summary>What a stretch of a river being drawn comes to.</summary>
public enum ERiverGoal
{
	/// <summary>A place on land, from which it may go on.</summary>
	Land,

	/// <summary>The water: the river is done.</summary>
	Water,

	/// <summary>Another river, joined by a junction: done.</summary>
	River,

	/// <summary>Another river's source, which it goes on into: done.</summary>
	Source,
}
