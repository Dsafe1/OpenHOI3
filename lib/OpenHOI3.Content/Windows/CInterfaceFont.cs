namespace OpenHOI3.Content.Windows;

/// <summary>
/// A font the interface files declare, as a page that changes an element's font lists them
/// (<see cref="IInterfaceInspector.Fonts"/>).
/// </summary>
/// <param name="Name">The name an interface file gives it, which an element names it by.</param>
/// <param name="TrueType">Whether it is a <c>font = { }</c> entry, a typeface at a height, rather than a <c>bitmapfont</c>.</param>
/// <param name="File">The <c>.gfx</c> file that declared it.</param>
public sealed record CInterfaceFont(string Name, bool TrueType, string File);
