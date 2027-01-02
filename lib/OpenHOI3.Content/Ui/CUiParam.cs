using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>A template's parameter (<c>docs/mechanics/uilanguage.md</c>, section 12.1): its name, and what it is where a use does not give it - none for one a use must give.</summary>
public sealed record CUiParam(string Name, CUiValue? Default);
