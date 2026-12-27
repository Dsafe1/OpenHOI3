using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Where a dragged row would land in the outliner: the place in the list, and how to show it - a line above the row of
/// that number, further right where that is inside a group, or the group's own row marked where it goes into it last.
/// </summary>
public readonly record struct COutlinerDropTarget(COutlinerPlace Place, int Row, bool IsInside = false, bool IsOnGroup = false);
