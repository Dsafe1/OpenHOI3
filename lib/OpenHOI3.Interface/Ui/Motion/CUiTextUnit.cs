namespace OpenHOI3.Interface.Ui.Motion;

/// <summary>
/// One character of a text as a change sees it (<c>docs/mechanics/uilanguage.md</c>, section 14.1), with the colour its
/// escapes give it - the escape's letter, or nothing before any - a flag or a sign in the line one character.
/// </summary>
public readonly record struct CUiTextUnit(string Text, char Colour);
