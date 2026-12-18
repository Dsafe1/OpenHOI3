using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, under an enhanced mod's map look that asks for it (<c>day_night</c>; <c>docs/mechanics/mapdraw.md</c>, section 9):
/// the sun over the map by the game's date and hour - eased between the hours, so that the night's edge moves rather than
/// steps - and the land's lights at night, made once from each province's industry, infrastructure and victory points.
/// In the lobby the sun stands where it does at one in the afternoon.
/// </summary>
public partial class CMapView
{
	/// <summary>The hour the sun is shown at, eased towards the game's.</summary>
	private float _sunHour = -1f;

	private bool _lightsMade;

	/// <summary>The lobby's hour.</summary>
	private const float LobbyHour = 13f;

	/// <summary>How fast the shown hour closes on the game's, a share a second.</summary>
	private const float SunEase = 4f;

	private void StepSun(double delta)
	{
		if (_surface is not { } surface)
		{
			return;
		}
		bool on = NewLook && _mapLook.DayNight;
		if (!on)
		{
			if (_sunHour >= 0f)
			{
				surface.SetSun(Vector4.Zero, new Vector4(0, 0, 1, 1));
				_sunHour = -1f;
			}
			return;
		}
		if (!_lightsMade && _state is not null && !GameBusy)
		{
			MakeLights(surface);
		}
		// The game's hour and day read only while its hours are not running beside the frame; held as they were meanwhile.
		if (_state is not null && !GameBusy)
		{
			_sunGameHour = _state.Hour;
			_sunDayOfYear = CMapSun.DayOfYear(_state.Date.Month, _state.Date.Day);
		}
		float wanted = IsLobby || _state is null ? LobbyHour : _sunGameHour;
		if (_sunHour < 0f)
		{
			_sunHour = wanted;
		}
		else
		{
			// The short way round the day.
			float gap = Mathf.Wrap(wanted - _sunHour, -12f, 12f);
			_sunHour = Mathf.Wrap(_sunHour + gap * Mathf.Min(1f, (float)delta * SunEase), 0f, 24f);
		}
		int dayOfYear = _state is null ? 1 : _sunDayOfYear;
		var sun = new Vector4(CMapSun.OverheadLongitude(_sunHour), CMapSun.Declination(dayOfYear), 1f, 0f);
		(float greenwich, float equator, float degreeX, float degreeY) = _mapLook.Globe;
		var globe = new Vector4(greenwich / _map.Width, equator / _map.Height, degreeX / _map.Width, degreeY / _map.Height);
		surface.SetSun(sun, globe);
	}

	private float _sunGameHour = LobbyHour;
	private int _sunDayOfYear = 1;

	/// <summary>
	/// The land's lights made from the provinces as they stand: each owned land province by its label, the texture's rows
	/// counted from the south as the land effects read the map's textures (the distance fields' and the relief's too).
	/// </summary>
	private void MakeLights(CMapSurface surface)
	{
		_lightsMade = true;
		CBuilding? industry = null;
		CBuilding? infrastructure = null;
		foreach (CBuilding building in _state.Buildings)
		{
			industry ??= building.Key == "industry" ? building : null;
			infrastructure ??= building.Key == "infra" ? building : null;
		}
		var places = new List<(System.Numerics.Vector2, float, int)>();
		foreach (CProvince province in _state.Provinces)
		{
			if (province.IsSea || province.Owner is null || province.Id <= 0 || province.Id >= _map.LabelPositions.Count)
			{
				continue;
			}
			float factories = industry is null ? 0f : (float)province.BuildingLevel(industry).Raw / 1000f;
			float roads = infrastructure is null ? 0f : (float)province.BuildingLevel(infrastructure).Raw / 1000f;
			float strength = Mathf.Clamp(0.07f * factories + 0.01f * Mathf.Max(0f, roads - 3f) + 0.03f * Mathf.Min(province.Points, 10), 0f, 1f);
			// The world's point, its y counted from the south, as the land effects read the map's textures.
			var label = _map.LabelPositions[province.Id];
			var place = new System.Numerics.Vector2(label.X + 0.5f, label.Y + 0.5f);
			places.Add((place, strength, province.Id));
		}
		byte[] lights = CNightLights.Make(_map.Width, _map.Height, places, out int width, out int height);
		surface.SetNightLights(lights, width, height);
	}
}
