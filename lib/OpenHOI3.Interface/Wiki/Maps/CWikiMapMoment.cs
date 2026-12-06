using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// One moment of a <see cref="CWikiMapScene"/>: the hour it shows, what it is called under its picture - "As it formed,
/// 13 Sep 1937: 4 divisions" - and the layers drawn over the scene's for it alone.
/// </summary>
public sealed class CWikiMapMoment
{
	public long Hour { get; init; }

	public string Caption { get; init; } = "";

	/// <summary>A "[?]" after the caption where the infobox draws it: what the caption leaves unsaid; null for none.</summary>
	public string? CaptionHint { get; set; }

	/// <summary>
	/// Its short name, where a page steps through its moments by name - "At its start", "Germany's side at its largest",
	/// "Today" - on a slider's bar or a switch's button (<see cref="EWikiMapLayout"/>); empty where it has none.
	/// </summary>
	public string Name { get; set; } = "";

	/// <summary>
	/// The scene's sides named as they stood at this moment, the first side's first (<see cref="CWikiMapScene.Sides"/>) - a
	/// war's, each by the country that led it then; null where the scene's own labels hold for every moment.
	/// </summary>
	public IReadOnlyList<string>? SideLabels { get; set; }

	public List<CWikiMapLayer> Layers { get; } = new();

	/// <summary>
	/// A legend's label as this moment gives it: a side's - the first side's role (<see cref="EWikiMapRole.EncirclerSide"/>),
	/// the second's (<see cref="EWikiMapRole.TrappedSide"/>) - by <see cref="SideLabels"/> where the moment names its sides;
	/// any other as it is.
	/// </summary>
	public string Label(EWikiMapRole role, string label) => SideLabels switch
	{
		{ Count: > 0 } labels when role == EWikiMapRole.EncirclerSide => labels[0],
		{ Count: > 1 } labels when role == EWikiMapRole.TrappedSide => labels[1],
		_ => label,
	};
}
