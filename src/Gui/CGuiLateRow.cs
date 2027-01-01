using System;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// A row's place in a <see cref="CGuiListBox"/>, the size of the row and empty until the list first shows it, when what it
/// holds is made: for a list of hundreds of rows of which a few are in view. Once made it stays. Ours; what is on screen is
/// the same (<c>docs/performance.md</c>, section 65).
/// </summary>
public partial class CGuiLateRow : Control
{
	private Func<Control?>? _make;

	/// <param name="size">The row's size, which the list counts its rows by before any is made.</param>
	/// <param name="make">Makes what the row holds, its upper left corner the row's; null where it cannot be made.</param>
	public CGuiLateRow(Vector2 size, Func<Control?> make)
	{
		_make = make;
		Name = "Row";
		MouseFilter = MouseFilterEnum.Ignore;
		Size = size;
		Visible = false;
	}

	public override void _Notification(int what)
	{
		if (what != NotificationVisibilityChanged || !Visible || _make is not { } make)
		{
			return;
		}
		_make = null;
		if (make() is { } content)
		{
			AddChild(content);
		}
	}
}
