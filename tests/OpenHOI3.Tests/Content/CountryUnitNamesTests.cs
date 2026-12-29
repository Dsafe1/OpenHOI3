using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Content;

/// <summary>What an enhanced game's mod has each country call its new units (<c>docs/mechanics/builders.md</c>, section 13).</summary>
public class CountryUnitNamesTests : IDisposable
{
	private readonly string _root = Path.Combine(Path.GetTempPath(), "openhoi3-unitnames-" + Guid.NewGuid().ToString("N"));
	private readonly List<string> _warnings = new();
	private readonly CCountry _germany = new() { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };
	private readonly CCountry _poland = new() { Tag = new CCountryTag("POL"), Name = "Poland", DefinitionFile = "" };

	public void Dispose()
	{
		if (Directory.Exists(_root))
		{
			Directory.Delete(_root, recursive: true);
		}
		GC.SuppressFinalize(this);
	}

	private CGameState State(string table, bool enhanced = true)
	{
		Directory.CreateDirectory(Path.Combine(_root, "common"));
		Directory.CreateDirectory(Path.Combine(_root, "localisation", "openhoi"));
		File.WriteAllText(Path.Combine(_root, "common", "openhoi_enhanced.txt"), "");
		File.WriteAllBytes(Path.Combine(_root, "localisation", "openhoi", "unitnames.csv"),
			Encoding.Latin1.GetBytes(string.Concat(table.Split('|').Select(row => row + ";;;;;;;;;;;;;x\n"))));
		var texts = new CUnitNameTexts
		{
			Corps = "$NUM$$ORDER$ Corps",
			Army = "$NUM$$ORDER$ Army",
			Air = "$NUM$$ORDER$ $TYPE$ Air wing",
			Theatre = "$NUM$$ORDER$ Theatre",
			NamedTheatre = "$PROV$ HQ",
			Ordinals = new[] { "th", "st", "nd", "rd" },
		};
		CCountryUnitNamesReader.Read(CLocalisation.Load(CDirectorySettings.At(_root)), texts,
			new HashSet<string> { "GER", "POL" }, _warnings.Add);
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) },
			new[] { _germany, _poland }) { NameTexts = texts };
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static string[] Take(CGameState state, CCountry country, EUnitKind kind, int count)
	{
		return Enumerable.Range(0, count).Select(_ =>
		{
			string name = CUnitNames.ForKind(state, country, kind, null);
			CUnitNames.Register(country, name);
			return name;
		}).ToArray();
	}

	[Fact]
	public void ACountryCountsByItsOwnPatternAndAnotherByEverybodys()
	{
		CGameState state = State("OPENHOI_UNITNAME_CORPS_GER;$ROMAN$. A.K.");
		CUnitNames.Register(_germany, "II. A.K.");     // its order of battle's: the count goes round it

		Assert.Equal(new[] { "I. A.K.", "III. A.K.", "IV. A.K." }, Take(state, _germany, EUnitKind.Corps, 3));
		Assert.Equal(new[] { "1st Corps", "2nd Corps" }, Take(state, _poland, EUnitKind.Corps, 2));
		Assert.Equal(new[] { "1st Army" }, Take(state, _germany, EUnitKind.Army, 1));
		Assert.Empty(_warnings);
	}

	[Fact]
	public void ANameForANumberStandsInThePatternsPlace()
	{
		CGameState state = State("OPENHOI_UNITNAME_ARMY_GER;$NUM$ème Armée|OPENHOI_UNITNAME_ARMY_GER_1;1ère Armée|OPENHOI_UNITNAME_ARMY_GER_3;Armée des Alpes");
		Assert.Equal(new[] { "1ère Armée", "2ème Armée", "Armée des Alpes", "4ème Armée" }, Take(state, _germany, EUnitKind.Army, 4));
	}

	[Fact]
	public void WithNoPatternEverybodysGoesOnAndWithNoNumberTheNamesRunOutIntoIt()
	{
		CGameState state = State("OPENHOI_UNITNAME_ARMY_POL_1;Armia Modlin|OPENHOI_UNITNAME_CORPS_POL;Grupa Operacyjna|OPENHOI_UNITNAME_CORPS_POL_1;GO Narew|OPENHOI_UNITNAME_CORPS_POL_4;GO Wyszków");
		Assert.Equal(new[] { "Armia Modlin", "2nd Army" }, Take(state, _poland, EUnitKind.Army, 2));
		Assert.Equal(new[] { "GO Narew", "GO Wyszków", "Grupa Operacyjna", "Grupa Operacyjna" }, Take(state, _poland, EUnitKind.Corps, 4));
	}

	[Fact]
	public void TheCountPassesOverTheNumbersReservedForUnitsAnEventBrings()
	{
		CGameState state = State("OPENHOI_UNITNAME_ARMY_GER;$NUM$. Armee|OPENHOI_UNITNAME_ARMY_GER_1;Erste Armee|OPENHOI_UNITNAME_ARMY_GER_RESERVED;1-3 5"
			+ "|OPENHOI_UNITNAME_CORPS_POL_RESERVED;1");
		Assert.Equal(new[] { "4. Armee", "6. Armee", "7. Armee" }, Take(state, _germany, EUnitKind.Army, 3));
		Assert.Equal(new[] { "2nd Corps" }, Take(state, _poland, EUnitKind.Corps, 1));     // everybody's pattern, the country's own gap
		Assert.Empty(_warnings);
	}

	[Fact]
	public void AReservedWordThatIsNoNumberIsReportedAndTheOthersStand()
	{
		CGameState state = State("OPENHOI_UNITNAME_CORPS_GER_RESERVED;1 x 4-3 0 2-99999 1-2-3|OPENHOI_UNITNAME_NAMED_THEATRE_GER_RESERVED;1");
		Assert.Equal(6, _warnings.Count);
		Assert.Equal(new[] { "2nd Corps" }, Take(state, _germany, EUnitKind.Corps, 1));
	}

	[Fact]
	public void ATheatreIsNamedAfterItsProvinceFirstAndThenCounted()
	{
		CGameState state = State("OPENHOI_UNITNAME_NAMED_THEATRE_GER;Oberkommando $PROV$|OPENHOI_UNITNAME_THEATRE_GER;$NUM$. Oberkommando");
		Assert.Equal("Oberkommando Berlin", CUnitNames.ForTheatre(state, _germany, "Berlin"));
		CUnitNames.Register(_germany, "Oberkommando Berlin");
		Assert.Equal("2. Oberkommando", CUnitNames.ForTheatre(state, _germany, "Berlin"));
		Assert.Equal("Berlin HQ", CUnitNames.ForTheatre(state, _poland, "Berlin"));
	}

	[Fact]
	public void AFaithfulGameHasNoneOfIt()
	{
		CGameState state = State("OPENHOI_UNITNAME_CORPS_GER;$ROMAN$. A.K.|OPENHOI_UNITNAME_CORPS_GER_1;Erstes", enhanced: false);
		Assert.Equal(new[] { "1st Corps", "2nd Corps" }, Take(state, _germany, EUnitKind.Corps, 2));
	}

	[Fact]
	public void AKeyThatNamesNothingIsReportedAndLeftOut()
	{
		CGameState state = State("OPENHOI_UNITNAME_CROPS_GER;a|OPENHOI_UNITNAME_CORPS_XXX;b|OPENHOI_UNITNAME_CORPS_GER_0;c|OPENHOI_UNITNAME_CORPS;d|OPENHOI_UNITNAME_NAMED_THEATRE_GER_1;e");
		Assert.Equal(5, _warnings.Count);
		Assert.Equal(new[] { "1st Corps" }, Take(state, _germany, EUnitKind.Corps, 1));
	}

	[Fact]
	public void RomanNumeralsAreWrittenAsTheyAre()
	{
		Assert.Equal(new[] { "I", "IV", "IX", "XIV", "XL", "XLIX", "XC", "CDXLIV", "MCMXLV", "4000" },
			new[] { 1, 4, 9, 14, 40, 49, 90, 444, 1945, 4000 }.Select(CUnitNames.RomanOf));
	}
}
