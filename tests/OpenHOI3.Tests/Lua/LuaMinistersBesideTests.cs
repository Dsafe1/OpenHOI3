using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Lua;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using Xunit;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// A refusal of the game's inside the ministers' Lua beside the unit pass (<c>CTick.RunMinistersBesideUnits</c>) stops the
/// hour, where the Lua would make it a failure of the script's own - reported, the run going on, and the hour otherwise
/// than in turn. The theatres' needs of a country not read before the pass are refused there.
/// </summary>
public sealed class LuaMinistersBesideTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-ministersbeside-" + Guid.NewGuid().ToString("N"));

	public LuaMinistersBesideTests()
	{
		Directory.CreateDirectory(Path.Combine(_root, "script"));
		// The first country's AI kept by the state its runs go on, and its theatres' needs asked in every run after: in a
		// later hour that country's minister is not due, so its needs were not read before the pass.
		File.WriteAllText(Path.Combine(_root, "script", "autoexec.lua"), """
			Kept = nil
			function ProductionMinister_Tick(minister)
				local ai = minister:GetOwnerAI()
				if Kept == nil then Kept = ai end
				Kept:GetTheatreSubUnitNeedCounts()
			end
			function TechMinister_Tick(minister, sliders, research)
			end
			""");
	}

	public void Dispose()
	{
		Directory.Delete(_root, recursive: true);
	}

	/// <summary>Four countries, every one on the first of the scripts' states (a country's number over 24, of 8).</summary>
	private static CGameState World(CAiScripts scripts, bool inTurn)
	{
		var tags = new[] { "GER", "ENG", "FRA", "ITA" };
		var countries = tags.Select(tag => new CCountry { Tag = new CCountryTag(tag), Name = tag, DefinitionFile = "" }).ToArray();
		var provinces = new List<CProvince> { new(0, "", isSea: false) };
		for (int i = 0; i < countries.Length; i++)
		{
			provinces.Add(new CProvince(i + 1, "", isSea: false) { Owner = countries[i].Tag, Controller = countries[i].Tag });
			countries[i].ProductionCountdown = 1;
			countries[i].TechCountdown = 1;
			countries[i].Capital = i + 1;
		}
		return new CGameState(new CDate(1936, 1, 1), provinces, countries) { AiScripts = scripts, AiInTurn = inTurn };
	}

	[Fact]
	public void A_refusal_inside_the_ministers_lua_beside_the_pass_stops_the_hour()
	{
		var inTurnReports = new List<string>();
		using var inTurnScripts = new CAiScripts(CDirectorySettings.At(_root), inTurnReports.Add);
		CGameState inTurn = World(inTurnScripts, inTurn: true);
		var asideReports = new List<string>();
		using var asideScripts = new CAiScripts(CDirectorySettings.At(_root), asideReports.Add);
		CGameState aside = World(asideScripts, inTurn: false);

		Exception? stopped = null;
		for (int hour = 0; hour < 24 && stopped is null; hour++)
		{
			CTick.RunHour(inTurn);
			stopped = Record.Exception(() => CTick.RunHour(aside));
		}

		// In turn every country's needs are read as they stand, and nothing fails.
		Assert.DoesNotContain(inTurnReports, line => line.Contains("theatres' needs", StringComparison.Ordinal));
		// Beside the pass the refusal is thrown on the game's thread after the join - not left a script's failure.
		var refusal = Assert.IsType<InvalidOperationException>(stopped);
		Assert.Contains("theatres' needs of", refusal.Message, StringComparison.Ordinal);
		Assert.Null(aside.TheatreNeedsRead);
	}
}
