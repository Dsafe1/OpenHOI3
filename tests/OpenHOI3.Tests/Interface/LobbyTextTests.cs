using System.Collections.Generic;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Tests.Interface;

/// <summary>What the lobby says, as <c>docs/mechanics/frontend.md</c>, section 3, has it.</summary>
public class LobbyTextTests
{
	private static readonly Dictionary<string, string> Texts = new()
	{
		["WORLD_YEAR"] = "§Y$NAME$§W, $DAY$ of $MONTH$, $YEAR$",
		["ATWAR"] = "At War.",
		["ATPEACE"] = "At Peace.",
		["MP_FEW_PLAYERS"] = "You need more than one player to start a game.",
		["NOT_SELECT"] = "All players must select a country.",
		["NOT_EXIST"] = "$TAG$ does not exist at this time.",
		["CANT_START_REASON_SELECT_SAVE_GAME"] = "Please select the Save Game first.",
		["CANT_START_REASON_SELECT_BOOKMARK"] = "Select a bookmark.",
	};

	private static string Localise(string key) => Texts.GetValueOrDefault(key, key);

	private static CGameState World()
	{
		var germany = new CCountry { Tag = new CCountryTag("GER"), Name = "Germany", DefinitionFile = "" };
		var poland = new CCountry { Tag = new CCountryTag("POL"), Name = "Poland", DefinitionFile = "" };
		var austria = new CCountry { Tag = new CCountryTag("AUS"), Name = "Austria", DefinitionFile = "" };
		var provinces = new[]
		{
			new CProvince(0, "", isSea: false),
			new CProvince(1, "Berlin", isSea: false) { Owner = germany.Tag, Controller = germany.Tag },
			new CProvince(2, "Warsaw", isSea: false) { Owner = poland.Tag, Controller = poland.Tag },
		};
		return new CGameState(new CDate(1936, 1, 1), provinces, new[] { germany, poland, austria });
	}

	[Fact]
	public void The_year_label_names_the_start_and_the_date_and_a_row_its_hour()
	{
		Assert.Equal("§YThe Road to War§W, 1 of January, 1936", CLobbyText.YearLabel(Localise, "The Road to War", new CDate(1936, 1, 1)));
		Assert.True(OpenHOI3.Content.Saves.CSaveValues.TryHours("1941.7.16.18", out long hours));
		Assert.Equal(" 18:00, 16 July, 1941", CLobbyText.Date(Localise, hours));
		Assert.Equal("16 July, 1941", CLobbyText.Day(Localise, hours));
	}

	[Fact]
	public void The_save_folder_button_says_the_mods_text_and_names_the_folder_or_has_words_of_its_own()
	{
		static string Mods(string key) => key switch
		{
			"OPENHOI_OPEN_SAVE_FOLDER" => "Ordner öffnen",
			"OPENHOI_OPEN_SAVE_FOLDER_TIP" => "Spielstände: $FOLDER$",
			_ => key,
		};
		Assert.Equal("Ordner öffnen", CLobbyText.SaveFolderText(Mods));
		Assert.Equal(@"Spielstände: C:\saves", CLobbyText.SaveFolderTooltip(Mods, @"C:\saves"));
		// A mod with no texts: the words in their place, never the key.
		Assert.Equal("Open folder", CLobbyText.SaveFolderText(Localise));
		Assert.Equal(@"Opens the folder your saved games are kept in: C:\saves", CLobbyText.SaveFolderTooltip(Localise, @"C:\saves"));
	}

	[Fact]
	public void A_player_with_no_country_shows_the_first_country_declared_on_the_row_shield()
	{
		// The original gives the row's shield no country, drawn as the first of the flags: REB's in every install.
		Assert.Equal("GER", CLobbyText.UnchosenShield(World())!.Tag.Value);
		Assert.Null(CLobbyText.UnchosenShield(new CGameState(new CDate(1936, 1, 1), new[] { new CProvince(0, "", isSea: false) },
			System.Array.Empty<CCountry>())));
	}

	[Fact]
	public void At_war_with_anyone_says_At_War_and_names_nobody()
	{
		CGameState state = World();
		CCountry germany = state.Country(new CCountryTag("GER"))!;
		Assert.Equal("At Peace.", CLobbyText.Wars(Localise, state, germany));
		var war = new CWar("War", new CDate(1939, 9, 1));
		war.Attackers.Add(germany.Tag);
		war.Defenders.Add(new CCountryTag("POL"));
		state.Wars.Add(war);

		Assert.Equal("At War.", CLobbyText.Wars(Localise, state, germany));
	}

	[Fact]
	public void Play_wants_a_country_owning_land_and_on_each_tab_its_own_kind_of_start()
	{
		CGameState state = World();
		CCountry germany = state.Country(new CCountryTag("GER"))!;

		// In order: no country, a country of no land, the saves' tab with none loaded, the start's tab with one loaded.
		Assert.Equal("All players must select a country.", CLobbyText.WhyNotPlay(Localise, state, null, false, false));
		Assert.Equal("Austria does not exist at this time.",
			CLobbyText.WhyNotPlay(Localise, state, state.Country(new CCountryTag("AUS")), false, false));
		Assert.Equal("Please select the Save Game first.", CLobbyText.WhyNotPlay(Localise, state, germany, true, false));
		Assert.Equal("Select a bookmark.", CLobbyText.WhyNotPlay(Localise, state, germany, false, true));
		// A save let go for the start leaves no bookmark chosen until a row is clicked.
		Assert.Equal("Select a bookmark.", CLobbyText.WhyNotPlay(Localise, state, germany, false, false, bookmarkChosen: false));
		Assert.Equal("Please select the Save Game first.",
			CLobbyText.WhyNotPlay(Localise, state, germany, true, false, bookmarkChosen: false));
		Assert.Null(CLobbyText.WhyNotPlay(Localise, state, germany, false, false));
		Assert.Null(CLobbyText.WhyNotPlay(Localise, state, germany, true, true));
	}

	[Fact]
	public void Between_machines_one_player_is_told_too_few_and_a_game_of_one_is_not()
	{
		const string few = "You need more than one player to start a game.";
		Assert.Equal(few, CLobbyText.FewPlayers(Localise, betweenMachines: true, players: 1));
		Assert.Equal(few, CLobbyText.FewPlayers(Localise, betweenMachines: true, players: 0));
		Assert.Null(CLobbyText.FewPlayers(Localise, betweenMachines: true, players: 2));
		Assert.Null(CLobbyText.FewPlayers(Localise, betweenMachines: false, players: 1));
	}

	[Fact]
	public void Between_machines_the_first_player_with_no_country_or_one_of_no_land_holds_Play()
	{
		CGameState state = World();
		var germany = new CCountryTag("GER");
		var austria = new CCountryTag("AUS");
		Assert.Null(CLobbyText.WhyNotPlayers(Localise, state, new CCountryTag?[] { germany, new CCountryTag("POL") }));
		// Two players of one country are no reason.
		Assert.Null(CLobbyText.WhyNotPlayers(Localise, state, new CCountryTag?[] { germany, germany }));
		// Whichever comes first of the players in turn: a country of no land before a player with none, and after.
		Assert.Equal("Austria does not exist at this time.",
			CLobbyText.WhyNotPlayers(Localise, state, new CCountryTag?[] { germany, austria, null }));
		Assert.Equal("All players must select a country.",
			CLobbyText.WhyNotPlayers(Localise, state, new CCountryTag?[] { germany, null, austria }));
		// A country the world does not have at all is named by its tag.
		Assert.Equal("CZE does not exist at this time.",
			CLobbyText.WhyNotPlayers(Localise, state, new CCountryTag?[] { new CCountryTag("CZE") }));
	}
}
