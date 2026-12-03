using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Playthrough;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A war's territorial changes are gains from the other side alone (<c>docs/mechanics/wiki.md</c>, section 4, the war
/// page; the maintainer's): a province handed between allies is none, one taken from the enemy and handed on is the
/// last owner's gain from the enemy, and a side is the one a country was on as the province changed hands.
/// </summary>
public class WikiTerritoryTests
{
	[Fact]
	public void Only_a_gain_from_the_other_side_is_a_territorial_change()
	{
		string[] tags = { "GER", "ITA", "CRO", "SOV", "FRA" };
		var state = new CGameState(new CDate(1941, 6, 22),
			Enumerable.Range(0, 6).Select(i => new CProvince(i, "P" + i, isSea: false)).ToArray(),
			tags.Select(t => new CCountry { Tag = new CCountryTag(t), Name = t, DefinitionFile = "" }).ToArray());
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		state.Playthrough.Start(state);
		CPlaythrough record = state.Playthrough;
		int Of(string tag) => record.Texts.Of(tag);
		void Side(long hour, string tag, int attacking, int joined) =>
			record.TableNamed("war_side")!.Add(hour, 1, Of(tag), attacking, joined, 0, 0);
		void Owner(long hour, int province, string from, string to) =>
			record.TableNamed("province_owner")!.Add(hour, province, Of(from), Of(to), 0);
		long start = state.TotalHours;
		foreach (string tag in new[] { "GER", "ITA", "CRO" })
		{
			Side(start, tag, 1, 1);
		}
		Side(start, "SOV", 0, 1);
		Side(start, "FRA", 0, 1);
		// Italy hands one of its own to Croatia, an ally: no gain.
		Owner(start + 10, 1, "ITA", "CRO");
		// Germany takes one from the Soviet Union: a gain.
		Owner(start + 20, 2, "SOV", "GER");
		// Italy takes one from the Soviet Union and hands it to Croatia: Croatia's gain from the Soviet Union.
		Owner(start + 30, 3, "SOV", "ITA");
		Owner(start + 40, 3, "ITA", "CRO");
		// France, on the Soviet side, loses one to Germany, then leaves and joins Germany's side: still a gain from an enemy.
		Owner(start + 50, 4, "FRA", "GER");
		Side(start + 60, "FRA", 0, 0);
		Side(start + 70, "FRA", 1, 1);
		// Then, allied with Germany, France hands it another: no gain.
		Owner(start + 80, 5, "FRA", "GER");

		var r = new CWikiRecord(state, new CWikiWords(key => key));
		var members = new Dictionary<string, (int Side, long Joined, long Left)>
		{
			["GER"] = (1, start, -1), ["ITA"] = (1, start, -1), ["CRO"] = (1, start, -1), ["SOV"] = (2, start, -1), ["FRA"] = (1, start, -1),
		};
		var changes = CWikiSettlement.Changes(r, 1, members, start, -1);
		Assert.Equal(new[] { (2, "SOV", "GER"), (3, "SOV", "CRO"), (4, "FRA", "GER") }, changes.Select(c => (c.Province, c.From, c.To)));
		Assert.Equal(2, r.SideAt(1, "FRA", start + 55));
		Assert.Equal(1, r.SideAt(1, "FRA", start + 75));
	}
}
