using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Convoys;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Intelligence;
using OpenHOI3.Sim.Replay;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Supply;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Sim;
using static OpenHOI3.Tests.Sim.ConvoySeaWorld;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// Own convoys, marked seas and the danger known, written to an enhanced save and read back, and in the game's fingerprint,
/// against <c>docs/mechanics/savegame.md</c>, section 39, and <c>docs/mechanics/ownconvoys.md</c>, section 6.
/// </summary>
public class SaveOwnConvoyTests
{
	/// <summary>Britain and Germany at war over a sea of thirty by sixteen, each with a fleet out, and some of Britain's convoys.</summary>
	private static (CGameState State, CCountry Britain, List<int> Seas) World(bool convoys = true, EChoice[]? choices = null)
	{
		(ConvoySeaWorld world, List<int> seas, List<int> ports) = WholeMap(30, 16, seed: 31);
		world.Capital(ports[0]);
		CGameState state = world.State(choices ?? new[] { EChoice.OwnConvoys, EChoice.ConvoySeaMarks });
		CCountry britain = state.Country(Eng)!;
		Fleet(state, Ger, seas[200]);
		Fleet(state, Eng, seas[200]);
		if (convoys)
		{
			for (int at = 1; at < 7; at++)
			{
				CConvoyMaker.Create(state, britain, ports[0], ports[at], forSupplies: at % 2 == 0);
			}
			britain.Transports = 60;
			britain.Escorts = 20;
		}
		return (state, britain, seas);
	}

	private static void Fill(CGameState state, CCountry britain, List<int> seas)
	{
		for (int at = 0; at < 40; at++)
		{
			britain.SeaMarks[seas[at * 7]] = at % 5 == 0 ? ESeaMark.Never : ESeaMark.Avoid;
			britain.ConvoyDanger[seas[at * 3]] = 10 + at;
		}
		foreach (int at in new[] { 0, 3, 9 })
		{
			britain.SeaMarksByHand.Add(seas[at * 7]);
		}
		britain.LastWarChangeHour = state.TotalHours - 9;
		(britain.Convoys[1].IsOwn, britain.Convoys[1].KeepTransports, britain.Convoys[1].KeepEscorts) = (true, 9, 4);
		(britain.Convoys[2].IsOwn, britain.Convoys[2].IsByHand) = (true, true);
	}

	private static string Written(CGameState state, CCountry country)
	{
		var writer = new CSaveTextWriter();
		CSaveSeaMarks.Write(writer, state, country);
		foreach (CConvoy convoy in country.Convoys)
		{
			CSaveConvoys.Write(writer, convoy, state.Rules.Enhanced);
		}
		return writer.Text;
	}

	private static CSaveReport Read(CGameState state, CCountry country, string text)
	{
		var report = new CSaveReport();
		ClausewitzNode node = ClausewitzParser.Parse(text);
		CSaveSeaMarks.Read(state, country, node, report);
		foreach (ClausewitzNode block in node.All("convoy"))
		{
			CSaveConvoys.Read(state, country, block, report);
		}
		return report;
	}

	[Fact]
	public void All_of_it_comes_back_and_ten_days_on_the_two_games_are_the_same()
	{
		(CGameState state, CCountry britain, List<int> seas) = World();
		Fill(state, britain, seas);
		string text = Written(state, britain);

		(CGameState loaded, CCountry again, _) = World(convoys: false);
		(again.Transports, again.Escorts) = (60, 20);
		again.SeaMarks[seas[1]] = ESeaMark.Never;                       // what it held before is not the save's
		again.SeaMarksByHand.Add(seas[1]);
		again.ConvoyDanger[seas[1]] = 5;
		Assert.Empty(Read(loaded, again, text).UnreadKeys);

		Assert.Equal(britain.SeaMarks, again.SeaMarks);
		Assert.Equal(britain.SeaMarksByHand, again.SeaMarksByHand);
		Assert.Equal(britain.ConvoyDanger, again.ConvoyDanger);
		Assert.Equal(britain.LastWarChangeHour, again.LastWarChangeHour);
		Assert.Equal(britain.Convoys.Select(convoy => (convoy.IsOwn, convoy.IsByHand, convoy.KeepTransports, convoy.KeepEscorts)),
			again.Convoys.Select(convoy => (convoy.IsOwn, convoy.IsByHand, convoy.KeepTransports, convoy.KeepEscorts)));
		Assert.Equal(CStateHash.Of(state), CStateHash.Of(loaded));

		for (int day = 0; day < 10; day++)
		{
			foreach (CGameState game in new[] { state, loaded })
			{
				game.SetClock(game.TotalHours + CGameState.HoursPerDay);
				CSupplyNetwork network = CSupplyNetworks.Refresh(game);
				CConvoyDay.Sail(game, network, game.Country(Eng)!);
				CConvoyShips.Distribute(game, network, game.Country(Eng)!);
				CProvinceIntel.Rebuild(game);
				CConvoyDanger.RunDaily(game);
			}
			Assert.Equal(CStateHash.Of(state), CStateHash.Of(loaded));
			Assert.Equal(britain.Convoys.Select(convoy => string.Join(" ", convoy.Path)), again.Convoys.Select(convoy => string.Join(" ", convoy.Path)));
		}
		Assert.Contains(britain.Convoys, convoy => convoy.Path.Count > 0);
	}

	[Fact]
	public void Every_line_is_one_short_text_in_quotes()
	{
		(CGameState state, CCountry britain, List<int> seas) = World();
		Fill(state, britain, seas);

		string[] lines = Written(state, britain).Split('\n').Where(line => line.Contains("openhoi_")).ToArray();

		Assert.All(lines, line => Assert.Matches("^\\s*openhoi_[a-z_]+=\"[-0-9. ]+\"\\s*$", line));
		Assert.All(lines, line => Assert.True(line.Length < 150, line));
		Assert.Contains(lines, line => line.Contains("openhoi_own=\"9 4\""));
		Assert.Contains(lines, line => line.Contains("openhoi_own=\"-1 -1 1\""));
	}

	[Fact]
	public void Nothing_is_written_or_hashed_where_there_is_nothing_nor_by_a_faithful_game()
	{
		(CGameState state, CCountry britain, List<int> seas) = World();
		Assert.DoesNotContain("openhoi_", Written(state, britain));
		Assert.DoesNotContain(CStateHash.CountryFields(state), field => field.Key.Contains("own convoys"));

		// A war's change more than a day old is read by nothing any more.
		britain.LastWarChangeHour = state.TotalHours - 25;
		Assert.DoesNotContain("openhoi_", Written(state, britain));
		Assert.DoesNotContain(CStateHash.CountryFields(state), field => field.Key.Contains("own convoys"));

		Fill(state, britain, seas);
		Assert.Contains(CStateHash.CountryFields(state), field => field.Key == "ENG own convoys and marked seas");
		state.Rules.CopyFrom(new CRules());
		Assert.DoesNotContain("openhoi_", Written(state, britain));
		// An enhanced game whose choices were switched off keeps them.
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		Assert.Contains("openhoi_sea_avoid", Written(state, britain));
	}

	[Theory]
	[InlineData("marks")]
	[InlineData("danger")]
	[InlineData("war")]
	[InlineData("keep")]
	[InlineData("ships")]
	[InlineData("whose mark")]
	[InlineData("whose convoy")]
	public void Each_part_moves_the_fingerprint(string part)
	{
		(CGameState state, CCountry britain, List<int> seas) = World();
		Fill(state, britain, seas);
		ulong before = CStateHash.Whole(CStateHash.Of(state));

		switch (part)
		{
			case "marks": britain.SeaMarks[seas[0]] = ESeaMark.Avoid; break;
			case "danger": britain.ConvoyDanger[seas[0]]++; break;
			case "war": britain.LastWarChangeHour++; break;
			case "whose mark": britain.SeaMarksByHand.Remove(seas[21]); break;
			case "whose convoy": britain.Convoys[1].IsByHand = true; break;
			case "keep": britain.Convoys[2].KeepEscorts = 1; break;
			default: britain.Convoys[2].Transports++; break;
		}

		Assert.NotEqual(before, CStateHash.Whole(CStateHash.Of(state)));
	}

	[Fact]
	public void A_save_of_before_it_was_kept_who_made_them_loads_on()
	{
		(CGameState state, CCountry britain, List<int> seas) = World(convoys: false);

		CSaveReport report = Read(state, britain, $"openhoi_sea_avoid=\"{seas[0]}\" convoy={{ id={{ id=3 type=42 }} openhoi_own=\"9 4\" }}");

		Assert.Empty(report.UnreadKeys);
		Assert.Equal(ESeaMark.Avoid, britain.SeaMarks[seas[0]]);
		Assert.Empty(britain.SeaMarksByHand);
		Assert.Equal((true, false, 9, 4), (britain.Convoys[0].IsOwn, britain.Convoys[0].IsByHand, britain.Convoys[0].KeepTransports, britain.Convoys[0].KeepEscorts));
	}

	[Fact]
	public void What_makes_no_sense_is_left_out_and_reported()
	{
		(CGameState state, CCountry britain, List<int> seas) = World(convoys: false);
		int port = state.Provinces.First(province => province.Controller == Eng).Id;

		CSaveReport report = Read(state, britain, $"openhoi_sea_avoid=\"{seas[0]} {port} 999999\" openhoi_sea_never=\"x\" "
			+ $"openhoi_convoy_danger=\"{seas[0]} 5 {seas[1]}\" openhoi_convoy_danger=\"{seas[2]} 7\" "
			+ "convoy={ id={ id=3 type=42 } openhoi_own=\"9\" } convoy={ id={ id=4 type=42 } openhoi_own=\"1000 2\" }");

		Assert.Equal(new[] { seas[0] }, britain.SeaMarks.Keys);
		Assert.Equal(new[] { KeyValuePair.Create(seas[2], 7) }, britain.ConvoyDanger);
		Assert.All(britain.Convoys, convoy => Assert.False(convoy.IsOwn));
		Assert.Equal(2, report.UnreadKeys[("country", CSaveSeaMarks.AvoidKey)]);
		Assert.Equal(1, report.UnreadKeys[("country", CSaveSeaMarks.NeverKey)]);
		Assert.Equal(1, report.UnreadKeys[("country", CSaveSeaMarks.DangerKey)]);
		Assert.Equal(2, report.UnreadKeys[("convoy", CSaveConvoys.OwnKey)]);
	}
}
