using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;
using OpenHOI3.Sim.Wars;
using OpenHOI3.Tests.Content;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A battle's map where its attackers did not stand on land beside it (<c>docs/mechanics/wiki.md</c>, section 4, <i>The
/// battle's map</i>): an attack from the sea, its counters and its arrow off the coast; attackers risen in the province
/// itself, beside its defenders and no arrow; and attackers landed or dropped into it, beside its defenders with an arrow
/// from where they set out.
/// </summary>
public sealed class WikiBattleMapLandingTests : IDisposable
{
	private static readonly CCountryTag Usa = new("USA");
	private static readonly CCountryTag Ita = new("ITA");

	private static string Localise(string key) => key switch
	{
		"USA" => "USA",
		"ITA" => "Italy",
		"USA_ADJ" => "American",
		"ITA_ADJ" => "Italian",
		"BATTLE_OF" => "Battle of",
		_ => key,
	};

	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-wikilanding-" + Guid.NewGuid().ToString("N"));

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
	}

	/// <summary>
	/// A strip four pixels high: Caserta (2) ten pixels wide in the west, Napoli (1) ten, then the Tyrrhenian Sea (3) sixty
	/// - so the sea's own point stands some thirty-five pixels east of Napoli's, and its coast five.
	/// </summary>
	private CMap Map()
	{
		void Write(string relative, byte[] content)
		{
			string path = Path.Combine(_root, relative.Replace('/', Path.DirectorySeparatorChar));
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, content);
		}
		Write("map/default.map", Encoding.Latin1.GetBytes("max_provinces = 4\nsea_starts = { 3 }\ndefinitions = \"definition.csv\"\nprovinces = \"provinces.bmp\"\n"));
		Write("map/definition.csv", Encoding.Latin1.GetBytes("province;red;green;blue;x;x\n1;10;0;0;Napoli;x\n2;20;0;0;Caserta;x\n3;30;0;0;Tyrrhenian Sea;x\n"));
		Write("map/adjacencies.csv", Encoding.Latin1.GetBytes("From;To;Type;Through;Comment\n-1;-1;;-1;-1\n"));
		var row = new List<(byte, byte, byte)>();
		foreach ((int id, int width) in new[] { (2, 10), (1, 10), (3, 60) })
		{
			row.AddRange(Enumerable.Repeat(((byte)(id * 10), (byte)0, (byte)0), width));
		}
		(byte, byte, byte)[] pixels = row.ToArray();
		Write("map/provinces.bmp", TestBitmap.Rgb24(pixels.Length, new[] { pixels, pixels, pixels, pixels }));
		return CMap.Load(CDirectorySettings.At(_root), _ => { });
	}

	/// <summary>
	/// An American division made at <paramref name="madeAt"/> attacking Napoli, held by an Italian one; before the battle,
	/// <paramref name="before"/> writes what else the record holds of the American, given its id and the hour.
	/// </summary>
	private static (CGameState State, CWiki Wiki) Napoli(CMap map, int madeAt, Action<CGameState, int, long>? before = null)
	{
		var state = new CGameState(new CDate(1955, 6, 17),
			new[]
			{
				new CProvince(0, "", isSea: false), new CProvince(1, "Napoli", isSea: false) { Owner = Ita, Controller = Ita },
				new CProvince(2, "Caserta", isSea: false) { Owner = Ita, Controller = Ita }, new CProvince(3, "Tyrrhenian Sea", isSea: true),
			},
			new[]
			{
				new CCountry { Tag = Usa, Name = "USA", DefinitionFile = "", Color = new CColor(0.3f, 0.3f, 0.8f, 1f) },
				new CCountry { Tag = Ita, Name = "Italy", DefinitionFile = "", Color = new CColor(0.3f, 0.7f, 0.3f, 1f) },
			});
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var war = new CWar("War of Italian Aggression");
		war.Attackers.Add(Usa);
		war.Defenders.Add(Ita);
		state.Wars.Add(war);
		var infantry = new CSubUnitType("infantry_brigade", EUnitBranch.Land);
		CUnit Division(CCountryTag owner, int id, int location, string name)
		{
			var unit = new CUnit(EUnitKind.Division, owner) { Id = id, Location = location, Name = name };
			for (int i = 0; i < 2; i++)
			{
				unit.SubUnits.Add(new CSubUnit(infantry) { Id = id * 10 + i, Unit = unit, Strength = CFixedPoint.FromInt(30) });
			}
			state.Country(owner)!.Units.Add(unit);
			return unit;
		}
		CUnit american = Division(Usa, 1, madeAt, "3rd Infantry Division");
		CUnit italian = Division(Ita, 2, 1, "Divisione Pasubio");
		state.Playthrough.Start(state);
		state.SetClock(state.TotalHours + 24);
		before?.Invoke(state, american.Id, state.TotalHours);
		var battle = new CCombat(1, ECombatKind.Land);
		battle.Attacker.Add(american);
		battle.Defender.Add(italian);
		state.Combats.Add(battle);
		CStrengthTrace.Lost(state, american.SubUnits[0], 1_000, ELossCause.Combat, battle);
		CStrengthTrace.Lost(state, italian.SubUnits[0], 9_000, ELossCause.Combat, battle);
		battle.IsConcluded = true;
		state.Playthrough.BattleEnded(state, battle);
		return (state, new CWiki(Localise) { Map = map });
	}

	private static List<CWikiMapMarker> Counters(CWikiMapMoment moment) => moment.Layers.OfType<CWikiMapItems<CWikiMapMarker>>().Single().Items;

	private static List<CWikiMapArrow> Arrows(CWikiMapMoment moment) => moment.Layers.OfType<CWikiMapItems<CWikiMapArrow>>().Single().Items;

	[Fact]
	public void An_attack_from_the_sea_draws_its_counters_and_its_arrow_off_the_coast()
	{
		CMap map = Map();
		// The Americans aboard their fleet in the sea beside Napoli as the battle began: a landing's attack.
		(CGameState state, CWiki wiki) = Napoli(map, madeAt: 3);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		CWikiMapMoment moment = Assert.Single(CWikiBattleMap.Scene(r, 1)!.Moments);

		CWikiMapPoint napoli = CWikiMapPoint.Of(map, 1);
		// Napoli's coast five pixels east of its point: the stack twelve out, not at the sea's own point far off.
		var offshore = new CWikiMapPoint(napoli.X + CWikiMapOffshore.StandOff, napoli.Y, 3);
		Assert.Equal(offshore, CWikiMapOffshore.Of(map, 1, 3));
		Assert.NotEqual(CWikiMapPoint.Of(map, 3).X, offshore.X);
		Assert.Equal(new[] { offshore, napoli }, Counters(moment).Select(m => m.At));
		CWikiMapArrow arrow = Assert.Single(Arrows(moment));
		Assert.Equal((offshore, napoli, EWikiMapArrowStyle.Attack), (arrow.From, arrow.To, arrow.Style));
		Assert.Equal(Counters(moment)[0].Shade, arrow.Shade);
	}

	[Fact]
	public void Attackers_risen_in_the_province_stand_beside_its_defenders_with_no_arrow()
	{
		CMap map = Map();
		// Partisans made in Napoli itself.
		(CGameState state, CWiki wiki) = Napoli(map, madeAt: 1);
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		CWikiMapScene scene = CWikiBattleMap.Scene(r, 1)!;
		CWikiMapMoment moment = Assert.Single(scene.Moments);

		Assert.Empty(Arrows(moment));
		CWikiMapPoint napoli = CWikiMapPoint.Of(map, 1);
		List<CWikiMapMarker> counters = Counters(moment);
		// The defenders at Napoli's point; the attackers two and a half counters east of it, as the view shows a counter - a stack of their own.
		Assert.Equal(napoli, counters[1].At);
		int aside = (int)Math.Round(scene.View.Width * CWikiBattleMap.CounterShare * CWikiBattleMap.AsideCounters);
		Assert.Equal(CWikiMapPoint.At(napoli.X + aside, napoli.Y), counters[0].At);
		Assert.True(aside > 0);
	}

	[Theory]
	// Landed from the sea an hour before: the arrow from off the coast.
	[InlineData(3, 1, true)]
	// Dropped from the air out of Caserta: the arrow from Caserta.
	[InlineData(2, 1, false)]
	public void Attackers_landed_or_dropped_into_the_province_stand_beside_its_defenders_with_an_arrow_from_where_they_set_out(
		int setOut, int landedHoursBefore, bool bySea)
	{
		CMap map = Map();
		(CGameState state, CWiki wiki) = Napoli(map, madeAt: setOut, (s, unit, hour) =>
		{
			long landed = hour - landedHoursBefore;
			s.Playthrough.TableNamed("unit_moved")!.Add(landed, unit, 1);
			s.Playthrough.TableNamed("unit_carried")!.Add(landed, unit, 99, 0, 1, 1);
		});
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		Assert.Equal(setOut, CWikiBattleMap.CameFrom(r, state.Playthrough.TableNamed("unit_carried")!, 1, 1, r.Eng(1).Start));
		CWikiMapMoment moment = Assert.Single(CWikiBattleMap.Scene(r, 1)!.Moments);

		CWikiMapPoint napoli = CWikiMapPoint.Of(map, 1);
		CWikiMapArrow arrow = Assert.Single(Arrows(moment));
		Assert.Equal(bySea ? CWikiMapOffshore.Of(map, 1, 3) : CWikiMapPoint.Of(map, 2), arrow.From);
		Assert.Equal(napoli, arrow.To);
		// The Americans in Napoli as it began, beside the Italians, east of its point.
		List<CWikiMapMarker> counters = Counters(moment);
		Assert.Equal(0, counters[0].At.Province);
		Assert.True(counters[0].At.X > napoli.X);
		Assert.Equal(napoli, counters[1].At);
	}

	[Fact]
	public void An_attacker_in_the_province_before_with_no_landing_set_out_from_nowhere()
	{
		CMap map = Map();
		// Moved into Napoli a day before, on foot: there before the fighting, no arrow.
		(CGameState state, CWiki wiki) = Napoli(map, madeAt: 2, (s, unit, hour) => s.Playthrough.TableNamed("unit_moved")!.Add(hour - 24, unit, 1));
		var r = new CWikiRecord(state, wiki.Words) { Map = map };
		Assert.Equal(0, CWikiBattleMap.CameFrom(r, state.Playthrough.TableNamed("unit_carried")!, 1, 1, r.Eng(1).Start));
		Assert.Empty(Arrows(CWikiBattleMap.Scene(r, 1)!.Moments[0]));
	}
}
