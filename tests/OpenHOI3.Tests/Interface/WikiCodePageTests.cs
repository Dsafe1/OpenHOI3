using System;
using System.Linq;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// A name of the game's held as its bytes (<c>docs/mechanics/wiki.md</c>, section 5): BlackICE's "I. Ustaška divizija" is
/// written with the byte 0x9A, read as the control U+009A, and the Wiki reads it as the game's interface draws it
/// (<see cref="CWindows1252.ToDisplay"/>) - found by "ustaska" and "ustaška", saved to a web page with its š.
/// </summary>
public class WikiCodePageTests
{
	private static readonly CCountryTag Cro = new("CRO");

	/// <summary>The name as the loader holds it: each byte of the file the character of its number.</summary>
	private const string HeldName = "I. Usta\u009aka divizija";

	[Fact]
	public void A_name_held_as_its_bytes_folds_as_it_is_drawn()
	{
		Assert.Equal("i. ustaska divizija", CWiki.Fold(HeldName));
		Assert.Equal(CWiki.Fold("I. Ustaška divizija"), CWiki.Fold(HeldName));
		// The curly quotes and the ligature Windows-1252 puts in 0x80 to 0x9F, the oe as two letters.
		Assert.Equal("“manoeuvre”", CWikiFind.Fold("\u0093man\u009cuvre\u0094", out int[] from));
		// Each folded letter points back at the letter it came from.
		Assert.Equal(new[] { 0, 1, 2, 3, 4, 4, 5, 6, 7, 8, 9 }, from);
	}

	[Fact]
	public void A_saved_page_writes_the_letter_not_the_control()
	{
		Assert.Equal("I. Ustaška divizija &amp; Žepče", CWikiHtml.Escape("I. Usta\u009aka divizija & \u008eepče"));
		Assert.DoesNotContain(CWikiHtml.Escape(HeldName), c => c is >= '\u0080' and <= '\u009f');
		Assert.Equal("I. Ustaška divizija 1941-06-01", CWikiHtml.FileStem(HeldName, new CDate(1941, 6, 1)));
	}

	[Fact]
	public void The_search_finds_the_unit_with_or_without_its_accent()
	{
		var state = new CGameState(new CDate(1941, 6, 1),
			new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Zagreb", isSea: false) { Owner = Cro, Controller = Cro } },
			new[] { new CCountry { Tag = Cro, Name = "Croatia", DefinitionFile = "" } });
		state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		var unit = new CUnit(EUnitKind.Division, Cro) { Id = 1, Location = 1, Name = HeldName };
		unit.SubUnits.Add(new CSubUnit(new CSubUnitType("infantry_brigade", EUnitBranch.Land)) { Id = 10, Unit = unit, Strength = CFixedPoint.Parse("3") });
		state.Country(Cro)!.Units.Add(unit);
		state.Playthrough.Start(state);
		CDate before = state.Date;
		state.AdvanceOneHour();
		state.Playthrough.RunHour(state, before);
		var wiki = new CWiki(key => key);
		var unitPage = new CWikiAddress(EWikiKind.Unit, "1");
		Assert.Contains(wiki.Search(state, "ustaska"), f => f.Address.Equals(unitPage));
		Assert.Contains(wiki.Search(state, "Ustaška divizija"), f => f.Address.Equals(unitPage));
	}
}
