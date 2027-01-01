using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Movement;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Sim.Convoys;

/// <summary>
/// How dangerous a country knows each sea to be for its convoys, in thousandths. Ours, kept for every country at war of an
/// enhanced game with <see cref="EChoice.ConvoySeaMarks"/>, and made of what the country was told or saw and of nothing
/// else. See <c>docs/mechanics/ownconvoys.md</c>, section 4:
///
///     a ship of its convoys sunk, where its owner is told the place;
///     an enemy fleet at sea where the country's map shows a unit, once a day;
///     both half as much in each sea beside, and fading day by day;
///     and, worked out when asked and not kept, the water around a harbour an enemy holds.
/// </summary>
public static class CConvoyDanger
{
	/// <summary>What a ship sunk adds, in the <c>military</c> defines.</summary>
	public const string SunkDefine = "OPENHOI_CONVOY_DANGER_SUNK";

	/// <summary>What an enemy fleet seen adds a day.</summary>
	public const string SeenDefine = "OPENHOI_CONVOY_DANGER_SEEN";

	/// <summary>How many thousandths of what is kept goes each day.</summary>
	public const string FadeDefine = "OPENHOI_CONVOY_DANGER_FADE";

	/// <summary>What the water an enemy's harbour opens onto has.</summary>
	public const string PortDefine = "OPENHOI_CONVOY_DANGER_PORT";

	/// <summary>How many provinces out from that water the danger reaches, that one the first.</summary>
	public const string ReachDefine = "OPENHOI_CONVOY_DANGER_REACH";

	internal const long Sunk = 100 * CFixedPoint.Scale;
	private const long Seen = 20 * CFixedPoint.Scale;
	private const long Fade = 30 * CFixedPoint.Scale;
	private const long Port = 300 * CFixedPoint.Scale;

	private const long Reach = 2 * CFixedPoint.Scale;

	/// <summary>
	/// A raid sank ships of a country's convoy in a sea province, and the country is told so. Two halves of an odd figure
	/// are cut towards nought.
	/// </summary>
	public static void NoteLoss(CGameState state, CCountryTag owner, int province, int ships)
	{
		if (ships > 0 && state.Rules.Chooses(EChoice.ConvoySeaMarks) && state.Country(owner) is { } country)
		{
			Add(state, country, state.Province(province), ships * Figure(state, SunkDefine, Sunk) / CFixedPoint.Scale);
		}
	}

	/// <summary>
	/// The day's step, right after what every country knows is made again (<see cref="CProvinceIntel.Rebuild"/>): a country
	/// at peace forgets all of it, one at war a part, and then sees what it sees today.
	/// </summary>
	public static void RunDaily(CGameState state)
	{
		if (!state.Rules.Chooses(EChoice.ConvoySeaMarks))
		{
			return;
		}
		var atWar = new List<CCountry>();
		long left = Math.Max(0, CFixedPoint.Scale * CFixedPoint.Scale - Figure(state, FadeDefine, Fade));
		foreach (CCountry country in state.Countries)
		{
			if (!state.IsAtWar(country.Tag))
			{
				country.ConvoyDanger.Clear();
				continue;
			}
			atWar.Add(country);
			foreach ((int province, int danger) in country.ConvoyDanger.ToArray())
			{
				Set(country, province, danger * left / (CFixedPoint.Scale * CFixedPoint.Scale));
			}
		}

		long seen = Figure(state, SeenDefine, Seen) / CFixedPoint.Scale;
		foreach (CCountry enemy in atWar)
		{
			foreach (CUnit unit in enemy.AllUnits())
			{
				if (unit.Kind != EUnitKind.Navy || unit.Location <= 0 || unit.Location >= state.Provinces.Count)
				{
					continue;
				}
				CProvince here = state.Province(unit.Location);
				if (!here.IsSea)
				{
					continue;
				}
				foreach (CCountry country in atWar)
				{
					// At 2 the map shows a unit and not which: so nothing of the fleet itself is asked.
					if (CProvinceIntel.Level(state, here, country.Tag) >= CProvinceIntel.AtSea
						&& CCountryLists.AtWar(state, country.Tag, enemy.Tag))
					{
						Add(state, country, here, seen);
					}
				}
			}
		}
	}

	/// <summary>
	/// All the danger a country knows today, by sea province: what it keeps, and the water around the harbours its enemies
	/// hold. What the AI decides by and what the map tells the player; empty in a game without the choice. Made afresh at
	/// each call, so one look at many ways asks it once.
	/// </summary>
	public static Dictionary<int, int> Known(CGameState state, CCountry country)
	{
		if (!state.Rules.Chooses(EChoice.ConvoySeaMarks))
		{
			return new Dictionary<int, int>();
		}
		Dictionary<int, int> known = AroundEnemyPorts(state, country);
		foreach ((int province, int danger) in country.ConvoyDanger)
		{
			known[province] = known.GetValueOrDefault(province) + danger;
		}
		return known;
	}

	/// <summary>The danger of a way: that of its provinces added up.</summary>
	public static long Exposure(IReadOnlyDictionary<int, int> known, IEnumerable<int> path)
	{
		long exposure = 0;
		foreach (int province in path)
		{
			exposure += known.GetValueOrDefault(province);
		}
		return exposure;
	}

	/// <summary>
	/// The danger of the enemy's harbours alone: that of the nearest, several near one sea no more than one. Who holds which
	/// land is on everybody's map and that a port is there is taken as known; how large it is is not asked.
	/// </summary>
	public static Dictionary<int, int> AroundEnemyPorts(CGameState state, CCountry country)
	{
		var around = new Dictionary<int, int>();
		if (!state.IsAtWar(country.Tag))
		{
			return around;
		}
		long most = Figure(state, PortDefine, Port) / CFixedPoint.Scale;
		long reach = Figure(state, ReachDefine, Reach) / CFixedPoint.Scale;
		var ring = new List<int>();
		foreach (CProvince province in state.Provinces)
		{
			if (!province.IsSea && province.PortSea > 0 && province.Controller is { } holder
				&& CConvoyRules.IsHarbour(state, province) && CCountryLists.AtWar(state, country.Tag, holder)
				&& around.TryAdd(province.PortSea, (int)most))
			{
				ring.Add(province.PortSea);
			}
		}
		for (int steps = 1; steps < reach; steps++)
		{
			var next = new List<int>();
			foreach (int id in ring)
			{
				foreach (CProvince sea in SeasBeside(state, state.Province(id)))
				{
					if (around.TryAdd(sea.Id, (int)(most * (reach - steps) / reach)))
					{
						next.Add(sea.Id);
					}
				}
			}
			ring = next;
		}
		return around;
	}

	/// <summary>Adds so much to a sea and half of it to each sea beside.</summary>
	private static void Add(CGameState state, CCountry country, CProvince here, long danger)
	{
		if (!CSeaMarks.CanMark(here) || danger <= 0)
		{
			return;
		}
		Set(country, here.Id, country.ConvoyDanger.GetValueOrDefault(here.Id) + danger);
		foreach (CProvince sea in SeasBeside(state, here))
		{
			Set(country, sea.Id, country.ConvoyDanger.GetValueOrDefault(sea.Id) + danger / 2);
		}
	}

	private static void Set(CCountry country, int province, long danger)
	{
		if (danger < 1)
		{
			country.ConvoyDanger.Remove(province);
			return;
		}
		country.ConvoyDanger[province] = (int)Math.Min(danger, int.MaxValue);
	}

	/// <summary>The seas a ship can go to from this one, each once.</summary>
	internal static IEnumerable<CProvince> SeasBeside(CGameState state, CProvince here)
	{
		for (int at = 0; at < here.Edges.Length; at++)
		{
			CProvinceEdge edge = here.Edges[at];
			if (edge.Kind == EProvinceEdgeKind.Impassable || edge.To <= 0 || edge.To >= state.Provinces.Count
				|| !CSeaMarks.CanMark(state.Province(edge.To)))
			{
				continue;
			}
			bool before = false;
			for (int earlier = 0; earlier < at && !before; earlier++)
			{
				before = here.Edges[earlier].To == edge.To && here.Edges[earlier].Kind != EProvinceEdgeKind.Impassable;
			}
			if (!before)
			{
				yield return state.Province(edge.To);
			}
		}
	}

	/// <summary>A figure of a mod's <c>military</c> defines in thousandths, or the engine's own where it gives none.</summary>
	internal static long Figure(CGameState state, string define, long otherwise)
	{
		return state.Defines.Has(CConvoyRules.MilitarySection, define)
			? state.Defines[CConvoyRules.MilitarySection, define].Raw : otherwise;
	}
}
