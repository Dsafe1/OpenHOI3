using System.Collections.Generic;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Small maps of one place side by side, a frame for each moment - an encirclement as it formed, at its largest and its
/// last land - all of one view, so that the strip reads as the place changing; and a legend of its shades, a label for
/// each role shown.
/// </summary>
public sealed class CWikiMapStrip
{
	public List<CWikiMapFrame> Frames { get; } = new();

	public CWikiMapView View { get; init; }

	public List<(EWikiMapRole Role, string Label)> Legend { get; } = new();
}
