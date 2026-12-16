namespace OpenHOI3.Content.MapCheck;

/// <summary>What a border counts as for who crosses it, set beside where the river runs (<c>docs/maprivers.md</c>, section 2).</summary>
public enum ERiverBorder
{
	/// <summary>No river, and none along it worth telling of.</summary>
	None,

	/// <summary>A river both ways.</summary>
	River,

	/// <summary>A river one way and none the other.</summary>
	OneWay,

	/// <summary>A river both ways, and none anywhere on the border: the walks meet one that runs elsewhere.</summary>
	Elsewhere,

	/// <summary>A river all along it, and no crossing.</summary>
	Uncounted,
}
