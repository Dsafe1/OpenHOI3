using System.Collections.Generic;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// The interface on screen as a page inspects it - which element is under the mouse, and drawing an element's text in
/// another font: what a mod's debugging page asks through <c>OpenHOI3.Interface</c>
/// (<c>docs/mechanics/modwindows.md</c>, section 6.9). The client answers, which holds the elements; nothing here is
/// the game's, so a page asks it as it draws.
///
/// A change of font is the screen's alone, as a page's own look is: no order, no part of the game, not saved, and gone
/// when the element is made again - a window closed and opened.
/// </summary>
public interface IInterfaceInspector
{
	/// <summary>What is under the mouse now, or what last was while the mouse is over a page.</summary>
	CInterfaceUnderMouse UnderMouse();

	/// <summary>The element of that number, or null where it is gone.</summary>
	CInterfaceElement? Element(int id);

	/// <summary>Every font the interface files declare, by name.</summary>
	IReadOnlyList<CInterfaceFont> Fonts();

	/// <summary>
	/// The element's text drawn in the font of that name from now on - and, with <paramref name="everyOfName"/>, every
	/// other element on screen of the element's name that draws text. Answers how many were changed; -1 where no font
	/// of that name could be loaded.
	/// </summary>
	int SetFont(int id, string font, bool everyOfName);

	/// <summary>Every element changed and still there given back the font its file names. Answers how many.</summary>
	int Restore();

	/// <summary>How many elements still there are drawn in another font than their file's.</summary>
	int Changed { get; }

	/// <summary>
	/// The next press of the left button on the interface picks the element under it, and does nothing else: no button
	/// is pressed by it. The right button or Escape gives the picking up.
	/// </summary>
	void StartPick();

	/// <summary>Gives a picking started up.</summary>
	void CancelPick();

	/// <summary>Whether a picking is under way.</summary>
	bool Picking { get; }

	/// <summary>The element picked since this was last asked, once; null where none was.</summary>
	int? TakePicked();
}
