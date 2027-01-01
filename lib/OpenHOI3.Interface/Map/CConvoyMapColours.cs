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
	/// How much of the marks' lines is laid while seas are marked, otherwise in the supply and the naval map mode - whose sea
	/// has strong colours of its own - and in every other.
	/// </summary>
	public const float HatchMarking = 1f;
	public const float HatchSupply = 0.75f;
	public const float HatchNaval = 0.95f;
	public const float HatchElsewhere = 0.12f;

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

	/// <summary>How much of the lines is laid, by whether seas are being marked and by the map mode.</summary>
	public static float Hatch(bool marking, bool supply, bool naval) => marking ? HatchMarking : naval ? HatchNaval : supply ? HatchSupply : HatchElsewhere;

	/// <summary>What is laid over a province, or null for nothing.</summary>
	public static CColor? Over(CConvoyDrawing drawing, CProvince province)
	{
		if (drawing.Stage == EConvoyDrawing.Off)
		{
			return null;
		}
		if (drawing.Stage == EConvoyDrawing.Seas)
		{
			return province.IsSea && province.Id != 0 ? drawing.DangerAt(province.Id) switch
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
		return province.IsSea ? null : new CColor(0f, 0f, 0f, Shade);
	}
}
