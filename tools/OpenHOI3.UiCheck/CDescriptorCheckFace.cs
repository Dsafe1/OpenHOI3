using OpenHOI3.Content.Gui;

namespace OpenHOI3.UiCheck;

/// <summary>
/// A large font drawn from its own glyphs (<c>interface.md</c>, section 6): the client draws it at the size of its
/// descriptor's line, the pen moving by the descriptor's advances, with no kerning - so a character's advance over the
/// size is its advance over the line, and a line is one size high.
/// </summary>
internal sealed class CDescriptorCheckFace : IUiCheckFace
{
	private readonly CFontDescriptor _descriptor;

	public CDescriptorCheckFace(CFontDescriptor descriptor, string name)
	{
		_descriptor = descriptor;
		Name = name;
	}

	public string Name { get; }

	public double Advance(char character) => _descriptor.Advance(character) / (double)_descriptor.LineHeight;

	public double Pair(char first, char second) => 0;

	public double LineHeight => 1;
}
