using Godot;
using OpenHOI3.Ui;

namespace OpenHOI3.Gui;

/// <summary>
/// What a declared window itself has to say under the pointer (<c>docs/mechanics/uilanguage.md</c>, section 16): the
/// <c>tooltip</c> of a part that is nothing to press, and the whole of words drawn cut - of the window that what is hovered
/// stands in, and of the windows in it that let the pointer through, a row that is nothing to press. They take no pointer:
/// what they lie on keeps its presses. Nothing is made or measured to find them; the surfaces with any are known, and where
/// none of those under a pointer at rest says anything they are asked again ten times a second and not every frame.
/// </summary>
public sealed class CTooltipUnder
{
	/// <summary>How long a pointer at rest is taken to be over nothing still, in milliseconds.</summary>
	private const ulong Rest = 100;

	/// <summary>Where nothing was found in the windows of what is hovered, a part's words and cut ones apart.</summary>
	private readonly (Vector2 Mouse, ulong Hovered, ulong Until)[] _nothing = new (Vector2, ulong, ulong)[2];

	/// <summary>The words of a part under a point of the canvas, and where it stands on it; null where none has any, or what is hovered is drawn over it.</summary>
	/// <param name="answered">Whether what is hovered says something itself: then only a part drawn over it is asked.</param>
	public (string Words, Vector2 At)? Part(Viewport viewport, Vector2 mouse, bool answered) => Find(viewport, mouse, answered, cut: false);

	/// <summary>The whole of the words cut under a point of the canvas, and where they stand on it; null where none are.</summary>
	public (string Words, Vector2 At)? Cut(Viewport viewport, Vector2 mouse) => Find(viewport, mouse, answered: false, cut: true);

	private (string, Vector2)? Find(Viewport viewport, Vector2 mouse, bool answered, bool cut)
	{
		if (CUiLeanPane.Under(viewport) is not { } hovered || hovered is CUiVeil)
		{
			return null;
		}
		if (cut && hovered is IUiTips { Cut: { } cell })
		{
			return cell;                                    // a table's own
		}
		if (SurfaceOver(hovered) is not { } surface)
		{
			return null;
		}
		if ((cut ? surface.CutAt(mouse) : surface.WordsAt(mouse, answered ? surface.OrderOf(hovered) : -1)) is { } own)
		{
			return own;
		}
		// What lets the pointer through lies over what took it only where that is a list or the window's own ground.
		Node? under = hovered is CUiSurface or CUiLeanFace ? surface.GetParent() : hovered as CGuiListBox;
		ref (Vector2 Mouse, ulong Hovered, ulong Until) nothing = ref _nothing[cut ? 1 : 0];
		ulong now = Time.GetTicksMsec();
		if (under is null || (nothing.Mouse == mouse && nothing.Hovered == hovered.GetInstanceId() && now < nothing.Until))
		{
			return null;
		}
		for (int index = surface.Client.WithWords.Count - 1; index >= 0; index--)
		{
			CUiSurface inside = surface.Client.WithWords[index];
			if (inside != surface && inside.IsVisibleInTree() && under.IsAncestorOf(inside)
				&& (cut ? inside.CutAt(mouse) : inside.WordsAt(mouse, -1)) is { } found)
			{
				return found;
			}
		}
		nothing = (mouse, hovered.GetInstanceId(), now + Rest);
		return null;
	}

	/// <summary>The surface of the nearest declared window a control stands in.</summary>
	private static CUiSurface? SurfaceOver(Control control)
	{
		for (Node? node = control; node is not null; node = node.GetParent())
		{
			if (node is CGuiWindow { OwnSurface: { } surface })
			{
				return surface;
			}
		}
		return null;
	}
}
