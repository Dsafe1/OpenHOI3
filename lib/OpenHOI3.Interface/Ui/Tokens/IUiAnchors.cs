namespace OpenHOI3.Interface.Ui.Tokens;

/// <summary>
/// The named rectangles an expression measures from (<c>docs/mechanics/uilanguage.md</c>, section 7): <c>screen</c>,
/// <c>parent</c>, <c>host</c>, <c>window</c>, <c>topbar</c>, <c>minimap</c>, <c>pointer</c>, and another window's,
/// <c>window:name</c>. Layout answers <c>parent</c> and <c>window</c>; the client the engine's own.
/// </summary>
public interface IUiAnchors
{
	/// <summary>A rectangle by its name as written - <c>parent</c>, <c>window:unitpanel</c> - or false where there is none.</summary>
	bool TryGet(string rectangle, out CUiRect rect);

	/// <summary>A fact as published, for an expression that takes one for a number (<c>fact.level</c>); null where none is.</summary>
	string? Fact(string name) => null;
}
