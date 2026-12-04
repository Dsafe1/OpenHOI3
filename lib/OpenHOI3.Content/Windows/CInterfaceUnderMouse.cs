using System.Collections.Generic;

namespace OpenHOI3.Content.Windows;

/// <summary>
/// What of the interface is under the mouse (<see cref="IInterfaceInspector.UnderMouse"/>).
/// </summary>
/// <param name="Held">
/// Whether this is what was under it when it last stood over the interface: while it is over a window of the drawing
/// library - a page - the answer is kept, so that it does not follow the mouse across the interface on its way there.
/// </param>
/// <param name="Elements">Every element whose box holds the mouse, from the furthest back to the frontmost, as drawn.</param>
public sealed record CInterfaceUnderMouse(bool Held, IReadOnlyList<CInterfaceElement> Elements);
