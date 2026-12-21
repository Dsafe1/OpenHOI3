namespace OpenHOI3.Content.Ui.Shading;

/// <summary>A token of a <c>.shade</c> file, with the line and the column it starts at, both counted from one.</summary>
public readonly record struct CShadeToken(EShadeTokenKind Kind, string Text, int Line, int Column)
{
	public bool Is(string text) => Kind is EShadeTokenKind.Symbol or EShadeTokenKind.Identifier && Text == text;
}
