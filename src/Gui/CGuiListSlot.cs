using System;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// A row of a list not made yet (<see cref="CGuiListBox.AddLater"/>): as high as the row will be, and how to make it once it
/// comes near what the list shows. Never put in the tree, and nothing is drawn of it.
/// </summary>
public partial class CGuiListSlot : Control
{
	/// <summary>Makes the row; null where it cannot be, and the row stays empty.</summary>
	public Func<Control?> Make { get; init; } = () => null;

	/// <summary>A row it will be as high as, whatever that comes to once it is laid out; null for one as high as it was said.</summary>
	public Control? Like { get; init; }
}
