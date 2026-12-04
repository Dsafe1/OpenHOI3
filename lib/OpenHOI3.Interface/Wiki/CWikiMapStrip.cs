using System.Collections.Generic;
using OpenHOI3.Interface.Wiki.Maps;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// Maps of one place, a frame for each moment - an encirclement as it formed, at its largest and its last land - all of
/// one view, so that the strip reads as the place changing; and a legend of its shades, a label for each role shown. The
/// window lays them out by <see cref="Layout"/>.
/// </summary>
public sealed class CWikiMapStrip
{
	public List<CWikiMapFrame> Frames { get; } = new();

	public CWikiMapView View { get; init; }

	public List<(EWikiMapRole Role, string Label)> Legend { get; } = new();

	/// <summary>The scene the strip shows, a frame a moment (<c>wiki.md</c>, section 5a); null for a strip made of roles alone.</summary>
	public CWikiMapScene? Scene { get; init; }

	/// <summary>
	/// The mode the strip is drawn in, the reader not offered a choice: a map a page of the player's notes asks for in one
	/// (<c>wiki.md</c>, section 8.1); null for the window's choice.
	/// </summary>
	public EWikiMapMode? Mode { get; init; }

	/// <summary>
	/// How the window lays its frames out (<see cref="EWikiMapLayout"/>; <c>wiki.md</c>, section 5a): one under another, one
	/// picture stepped by a slider or switched by buttons, or a row of small ones. A saved page shows every frame.
	/// </summary>
	public EWikiMapLayout Layout { get; init; }

	/// <summary>
	/// A strip of a scene: its view, a frame for each moment with the moment's caption and hour, and the legend's shades that
	/// are roles' - a colour of a page's own has no role to stand for it in this legend, and is left out of it.
	/// </summary>
	public static CWikiMapStrip Of(CWikiMapScene scene, EWikiMapLayout layout = EWikiMapLayout.Column)
	{
		var strip = new CWikiMapStrip { View = scene.View, Scene = scene, Layout = layout };
		foreach (CWikiMapMoment moment in scene.Moments)
		{
			strip.Frames.Add(new CWikiMapFrame { Caption = moment.Caption, Hour = moment.Hour, Moment = moment });
		}
		foreach ((CWikiMapShade shade, string label) in scene.Legend)
		{
			if (!shade.Own)
			{
				strip.Legend.Add((shade.Role, label));
			}
		}
		return strip;
	}
}
