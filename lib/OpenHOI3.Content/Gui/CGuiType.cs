namespace OpenHOI3.Content.Gui;

/// <summary>
/// One element as an interface file declares it: what the file said, not what is on
/// screen. See <c>docs/mechanics/interface.md</c>.
/// </summary>
public abstract class CGuiType
{
	/// <summary>The name the game's code finds it by. Compared without regard to case.</summary>
	public string Name { get; init; } = "";

	/// <summary>The keyword that declared it, as the file spelt it: <c>iconType</c>.</summary>
	public string Keyword { get; init; } = "";

	/// <summary>
	/// The interface file that declared it, as the reader names it, and the line its block begins on: where a report of a
	/// fault in it points (<c>docs/mechanics/logs.md</c>, section 4). Set by the reader once the element is made.
	/// </summary>
	public string File { get; internal set; } = "";
	public int Line { get; internal set; }

	/// <summary>Where its upper left corner is, from the point <see cref="Orientation"/> names.</summary>
	public CGuiPoint Position { get; init; }

	public EGuiOrientation Orientation { get; init; }

	/// <summary>
	/// Ours: the element is drawn as large as with the interface's scale at 1, whatever that scale is - a backdrop made
	/// to fill a screen, which a smaller interface would otherwise leave short of its edges. Set by the reader for the
	/// names a mod lists under <c>openhoi_unscaled</c> (<c>docs/mechanics/interface.md</c>, section 9).
	/// </summary>
	public bool KeepsSize { get; internal set; }

	/// <summary>
	/// Ours: a text box whose text is kept on one line, drawn smaller where it is wider than the box, rather than broken
	/// into lines - a country's name in a heading that has room for one. Set by the reader for the names a mod lists under
	/// <c>openhoi_one_line</c> (<c>docs/mechanics/interface.md</c>, section 9).
	/// </summary>
	public bool OneLine { get; internal set; }

	public override string ToString()
	{
		return $"{Keyword} {Name}";
	}
}
