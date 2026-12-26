using Godot;

namespace OpenHOI3.Ui;

/// <summary>A control of a declared window's own that has words for the engine's tooltip: the window's surface for a <c>key</c>, a <c>table</c> for a cell.</summary>
public interface IUiTips
{
	/// <summary>What is under the pointer says, and where it stands on the screen; null where it says nothing.</summary>
	(string Text, Vector2 At)? Tip { get; }

	/// <summary>The whole of words of its own that are drawn cut under the pointer, and where they stand; null where none are.</summary>
	(string Whole, Vector2 At)? Cut => null;
}
