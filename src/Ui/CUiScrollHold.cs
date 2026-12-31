using System;
using Godot;

namespace OpenHOI3.Ui;

/// <summary>
/// What holds the engine's elements that stand in a declared <c>scroll</c> (<c>docs/mechanics/uilanguage.md</c>, section
/// 16): cut at the scroll's rectangle, their own pictures and rows with them, and moved with the content by one position.
/// It takes no pointer of its own; the wheel over whatever it holds comes up to it from there, an element taking every
/// other event itself.
/// </summary>
public partial class CUiScrollHold : Control
{
	private readonly CUiScrollPane _pane;
	private readonly Control _cut;

	public CUiScrollHold(CUiScrollPane pane)
	{
		_pane = pane;
		Name = "UiScrollHold";
		MouseFilter = MouseFilterEnum.Pass;
		_cut = new Control { Name = "Cut", ClipContents = true, MouseFilter = MouseFilterEnum.Ignore };
		Content = new Control { Name = "Content", MouseFilter = MouseFilterEnum.Ignore };
		AddChild(_cut);
		_cut.AddChild(Content);
	}

	/// <summary>What the elements stand in: their places are measured from the scroll's corner, as if it stood at its top.</summary>
	public Control Content { get; }

	/// <summary>Over the scroll's rectangle, in the coordinates of what it stands in.</summary>
	public void Cover(Rect2 rect)
	{
		Position = rect.Position;
		Size = _cut.Size = Content.Size = rect.Size;
	}

	/// <summary>The content moved so far up.</summary>
	public void Move(double down) => Content.Position = new Vector2(0f, -(float)down);

	/// <summary>Never under the pointer itself: only what it holds is.</summary>
	public override bool _HasPoint(Vector2 point) => false;

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel && _pane.Scrolls)
		{
			_pane.GlideNotches(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
			AcceptEvent();
		}
	}

	/// <summary>
	/// A row of a declared window's list brought into view, gliding as the wheel sends it there, where it is not all in view: by the
	/// list where that scrolls itself, and by each scroll it stands in (<c>docs/mechanics/uilanguage.md</c>, section 16).
	/// </summary>
	public static void Reveal(Control row)
	{
		for (Node? at = row.GetParent(); at is not null; at = at.GetParent())
		{
			if (at is Gui.CGuiListBox list)
			{
				list.Reach(row);
			}
			else if (at is CUiScrollHold hold)
			{
				Rect2 stands = hold.Content.GetGlobalTransform().AffineInverse() * row.GetGlobalRect();
				hold._pane.Reach(stands.Position.Y, stands.Size.Y, hold.Size.Y);
			}
		}
	}

	/// <summary>Whether something stands in one that has more than it shows, at any depth: the wheel over it is that scroll's.</summary>
	public static bool Scrolls(Node node)
	{
		for (Node? at = node.GetParent(); at is not null; at = at.GetParent())
		{
			if (at is CUiScrollHold { _pane.Scrolls: true })
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>Whether something stands in one, at any depth: the wheel it has no use for is the scroll's.</summary>
	public static bool Holds(Node node)
	{
		for (Node? at = node.GetParent(); at is not null; at = at.GetParent())
		{
			if (at is CUiScrollHold)
			{
				return true;
			}
		}
		return false;
	}
}
