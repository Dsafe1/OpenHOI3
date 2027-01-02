namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>What a measure answers (<c>docs/mechanics/uilanguage.md</c>, section 10.1): a width and a height in canvas units, and how many lines.</summary>
public readonly record struct CUiTextSize(double Width, double Height, int Lines);
