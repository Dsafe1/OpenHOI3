using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// Ours, for a mod's look: a unit's row or header tinted by what the unit is - a division, a headquarters by its level, a
/// fleet, an air unit. Where a mod's picture for it holds a frame for each kind - <see cref="Kinds"/> times the frames the
/// element shows already - the engine picks the frame of the unit's kind; with fewer, the frame it always showed
/// (<c>docs/mechanics/unitpanel.md</c>, *Ours*). The original's pictures have no such frames, so nothing changes there.
/// </summary>
public static class CUnitTint
{
	/// <summary>The kinds, in the order of their frames: division, corps, army, army group, theatre, fleet, air.</summary>
	public const int Kinds = 7;

	public static int Kind(CUnit unit) => unit.Kind switch
	{
		EUnitKind.Division => 0,
		EUnitKind.Corps => 1,
		EUnitKind.Army => 2,
		EUnitKind.ArmyGroup => 3,
		EUnitKind.Theatre => 4,
		EUnitKind.Navy => 5,
		EUnitKind.Air => 6,
		_ => 0,
	};

	/// <summary>
	/// The frame to show, from 1: <paramref name="frame"/> of the <paramref name="perKind"/> the element shows, in the run of
	/// the unit's kind where the picture holds <paramref name="frames"/> enough for every kind; else <paramref name="frame"/>.
	/// </summary>
	public static int Frame(int frame, int perKind, int frames, CUnit unit)
	{
		return frames >= Kinds * perKind ? Kind(unit) * perKind + frame : frame;
	}
}
