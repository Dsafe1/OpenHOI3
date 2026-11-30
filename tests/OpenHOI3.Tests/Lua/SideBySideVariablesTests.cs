using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Sim;
using Xunit;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// The AI's scripts run side by side only read the game: a country variable their conditions ask for and do not find,
/// which <c>check_variable</c> makes at nought, is made once the runs are over, in the runs' order
/// (<c>CGameState.VariablesAsked</c>). Made as they asked, until 2026-11-30, two workers making one country's variables
/// at once broke its table, and a BlackICE game loaded and run on threw on its next reading.
/// </summary>
public sealed class SideBySideVariablesTests : IDisposable
{
	private static readonly CCountryTag Ger = new("GER");

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-sidebyside-" + Guid.NewGuid().ToString("N"));

	public SideBySideVariablesTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script"));
		File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), "");
	}

	public void Dispose()
	{
		Directory.Delete(_root, recursive: true);
	}

	/// <summary>Germany and 199 more, so that a minister's runs fall on every worker (a country's number over 24, of 8).</summary>
	private static CGameState World()
	{
		var countries = new List<CCountry> { new() { Tag = Ger, Name = "Germany", DefinitionFile = "" } };
		for (int i = 0; countries.Count < 200; i++)
		{
			string tag = "" + (char)('A' + i / 26 % 26) + (char)('A' + i % 26) + 'X';
			countries.Add(new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" });
		}
		return new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", false) }, countries);
	}

	[Fact]
	public void Variables_the_runs_ask_another_country_for_are_made_after_them_in_their_order()
	{
		CGameState state = World();
		const int Each = 50;
		// Every country asks Germany for fifty variables of its own, as a decision's condition scoped to another country does.
		var conditions = state.Countries.ToDictionary(country => country.Tag, country => Enumerable.Range(0, Each)
			.Select(n => ScriptWorld.Condition($"GER = {{ check_variable = {{ which = v_{country.Tag.Value}_{n} value = 0 }} }}"))
			.ToList());
		var answers = new System.Collections.Concurrent.ConcurrentBag<bool>();
		using var scripts = new CAiScripts(CDirectorySettings.At(_root), _ => { });

		scripts.RunSideBySide(state, state.Countries, 0, (_, country) =>
		{
			foreach (CTrigger condition in conditions[country.Tag])
			{
				answers.Add(CConditions.Holds(state, condition, CEventScope.Start(country.Tag)));
				// Nothing of the run's asking is in the game while the runs go on.
				Assert.False(state.Country(Ger)!.Variables.ContainsKey($"v_{country.Tag.Value}_0"));
			}
		});

		Assert.Equal(200 * Each, answers.Count);
		Assert.All(answers, Assert.True);
		// Made afterwards, in the runs' order - the countries' - and each run's in its asking's.
		var expected = state.Countries.SelectMany(country => Enumerable.Range(0, Each).Select(n => $"v_{country.Tag.Value}_{n}"));
		Assert.Equal(expected, state.Country(Ger)!.Variables.Keys);
		Assert.Null(state.VariablesAsked);
	}

	[Fact]
	public void Asked_outside_a_side_by_side_run_a_variable_is_made_at_once()
	{
		CGameState state = World();
		Assert.True(CConditions.Holds(state, ScriptWorld.Condition("check_variable = { which = asked value = 0 }"), CEventScope.Start(Ger)));
		Assert.True(state.Country(Ger)!.Variables.ContainsKey("asked"));
	}
}
