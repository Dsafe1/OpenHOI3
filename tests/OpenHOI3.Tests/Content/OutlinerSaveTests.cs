using System;
using System.Linq;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Rules;

namespace OpenHOI3.Tests.Content;

/// <summary>The player's order and groups of the outliner in a save, as <c>docs/mechanics/savegame.md</c>, section 34, has them.</summary>
public class OutlinerSaveTests
{
	private static readonly CCountryTag Ger = new("GER");

	/// <summary>What the history made is numbered under 100, so 100 and on were made in play.</summary>
	private static CGameState State(bool enhanced = true)
	{
		var country = new CCountry { Tag = Ger, Name = "Germany", DefinitionFile = "" };
		var state = new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) }, new[] { country })
		{
			HistoryUnitNext = 100,
		};
		if (enhanced)
		{
			state.Rules.CopyFrom(new CRules(Array.Empty<EFix>()));
		}
		return state;
	}

	private static void Fill(CCountry country)
	{
		country.AirLayout.Items.Add(new COutlinerItem(7));
		COutlinerGroup fighters = country.AirLayout.AddGroup("JGs Europe");
		fighters.Units.AddRange(new[] { 101, 8 });
		fighters.IsOpen = false;
		country.AirLayout.AddGroup("Empty");
	}

	[Fact]
	public void The_order_and_the_groups_are_written_and_read_back()
	{
		CGameState state = State();
		Fill(state.Country(Ger)!);
		string text = CSaveWriter.Write(state);
		Assert.Contains("openhoi_outliner=\r\n{\r\n\ttag=\"GER\"\r\n\tair=\r\n\t{\r\n\t\tgroup=\r\n\t\t{\r\n\t\t\tname=\"Empty\"\r\n\t\t\topen=yes\r\n\t\t}\r\n"
			+ "\t\tgroup=\r\n\t\t{\r\n\t\t\tname=\"JGs Europe\"\r\n\t\t\topen=no\r\n\t\t\tunit=", text);

		CGameState loaded = State();
		var ids = new CSaveIds();
		ids.SetHistoryNext(100);
		ids.SetHighest(5, CSaveIds.Played);
		var report = new CSaveReport();
		CSaveOutliner.Read(loaded, ClausewitzParser.Parse(text).Get(CSaveOutliner.Key)!, ids, report);

		Assert.Empty(report.Lines());
		CCountry germany = loaded.Country(Ger)!;
		Assert.Empty(germany.NavalLayout.Items);
		Assert.Equal(3, germany.AirLayout.Items.Count);
		Assert.Equal(("Empty", true, 0), (germany.AirLayout.Items[0].Group!.Name, germany.AirLayout.Items[0].Group!.IsOpen,
			germany.AirLayout.Items[0].Group!.Units.Count));
		COutlinerGroup fighters = germany.AirLayout.Items[1].Group!;
		Assert.Equal(("JGs Europe", false), (fighters.Name, fighters.IsOpen));
		Assert.Equal(new[] { 101, 8 }, fighters.Units);
		Assert.Equal(7, germany.AirLayout.Items[2].Unit);
		Assert.Equal(2, germany.AirLayout.Items.Where(item => item.Group is not null).Select(item => item.Group!.Id).Distinct().Count());
		Assert.Equal(text, Rewritten(loaded, text));
	}

	/// <summary>The loaded state written again, for the block alone: the rest of the two games is not the same.</summary>
	private static string Rewritten(CGameState loaded, string text)
	{
		static (int From, int To) Block(string save)
		{
			int from = save.IndexOf(CSaveOutliner.Key, StringComparison.Ordinal);
			return (from, save.IndexOf("\r\n}\r\n", from, StringComparison.Ordinal));
		}
		string again = CSaveWriter.Write(loaded);
		(int from, int to) = Block(text);
		(int againFrom, int againTo) = Block(again);
		return text[..from] + again[againFrom..againTo] + text[to..];
	}

	[Fact]
	public void A_closed_section_is_written_closed_with_nothing_else_arranged()
	{
		CGameState state = State();
		state.Country(Ger)!.NavalLayout.IsOpen = false;
		string text = CSaveWriter.Write(state);
		Assert.Contains("openhoi_outliner=\r\n{\r\n\ttag=\"GER\"\r\n\tnaval=\r\n\t{\r\n\t\tclosed=yes\r\n\t}\r\n}\r\n", text);

		CGameState loaded = State();
		loaded.Country(Ger)!.AirLayout.IsOpen = false;                       // the block is the whole of its country's
		CSaveOutliner.Read(loaded, ClausewitzParser.Parse(text).Get(CSaveOutliner.Key)!, new CSaveIds(), new CSaveReport());
		Assert.False(loaded.Country(Ger)!.NavalLayout.IsOpen);
		Assert.True(loaded.Country(Ger)!.AirLayout.IsOpen);
	}

	[Fact]
	public void The_order_of_the_headquarters_is_written_and_read_back_beside_the_groups()
	{
		CGameState state = State();
		Fill(state.Country(Ger)!);
		COutlinerLayout air = state.Country(Ger)!.AirLayout;
		air.ByHeadquarters = true;
		var above = new COutlinerGroup(102, "") { IsOpen = false };
		above.Units.AddRange(new[] { 8, 101 });
		air.Headquarters.Items.Add(new COutlinerItem(0, above));
		air.Headquarters.Items.Add(new COutlinerItem(7));
		string text = CSaveWriter.Write(state);
		Assert.Contains("\tair=\r\n\t{\r\n\t\tby_headquarters=yes\r\n", text);
		Assert.Contains("\t\theadquarters=\r\n\t\t{\r\n\t\t\tgroup=\r\n\t\t\t{\r\n\t\t\t\thq=\r\n", text);

		CGameState loaded = State();
		var ids = new CSaveIds();
		ids.SetHistoryNext(100);
		ids.SetHighest(5, CSaveIds.Played);
		CSaveOutliner.Read(loaded, ClausewitzParser.Parse(text).Get(CSaveOutliner.Key)!, ids, new CSaveReport());
		COutlinerLayout read = loaded.Country(Ger)!.AirLayout;
		Assert.True(read.ByHeadquarters);
		Assert.False(loaded.Country(Ger)!.NavalLayout.ByHeadquarters);
		Assert.Equal(3, read.Items.Count);
		Assert.Equal(2, read.Headquarters.Items.Count);
		COutlinerGroup group = read.Headquarters.Items[0].Group!;
		Assert.Equal((102, false), (group.Id, group.IsOpen));
		Assert.Equal(new[] { 8, 101 }, group.Units);
		Assert.Equal(7, read.Headquarters.Items[1].Unit);
		Assert.Equal(text, Rewritten(loaded, text));
	}

	[Fact]
	public void Nothing_arranged_and_a_faithful_game_write_no_block_and_one_of_no_country_is_reported()
	{
		Assert.DoesNotContain(CSaveOutliner.Key, CSaveWriter.Write(State()));
		CGameState faithful = State(enhanced: false);
		Fill(faithful.Country(Ger)!);
		Assert.DoesNotContain(CSaveOutliner.Key, CSaveWriter.Write(faithful));

		var report = new CSaveReport();
		CSaveOutliner.Read(State(), ClausewitzParser.Parse("openhoi_outliner=\r\n{\r\n\ttag=\"XXX\"\r\n}\r\n").Get(CSaveOutliner.Key)!,
			new CSaveIds(), report);
		Assert.Single(report.Lines());
	}
}
