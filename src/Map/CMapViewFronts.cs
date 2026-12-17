using System;
using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, under an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): the fronts - the borders between
/// provinces whose controllers are at war - handed to the surface whenever who holds what or who fights whom has changed
/// (<see cref="CMapSurface.SetFronts"/>). Not in the lobby.
/// </summary>
public partial class CMapView
{
	/// <summary>What the fronts were last made for: each province's controller and the pairs at war.</summary>
	private string _frontsMade = "";

	private void UpdateFronts()
	{
		if (_surface is not { } surface || !NewLook || IsLobby || _state is null || GameBusy)
		{
			return;
		}
		var index = new Dictionary<CCountryTag, int>();
		var tags = new List<CCountryTag>();
		var controllerOf = new int[_map.ProvinceCount];
		Array.Fill(controllerOf, -1);
		foreach (CProvince province in _state.Provinces)
		{
			if (province.IsSea || province.Controller is not { } tag || province.Id <= 0 || province.Id >= controllerOf.Length)
			{
				continue;
			}
			if (!index.TryGetValue(tag, out int i))
			{
				i = tags.Count;
				index[tag] = i;
				tags.Add(tag);
			}
			controllerOf[province.Id] = i;
		}
		int count = tags.Count;
		var enemies = new bool[count * count];
		var fighting = new List<int>();
		for (int i = 0; i < count; i++)
		{
			if (_state.IsAtWar(tags[i]))
			{
				fighting.Add(i);
			}
		}
		var signature = new System.Text.StringBuilder();
		foreach (int a in fighting)
		{
			foreach (int b in fighting)
			{
				if (a < b && CMovementRules.IsEnemy(_state, tags[a], tags[b]))
				{
					enemies[a * count + b] = enemies[b * count + a] = true;
					signature.Append(tags[a].Value).Append(tags[b].Value);
				}
			}
		}
		if (signature.Length > 0)
		{
			signature.Append('|');
			foreach (int c in controllerOf)
			{
				signature.Append((char)('0' + Math.Max(-1, c) % 64));
			}
		}
		string made = signature.ToString();
		if (made == _frontsMade)
		{
			return;
		}
		_frontsMade = made;
		surface.SetFronts(controllerOf, enemies, count);
	}
}
