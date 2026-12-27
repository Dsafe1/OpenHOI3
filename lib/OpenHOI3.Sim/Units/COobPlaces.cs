using System.Collections.Generic;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Theatres;

namespace OpenHOI3.Sim.Units;

/// <summary>
/// Where an enhanced game's <c>load_oob_openhoi</c> puts the units of its file: at the province the file writes, or at one
/// of the fallbacks of the first <c>relocate</c> block that takes that province. Each province is asked once for a file,
/// for land units and for air units apart, so that a file's units keep together. It reads the state and changes nothing,
/// which is how the effect's own text asks it too. See <c>docs/mechanics/units.md</c>, "load_oob_openhoi".
/// </summary>
public sealed class COobPlaces
{
	public const string Keyword = "load_oob_openhoi";
	public const string File = "file";
	public const string Relocate = "relocate";
	public const string From = "from";
	public const string To = "to";
	public const string Province = "province";
	public const string Trigger = "trigger";

	/// <summary><c>from</c>'s word for every province of the file, whoever holds it: the trigger says which.</summary>
	public const string Any = "any";

	private readonly CGameState _state;
	private readonly CCountry _country;
	private readonly CEffect _effect;
	private readonly CEventScope _scope;
	private readonly CScriptReport? _report;
	private readonly Dictionary<(int Province, bool Air), int> _found = new();

	/// <param name="country">The country the units are read into.</param>
	/// <param name="scope">The scope the effect runs in, whose THIS and FROM the triggers keep.</param>
	public COobPlaces(CGameState state, CCountry country, CEffect effect, CEventScope scope, CScriptReport? report = null)
	{
		_state = state;
		_country = country;
		_effect = effect;
		_scope = scope;
		_report = report;
	}

	/// <summary>The province a unit of this kind stands in that the file puts in the one given: that one, where nothing moves it.</summary>
	public int Of(EUnitKind kind, int province)
	{
		if (kind == EUnitKind.Navy || province <= 0 || province >= _state.Provinces.Count || _state.Province(province).IsSea)
		{
			return province;
		}
		bool air = kind == EUnitKind.Air;
		if (!_found.TryGetValue((province, air), out int place))
		{
			_found[(province, air)] = place = Find(province, air);
		}
		return place;
	}

	private int Find(int province, bool air)
	{
		foreach (CScriptField relocate in _effect.Fields)
		{
			if (relocate.Key != Relocate || !Takes(relocate, province))
			{
				continue;
			}
			// The first block that takes the province settles it, a place found or not.
			foreach (CScriptField to in relocate.Fields)
			{
				if (to.Key == To && Usable(to, air) is { } place)
				{
					return place;
				}
			}
			return province;
		}
		return province;
	}

	/// <summary>Whether a block's <c>from</c> names the province, as <c>any</c> does each, and its trigger holds there.</summary>
	private bool Takes(CScriptField relocate, int province)
	{
		bool named = relocate.Fields.Exists(field => field.Key == From
			&& (field.Argument.IsWord(Any) || field.Argument.Province == province));
		return named && Holds(relocate, province);
	}

	/// <summary>
	/// A fallback's province where it can be used, or null. Written as a number it has to be held by the country and neither
	/// sieged nor encircled; a trigger of its own is asked in place of that. An air unit needs an air base in either case.
	/// </summary>
	private int? Usable(CScriptField to, bool air)
	{
		CScriptField? own = to.Fields.Find(field => field.Key == Province);
		int id = (own?.Argument ?? to.Argument).Province;
		if (id <= 0 || id >= _state.Provinces.Count || _state.Province(id) is not { IsSea: false } place)
		{
			return null;
		}
		bool usable = to.Fields.Exists(field => field.Trigger is not null)
			? Holds(to, id)
			: place.Controller == _country.Tag && place.DaysSieged == 0 && place.DaysEncircled == 0;
		return usable && (!air || CTheatreFigures.WholeLevel(place, CTheatreFigures.AirBase(_state)) > 0) ? id : null;
	}

	/// <summary>Whether every trigger of a block holds, asked of the province; none holds always.</summary>
	private bool Holds(CScriptField block, int province)
	{
		CEventScope scope = _scope.With(null, province);
		return !block.Fields.Exists(field => field.Trigger is { } trigger && !CConditions.Holds(_state, trigger, scope, _report));
	}
}
