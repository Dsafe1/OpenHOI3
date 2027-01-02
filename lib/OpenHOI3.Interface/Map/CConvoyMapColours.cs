using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The colours the convoy tool lays over the map, each with how much of it is laid. See
/// <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public static class CConvoyMapColours
{
	/// <summary>A harbour supplies may go out from or to.</summary>
	public static readonly CColor Supplies = new(1f, 0.78f, 0.25f);

	/// <summary>One resources may come home from or to.</summary>
	public static readonly CColor Resources = new(0.35f, 0.9f, 0.95f);

	/// <summary>A way that may be taken, and one that goes through danger or through water its owner avoids.</summary>
	public static readonly CColor Way = new(1f, 1f, 1f);
	public static readonly CColor DangerousWay = new(1f, 0.55f, 0.2f);

	/// <summary>A sea convoys avoid, and one they never enter: told apart by how light they are as well as by their colour.</summary>
	public static readonly CColor Avoid = new(1f, 0.88f, 0.1f);
	public static readonly CColor Never = new(0.95f, 0.07f, 0.07f);

	/// <summary>
	/// How much of the marks' lines is laid in the convoy map mode, and in the naval one; no other mode has any.
	/// </summary>
	public const float HatchInMode = 1f;
	public const float HatchInNaval = 0.12f;

	/// <summary>A convoy about to be taken away.</summary>
	public static readonly CColor Going = new(1f, 0.25f, 0.2f);

	/// <summary>The land by who holds it: the country itself, its faction, an enemy and anyone else.</summary>
	private static readonly CColor Ours = new(0.44f, 0.58f, 0.42f);
	private static readonly CColor Friends = new(0.40f, 0.50f, 0.62f);
	private static readonly CColor Enemies = new(0.62f, 0.33f, 0.30f);
	private static readonly CColor Others = new(0.50f, 0.48f, 0.44f);

	/// <summary>The darker a sea, the more dangerous it is known to be.</summary>
	private const float SomeDanger = 0.3f;
	private const float HighDanger = 0.6f;

	/// <summary>What is not to be clicked is darkened by this much.</summary>
	private const float Shade = 0.45f;

	private const float Lit = 0.75f;

	/// <summary>A harbour's colour by what would sail.</summary>
	public static CColor Of(bool supplies) => supplies ? Supplies : Resources;

	/// <summary>The colour of a mark's lines.</summary>
	public static CColor Of(ESeaMark mark) => mark == ESeaMark.Never ? Never : Avoid;

	/// <summary>How much of the lines is laid, by whether the map is in the convoy map mode or the naval one; nought in any other.</summary>
	public static float Hatch(bool inMode, bool inNaval) => inMode ? HatchInMode : inNaval ? HatchInNaval : 0f;

	/// <summary>The colour of a land province in the convoy map mode.</summary>
	public static CColor Ground(CGameState state, CProvince province, CCountryTag? player)
	{
		if (province.Controller is not { } held || player is not { } us)
		{
			return Others;
		}
		if (held == us)
		{
			return Ours;
		}
		if (held.Value == "REB" || CCountryLists.AtWar(state, held, us))
		{
			return Enemies;
		}
		return state.Country(held) is { Faction.Length: > 0 } theirs && theirs.Faction == state.Country(us)?.Faction ? Friends : Others;
	}

	/// <summary>What is laid over a province, or null for nothing.</summary>
	public static CColor? Over(CConvoyDrawing drawing, CProvince province)
	{
		if (drawing.Stage == EConvoyDrawing.Off)
		{
			return null;
		}
		if (province.IsSea)
		{
			return province.Id != 0 ? drawing.DangerAt(province.Id) switch
			{
				EConvoyDanger.High => new CColor(0f, 0f, 0f, HighDanger),
				EConvoyDanger.Some => new CColor(0f, 0f, 0f, SomeDanger),
				_ => null,
			} : null;
		}
		if (province.Id == 0 || drawing.Stage is not (EConvoyDrawing.PickStart or EConvoyDrawing.PickEnd))
		{
			return null;
		}
		if (province.Id == drawing.Start)
		{
			return Way with { A = Lit };
		}
		if (drawing.Lit.TryGetValue(province.Id, out bool supplies))
		{
			return Of(supplies) with { A = Lit };
		}
		return new CColor(0f, 0f, 0f, Shade);
	}
}
