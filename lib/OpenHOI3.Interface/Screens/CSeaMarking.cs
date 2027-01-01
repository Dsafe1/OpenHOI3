using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Interface.Screens;

/// <summary>
/// The marking of seas on the map, with no map: which seas a box holds, what a box or a click would mark with the brush
/// held, and which convoys that would stop. See <c>docs/mechanics/ownconvoys.md</c>, section 7.
/// </summary>
public sealed class CSeaMarking
{
	private readonly CGameState _state;
	private readonly CCountryTag _country;

	public CSeaMarking(CGameState state, CCountryTag country)
	{
		_state = state;
		_country = country;
	}

	/// <summary>What is being painted; <see cref="ESeaMark.None"/> rubs out.</summary>
	public ESeaMark Brush { get; set; } = ESeaMark.Avoid;

	/// <summary>Whether a country may mark seas in this game at all.</summary>
	public static bool IsOffered(CGameState state) => state.Rules.Chooses(EChoice.ConvoySeaMarks);

	/// <summary>The country's marks, empty where it has none.</summary>
	public IReadOnlyDictionary<int, ESeaMark> Marks => CSeaMarks.Of(_state, _country) ?? (IReadOnlyDictionary<int, ESeaMark>)new Dictionary<int, ESeaMark>();

	public ESeaMark At(int sea) => CSeaMarks.At(_state, _country, sea);

	/// <summary>
	/// The seas that can be marked and whose middle lies in a box, its corners in the positions file's frame; a box over the
	/// map's east and west edge holds what is on either side of it.
	/// </summary>
	public int[] InBox(float x1, float y1, float x2, float y2, int mapWidth)
	{
		float left = Math.Min(x1, x2);
		float right = Math.Max(x1, x2);
		float bottom = Math.Min(y1, y2);
		float top = Math.Max(y1, y2);
		bool Across(float x) => Enumerable.Range(-1, 3).Any(copy => x + copy * mapWidth >= left && x + copy * mapWidth <= right);
		return _state.Provinces.Where(sea => CSeaMarks.CanMark(sea) && sea.CentreY >= bottom && sea.CentreY <= top && Across(sea.CentreX))
			.Select(sea => sea.Id).ToArray();
	}

	/// <summary>
	/// The brush laid over seas: those it changes, or null where it changes none. A mark of the AI's that is the brush's is
	/// among them, as painting it makes it the player's (<c>docs/mechanics/ownconvoys.md</c>, section 9).
	/// </summary>
	public CSeaOrder? Paint(IEnumerable<int> seas)
	{
		int[] changed = seas.Where(sea => CanMark(sea) && (At(sea) != Brush || IsTheAis(sea))).ToArray();
		return changed.Length == 0 ? null : new CSeaOrder(changed, Brush);
	}

	/// <summary>Whether a sea has a mark the AI put there.</summary>
	private bool IsTheAis(int sea) => At(sea) != ESeaMark.None && _state.Country(_country)?.SeaMarksByHand.Contains(sea) == false;

	/// <summary>A click on one sea: the brush's mark put on it, or taken off where it has that very mark.</summary>
	public CSeaOrder? Click(int sea)
	{
		if (!CanMark(sea))
		{
			return null;
		}
		ESeaMark mark = CSeaMarks.At(_state, _country, sea);
		return mark == Brush ? mark == ESeaMark.None ? null : new CSeaOrder(new[] { sea }, ESeaMark.None) : new CSeaOrder(new[] { sea }, Brush);
	}

	/// <summary>Every mark of the country's taken off, or null where it has none.</summary>
	public CSeaOrder? ClearAll() => Marks.Count == 0 ? null : new CSeaOrder(Marks.Keys.ToArray(), ESeaMark.None);

	/// <summary>
	/// The convoys an order would leave without a way from any harbour they may use, and those it would send to another:
	/// what the player is told before it is given.
	/// </summary>
	public (List<CConvoy> Stopped, List<CConvoy> Elsewhere) Would(CSeaOrder order) => order.Mark == ESeaMark.Never && _state.Country(_country) is { } country
		? CSeaMarkLook.Of(_state, country, order.Seas)
		: (new List<CConvoy>(), new List<CConvoy>());

	/// <summary>The first of the two.</summary>
	public List<CConvoy> WouldStop(CSeaOrder order) => Would(order).Stopped;

	public CMarkSeasCommand Command(CSeaOrder order) => new(_country, order.Seas, order.Mark);

	public bool CanMark(int sea) => sea > 0 && sea < _state.Provinces.Count && CSeaMarks.CanMark(_state.Province(sea));
}
