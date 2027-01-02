using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>One column of a set (<c>docs/mechanics/uilanguage.md</c>, section 10.1): a fixed, <c>fit</c> or <c>fill</c> track, with a least and a most.</summary>
public sealed record CUiColumn(string Name, CUiProps Props, int Line);
