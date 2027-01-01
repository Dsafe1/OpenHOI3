using System.Collections.Generic;

namespace OpenHOI3.Sim.Countries;

/// <summary>The lists of names met while the countries' files are read, each that is the same as one before it given as that one.</summary>
public sealed class CUnitNameLists
{
	private readonly Dictionary<CUnitNameList, CUnitNameList> _met = new();

	public CUnitNameList Of(IReadOnlyCollection<string> names)
	{
		var made = new CUnitNameList(names);
		if (_met.TryGetValue(made, out CUnitNameList? same))
		{
			return same;
		}
		_met.Add(made, made);
		return made;
	}
}
