using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// What a panel that <c>widens</c> stands in on the client (<c>docs/mechanics/uilanguage.md</c>, section 10.4): what the
/// surface draws of it, on <see cref="Face"/>, and the engine's elements in it over that, in <see cref="Content"/>, both in the
/// window's own coordinates. At rest it is two empty controls that change nothing. Made wide, it is put over the elements of the
/// page, moved with the panel and cut to it by one position and one size: nothing in it is taken out of the tree, and nothing
/// but the panel's own plate is drawn again on the way.
/// </summary>
public partial class CUiWidePane : Control
{
	private readonly Control _cut;

	public CUiWidePane()
	{
		Name = "UiWidePane";
		MouseFilter = MouseFilterEnum.Ignore;
		Face = new Control { Name = "Face", MouseFilter = MouseFilterEnum.Ignore };
		_cut = new Control { Name = "Cut", MouseFilter = MouseFilterEnum.Ignore };
		Content = new Control { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(Face);
		AddChild(_cut);
		_cut.AddChild(Content);
	}

	/// <summary>What the panel's own parts are drawn on, under its elements.</summary>
	public Control Face { get; }

	/// <summary>What its elements stand in, at the window's own corner.</summary>
	public Control Content { get; }

	/// <summary>The panel moved so far from where it is laid out and cut to a rectangle of the window's; whole and in its place with neither.</summary>
	/// <param name="origin">Where what it stands in has its corner, in the window's coordinates.</param>
	public void Stand(Vector2 origin, Vector2 by, Rect2? cut)
	{
		Position = by - origin;
		_cut.ClipContents = cut is not null;
		_cut.Position = cut?.Position ?? Vector2.Zero;
		_cut.Size = cut?.Size ?? Vector2.Zero;
		Content.Position = -_cut.Position;
	}
}
