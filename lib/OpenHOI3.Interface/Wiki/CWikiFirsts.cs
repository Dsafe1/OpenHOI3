using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Playthrough;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// The technology levels a country was the first in the world to research (<c>docs/mechanics/wiki.md</c>, section 4,
/// <i>Research</i>): of each technology and level, the first a country reached by its own research - a level no country
/// held as the record began, and no country had reached before it. What each country held as the record began is the
/// record's <c>technology_start</c> (from 4 December 2026), with what its first day's rows raised, which the game's head
/// start fills. A record begun before that table was kept holds no row of a level held at the start, so there it is read
/// from a country's first row of a technology after the first day - the level before it - else its last of the first
/// day; and of a technology it never changed, its level as it stands. Only the countries that held land as the record
/// began count at the start; the levels a country formed in play was formed with, and what the game went on researching
/// for a country annexed, are none of its research (<see cref="CWikiLifetime.Own"/>).
/// </summary>
public static class CWikiFirsts
{
	/// <summary>A first: when, by whom, the technology and the level.</summary>
	public sealed record CFirst(long Hour, string Tag, string Technology, int Level);

	/// <summary>Every first of the record read, in the order they were made.</summary>
	public static List<CFirst> All(CWikiRecord r) => r.Firsts(Read);

	/// <summary>The technology levels a country was the first in the world to research, in the order it did.</summary>
	public static List<(string Technology, int Level)> Of(CWikiRecord r, string tag) =>
		All(r).Where(f => f.Tag == tag).Select(f => (f.Technology, f.Level)).ToList();

	private static List<CFirst> Read(CWikiRecord r)
	{
		long research = r.Began + CGameState.HoursPerDay;
		var started = AtStart(r);

		// Each technology's highest level held at the start by a country there then.
		var start = new Dictionary<(string Country, string Technology), int>();
		var decided = new HashSet<(string, string)>();
		CPlaythroughTable full = r.Full("technology");
		int cCountry = CWikiRecord.C(full, "country"), cTechnology = CWikiRecord.C(full, "technology"), cLevel = CWikiRecord.C(full, "level");
		// The levels as the record began, where it kept them: what each held, raised by its first day's rows.
		CPlaythroughTable begun = r.Full("technology_start");
		bool kept = begun.Count > 0;
		for (int row = 0; row < begun.Count; row++)
		{
			string country = r.Text(begun[row, CWikiRecord.C(begun, "country")]);
			if (started.Contains(country))
			{
				start[(country, r.Text(begun[row, CWikiRecord.C(begun, "technology")]))] = begun[row, CWikiRecord.C(begun, "level")];
			}
		}
		for (int row = 0; row < full.Count; row++)
		{
			if (kept)
			{
				if (full.Hours[row] >= research)
				{
					break;
				}
				string held = r.Text(full[row, cCountry]);
				if (started.Contains(held))
				{
					var at = (held, r.Text(full[row, cTechnology]));
					start[at] = System.Math.Max(start.GetValueOrDefault(at), full[row, cLevel]);
				}
				continue;
			}
			string country = r.Text(full[row, cCountry]);
			if (!started.Contains(country))
			{
				continue;
			}
			var key = (country, r.Text(full[row, cTechnology]));
			if (full.Hours[row] < research)
			{
				start[key] = full[row, cLevel];
			}
			else if (decided.Add(key) && !start.ContainsKey(key))
			{
				start[key] = full[row, cLevel] - 1;
			}
		}
		var highest = new Dictionary<string, int>();
		void Held(string technology, int level)
		{
			if (!highest.TryGetValue(technology, out int was) || level > was)
			{
				highest[technology] = level;
			}
		}
		foreach (((string _, string technology), int level) in start)
		{
			Held(technology, level);
		}
		foreach (var country in r.State.Countries.Where(c => !kept && started.Contains(c.Tag.Value)))
		{
			foreach ((string technology, int level) in country.TechnologyLevels)
			{
				if (!start.ContainsKey((country.Tag.Value, technology)))
				{
					Held(technology, level);
				}
			}
		}

		var firsts = new List<CFirst>();
		var reached = new HashSet<(string, int)>();
		CPlaythroughTable t = r.T("technology");
		for (int row = t.FirstAtOrAfter(research); row < t.Count; row++)
		{
			string country = r.Text(t[row, cCountry]), technology = r.Text(t[row, cTechnology]);
			int level = t[row, cLevel];
			if (level > highest.GetValueOrDefault(technology) && CWikiLifetime.Own(r, country, t.Hours[row]) && reached.Add((technology, level)))
			{
				firsts.Add(new CFirst(t.Hours[row], country, technology, level));
			}
		}
		return firsts;
	}

	/// <summary>The countries that owned land as the record began: each province's owner then, the first change's "from" or its owner now.</summary>
	private static HashSet<string> AtStart(CWikiRecord r)
	{
		var owners = new HashSet<string>();
		CPlaythroughTable t = r.Full("province_owner");
		int province = CWikiRecord.C(t, "province"), from = CWikiRecord.C(t, "from");
		var changed = new HashSet<int>();
		for (int row = 0; row < t.Count; row++)
		{
			if (changed.Add(t[row, province]))
			{
				owners.Add(r.Text(t[row, from]));
			}
		}
		for (int id = 1; id < r.State.Provinces.Count; id++)
		{
			if (!changed.Contains(id) && r.State.Province(id).Owner is { } owner)
			{
				owners.Add(owner.Value);
			}
		}
		owners.Remove("");
		return owners;
	}
}
