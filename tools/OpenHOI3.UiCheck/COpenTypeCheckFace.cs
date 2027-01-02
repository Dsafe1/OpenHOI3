using OpenHOI3.Content.Gui;

namespace OpenHOI3.UiCheck;

/// <summary>A typeface file's own metrics (<see cref="COpenTypeFace"/>): its advances and its kerning over its em.</summary>
internal sealed class COpenTypeCheckFace : IUiCheckFace
{
	private readonly COpenTypeFace _face;

	public COpenTypeCheckFace(COpenTypeFace face, string name)
	{
		_face = face;
		Name = name;
	}

	public string Name { get; }

	public double Advance(char character) => _face.AdvanceOf(character) / (double)_face.UnitsPerEm;

	public double Pair(char first, char second) => _face.Pair(_face.Glyph(first), _face.Glyph(second)) / (double)_face.UnitsPerEm;

	public double LineHeight => _face.LineHeight;
}
