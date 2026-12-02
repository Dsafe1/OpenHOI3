namespace OpenHOI3.Interface.Pedia;

/// <summary>What an OpenHOI3Pedia page is of (<c>docs/mechanics/pedia.md</c>): its address's first word.</summary>
public enum EPediaKind
{
	War,
	Battle,
	Leader,
	Unit,
	Country,

	/// <summary>The main page, <c>ohp://main</c>.</summary>
	Main,

	/// <summary>A war's campaign, by its id: its first battle's number.</summary>
	Campaign,

	/// <summary>A sortable list of battles: <c>ohp://battles/war-5</c>, <c>ohp://battles/campaign-2206</c>.</summary>
	Battles,

	Province,

	/// <summary>A ship, by its id as a brigade of its fleet.</summary>
	Ship,

	/// <summary>An encirclement, by its number.</summary>
	Pocket,

	/// <summary>A member of a government, by his country's tag and his number: <c>ohp://minister/GER-1001</c>.</summary>
	Minister,

	/// <summary>Every country of the playthrough, a sortable list: <c>ohp://countries</c>.</summary>
	Countries,
}
