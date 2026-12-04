using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Interface.Wiki.Maps;

/// <summary>
/// What a map on a page says, apart from how it is drawn (<c>docs/mechanics/wiki.md</c>, section 5a): the part of the map
/// it shows, the layers under every moment, the moments it steps through - an encirclement's three, a unit's service a
/// step at a time - each with layers of its own, the legend of its shades, and what its modes colour by: its sides and
/// each holder's colour (<see cref="EWikiMapMode"/>), the mode chosen as it is drawn. Plain data, built on the worker with the
/// page; a renderer draws a moment as the base layers and then the moment's, in order, and skips a layer it does not know.
/// </summary>
public sealed class CWikiMapScene
{
	public CWikiMapView View { get; init; }

	/// <summary>Drawn under every moment's own.</summary>
	public List<CWikiMapLayer> Layers { get; } = new();

	public List<CWikiMapMoment> Moments { get; } = new();

	/// <summary>A swatch and a label for each shade the moments show, in order.</summary>
	public List<(CWikiMapShade Shade, string Label)> Legend { get; } = new();

	/// <summary>
	/// Each holder's colour, a country's tag to its colour as the game's political map colours its land: for the political
	/// and mixed modes (<see cref="EWikiMapMode"/>). Filled as the scene is built, so that a renderer reads no game.
	/// </summary>
	public Dictionary<string, CWikiMapShade> Countries { get; } = new();

	/// <summary>
	/// The sides the scene tells of, numbered from 1 in this order (<see cref="CWikiMapBorders.Sides"/>): a shade and a label
	/// each - an encirclement's encircler's and trapped country's.
	/// </summary>
	public List<(CWikiMapShade Shade, string Label)> Sides { get; } = new();

	/// <summary>
	/// The legend in a mode: the entries whose shades the mode shows (<see cref="CWikiMapColouring.InLegend"/>); the sides
	/// named as the moment shown names them (<see cref="CWikiMapMoment.SideLabels"/>), where one is given.
	/// </summary>
	public IEnumerable<(CWikiMapShade Shade, string Label)> LegendIn(EWikiMapMode mode, CWikiMapMoment? moment = null) =>
		mode == EWikiMapMode.Factions && Sides.Count > 0
			? FactionsLegend(moment)
			: Legend.Where(entry => CWikiMapColouring.InLegend(entry.Shade, mode))
				.Select(entry => moment is null || entry.Shade.Own ? entry : (entry.Shade, moment.Label(entry.Shade.Role, entry.Label)));

	/// <summary>
	/// Everything a moment shows, bottom first: the scene's layers, then its own - each as the moment's hour shows it, what is
	/// keyed by time cut at it (<see cref="CWikiMapTime"/>): the land's changes made by then, a road so far, the markers then.
	/// </summary>
	public IEnumerable<CWikiMapLayer> LayersOf(CWikiMapMoment moment) => Layers.Concat(moment.Layers).Select(layer => CWikiMapTime.At(layer, moment.Hour));

	/// <summary>
	/// The mode a picture of the scene is drawn in where its page offers no choice of modes - a map in an infobox; null
	/// for the window's choice.
	/// </summary>
	public EWikiMapMode? Mode { get; init; }

	/// <summary>
	/// How much of a holder's own colour the factions' mode lets through its side's, and how far it fades the land of no side
	/// toward the paper (<see cref="CWikiMapColouring.FactionTint"/>, <see cref="CWikiMapColouring.NeutralFade"/>): a video
	/// wants a side to read as one colour, and the neutrals quieter.
	/// </summary>
	public double FactionTint { get; init; } = CWikiMapColouring.FactionTint;

	public double NeutralFade { get; init; } = CWikiMapColouring.NeutralFade;

	/// <summary>
	/// The mode a window that offers a choice of modes first draws the scene in, until the reader chooses one
	/// (<c>wiki.md</c>, section 5a): a campaign's and a war's the factions', as a video of the war is drawn; null for the
	/// window's own. <see cref="Mode"/>, where a scene names one, stands over it.
	/// </summary>
	public EWikiMapMode? Prefers { get; init; }

	/// <summary>
	/// The legend in the factions' mode: each side in its own shade, then the land of no side in the paper it is faded
	/// toward, and every entry whose shade the mode keeps - the page's subject, a colour of the page's own; the sides' roles
	/// are the sides' shades there, and not given twice.
	/// </summary>
	private IEnumerable<(CWikiMapShade Shade, string Label)> FactionsLegend(CWikiMapMoment? moment)
	{
		for (int i = 0; i < Sides.Count; i++)
		{
			yield return (Sides[i].Shade, moment?.SideLabels is { } labels && i < labels.Count ? labels[i] : Sides[i].Label);
		}
		foreach ((CWikiMapShade shade, string label) in Legend)
		{
			if (!shade.Own && shade.Role == EWikiMapRole.Other)
			{
				(byte r, byte g, byte b) = CWikiMapColouring.Pale;
				yield return (CWikiMapShade.Colour(r, g, b), label);
			}
			else if (shade.Own || !shade.IsSea && CWikiMapColouring.KeepsShade(shade))
			{
				yield return (shade, label);
			}
		}
	}
}
