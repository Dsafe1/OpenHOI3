using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Tests.Content;

/// <summary>The digits' selection groups in a save, as <c>docs/mechanics/savegame.md</c>, section 32, has them.</summary>
public class SelectionGroupSaveTests
{
	private static readonly CCountryTag Ger = new("GER");
	private static readonly CCountryTag Ita = new("ITA");
	private static readonly CCountryTag Jap = new("JAP");

	/// <summary>Three countries; what the history made is numbered under 100, so 100 and on were made in play.</summary>
	private static CGameState State()
	{
		CCountry Country(CCountryTag tag) => new() { Tag = tag, Name = tag.Value, DefinitionFile = "" };
		var provinces = new[] { new CProvince(0, "", isSea: false), new CProvince(1, "Berlin", isSea: false) };
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { Country(Ger), Country(Ita), Country(Jap) })
		{
			HistoryUnitNext = 100,
		};
	}

	private static CSaveIds Ids()
	{
		var ids = new CSaveIds();
		ids.SetHistoryNext(100);
		ids.SetHighest(5, CSaveIds.Played);
		return ids;
	}

	[Fact]
	public void A_country_with_groups_writes_one_block_after_the_allied_objectives_its_units_as_pairs_with_no_key()
	{
		CGameState state = State();
		// Italy keeps a unit of the history's and one made in play as its third group, and one unit as its nought.
		new CSetSelectionGroupCommand(Ita, 3, new[] { 7, 101 }).Execute(state);
		new CSetSelectionGroupCommand(Ita, 0, new[] { 12 }).Execute(state);

		string text = CSaveWriter.Write(state);

		Assert.Contains(
			"inflation_statistics=\r\n{\r\n}\r\n" +
			"selectionGroups=\r\n{\r\n\ttag=\"ITA\"\r\n" +
			"\t0=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=12\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n" +
			"\t3=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=7\r\n\t\t\ttype=41\r\n\t\t}\r\n\r\n\t\t{\r\n\t\t\tid=2\r\n\t\t\ttype=4713\r\n\t\t}\r\n\t}\r\n" +
			"}\r\nstrategic_warfare=", text);
		// One block, for the one country that has any.
		Assert.Equal(1, System.Text.RegularExpressions.Regex.Matches(text, "selectionGroups=").Count);
	}

	[Fact]
	public void No_group_writes_no_block_and_a_group_emptied_none_either()
	{
		CGameState state = State();
		Assert.DoesNotContain(CSaveSelectionGroups.Key, CSaveWriter.Write(state));
		new CSetSelectionGroupCommand(Ger, 5, new[] { 7 }).Execute(state);
		new CSetSelectionGroupCommand(Ger, 5, System.Array.Empty<int>()).Execute(state);
		Assert.DoesNotContain(CSaveSelectionGroups.Key, CSaveWriter.Write(state));
	}

	[Fact]
	public void Each_country_has_a_block_of_its_own_in_the_countries_order()
	{
		CGameState state = State();
		new CSetSelectionGroupCommand(Jap, 1, new[] { 30 }).Execute(state);
		new CSetSelectionGroupCommand(Ger, 9, new[] { 20 }).Execute(state);

		string text = CSaveWriter.Write(state);

		int germany = text.IndexOf("selectionGroups=\r\n{\r\n\ttag=\"GER\"", System.StringComparison.Ordinal);
		int japan = text.IndexOf("selectionGroups=\r\n{\r\n\ttag=\"JAP\"", System.StringComparison.Ordinal);
		Assert.True(germany >= 0 && japan > germany);
	}

	[Fact]
	public void Read_back_every_group_is_as_it_was_kept_in_its_order()
	{
		CGameState state = State();
		new CSetSelectionGroupCommand(Ita, 3, new[] { 101, 7, 104 }).Execute(state);
		new CSetSelectionGroupCommand(Ita, 0, new[] { 12 }).Execute(state);
		new CSetSelectionGroupCommand(Ger, 9, new[] { 20 }).Execute(state);
		ClausewitzNode root = ClausewitzParser.Parse(CSaveWriter.Write(state));

		CGameState loaded = State();
		var report = new CSaveReport();
		CSaveIds ids = Ids();
		foreach (ClausewitzNode node in root.All(CSaveSelectionGroups.Key))
		{
			CSaveSelectionGroups.Read(loaded, node, ids, report);
		}

		Assert.Empty(report.Lines());
		for (int group = 0; group < CCountry.SelectionGroupCount; group++)
		{
			Assert.Equal(state.Country(Ita)!.SelectionGroups[group], loaded.Country(Ita)!.SelectionGroups[group]);
			Assert.Equal(state.Country(Ger)!.SelectionGroups[group], loaded.Country(Ger)!.SelectionGroups[group]);
			Assert.Empty(loaded.Country(Jap)!.SelectionGroups[group]);
		}
		Assert.Equal(new[] { 101, 7, 104 }, loaded.Country(Ita)!.SelectionGroups[3]);
	}

	[Fact]
	public void A_block_is_the_whole_of_its_countrys_ten()
	{
		CGameState loaded = State();
		new CSetSelectionGroupCommand(Ger, 2, new[] { 5 }).Execute(loaded);
		new CSetSelectionGroupCommand(Ger, 4, new[] { 6 }).Execute(loaded);
		var report = new CSaveReport();
		ClausewitzNode node = ClausewitzParser.Parse(
			"selectionGroups=\r\n{\r\n\ttag=\"GER\"\r\n\t4=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=9\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n}\r\n")
			.Get(CSaveSelectionGroups.Key)!;

		CSaveSelectionGroups.Read(loaded, node, Ids(), report);

		Assert.Empty(loaded.Country(Ger)!.SelectionGroups[2]);
		Assert.Equal(new[] { 9 }, loaded.Country(Ger)!.SelectionGroups[4]);
	}

	[Fact]
	public void A_block_of_no_country_and_a_key_that_is_no_group_are_reported_and_left_out()
	{
		CGameState loaded = State();
		var report = new CSaveReport();
		ClausewitzNode root = ClausewitzParser.Parse(
			"selectionGroups=\r\n{\r\n\ttag=\"XXX\"\r\n\t1=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=9\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n}\r\n" +
			"selectionGroups=\r\n{\r\n\ttag=\"GER\"\r\n" +
			"\t10=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=8\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n" +
			"\t03=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=8\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n" +
			"\t1=\r\n\t{\r\n\r\n\t\t{\r\n\t\t\tid=9\r\n\t\t\ttype=41\r\n\t\t}\r\n\t}\r\n}\r\n");
		CSaveIds ids = Ids();

		foreach (ClausewitzNode node in root.All(CSaveSelectionGroups.Key))
		{
			CSaveSelectionGroups.Read(loaded, node, ids, report);
		}

		Assert.Equal(3, report.UnreadKeys.Count);
		Assert.Equal(new[] { 9 }, loaded.Country(Ger)!.SelectionGroups[1]);
		Assert.Empty(loaded.Country(Ger)!.SelectionGroups[3]);
		Assert.Empty(loaded.Country(Ita)!.SelectionGroups[1]);
	}
}
