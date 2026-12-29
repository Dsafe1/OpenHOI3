using System;
using System.Collections.Generic;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The faction map mode's colours, an enhanced game's: each province in the colour of its controller's faction, striped
/// with its owner's faction's, and one pale colour for the land of no faction. Made anew for each colouring of the map.
/// See <c>docs/mechanics/custommapmodes.md</c>, section 10.
/// </summary>
public sealed class CFactionMapColours
{
	/// <summary>The legend's name for the land of countries in no faction, and of nobody.</summary>
	public const string NoFaction = CCustomMapSources.TextPrefix + "NO_FACTION";

	/// <summary>The land of no faction: the light paper the Wiki's faction maps fade it toward.</summary>
	public static readonly CColor Neutral = Colour(Wiki.Maps.CWikiMapColouring.Pale);

	private readonly CGameState _state;
	private readonly Dictionary<string, CColor> _colours = new(StringComparer.OrdinalIgnoreCase);

	public CFactionMapColours(CGameState state)
	{
		_state = state;
		List<string> factions = CFactionColours.Factions(state);
		var legend = new List<(CColor Colour, string Label)>();
		for (int index = 0; index < factions.Count; index++)
		{
			CColor colour = Colour(CFactionColours.Of(factions, index));
			_colours[factions[index]] = colour;
			legend.Add((colour, factions[index]));
		}
		legend.Add((Neutral, NoFaction));
		Legend = legend;
	}

	/// <summary>Each colour with the localisation key of what it stands for: the factions, then no faction.</summary>
	public IReadOnlyList<(CColor Colour, string Label)> Legend { get; }

	/// <summary>A land province's colour and its stripes', the same whatever the player knows of it: who is in a faction is no secret.</summary>
	public (CColor Ground, CColor Stripes) Of(CProvince province)
	{
		CColor owner = Of(province.Owner);
		return (province.Controller is { } held && _state.Country(held) is not null ? Of(held) : owner, owner);
	}

	private CColor Of(CCountryTag? tag) =>
		tag is { } held && _state.Country(held) is { } country && _colours.TryGetValue(country.Faction, out CColor colour) ? colour : Neutral;

	private static CColor Colour((byte R, byte G, byte B) c) => new(c.R / 255f, c.G / 255f, c.B / 255f);
}
