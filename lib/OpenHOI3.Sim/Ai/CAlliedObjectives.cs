using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Sim.Ai;

/// <summary>
/// The provinces countries have asked their allies to take, as the original keeps them: for each country, a list of
/// records - a province and the countries of it - once for the asked country, a province and who asked, and mirrored
/// for the asker, a province and whom. A record is made when a province is first asked, at the end of the list, and a
/// country is added to its record once, at the end. **Taking an asking back slips on the asked country's side**: there
/// the record is struck while it still holds others who asked, and kept, empty, once the last of them is gone; the
/// asker's side strikes its record once empty, as it should, and so does the asked side under an enhanced game's fix
/// <c>allied_objective_withdraw</c>. A save keeps the asked side's alone. The province view's allied-objectives panel writes them;
/// the unit AI, the outliner, alert 15 and the map's markers read them. See <c>docs/mechanics/provinceview.md</c>,
/// section 6.
/// </summary>
public sealed class CAlliedObjectives
{
	/// <summary>A record as it is kept: its countries change in place.</summary>
	private sealed class CRecord
	{
		public CRecord(int province)
		{
			Province = province;
		}

		public int Province { get; }
		public List<CCountryTag> Countries { get; } = new();
	}

	private readonly Dictionary<CCountryTag, List<CRecord>> _asked = new();
	private readonly Dictionary<CCountryTag, List<CRecord>> _asking = new();

	/// <summary>
	/// The country is asked to take the province, or the asking taken back - with <paramref name="mended"/>, an enhanced
	/// game's fix <c>allied_objective_withdraw</c>, the asked country's record struck once empty, as the asker's is.
	/// </summary>
	public void Set(CCountryTag country, CCountryTag requester, int province, bool active, bool mended = false)
	{
		List<CRecord> asked = List(_asked, country);
		List<CRecord> asking = List(_asking, requester);
		if (active)
		{
			Add(asked, province, requester);
			Add(asking, province, country);
			return;
		}
		if (asked.FirstOrDefault(record => record.Province == province) is { } of && of.Countries.Remove(requester)
			&& (of.Countries.Count > 0) != mended)
		{
			// The original's slip, kept but for the fix: the record goes while others still ask, and stays once none do.
			asked.Remove(of);
		}
		if (asking.FirstOrDefault(record => record.Province == province) is { } by && by.Countries.Remove(country)
			&& by.Countries.Count == 0)
		{
			asking.Remove(by);
		}
	}

	/// <summary>Whom the requester has asked to take the province, in the order asked.</summary>
	public List<CCountryTag> AskedBy(CCountryTag requester, int province)
	{
		return _asking.TryGetValue(requester, out List<CRecord>? asking)
			&& asking.FirstOrDefault(record => record.Province == province) is { } found
			? new List<CCountryTag>(found.Countries)
			: new List<CCountryTag>();
	}

	/// <summary>The provinces the requester has asked others to take, and whom: record by record, each in the order asked.</summary>
	public IReadOnlyList<(int Province, CCountryTag Country)> Asking(CCountryTag requester)
	{
		return Pairs(_asking, requester);
	}

	/// <summary>The provinces the country has been asked to take, and by whom: record by record, each in the order asked.</summary>
	public IReadOnlyList<(int Province, CCountryTag Requester)> AskedOf(CCountryTag country)
	{
		return Pairs(_asked, country);
	}

	/// <summary>The country's records as the asked one, in their order - an emptied one among them.</summary>
	public IReadOnlyList<CAlliedObjective> RecordsAskedOf(CCountryTag country)
	{
		return Records(_asked, country);
	}

	/// <summary>The requester's records as the asker, in their order.</summary>
	public IReadOnlyList<CAlliedObjective> RecordsAsking(CCountryTag requester)
	{
		return Records(_asking, requester);
	}

	/// <summary>
	/// Every objective the country asked or was asked, either way - what leaving a faction does: its own two lists
	/// emptied, and the country taken out of every other record, a record it leaves empty struck.
	/// </summary>
	public void Clear(CCountryTag country)
	{
		_asked.Remove(country);
		_asking.Remove(country);
		foreach (Dictionary<CCountryTag, List<CRecord>> lists in new[] { _asked, _asking })
		{
			foreach (List<CRecord> records in lists.Values)
			{
				records.RemoveAll(record => record.Countries.Remove(country) && record.Countries.Count == 0);
			}
		}
	}

	private static void Add(List<CRecord> records, int province, CCountryTag country)
	{
		CRecord? record = records.FirstOrDefault(each => each.Province == province);
		if (record is null)
		{
			records.Add(record = new CRecord(province));
		}
		if (!record.Countries.Contains(country))
		{
			record.Countries.Add(country);
		}
	}

	private static IReadOnlyList<(int, CCountryTag)> Pairs(Dictionary<CCountryTag, List<CRecord>> lists, CCountryTag country)
	{
		if (!lists.TryGetValue(country, out List<CRecord>? records))
		{
			return System.Array.Empty<(int, CCountryTag)>();
		}
		var pairs = new List<(int, CCountryTag)>();
		foreach (CRecord record in records)
		{
			foreach (CCountryTag other in record.Countries)
			{
				pairs.Add((record.Province, other));
			}
		}
		return pairs;
	}

	private static IReadOnlyList<CAlliedObjective> Records(Dictionary<CCountryTag, List<CRecord>> lists, CCountryTag country)
	{
		return lists.TryGetValue(country, out List<CRecord>? records)
			? records.Select(record => new CAlliedObjective(record.Province, record.Countries.ToList())).ToList()
			: System.Array.Empty<CAlliedObjective>();
	}

	private static List<CRecord> List(Dictionary<CCountryTag, List<CRecord>> lists, CCountryTag country)
	{
		if (!lists.TryGetValue(country, out List<CRecord>? list))
		{
			lists[country] = list = new List<CRecord>();
		}
		return list;
	}
}
