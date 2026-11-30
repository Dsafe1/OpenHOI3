using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// What the map's cursor is chosen from, as it stands this frame (<see cref="CMapCursor"/>).
/// </summary>
/// <param name="Dragging">The left button held and moved far enough to be a drag.</param>
/// <param name="DragArmed">The left button down on the map and not yet a drag.</param>
/// <param name="Units">The selected units, the first being the one whose row comes first.</param>
/// <param name="ProvincesSelected">Whether a province is selected - with no unit, the selection's kind.</param>
/// <param name="MayPlace">While something from the deploy menu is being placed, whether it may go in a province; else null.</param>
/// <param name="UnderPointer">The province under the pointer, or 0.</param>
/// <param name="OverInterface">The pointer is over an element of the interface.</param>
/// <param name="HoveredUnit">The unit whose counter is under the pointer, if any.</param>
/// <param name="HoveredPicture">A building's picture or a battle's marker is under the pointer, with no counter.</param>
public sealed record CMapCursorScene(bool Dragging, bool DragArmed, IReadOnlyList<CUnit> Units, bool ProvincesSelected,
	Func<CProvince, bool>? MayPlace, int UnderPointer, bool OverInterface, CUnit? HoveredUnit, bool HoveredPicture);
