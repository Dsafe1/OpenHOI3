namespace OpenHOI3.Content.MapEdit;

/// <summary>One thing done in the map editor, undone and done again as one (<c>docs/mapeditor.md</c>, section 2).</summary>
/// <param name="Title">What it was, for the undo button: "Paint 12 pixels".</param>
public abstract record CMapChange(string Title);
