using System.Collections.Generic;
using OpenHOI3.Interface.Script;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Script;
using OpenHOI3.Tests.Sim;

namespace OpenHOI3.Tests.Interface;

/// <summary>
/// Conditions and effects as words, against <c>docs/mechanics/scripttext.md</c>, on
/// <see cref="ScriptWorld"/>'s strip of ground, where each country's name is its tag.
/// </summary>
public class ScriptTextTests
{
	private static readonly Dictionary<string, string> Table = new()
	{
		["ATWAR"] = "At War.",
		["ATPEACE"] = "At Peace.",
		["IS_AI"] = "Is AI",
		["IS_NOT_AI"] = "Is NOT AI",
		["AND_TRIGGER_STARTS"] = "All of the below",
		["OR_TRIGGER_STARTS"] = "One of the below",
		["ADD_MONEY_EFFECT"] = "Gain §G$VALUE$§W money§W.\n",
		["REMOVE_MONEY_EFFECT"] = "Lose §R$VALUE$§W money§W.\n",
		["ADD_MANPOWER_EFFECT"] = "Gain §G$VALUE$§W manpower§W.\n",
		["NEW_CORE_EFFECT"] = "Gain core on §Y$NEW$§W.\n",
		["RANDOM_LIST_EFFECT"] = "One of §Y$SIZE$§W options will happen.\n",
		["RANDOM_EFFECT"] = "§Y$CHANCE$§W% chance of ",
		["NO_EFFECT"] = "No Effect",
		["industry"] = "Industry",
		["free_press"] = "Free Press",
		["OPENHOI_EFFECT_ALL_BUILDINGS"] = "Every building",
		["OPENHOI_EFFECT_DAMAGE_BUILDING"] = "$BUILDING$ in $PROVINCE$ loses $VALUE$ levels.",
		["OPENHOI_EFFECT_DAMAGE_BUILDING_SHARE"] = "$BUILDING$ in $PROVINCE$ loses $VALUE$.",
		["OPENHOI_EFFECT_DAMAGE_UNITS"] = "Units in $PROVINCE$ lose $STRENGTH$ and $ORGANISATION$.",
		["OPENHOI_EFFECT_REMOVE_UNIT"] = "$NAME$ goes.",
		["OPENHOI_EFFECT_CHANGE_LEADER_SKILL"] = "Skill of $NAME$: $VALUE$",
		["OPENHOI_EFFECT_CHANGE_LEADER_SKILL_ALL"] = "Skill of every leader: $VALUE$",
		["OPENHOI_EFFECT_CONVERT_BRIGADE"] = "$NAME$ becomes $TYPE$",
		["OPENHOI_EFFECT_CONVERT_BRIGADE_STRENGTH"] = " at $STRENGTH$ strength",
		["OPENHOI_EFFECT_CONVERT_BRIGADE_ORGANISATION"] = " with $ORGANISATION$ organisation",
		["OPENHOI_EFFECT_ADD_NUKES"] = "Nukes: $VALUE$",
		["VARIABLE"] = "The variable ",
		["IS_GREATER_THAN"] = " is more than ",
		["IS_EQUAL_OR_LESS_THAN"] = " is less than ",
		["OPENHOI_CONDITION_VARIABLE_RANGE"] = "$VARIABLE$ is from $MIN$ to $MAX$.",
		["OPENHOI_CONDITION_VARIABLE_RANGE_NOT"] = "$VARIABLE$ is not from $MIN$ to $MAX$.",
		["OPENHOI_CONDITION_VARIABLE_MOST"] = "$VARIABLE$ is at most $MAX$.",
		["OPENHOI_CONDITION_LOST_UNIT"] = "$NAME$ was lost.",
		["OPENHOI_EFFECT_ADD_TRANSPORTS"] = "Transports: $VALUE$",
	};

	private static CScriptWords Words(CGameState state)
	{
		return new CScriptWords(key => Table.GetValueOrDefault(key, key), state, ScriptWorld.Ger);
	}

	private static string Conditions(string text, bool atWar = false)
	{
		CGameState state = ScriptWorld.State(atWar);
		return CConditionText.For(Words(state), ScriptWorld.Condition(text), CEventScope.Start(ScriptWorld.Ger));
	}

	[Theory]
	[InlineData("check_variable = { which = v value = 4 }", "(§G*§W)The variable v is more than §Y4.00§W\n")]
	[InlineData("check_variable = { which = v value = w }", "(§G*§W)The variable v is more than §Y3.00§W\n")]
	[InlineData("check_variable = { which = v min = 7 max = 9.5 }", "(§R*§W)§Yv§W is from §Y7§W to §Y9.5§W.\n")]
	[InlineData("NOT = { check_variable = { which = v min = 7 max = 9.5 } }", "(§G*§W)§Yv§W is not from §Y7§W to §Y9.5§W.\n")]
	[InlineData("check_variable = { which = v max = w }", "(§R*§W)§Yv§W is at most §Y3§W.\n")]
	[InlineData("lost_unit = \"Bismarck\"", "(§R*§W)§YBismarck§W was lost.\n")]
	public void An_enhanced_games_conditions_are_worded_by_the_mod(string text, string says)
	{
		CGameState state = ScriptWorld.State();
		state.Country(ScriptWorld.Ger)!.Variables["v"] = CFixedPoint.FromInt(5);
		state.Country(ScriptWorld.Ger)!.Variables["w"] = CFixedPoint.FromInt(3);
		Assert.Equal(says, CConditionText.For(Words(state), ScriptWorld.Condition(text, enhanced: true), CEventScope.Start(ScriptWorld.Ger)));
	}

	[Fact]
	public void A_decision_with_a_target_calls_FROM_by_its_name()
	{
		CGameState state = ScriptWorld.State();
		CTrigger allow = ScriptWorld.Condition("FROM = { check_variable = { which = v value = 4 } }", enhanced: true);
		CEventScope scope = CEventScope.Start(ScriptWorld.Ger, fromCountry: ScriptWorld.Pol);
		CScriptWords plain = Words(state);
		var named = new CScriptWords(plain.Localise, state, ScriptWorld.Ger) { Target = ScriptWorld.Pol };
		Assert.Equal("(§R*§W)TRIGGER_FROM the variable v is more than §Y4.00§W\n", CConditionText.For(plain, allow, scope));
		Assert.Equal("(§R*§W)" + plain.Country(ScriptWorld.Pol) + " the variable v is more than §Y4.00§W\n", CConditionText.For(named, allow, scope));
	}

	private static string Effects(string text)
	{
		CGameState state = ScriptWorld.State();
		return CEffectText.For(Words(state), ScriptWorld.Effects(text), CEventScope.Start(ScriptWorld.Ger));
	}

	/// <summary>The table with the ruling party's keys, and the national socialists ruling Germany or nobody.</summary>
	private static (CScriptWords Words, CGameState State) Ruled(string ruling, bool named = true)
	{
		var group = new CIdeologyGroup("fascism", 0, 0);
		group.IdeologyOrder.Add("national_socialist");
		group.Ideologies.Add("national_socialist");
		CGameState state = ScriptWorld.State(groups: new[] { group });
		state.Country(ScriptWorld.Ger)!.RulingIdeology = ruling;
		var table = new Dictionary<string, string>
		{
			["ADD_RULING_PARTY_ORG_EFFECT"] = "$NAME$ gains §Y$VALUE$§W organisation.",
			["REMOVE_RULING_PARTY_POP_EFFECT"] = "$NAME$ loses §Y$VALUE$§W popularity.\n",
			["ORGANISATION_IS_ATLEAST_TRIGGER"] = "$IDEOLOGY$ has $VALUE$ organisation.\n",
			["national_socialist"] = "National Socialist",
		};
		if (named)
		{
			table["national_socialist_GER"] = "NSDAP";
		}
		return (new CScriptWords(key => table.GetValueOrDefault(key, key), state, ScriptWorld.Ger), state);
	}

	[Theory]
	[InlineData("national_socialist", true, "NSDAP")]
	[InlineData("national_socialist", false, "National Socialist")]
	[InlineData("", true, "§RNO_SUCH_IDEOLOGY§W")]
	public void The_ruling_party_is_called_by_its_name_in_the_country(string ruling, bool named, string name)
	{
		(CScriptWords words, _) = Ruled(ruling, named);
		CEventScope scope = CEventScope.Start(ScriptWorld.Ger);
		Assert.Equal($"{name} gains §Y20§W organisation.{name} loses §Y5§W popularity.",
			CEffectText.For(words, ScriptWorld.Effects("organisation = 20 popularity = -5"), scope));
		Assert.Contains($"{name} has 60 organisation.", CConditionText.For(words, ScriptWorld.Condition("organisation = 60"), scope));
	}

	[Fact]
	public void At_the_top_each_condition_is_a_line_with_its_asterisk()
	{
		Assert.Equal("(§G*§W)At War.\n(§R*§W)Is NOT AI\n", Conditions("war = yes ai = no", atWar: true));
	}

	[Fact]
	public void Inside_a_not_the_words_turn_round_and_red_is_where_a_condition_holds()
	{
		Assert.Equal("(§G*§W)At Peace.\n", Conditions("NOT = { war = yes }"));
		Assert.Equal("(§R*§W)At Peace.\n", Conditions("NOT = { war = yes }", atWar: true));
	}

	[Fact]
	public void A_block_below_the_top_has_its_header_and_its_conditions_a_level_deeper()
	{
		Assert.Equal("(§G*§W)One of the below:\n   (§G*§W)At War.\n   (§R*§W)Is NOT AI\n",
			Conditions("OR = { war = yes ai = no }", atWar: true));
	}

	[Fact]
	public void A_scope_of_one_line_puts_it_after_the_name_lowered_and_without_its_asterisk()
	{
		Assert.Equal("(§G*§W)POL at War.\n", Conditions("POL = { war = yes }", atWar: true));
	}

	[Fact]
	public void A_scope_of_two_lines_goes_under_its_name_with_their_asterisks()
	{
		Assert.Equal("(§G*§W)POL:\n   (§G*§W)At War.\n   (§G*§W)Is AI\n", Conditions("POL = { war = yes ai = yes }", atWar: true));
	}

	[Fact]
	public void A_block_inside_a_not_has_no_asterisk_of_its_own_beside_the_nots()
	{
		Assert.Equal("(§R*§W)POL:\n   (§G*§W)Is AI\n   (§R*§W)GER at Peace.\n",
			Conditions("POL = { ai = yes NOT = { GER = { war = yes } } }", atWar: true));
	}

	[Fact]
	public void A_key_no_table_has_is_shown_as_itself()
	{
		Assert.Equal("(§R*§W)HAS_FULL_FRONTAGE\n", Conditions("frontage_full = yes"));
	}

	[Fact]
	public void An_effects_line_and_a_scope_of_another_country_with_its_head()
	{
		Assert.Equal("Gain §G5§W money§W.\n(POL):    Gain §G§G2.0§W§W manpower§W.",
			Effects("money = 5 POL = { manpower = 2 }"));
	}

	[Fact]
	public void A_scope_of_the_players_own_country_has_no_head()
	{
		Assert.Equal("Gain §G§G2.0§W§W manpower§W.", Effects("GER = { manpower = 2 }"));
	}

	[Fact]
	public void A_negative_figure_keeps_its_minus_inside_lose()
	{
		Assert.Equal("Lose §R-5§W money§W.", Effects("money = -5"));
	}

	[Fact]
	public void A_run_of_add_core_is_one_line_naming_each_province()
	{
		Assert.Equal("Gain core on §Y§Yp2§W,§Y p4§W§W.", Effects("add_core = 2 add_core = 4"));
	}

	[Fact]
	public void Add_core_says_nothing_where_the_core_is_had_and_takes_the_run_before_it_with_it()
	{
		Assert.Equal("", Effects("add_core = 2 add_core = 3"));
	}

	[Fact]
	public void A_random_list_gives_each_entrys_chance_whole()
	{
		Assert.Equal("One of §Y2§W options will happen.\n§Y25§W% chance of Gain §G1§W money§W.\n\n§Y75§W% chance of No Effect",
			Effects("random_list = { 25 = { money = 1 } 75 = { } }"));
	}

	[Theory]
	[InlineData("war = { target = POL }", false, "Declare War on §YPOL§W.\n")]
	[InlineData("war = { target = THIS }", false, "Declare War on §YGER§W.\n")]
	[InlineData("war = { target = FROM }", false, "Declare War on §YITA§W.\n")]
	// At war already, it would do nothing and says nothing.
	[InlineData("war = { target = POL }", true, "")]
	[InlineData("add_wargoal = { target = POL war_goal = { casus_belli = conquer } }", true, "§W§YGER§W conquers §YPOL§W")]
	public void A_wars_line_names_the_target_its_block_writes(string text, bool atWar, string expected)
	{
		CGameState state = ScriptWorld.State(atWar);
		state.CasusBelliTypes = new[] { OpenHOI3.Sim.Wars.CCasusBelliType.Null, new OpenHOI3.Sim.Wars.CCasusBelliType("conquer", 1) };
		var table = new Dictionary<string, string>
		{
			["WAR_EFFECT"] = "Declare War on $WHO$.\n",
			["WARGOAL_EFFECT"] = "$GOAL$",
			["conquer_setup"] = "$ACTOR$ conquers $RECIPIENT$",
		};
		var words = new CScriptWords(key => table.GetValueOrDefault(key, key), state, ScriptWorld.Ger);
		CEventScope scope = CEventScope.Start(ScriptWorld.Ger, fromCountry: ScriptWorld.Ita);

		Assert.Equal(expected.TrimEnd('\n'), CEffectText.For(words, ScriptWorld.Effects(text), scope).TrimEnd('\n'));
	}

	[Fact]
	public void An_enhanced_games_kill_leader_says_what_he_commands_and_where()
	{
		CGameState state = ScriptWorld.State();
		OpenHOI3.Sim.Countries.CCountry germany = state.Country(ScriptWorld.Ger)!;
		var leader = new OpenHOI3.Sim.Leaders.CLeader(7) { Name = "Rommel", Country = ScriptWorld.Ger, Rank = 1 };
		state.Leaders[7] = leader;
		germany.Leaders.Add(leader);
		germany.ActiveLeaders.Add(leader);
		var words = new CScriptWords(
			key => key == "KILL_LEADER_EFFECT" ? "Leader $NAME$$WHERE$ dies [$UNIT$|$LOCATION$]." : key, state, ScriptWorld.Ger);
		string Line() => CEffectText.For(words, ScriptWorld.Effects("kill_leader = 7"), CEventScope.Start(ScriptWorld.Ger));

		// A faithful game fills the name alone, as the original does.
		Assert.Equal("Leader §YRommel§W$WHERE$ dies [$UNIT$|$LOCATION$].", Line());

		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		// He commands nothing: the three are empty, and no bracket is left behind.
		Assert.Equal("Leader §YRommel§W dies [|].", Line());

		var unit = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Division, ScriptWorld.Ger) { Id = 900, Name = "7. Panzer", Location = 1 };
		germany.Units.Add(unit);
		unit.Leader = leader;
		leader.Unit = unit;
		Assert.Equal("Leader §YRommel§W (§R7. Panzer§W, §Rp1§W) dies [7. Panzer|p1].", Line());
		// A unit with no place has the unit alone in its bracket.
		unit.Location = 0;
		Assert.Equal("Leader §YRommel§W (§R7. Panzer§W) dies [7. Panzer|].", Line());
	}

	private static readonly Dictionary<string, string> OobWords = new()
	{
		[CLoadOobText.MissingKey] = "§RNot in the mod or the game.§W",
		[CLoadOobText.UnitsKey] = "§Y$COUNT$§W units in $PLACES$",
		[CLoadOobText.PlaceKey] = "§Y$NAME$§W",
		[CLoadOobText.PlaceManyKey] = "§Y$NAME$§W ($COUNT$)",
		[CLoadOobText.PlacesMoreKey] = " and $COUNT$ more",
		[CLoadOobText.BrigadesKey] = "$COUNT$ brigades",
		[CLoadOobText.ShipsKey] = "$COUNT$ ships",
		[CLoadOobText.WingsKey] = "$COUNT$ wings",
		[CLoadOobText.ProductionKey] = "§Y$COUNT$§W added to production",
		[CLoadOobText.LeadersKey] = "§Y$COUNT$§W leaders take command:",
		[CLoadOobText.LeaderKey] = "  §Y$NAME$§W to $KIND$ - $WHERE$",
		[CLoadOobText.LeaderUnknownKey] = "  §R$ID$ - not one of this country's leaders§W",
		[CLoadOobText.LeadersMoreKey] = "  and $COUNT$ more",
		[CLoadOobText.NoCommandKey] = "no command",
		[CLoadOobText.CommandKey] = "§R$UNIT$§W",
		[CLoadOobText.CommandAtKey] = "§R$UNIT$, $PROVINCE$§W",
		[CLoadOobText.RankMadeKey] = "    rank $RANK$, made $WANTED$ for $KIND$",
		[CLoadOobText.RankWrongKey] = "    §Rrank $RANK$, and $KIND$ wants $WANTED$§W",
		[CLoadOobText.HoldAltKey] = "§Ghold Alt for the rest§W",
		[CLoadOobText.KindKeyStem + "CORPS"] = "a corps",
		[CLoadOobText.KindKeyStem + "ARMY"] = "an army",
		[CLoadOobText.KindKeyStem + "NAVY"] = "a fleet",
	};

	[Fact]
	public void An_enhanced_games_load_oob_says_what_its_file_would_do()
	{
		CGameState state = ScriptWorld.State();
		OpenHOI3.Sim.Countries.CCountry germany = state.Country(ScriptWorld.Ger)!;
		var summary = new OpenHOI3.Sim.Units.COrderOfBattleSummary { Found = true, Units = 7, Brigades = 9, Wings = 2, Constructions = 3 };
		foreach ((int province, int units) in new[] { (1, 3), (2, 1), (3, 1), (4, 1), (5, 1) })
		{
			summary.Places.Add(new OpenHOI3.Sim.Units.COrderOfBattlePlace(province, units));
		}
		OpenHOI3.Sim.Leaders.CLeader Leader(int id, string name, int rank, OpenHOI3.Sim.Leaders.ELeaderType type = OpenHOI3.Sim.Leaders.ELeaderType.Land)
		{
			var leader = new OpenHOI3.Sim.Leaders.CLeader(id) { Name = name, Country = ScriptWorld.Ger, Rank = rank, Type = type };
			state.Leaders[id] = leader;
			germany.Leaders.Add(leader);
			return leader;
		}
		OpenHOI3.Sim.Leaders.CLeader guderian = Leader(1, "Guderian", 2);
		OpenHOI3.Sim.Leaders.CLeader rommel = Leader(2, "Rommel", 1);
		Leader(3, "Raeder", 1, OpenHOI3.Sim.Leaders.ELeaderType.Sea);
		var division = new OpenHOI3.Sim.Units.CUnit(OpenHOI3.Sim.Units.EUnitKind.Division, ScriptWorld.Ger) { Id = 900, Name = "7. Panzer", Location = 1 };
		rommel.Unit = division;
		summary.Leaders.Add(new OpenHOI3.Sim.Units.COrderOfBattleLeader(1, OpenHOI3.Sim.Units.EUnitKind.Corps));
		summary.Leaders.Add(new OpenHOI3.Sim.Units.COrderOfBattleLeader(2, OpenHOI3.Sim.Units.EUnitKind.Army));
		summary.Leaders.Add(new OpenHOI3.Sim.Units.COrderOfBattleLeader(3, OpenHOI3.Sim.Units.EUnitKind.Navy));
		summary.Leaders.Add(new OpenHOI3.Sim.Units.COrderOfBattleLeader(99, OpenHOI3.Sim.Units.EUnitKind.Corps));
		state.SummariseOrderOfBattle = file => file == "GER/new.txt" ? summary : new OpenHOI3.Sim.Units.COrderOfBattleSummary();
		bool alt = false;
		var words = new CScriptWords(key => OobWords.GetValueOrDefault(key, key), state, ScriptWorld.Ger) { ShowAll = () => alt };
		string Line(string file) => CLoadOobText.For(words, file, germany);

		// A faithful game's is the path, bare.
		Assert.Equal("GER/new.txt", Line("GER/new.txt"));

		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(System.Array.Empty<OpenHOI3.Sim.Rules.EFix>()));
		Assert.Equal("GER/none.txt\n§RNot in the mod or the game.§W\n", Line("GER/none.txt"));
		string head = "GER/new.txt\n§Y7§W units in §Yp1§W (3), §Yp2§W, §Yp3§W, §Yp4§W";
		string rest = "\n9 brigades, 2 wings\n§Y3§W added to production\n§Y4§W leaders take command:"
			+ "\n  §YGuderian§W to a corps - no command"
			// He commands a division now, and an army wants rank 3: the game has the fix, so the file makes it so.
			+ "\n  §YRommel§W to an army - §R7. Panzer, p1§W\n    rank 1, made 3 for an army"
			+ "\n  §YRaeder§W to a fleet - no command"
			+ "\n  §R99 - not one of this country's leaders§W";
		// Four places and the rest counted, with the hint; Alt names them all.
		Assert.Equal(head + " and 1 more" + rest + "\n§Ghold Alt for the rest§W\n\n", Line("GER/new.txt"));
		alt = true;
		Assert.Equal(head + ", §YSea§W" + rest + "\n", Line("GER/new.txt"));

		// Moved by load_oob_openhoi, they are named where they come to stand.
		summary.Stands.Add(new OpenHOI3.Sim.Units.COrderOfBattleStand(1, OpenHOI3.Sim.Units.EUnitKind.Division, true, 3));
		summary.Stands.Add(new OpenHOI3.Sim.Units.COrderOfBattleStand(1, OpenHOI3.Sim.Units.EUnitKind.Navy, false, 1));
		summary.Stands.Add(new OpenHOI3.Sim.Units.COrderOfBattleStand(2, OpenHOI3.Sim.Units.EUnitKind.Division, true, 3));
		OpenHOI3.Sim.Script.CEffect moving = Assert.Single(ScriptWorld.Effects("load_oob_openhoi = { file = \"GER/new.txt\" relocate = { from = 1 to = 2 } }"));
		Assert.StartsWith("GER/new.txt\n§Y7§W units in §Yp2§W (6), §Yp1§W\n",
			CEffectLines.Line(words, moving, OpenHOI3.Sim.Script.CEventScope.Start(ScriptWorld.Ger), ""));

		// A game without the rank fix says he keeps a rank the unit does not take.
		state.Rules.CopyFrom(new OpenHOI3.Sim.Rules.CRules(new[] { OpenHOI3.Sim.Rules.EFix.OobLeaderRanks }));
		Assert.Contains("\n    §Rrank 1, and an army wants 3§W", Line("GER/new.txt"));
		Assert.DoesNotContain("rank 2", Line("GER/new.txt"));      // Guderian's fits a corps
		// A localisation without the lines leaves the path.
		Assert.Equal("GER/new.txt", CLoadOobText.For(new CScriptWords(key => key, state, ScriptWorld.Ger), "GER/new.txt", germany));
	}

	[Fact]
	public void Effects_that_say_nothing_write_nothing()
	{
		Assert.Equal("", Effects("set_country_flag = done"));
	}

	private static readonly Dictionary<string, string> Original = new()
	{
		["ADD_DISSENT_EFFECT"] = "Gain §R$VALUE$§W in dissent§W.\n",
		["REMOVE_NEUTRALITY_EFFECT"] = "§Y$COUNTRY$§W loses §G$VALUE$§W in neutrality§W.\n",
		["ADD_THREAT_EFFECT"] = "§Y$COUNTRY$§W gains §R$VALUE$§W threat on §Y$TARGET_COUNTRY$§W.\n",
		["REMOVE_UNITY_EFFECT"] = "Lose §R$VALUE$§W unity§W.\n",
		["REMOVE_MONEY_EFFECT"] = "Lose §R$VALUE$§W money§W.\n",
		["ADD_MANPOWER_EFFECT"] = "Gain §G$VALUE$§W manpower§W.\n",
		["NEW_CORE_EFFECT"] = "Gain core on §Y$NEW$§W.\n",
		["sudetenland"] = "Sudetenland",
	};

	/// <summary>Effects as the Wiki tells them: as written, and in its own words where it has them.</summary>
	private static string Told(string text, bool prose, int province = 0)
	{
		CGameState state = ScriptWorld.State();
		var words = new CScriptWords(key => Original.GetValueOrDefault(key, key), state, null)
		{
			AsWritten = true,
			Prose = prose ? (key, english) => english : null,
		};
		return CEffectText.For(words, ScriptWorld.Effects(text), CEventScope.Start(ScriptWorld.Ger, province));
	}

	private const string Munich = "dissent = 5 sudetenland = { add_core = THIS } threat = { who = all value = 8 } neutrality = -10 "
		+ "national_unity = -1 money = -5 manpower = 2 add_core = 4";

	[Fact]
	public void The_game_keeps_the_originals_words_a_loss_with_its_minus_and_the_threat_on_all()
	{
		Assert.Equal("Gain §R5§W in dissent§W.\nSudetenland: add_core = THIS\n§YGER§W gains §R8§W threat on §YALL§W.\n"
			+ "§YGER§W loses §G-10§W in neutrality§W.\nLose §R-1§W unity§W.\nLose §R-5§W money§W.\nGain §G§G2.0§W§W manpower§W.\n"
			+ "Gain core on §Y§YPROV4§W§W.", Told(Munich, prose: false));
	}

	[Fact]
	public void The_wiki_names_the_country_tells_a_loss_by_how_much_and_words_a_regions_cores()
	{
		Assert.Equal("GER gains 5 dissent.\nSudetenland becomes core territory of GER.\n§YGER§W gains §R8§W threat on §Yevery country§W.\n"
			+ "§YGER§W loses §G10§W in neutrality§W.\nGER loses 1 national unity.\nGER loses 5 money.\nGER gains 2.0 manpower.\n"
			+ "GER gains a core on PROV4.", Told(Munich, prose: true));
	}

	[Fact]
	public void The_wiki_folds_cores_onto_one_line_only_while_they_are_one_countrys()
	{
		// In a province's scope - a province event's option - each country its own core: never Italy credited with Germany's.
		Assert.Equal("GER gains a core on PROV4.\nITA gains a core on PROV4.", Told("add_core = GER add_core = ITA", prose: true, province: 4));
		Assert.Equal("GER loses its core on PROV4.\nITA loses its core on PROV4.", Told("remove_core = GER remove_core = ITA", prose: true, province: 4));
		Assert.Equal("GER gains cores on PROV4§W,§Y PROV4.\nITA gains a core on PROV4.",
			Told("add_core = GER add_core = GER add_core = ITA", prose: true, province: 4));
		// A run of one country's folds as before.
		Assert.Equal("GER gains cores on PROV4§W,§Y PROV5.", Told("add_core = 4 add_core = 5", prose: true));
		// The original's words name no country, and fold the run as it does.
		Assert.Equal("Gain core on §Y§YPROV4§W,§Y PROV4§W§W.", Told("add_core = GER add_core = ITA", prose: false, province: 4));
	}

	[Fact]
	public void The_wiki_words_a_regions_provinces_ceded_and_made_cores_naming_the_country_once()
	{
		Assert.Equal("Sudetenland passes to POL and becomes its core territory.",
			Told("sudetenland = { secede_province = POL add_core = POL }", prose: true));
		Assert.Equal("Sudetenland passes to POL and comes under the control of ITA.",
			Told("sudetenland = { secede_province = POL change_controller = ITA }", prose: true));
	}

	[Fact]
	public void The_wiki_leaves_a_regions_effects_as_written_where_it_has_no_words_for_one()
	{
		Assert.Equal("Sudetenland: add_core = FROM", Told("sudetenland = { add_core = FROM }", prose: true));
		Assert.Equal("Sudetenland: secede_province = POL, money = 5", Told("sudetenland = { secede_province = POL money = 5 }", prose: true));
	}

	// ---- an enhanced game's own effects (section 4)

	private static string Own(string text, int province = 0, bool asWritten = false)
	{
		CGameState state = ScriptWorld.State();
		var words = new CScriptWords(key => Table.GetValueOrDefault(key, key), state, ScriptWorld.Ger) { AsWritten = asWritten };
		return CEffectText.For(words, ScriptWorld.Effects(text, enhanced: true), CEventScope.Start(ScriptWorld.Ger, province));
	}

	[Fact]
	public void An_if_says_what_it_will_do_as_the_game_stands()
	{
		const string both = "if = { limit = { tag = $ } money = 5 else = { manpower = 3 } }";
		Assert.Equal(Own("money = 5"), Own(both.Replace("$", "GER")));
		Assert.Equal(Own("manpower = 3"), Own(both.Replace("$", "POL")));
		Assert.DoesNotContain("money", Own("if = { limit = { tag = POL } money = 5 }"));
		// As deep as the block stands: a scope's effects read the same through it.
		Assert.Equal(Own("POL = { money = 5 manpower = 3 }"), Own("POL = { if = { limit = { tag = POL } money = 5 manpower = 3 } }"));
		Assert.Equal("if = { … }", Own(both.Replace("$", "GER"), asWritten: true));
	}

	[Fact]
	public void Its_own_effects_say_what_a_mod_words_and_nothing_where_it_does_not()
	{
		Assert.Contains("§YIndustry§W in §Yp2§W loses §Y2§W levels.", Own("damage_building = { building = industry damage = 2 }", province: 2));
		Assert.Contains("§YEvery building§W in §Yp2§W loses §Y50%§W.", Own("damage_building = { building = all share = 0.5 }", province: 2));
		Assert.Contains("Units in §Yp2§W lose §Y20%§W and §Y50%§W.", Own("damage_units = { strength = 0.2 organisation = 0.5 }", province: 2));
		Assert.Contains("Nukes: §G+2§W", Own("add_nukes = 2"));
		// The escorts have no words of the mod's.
		Assert.Equal(Own("add_convoys = { transports = -3 }"), Own("add_convoys = { transports = -3 escorts = 4 }"));
		Assert.Contains("Transports: §R-3§W", Own("add_convoys = { transports = -3 escorts = 4 }"));
		Assert.DoesNotContain("change_law", Own("change_law = free_press"));
	}

	[Fact]
	public void All_leaders_have_one_line_and_none_where_nobody_would_change()
	{
		CGameState state = ScriptWorld.State();
		OpenHOI3.Sim.Countries.CCountry germany = state.Country(ScriptWorld.Ger)!;
		var words = new CScriptWords(key => Table.GetValueOrDefault(key, key), state, ScriptWorld.Ger);
		string Line(string who) => CEffectText.For(words, ScriptWorld.Effects($"change_leader_skill = {{ leader = {who} value = 1 }}", enhanced: true),
			CEventScope.Start(ScriptWorld.Ger));
		Assert.DoesNotContain("Skill", Line("all"));

		germany.ActiveLeaders.Add(new OpenHOI3.Sim.Leaders.CLeader(5) { Name = "Rommel", Skill = 3 });
		germany.ActiveLeaders.Add(new OpenHOI3.Sim.Leaders.CLeader(6) { Name = "Guderian", Skill = OpenHOI3.Sim.Leaders.CLeaders.MostSkill });
		Assert.Contains("Skill of every leader: §G+1§W", Line("all"));
		Assert.Contains("Skill of §YRommel§W: §G+1§W", Line("5"));
		// He has the most there is.
		Assert.DoesNotContain("Skill", Line("6"));
	}

	[Fact]
	public void A_unit_nobody_has_is_not_spoken_of_but_as_the_file_is_written()
	{
		Assert.DoesNotContain("goes.", Own("remove_unit = \"I. Korps\""));
		const string convert = "convert_brigade = { name = \"1st\" type = infantry_brigade";
		Assert.EndsWith("infantry_brigade§W", Own(convert + " }", asWritten: true));
		Assert.EndsWith("infantry_brigade§W at §Y50%§W strength", Own(convert + " strength = 0.5 }", asWritten: true));
		Assert.EndsWith("at §Y50%§W strength with §Y100%§W organisation", Own(convert + " organisation = 2 strength = 0.5 }", asWritten: true));
		Assert.Contains("§YI. Korps§W goes.", Own("remove_unit = \"I. Korps\"", asWritten: true));
	}
}
