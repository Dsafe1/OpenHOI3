using System;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// The box of a declared window's <c>field</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.2): an edit box as the interface files'
/// are, with the words of the mod's for its tooltip. What lies behind its line is its node's style.
/// </summary>
public partial class CUiTyped : CGuiTextBox, IUiTips
{
	/// <summary>What its tooltip says now; nothing where it has none, and then what it stands on says its own.</summary>
	public Func<string> Words { get; set; } = () => "";

	public (string Text, Vector2 At)? Tip => Words() is { Length: > 0 } words ? (words, GetGlobalTransform() * Vector2.Zero) : null;
}
