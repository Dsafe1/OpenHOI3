namespace OpenHOI3.Content.Windows;

/// <summary>
/// One element of the interface on screen, as a page that inspects the interface sees it
/// (<see cref="IInterfaceInspector"/>; <c>docs/mechanics/modwindows.md</c>, section 6.9).
/// </summary>
/// <param name="Id">A number for the element, kept while it lives: what a page asks about it by.</param>
/// <param name="Name">The name its interface file gives it.</param>
/// <param name="Kind">The keyword it was declared with - <c>instantTextBoxType</c>, <c>guiButtonType</c>.</param>
/// <param name="File">The interface file that declared it, below the install or the mod.</param>
/// <param name="Line">The line of that file its declaration begins on.</param>
/// <param name="TakesMouse">Whether it is the element that takes the mouse there: the one a click or a tooltip goes to.</param>
/// <param name="Shown">Whether it is shown.</param>
/// <param name="HasFont">Whether it draws text in a font its interface file named, which a page may change.</param>
/// <param name="Font">The font it draws in now, by the name the interface files give it; empty where it draws none.</param>
/// <param name="DeclaredFont">The font its interface file names.</param>
/// <param name="Text">What it shows, colour escapes and all, on one line.</param>
public sealed record CInterfaceElement(int Id, string Name, string Kind, string File, int Line, bool TakesMouse, bool Shown,
	bool HasFont, string Font, string DeclaredFont, string Text);
