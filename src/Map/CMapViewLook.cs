using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Map;

/// <summary>
/// The mod's map look as the view goes by it, taken anew as another theme of the declared interface is put in force
/// (<c>docs/mechanics/mapdraw.md</c>, section 9): the lean, the screen pass, the fades and the counters' motion at once, the
/// map's colours in the next frame that may read the game. And the lobby's chosen country lit, where the look asks for it.
/// </summary>
public partial class CMapView
{
	/// <summary>Whose look the view goes by.</summary>
	private CGuiContext? _lookOf;

	/// <summary>The provinces of the lobby's chosen country.</summary>
	private readonly HashSet<int> _chosen = new();

	/// <summary>The look followed from now on, or no longer.</summary>
	private void FollowMapLook(bool follow)
	{
		if (_lookOf is not { } gui)
		{
			return;
		}
		gui.MapLookChanged -= TakeMapLook;
		if (follow)
		{
			gui.MapLookChanged += TakeMapLook;
			TakeMapLook();
		}
	}

	private void TakeMapLook()
	{
		CMapLook before = _mapLook;
		CMapLook now = _lookOf!.MapLook;
		if (ReferenceEquals(before, now))
		{
			return;
		}
		_mapLook = now;
		if (_counters is not null && before.CounterMotion != now.CounterMotion)
		{
			_counters.MotionLook = now.CounterMotion;
		}
		if (_battles is not null && before.Battles != now.Battles)
		{
			_battles.Look = now.Battles;
		}
		if (!ReferenceEquals(before.CountryColours, now.CountryColours) || before.Lamp != now.Lamp)
		{
			MakeColoursAgain();
		}
		TakeNameColour();
	}

	/// <summary>The map's colours made again in the next frame in which the game may be read.</summary>
	private void MakeColoursAgain() => _coloursUnder = -1;

	/// <summary>The lobby's chosen country kept, and the colours made again where the look lights it.</summary>
	private void TakeChosen()
	{
		if (!IsLobby || _chosen.SetEquals(_selection))
		{
			return;
		}
		_chosen.Clear();
		_chosen.UnionWith(_selection);
		if (_mapLook.Lamp is not null && NewLook)
		{
			MakeColoursAgain();
		}
	}

	/// <summary>The countries' names in the look's one colour, or each in its own - under the player's Legacy map too - and the provinces' likewise.</summary>
	private void TakeNameColour()
	{
		if (_names is not null)
		{
			_names.Ink = NewLook && _mapLook.NameColour is { } ink ? new Color(ink.X, ink.Y, ink.Z) : null;
			_names.LitInk = NewLook && _mapLook.NameColourLit is { } lit ? new Color(lit.X, lit.Y, lit.Z) : null;
		}
		if (_provinceNames is not null)
		{
			_provinceNames.Ink = NewLook && _mapLook.ProvinceNameColour is { } small ? new Color(small.X, small.Y, small.Z) : null;
			_provinceNames.SeaInk = NewLook && _mapLook.ProvinceNameColourSea is { } sea ? new Color(sea.X, sea.Y, sea.Z) : null;
			_provinceNames.SeaEdge = NewLook && _mapLook.ProvinceNameEdgeSea is { } edge ? new Color(edge.X, edge.Y, edge.Z) : null;
		}
	}

	/// <summary>The provinces' names on the land wholly in the lamp's light in the look's colour for them, as this colouring lit it: the names are drawn while the game may not be read.</summary>
	private void LightNames(byte[]? light)
	{
		if (_provinceNames is not null)
		{
			_provinceNames.LitInk = light is not null && NewLook && _mapLook.ProvinceNameColourLit is { } lit ? new Color(lit.X, lit.Y, lit.Z) : null;
			_provinceNames.TakeLight(light);
		}
	}

	/// <summary>The light of each province as it is worked out, kept from one colouring to the next.</summary>
	private byte[]? _lightBytes;

	/// <summary>Whose light it is: the player's, in the lobby the chosen country's; null where all is lit.</summary>
	private CCountryTag? _lightOf;

	/// <summary>The light of a holder's land not seen and seen, for this colouring.</summary>
	private readonly Dictionary<(CCountryTag? Holder, bool Seen), byte> _lightKnown = new();

	/// <summary>The bytes to work the light out into, where the look has a lamp and the owners' colours are what is shown; else null.</summary>
	private byte[]? BeginLight()
	{
		if (_mapLook.Lamp is null || !PoliticalShown || OverrideColours is not null)
		{
			_names?.LightOn(null);
			return null;
		}
		_lightOf = !IsLobby ? Player : _chosen.Count > 0 ? _state.Provinces[_chosen.First()].Owner : null;
		_names?.LightOn(_lightOf);
		_lightKnown.Clear();
		return _lightBytes ??= new byte[_map.ProvinceCount];
	}

	private byte LightOn(CProvince province, bool seen)
	{
		var key = (province.Controller, seen);
		if (!_lightKnown.TryGetValue(key, out byte light))
		{
			_lightKnown[key] = light = (byte)(CMapLight.On(_state, province.Controller, _lightOf, seen, _mapLook.Lamp!) * 255f + 0.5f);
		}
		return light;
	}
}
