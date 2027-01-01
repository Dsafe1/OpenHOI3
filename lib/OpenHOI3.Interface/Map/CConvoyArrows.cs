using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Aid;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The arrows the supply and naval map modes draw along convoys' ways: one for each of the player's convoys and for each
/// lend-lease convoy he gives, province to province, as the original makes them. See
/// <c>docs/mechanics/convoyarrows.md</c> and <c>reversing/findings/FINDINGS-convoyarrows.md</c>.
/// </summary>
public static class CConvoyArrows
{
	/// <summary>How far a supply convoy's points are moved, right and north, beside a resource convoy's on the same way [exe].</summary>
	public const int SupplyShift = 3;

	/// <summary>How far past a leg's end its last point is, as a share of the leg [exe].</summary>
	public const float Overrun = 0.25f;

	/// <summary>
	/// How many arrows the player should have: one for each of his convoys and each lend-lease convoy he gives. Fewer
	/// held than this and they are made again.
	/// </summary>
	public static int Wanted(CGameState state, CCountry player)
	{
		int wanted = player.Convoys.Count;
		foreach (CConvoy _ in Given(state, player))
		{
			wanted++;
		}
		return wanted;
	}

	/// <summary>
	/// Every arrow, in the order the original makes them: the player's convoys as his list has them, then for each country
	/// he gives lend-lease to, in the order the giving began, its lend-lease convoys from him.
	/// </summary>
	public static List<CConvoyArrow> Of(CGameState state, CCountry player, IReadOnlyList<CMapPosition> navalBases, int mapWidth)
	{
		var arrows = new List<CConvoyArrow>();
		foreach (CConvoy convoy in player.Convoys)
		{
			Add(arrows, state, convoy, navalBases, mapWidth);
		}
		// Ours: the convoys the player keeps as his own over the rest, where the game has any.
		if (arrows.Exists(arrow => arrow.Type == CArrowTypes.OwnConvoy))
		{
			arrows = arrows.Where(arrow => arrow.Type != CArrowTypes.OwnConvoy)
				.Concat(arrows.Where(arrow => arrow.Type == CArrowTypes.OwnConvoy)).ToList();
		}
		foreach (CConvoy convoy in Given(state, player))
		{
			Add(arrows, state, convoy, navalBases, mapWidth);
		}
		return arrows;
	}

	/// <summary>The arrow type a convoy is drawn with: the invasion's for lend-lease, the attack's for supplies, the march's for the rest.</summary>
	public static string TypeOf(CConvoy convoy) =>
		convoy.IsLendLease ? CArrowTypes.Invasion : convoy.IsSupply ? CArrowTypes.Attack : CArrowTypes.Move;

	/// <summary>
	/// A convoy's pieces: its points from its start along its way, split where a leg crosses the map's east and west edge.
	/// A convoy with no way has none.
	/// </summary>
	public static List<List<(int X, int Y)>> Pieces(CGameState state, CConvoy convoy, IReadOnlyList<CMapPosition> navalBases, int mapWidth)
	{
		var pieces = new List<List<(int X, int Y)>>();
		var points = new List<(int X, int Y)>();
		bool supply = convoy.IsSupply;
		int shift = supply ? SupplyShift : 0;
		CProvince before = state.Province(convoy.Start);
		for (int index = 0; index < convoy.Path.Count; index++)
		{
			CProvince here = state.Province(convoy.Path[index]);
			(int X, int Y) from = (before.CentreX + shift, before.CentreY + shift);
			(int X, int Y) to = (here.CentreX + shift, here.CentreY + shift);
			// A land province beside the sea is its harbour, which the shift does not move.
			if (!before.IsSea && here.IsSea)
			{
				from = Port(navalBases, before.Id);
			}
			else if (before.IsSea && !here.IsSea)
			{
				to = Port(navalBases, here.Id);
			}
			points.Add(from);
			if (Math.Abs(from.X - to.X) > mapWidth / 2)
			{
				// Across the edge: the piece runs to the end moved a map's width, and a quarter of the leg on; the next
				// begins at that place on the other side - which is a quarter of the leg beyond the end (kept).
				int across = from.X < to.X ? to.X - mapWidth : to.X + mapWidth;
				(int X, int Y) on = ((int)((across - from.X) * Overrun), (int)((to.Y - from.Y) * Overrun));
				points.Add((across, to.Y));
				points.Add((across + on.X, to.Y + on.Y));
				pieces.Add(points);
				points = new List<(int X, int Y)> { (to.X + on.X, to.Y + on.Y) };
			}
			if (index == convoy.Path.Count - 1)
			{
				// A quarter of the last leg on, from the leg as it stands - unwrapped, where the last leg crossed (kept).
				points.Add(to);
				points.Add((to.X + (int)((to.X - from.X) * Overrun), to.Y + (int)((to.Y - from.Y) * Overrun)));
				pieces.Add(points);
			}
			before = here;
		}
		return pieces;
	}

	private static void Add(List<CConvoyArrow> arrows, CGameState state, CConvoy convoy, IReadOnlyList<CMapPosition> navalBases, int mapWidth)
	{
		string type = COwnConvoys.IsOwn(state, convoy) ? CArrowTypes.OwnConvoy : TypeOf(convoy);
		foreach (List<(int X, int Y)> piece in Pieces(state, convoy, navalBases, mapWidth))
		{
			arrows.Add(new CConvoyArrow(type, piece));
		}
	}

	/// <summary>The lend-lease convoys the player gives, receiver by receiver in the order the giving began.</summary>
	private static IEnumerable<CConvoy> Given(CGameState state, CCountry player)
	{
		foreach (CLendLeaseGift gift in player.LendLeaseGiving)
		{
			if (state.Country(gift.Receiver) is not { } receiver)
			{
				continue;
			}
			foreach (CConvoy convoy in receiver.Convoys)
			{
				if (convoy.IsLendLease && convoy.LendLeaseFrom == player.Tag)
				{
					yield return convoy;
				}
			}
		}
	}

	private static (int X, int Y) Port(IReadOnlyList<CMapPosition> navalBases, int province) =>
		province >= 0 && province < navalBases.Count ? (navalBases[province].X, navalBases[province].Y) : (0, 0);
}
