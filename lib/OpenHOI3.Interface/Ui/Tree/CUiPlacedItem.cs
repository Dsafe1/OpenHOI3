namespace OpenHOI3.Interface.Ui.Tree;

/// <summary>
/// Something a screen made and put at a place (<c>docs/mechanics/uilanguage.md</c>, section 11.4): the window whose
/// declaration has the place, the place's name, the name it is known by there, the kind of element it is - and, where its
/// screen says one, how far from the place's point it stands in the files' pixels: a country's marker on the triangle.
/// </summary>
public sealed record CUiPlacedItem(string Window, string Place, string Name, string Kind)
{
	public (double X, double Y)? Offset { get; init; }
}
