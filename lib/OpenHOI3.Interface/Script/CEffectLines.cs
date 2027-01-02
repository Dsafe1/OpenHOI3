using System;
using System.Globalization;
using OpenHOI3.Interface.Events;
using OpenHOI3.Interface.Modifiers;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agreements;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Modifiers;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// The one line each effect writes of itself, word for word as the original writes it, and the
/// short name of what it acts on that folds a run of one keyword onto one line. Many lines are
/// nothing where the effect would change nothing; what the simulation does not hold is asked as
/// the conditions ask it. See <c>docs/mechanics/scripttext.md</c>, section 4, and
/// <c>reversing/findings/FINDINGS-scripttext.md</c>, sections 1 and 2, which have every line.
/// </summary>
public static class CEffectLines
{
	private const string Y = CScriptWords.Yellow;
	private const string W = CScriptWords.White;
	private const string R = CScriptWords.Red;
	private const string G = CScriptWords.Green;

	private static readonly string[] Months =
	{
		"January", "February", "March", "April", "May", "June",
		"July", "August", "September", "October", "November", "December",
	};

	/// <summary>
	/// What a run of one keyword is folded by: the province <c>add_core</c>, <c>remove_core</c> and a
	/// unit type act on, or nothing. <c>add_core</c>'s is nothing where the core is had, and
	/// <c>remove_core</c>'s - the same code - nothing where it is <i>not</i> had.
	/// </summary>
	public static string Label(CScriptWords words, CEffect effect, CEventScope scope)
	{
		if (effect.Kind == EEffectKind.UnitType)
		{
			return words.Province(effect.Argument.Province != 0 ? effect.Argument.Province : scope.Province);
		}
		if (effect.Keyword is not ("add_core" or "remove_core"))
		{
			return "";
		}
		(int province, CCountryTag? country) = Core(words, effect, scope);
		if (country is not { } core || (!words.AsWritten && words.State.Province(province).Cores.Contains(core)))
		{
			return "";
		}
		return words.Province(province);
	}

	public static string Line(CScriptWords words, CEffect effect, CEventScope scope, string group)
	{
		CScriptArgument value = effect.Argument;
		// The Wiki's words, where they are asked for and it has its own for the line.
		if (effect.Kind != EEffectKind.Keyword && words.Prose is not null && CEffectProse.Line(words, effect, scope, group) is { } prose)
		{
			return prose;
		}
		switch (effect.Kind)
		{
			case EEffectKind.Keyword:
				return Keyword(words, effect, scope, group);
			case EEffectKind.UnitType:
				return words.T("ADD_SUB_UNIT_EFFECT",
					("WHERE", words.Nested(Y + group + Label(words, effect, scope) + W)),
					("UNIT", Y + words.Localise(effect.Key) + W)) + "\n";
			case EEffectKind.Building:
			{
				CBuilding? building = null;
				foreach (CBuilding each in words.State.Buildings)
				{
					if (each.Key.Equals(effect.Key, StringComparison.OrdinalIgnoreCase))
					{
						building = each;
					}
				}
				// Told as written, set against nought: the level working then is not known.
				CFixedPoint working = building is null || words.AsWritten ? CFixedPoint.Zero : words.State.Province(scope.Province).BuildingLevel(building);
				// The value is set against the level working, though the effect adds it.
				return words.T(value.Amount < working ? "REMOVE_BUILDING_EFFECT" : "ADD_BUILDING_EFFECT",
					("BUILDING", words.Localise(effect.Key)), ("PROVINCE", words.Province(scope.Province)),
					("VALUE", CScriptWords.Trimmed(value.Amount)));
			}
			case EEffectKind.Ideology:
				return OrganisationPopularity(words, effect, scope);
			case EEffectKind.Technology:
			{
				CFixedPoint amount = value.Amount;
				return words.T("TECH_INVEST", ("TECH", words.Nested(words.Localise(effect.Key))),
					("DIRECTION", words.Nested(words.Localise(amount.Raw < 0 ? "LOSE" : "GAIN"))),
					("VALUE", Colour(amount) + CScriptWords.Trimmed(amount) + W + "\n"));
			}
			case EEffectKind.RebelType when words.AsWritten:
				return CEffectScript.Written(effect) + "\n";
			case EEffectKind.RebelType:
				return words.T("CREATE_REBELS", ("WHERE", words.Nested(Y + words.Province(scope.Province) + W)),
					("SIZE", words.Nested(R + RevoltSize(words, value, scope) + W)),
					("TYPE", words.Nested(R + words.Localise(effect.Key + "_title") + W)));
			case EEffectKind.GovernmentPosition:
				return ReplaceMinister(words, effect, scope);
			default:
				return "";
		}
	}

	/// <summary>
	/// A government position given a minister: "Name will become Position." - nothing where he is not
	/// found, the post is not one of his, or he holds it already.
	/// </summary>
	private static string ReplaceMinister(CScriptWords words, CEffect effect, CEventScope scope)
	{
		int id = (int)CConditions.WholeOf(effect.Argument.Amount);
		foreach (CCountry country in words.State.Countries)
		{
			if (!country.Ministers.TryGetValue(id, out CMinister? minister))
			{
				continue;
			}
			if (minister.TypeIn(effect.Key) is null
				|| (!words.AsWritten && words.State.Country(scope.Country) is { } holder
					&& holder.Government.TryGetValue(effect.Key, out CMinister? holding) && holding == minister))
			{
				return "";
			}
			return words.T("REPLACE_MINISTER_EFFECT", ("NAME", minister.Name), ("POSITION", words.Localise(effect.Key)));
		}
		return "";
	}

	private static string Keyword(CScriptWords words, CEffect effect, CEventScope scope, string group)
	{
		CGameState state = words.State;
		CScriptArgument value = effect.Argument;
		CFixedPoint amount = value.Amount;
		CCountry? country = state.Country(scope.Country);
		CCountryTag? target = CEffects.Target(state, effect, scope);
		// Told as written, an effect that names a country by FROM, which nothing told, or by THIS where it is no country, is
		// written as the script writes it.
		if (words.AsWritten && Unnamed(effect, scope))
		{
			return CEffectScript.Written(effect) + "\n";
		}
		if (words.Prose is not null && CEffectProse.Line(words, effect, scope, group) is { } prose)
		{
			return prose;
		}
		bool told = words.AsWritten;
		// Told as written, a war's target is the one its block names, where its value names none.
		if (told && target is null && CEffects.Field(effect, "target") is { } targeted)
		{
			target = AsItStands(state, targeted, scope);
		}
		// In the game it is the country the effect would act on, found as the effect itself finds it.
		if (!told && effect.Keyword is ("war" or "add_wargoal" or "undeclared_war"))
		{
			target = CWarEffects.WarTarget(state, effect, scope);
		}
		string Us() => words.Country(scope.Country);
		string Them() => words.Country(target);
		string Where() => words.Nested(Y + words.Province(scope.Province) + W);
		switch (effect.Keyword)
		{
			// Diplomacy.
			case "create_alliance":
				return !told && scope.Country is { } us && target is { } them && CCountryLists.HasAlliance(state, us, them)
					? ""
					: words.T("ALLIANCE_EFFECT", ("WHO", Y + Them() + W));
			case "leave_alliance":
				return told || scope.Country is { } leaver && target is { } left && CCountryLists.HasAlliance(state, leaver, left)
					? words.T("LEAVE_ALLIANCE_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()))
					: "";
			// Each says nothing where it would change nothing; a guarantee given the other way does not stop one.
			case "guarantee":
				return !told && Guaranteeing(state, scope.Country, target)
					? ""
					: words.T("START_GUARANTEE_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()));
			case "end_guarantee":
				return told || Guaranteeing(state, scope.Country, target)
					? words.T("END_GUARANTEE_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()))
					: "";
			case "non_aggression_pact":
				return !told && HasNap(state, scope.Country, target)
					? ""
					: words.T("START_NON_AGGRESSION_PACT_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()));
			case "end_non_aggression_pact":
				return told || HasNap(state, scope.Country, target)
					? words.T("END_NON_AGGRESSION_PACT_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()))
					: "";
			case "military_access":
				return !told && HasAccess(state, scope.Country, target)
					? ""
					: words.T("GRANT_MILITARY_ACCESS_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()));
			case "end_military_access":
				return told || HasAccess(state, scope.Country, target)
					? words.T("REVOKE_MILITARY_ACCESS_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()))
					: "";
			case "end_war":
				return told || scope.Country is { } side && target is { } enemy && CCountryLists.AtWar(state, side, enemy)
					? words.T("END_WAR_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()))
					: "";
			case "war":
				return !told && scope.Country is { } attacker && target is { } defender && CCountryLists.AtWar(state, attacker, defender)
					? ""
					: words.T("WAR_EFFECT", ("WHO", Y + Them() + W));
			case "undeclared_war":
				return !told && scope.Country is { } raider && target is { } raided && CCountryLists.AtWar(state, raider, raided)
					? ""
					: words.Localise("ADD_UNDECLARED_REGION_EFFECT")
						+ CConditionText.RegionName(words, new CTrigger(ETriggerKind.Region, CEffects.Field(effect, "region")?.Text ?? "", CScriptArgument.None));
			case "create_vassal":
				return target is null || (!told && (state.Country(target)?.Overlord == scope.Country || CCountryLists.OwnedCount(state, target) < 1))
					? ""
					: words.T("CREATE_VASSAL_EFFECT", ("COUNTRY", Us()), ("TARGET_COUNTRY", Them()));
			case "release_vassal":
				return target is null ? "" : words.T("RELEASE_VASSAL_EFFECT", ("TARGET", Y + Them() + W));
			case "casus_belli": return words.T("GAIN_CB", ("WHO", words.Nested(Y + words.Country(AsItStands(state, value, scope)) + W)));
			case "add_casus_belli":
				return words.T("REV_GAIN_CB", ("ACTIVE", words.Nested(Y + words.Country(AsItStands(state, value, scope)) + W)),
					("PASSIVE", words.Nested(Y + Us() + W)));
			case "inherit": return words.T("INHERIT", ("WHO", words.Nested(Y + words.Country(AsItStands(state, value, scope)) + W)));
			case "surrender_inherit":
				return words.T("SURRENDER_INHERIT", ("WHO", words.Nested(Y + words.Country(AsItStands(state, value, scope)) + W)));
			case "release":
			{
				CCountryTag? released = value.IsThis ? scope.Root.Country : value.IsFrom ? scope.FromCountry : CEventScope.Known(value.Tag);
				// Said only of a country that owns no province.
				return released is null || (!told && CCountryLists.OwnedCount(state, released) > 0)
					? ""
					: words.T("RELEASE", ("WHO", words.Nested(Y + words.Country(released) + W)));
			}
			case "relation":
			{
				CCountryTag? who = FieldCountry(state, effect, "who", scope);
				CFixedPoint much = CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero;
				string figure = Colour(much) + CScriptWords.Cut(much, 0) + W;
				return scope.Country == words.Player
					? words.T("RELATION_CHANGE_SHORT", ("PASSIVE", words.Nested(words.Country(who))), ("MUCH", figure))
					: words.T("RELATION_CHANGE", ("ACTIVE", words.Nested(Us())), ("PASSIVE", words.Nested(words.Country(who))), ("MUCH", figure));
			}
			case "threat":
			{
				CScriptArgument? who = CEffects.Field(effect, "who");
				CFixedPoint much = CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero;
				string named = who is null || who.IsWord("all") ? "ALL" : words.Country(FieldCountry(state, effect, "who", scope));
				return words.T(much.Raw <= 0 ? "REMOVE_THREAT_EFFECT" : "ADD_THREAT_EFFECT",
					("COUNTRY", Us()), ("TARGET_COUNTRY", named), ("VALUE", CScriptWords.Trimmed(much)));
			}
			case "split_troops":
				return words.T("SPLIT_TROOPS_EFF", ("NAME", words.Country(scope.Root.Country)),
					("VALUE", CScriptWords.Trimmed(CScriptWords.Percent(amount))));
			case "add_wargoal":
				return words.T("WARGOAL_EFFECT", ("GOAL", CWarText.Setup(words.Localise, state,
					target is { } against ? CWarEffects.WrittenGoal(state, effect, scope, against) : null)));

			// Politics.
			case "government":
				return words.T("GOV_CHANGE", ("GOV", words.Nested(Y + words.Localise(value.Text) + W)));
			case "coup_by":
				// THIS and FROM name a ruling party, and none is held here: the original's nothing where there is none.
				return value.IsThis || value.IsFrom
					? ""
					: words.T("PERFORM_COUP", ("PARTY", words.Nested(Y + CConditionLines.NameFor(words, value.Text, scope.Country) + W)));
			case "do_election":
			{
				CCountryTag? voting = AsItStands(state, value, scope);
				return voting is null || (!told && CCountryLists.OwnedCount(state, voting) > 0)
					? ""
					: words.T("ELECTION_EFFECT", ("WHO", words.Nested(Y + words.Country(voting) + W)));
			}
			case "join_faction":
				return !told && country is not null && country.Faction.Equals(value.Text, StringComparison.OrdinalIgnoreCase)
					? ""
					: words.T("JOIN_FACTION_EFFECT", ("FACTION", words.Nested(Y + words.Localise(value.Text) + W)));
			case "leave_faction":
			{
				if (!told && (country is null || !country.Faction.Equals(value.Text, StringComparison.OrdinalIgnoreCase)
					|| CCountryLists.FactionMembers(state, value.Text) is not { Count: > 0 } members || members[0] == country))
				{
					return "";
				}
				return words.T("LEAVE_FACTION_EFFECT", ("FACTION", words.Nested(Y + words.Localise(value.Text) + W)));
			}
			case "form_government_in_exile":
				return words.Localise(value.IsYes ? "FORM_GOVERMENT_IN_EXILE" : "REVOKE_GOVERMENT_IN_EXILE");
			case "country_event":
			case "province_event":
				return COwnEffectLines.Delayed(words, effect, SpawnEvent(words, effect, scope));
			case "remove_minister":
				return CConditionLines.MinisterName(words, (int)CConditions.WholeOf(amount)) is { } removed
					? words.T("REMOVE_MINISTER_EFFECT", ("NAME", removed))
					: "";
			case "kill_leader":
			{
				int id = (int)CConditions.WholeOf(amount);
				if (told)
				{
					// Any leader of the game by his number, in service now or not, named as the original's line names him.
					return state.Leaders.TryGetValue(id, out CLeader? anyone)
						? words.T("KILL_LEADER_EFFECT", ("NAME", Y + anyone.Name + W))
						: CEffectScript.Written(effect) + "\n";
				}
				CLeader? leader = country?.ActiveLeaders.Find(each => each.Id == id);
				return leader is null ? "" : KillLeader(words, leader);
			}
			case "load_oob":
				// The path asked for as a key, which shows it bare; an enhanced game's says what the file would do.
				return told ? words.Localise(value.Text) + "\n" : CLoadOobText.For(words, value.Text, country);
			case COobPlaces.Keyword:
			{
				string file = CEffects.Field(effect, COobPlaces.File)?.Text ?? "";
				return told || country is null || !state.Rules.Enhanced ? words.Localise(file) + "\n"
					: CLoadOobText.For(words, file, country, new COobPlaces(state, country, effect, scope));
			}
			case "organisation":
			case "popularity":
			{
				if (told)
				{
					// Which party ruled then is not known.
					return CEffectScript.Written(effect) + "\n";
				}
				string stem = effect.Keyword == "organisation" ? "ORG" : "POP";
				bool gains = amount.Raw > 0;
				return words.T(gains ? "ADD_RULING_PARTY_" + stem + "_EFFECT" : "REMOVE_RULING_PARTY_" + stem + "_EFFECT",
					("NAME", CConditionLines.RulingIdeology(words, country)),
					("VALUE", CScriptWords.Trimmed(gains ? amount : new CFixedPoint(-amount.Raw))));
			}

			// A country's figures and goods.
			case "money":
			case "crude_oil":
			case "rare_materials":
			case "supplies":
			case "energy":
			case "metal":
			case "fuel":
			{
				string stem = effect.Keyword.ToUpperInvariant();
				string whole = CScriptWords.Whole(amount);
				if (scope.Province != 0)
				{
					return words.T(amount.Raw <= 0 ? "REMOVE_PROVINCE_" + stem + "_EFFECT" : "ADD_PROVINCE_" + stem + "_EFFECT",
						("VALUE", whole), ("PROVINCE", words.Province(scope.Province)));
				}
				return words.T(amount.Raw > 0 ? "ADD_" + stem + "_EFFECT" : "REMOVE_" + stem + "_EFFECT", ("VALUE", whole));
			}
			case "national_unity":
			{
				// Told as written, the script's own figure: the modifier that scales it then is not known.
				long scaled = told ? amount.Raw : amount.Raw * (1000 + (country?.Modifier["national_unity_effect"].Raw ?? 0)) / 1000;
				return words.T(scaled > 0 ? "ADD_UNITY_EFFECT" : "REMOVE_UNITY_EFFECT", ("VALUE", CScriptWords.Whole(scaled / CFixedPoint.Scale)));
			}
			case "neutrality":
				return words.T(amount.Raw >= 0 ? "ADD_NEUTRALITY_EFFECT" : "REMOVE_NEUTRALITY_EFFECT",
					("COUNTRY", Us()), ("VALUE", CScriptWords.Trimmed(amount)));
			case "officer_pool":
				return words.T(amount.Raw >= 0 ? "ADD_OFFICERS_EFFECT" : "REMOVE_OFFICERS_EFFECT",
					("COUNTRY", Us()), ("VALUE", CScriptWords.Trimmed(amount)));
			case "manpower":
				return amount.Raw < 0
					? words.T("REMOVE_MANPOWER_EFFECT", ("VALUE", R + CManpowerText.Format(new CFixedPoint(-amount.Raw), 1) + W))
					: words.T("ADD_MANPOWER_EFFECT", ("VALUE", G + CManpowerText.Format(amount, 1) + W));
			case "dissent":
				return amount.Raw < 0
					? words.T("REMOVE_DISSENT_EFFECT", ("VALUE", CScriptWords.Trimmed(new CFixedPoint(-amount.Raw))))
					: words.T("ADD_DISSENT_EFFECT", ("VALUE", CScriptWords.Trimmed(amount)));
			case "practical":
			{
				CFixedPoint gain = CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero;
				if (gain.Raw == 0)
				{
					return "";
				}
				// The category's short name's key, never looked up.
				string category = (CEffects.Field(effect, "technology_group")?.Text ?? "") + "_short";
				return gain.Raw > 0
					? words.T("ADD_PRACTICAL_EFFECT", ("VAL", CScriptWords.Trimmed(gain)), ("TARGET", category))
					: words.T("REDUCE_PRACTICAL_EFFECT", ("VAL", CScriptWords.Trimmed(new CFixedPoint(-gain.Raw))), ("TARGET", category));
			}
			case "modify_spies":
			{
				long count = CConditions.WholeOf(CEffects.Field(effect, "value")?.Amount ?? CFixedPoint.Zero);
				string spied = words.Country(FieldCountry(state, effect, "target", scope));
				return count > 0 ? words.T("ADD_SPIES_EFFECT", ("VAL", CScriptWords.Whole(count)), ("TARGET", spied))
					: count < 0 ? words.T("REMOVE_SPIES_EFFECT", ("VAL", CScriptWords.Whole(-count)), ("TARGET", spied))
					: "";
			}
			case "war_exhaustion":
				return words.T("WAREXHAUSTION_EFFECT", ("DIRECTION", words.Localise(amount.Raw < 0 ? "LOSE" : "GAIN")),
					("VALUE", Colour(amount) + CScriptWords.Trimmed(amount) + W));

			// A province's things.
			case "add_core":
			{
				string label = Label(words, effect, scope);
				return label.Length == 0 ? "" : words.T("NEW_CORE_EFFECT", ("NEW", words.Nested(Y + group + label + W)));
			}
			case "remove_core":
			{
				string label = Label(words, effect, scope);
				return label.Length == 0 ? "" : words.T("LOSE_CORE_EFFECT", ("LOSE", words.Nested(Y + group + label + W)));
			}
			case "capital":
			{
				int id = value.IsThis || value.IsFrom ? 0 : (int)CConditions.WholeOf(amount);
				return !told && country?.Capital == id ? "" : words.T("CAPITAL_CHANGE", ("NEW", words.Nested(Y + words.Province(id) + W)));
			}
			case "change_controller":
				return !told && state.Province(scope.Province).Controller == target
					? ""
					: words.T("CHANGE_CONTROLLER_EFFECT", ("WHERE", Where()), ("WHO", Y + Them() + W));
			case "secede_province":
				return target is null || (!told && state.Province(scope.Province).Owner == target)
					? ""
					: words.T("SECEDE_PROVINCE", ("WHERE", Where()), ("WHO", words.Nested(Y + Them() + W)));
			case "change_manpower":
				return words.T("PROV_MANPOWER", ("DIRECTION", words.Nested(words.Localise(amount.Raw >= 0 ? "GAIN" : "LOSE"))),
					("VALUE", Colour(amount) + (CManpowerText.Short ? CManpowerText.Format(amount, 1) : CScriptWords.Whole(amount.Raw / CFixedPoint.Scale * 100)) + W), ("WHERE", Where()));
			case "leadership":
				return words.T("PROV_LEADERSHIP", ("DIRECTION", words.Nested(words.Localise(amount.Raw >= 0 ? "GAIN" : "LOSE"))),
					("VALUE", Colour(amount) + CScriptWords.Cut(amount, 2) + W), ("WHERE", Where()));
			case "revolt_risk":
				return words.T("REVOLTRISK_EFFECT", ("DIRECTION", words.Localise(amount.Raw < 0 ? "LOSE" : "GAIN")),
					("VALUE", Colour(amount) + CScriptWords.Trimmed(amount) + W), ("WHERE", words.Province(scope.Province)));
			case "create_revolt" when told:
				return CEffectScript.Written(effect) + "\n";
			case "create_revolt":
				return words.T("CREATE_REVOLT", ("WHERE", Where()), ("SIZE", words.Nested(R + RevoltSize(words, value, scope) + W)));
			case "local_intel_boost" when told:
				return CEffectScript.Written(effect) + "\n";
			case "local_intel_boost":
				return scope.Province == 0 || scope.FromCountry is null
					? ""
					: words.T("LOCAL_INTEL_BOOST", ("PROVINCE", words.Province(scope.Province)));
			case "strategic_resource":
				return value.IsWord("none")
					? words.Localise("EFF_NO_MORE_RES")
					: words.T("EFF_STRAT_RES", ("WHICH", words.Localise(value.Text)));
			case "change_province_name":
				return words.T("RENAME_PROV_EFF", ("OLD", words.Province(scope.Province)), ("NEW", value.Text));
			case "remove_brigade":
				return words.T("REMOVE_BRIGADE", ("NAME", value.Text));
			case "remove_fow" when told && scope.Province != 0:
				return CEffectScript.Written(effect) + "\n";
			case "remove_fow":
			{
				CCountryTag? whose = scope.Province != 0 ? state.Province(scope.Province).Owner : scope.Country;
				return words.T("REMOVE_FOW", ("COUNTRY", Y + words.Country(whose) + W), ("MONTHS", Y + CScriptWords.Trimmed(amount) + W));
			}
			case "add_country_modifier":
				return country is not null ? ModifierAdded(words, effect, country.EventModifiers, Us()) : "";
			case "add_province_modifier":
				return ModifierAdded(words, effect, state.Province(scope.Province).EventModifiers, words.Nested(words.Province(scope.Province)));
			case "remove_country_modifier":
				return country is not null && (told || country.EventModifiers.Exists(given => given.Modifier.Name == value.Text))
					? words.T("MODIFIER_REMOVED", ("WHERE", Us()), ("WHAT", words.Nested(words.Localise(value.Text))))
					: "";
			case "remove_province_modifier":
				return told || state.Province(scope.Province).EventModifiers.Exists(given => given.Modifier.Name == value.Text)
					? words.T("MODIFIER_REMOVED", ("WHERE", words.Nested(words.Province(scope.Province))), ("WHAT", words.Nested(words.Localise(value.Text))))
					: "";
			default:
				// Flags, variables, the AI's strategies and add_division say nothing; an enhanced game's own effects say what a
				// mod words.
				return COwnEffectLines.For(words, effect, scope);
		}
	}

	/// <summary>
	/// "Germany gets 'name' until date, giving the following effects:" and each of its values, where
	/// the modifier is not given already.
	/// </summary>
	/// <summary>The most characters of a <c>kill_leader</c>'s <c>$WHERE$</c>.</summary>
	private const int WhereLimit = 255;

	/// <summary>
	/// <c>KILL_LEADER_EFFECT</c> with the leader's name, as the original's. An enhanced game fills three places more
	/// for a text that asks for them (after BiceLib's <c>activateKillLeaderVariables</c>): <c>$UNIT$</c>, the unit he
	/// commands now; <c>$LOCATION$</c>, the province it stands in; and <c>$WHERE$</c>, the two ready in a bracket of
	/// punctuation and colour alone - a space, then <c>(unit, province)</c> in red - so every word of the sentence
	/// stays the localisation's. All three are empty for a leader who commands nothing, never left as written.
	/// </summary>
	private static string KillLeader(CScriptWords words, CLeader leader)
	{
		(string, string) name = ("NAME", Y + leader.Name + W);
		if (!words.State.Rules.Enhanced)
		{
			return words.T("KILL_LEADER_EFFECT", name);
		}
		string unit = "", location = "", where = "";
		if (leader.Unit is { } commanded)
		{
			unit = Text.CColouredText.Strip(commanded.Name);
			if (commanded.Location > 0 && commanded.Location < words.State.Provinces.Count)
			{
				location = Text.CColouredText.Strip(words.Province(commanded.Location));
			}
			where = location.Length != 0 ? $" ({R}{unit}{W}, {R}{location}{W})" : $" ({R}{unit}{W})";
			if (where.Length > WhereLimit)
			{
				where = where[..WhereLimit];
			}
		}
		return words.T("KILL_LEADER_EFFECT", name, ("UNIT", unit), ("LOCATION", location), ("WHERE", where));
	}

	private static string ModifierAdded(CScriptWords words, CEffect effect, System.Collections.Generic.List<CTimedModifier> given, string where)
	{
		CModifier? modifier = CEffects.Field(effect, "name") is { } name ? words.State.FindStaticModifier(name.Text) : null;
		if (modifier is null || (!words.AsWritten && CMarkEffects.Holds(given, modifier)))
		{
			return "";
		}
		long days = CConditions.WholeOf(CEffects.Field(effect, "duration")?.Amount ?? CFixedPoint.Zero);
		CDate until = (words.Today ?? words.State.Date).AddDays((int)Math.Max(days, 0));
		return words.T("MODIFIER_ADDED", ("WHERE", where), ("WHAT", words.Nested(words.Localise(modifier.Name))),
			("DATE", HourDate(words, until, words.TodayHour ?? words.State.Hour)),
			("EFFECT", words.Nested(CModifierText.AllValues(words.Localise, modifier))));
	}

	/// <summary>" 13:00, 1 January, 1936", the original's way of writing an hour's date, a space first.</summary>
	private static string HourDate(CScriptWords words, CDate date, int hour)
	{
		return string.Format(CultureInfo.InvariantCulture, " {0}:00, {1} {2}, {3}", hour, date.Day,
			words.Localise(Months[Math.Clamp(date.Month, 1, 12) - 1]), date.Year);
	}

	/// <summary>"will get the 'title' event." - the title in a scope whose FROM is the scope's own country.</summary>
	private static string SpawnEvent(CScriptWords words, CEffect effect, CEventScope scope)
	{
		int id = (int)CConditions.WholeOf(effect.Argument.Amount);
		foreach (CEvent each in words.State.Events)
		{
			if (each.Id != id)
			{
				continue;
			}
			CEventScope titled = effect.Keyword == "country_event"
				? CEventScope.Start(scope.Country, scope.Province, fromCountry: scope.Country)
				: scope;
			// Told as written, its title as the localisation gives it, its variables as written: what they would have said
			// then is not known.
			return words.T("SPAWN_EVENT", ("WHICH", words.AsWritten ? words.Localise(each.Title) : CEventText.Localise(words.Localise, words.State, each.Title, titled)));
		}
		return words.Localise("SPAWN_EVENT");
	}

	/// <summary>
	/// An ideology's organisation and popularity: gained where either figure is at least nought, a
	/// negative one shown in red with its minus; lost where both are below.
	/// </summary>
	private static string OrganisationPopularity(CScriptWords words, CEffect effect, CEventScope scope)
	{
		CFixedPoint organisation = CEffects.Field(effect, "organisation")?.Amount ?? CFixedPoint.Zero;
		CFixedPoint popularity = CEffects.Field(effect, "popularity")?.Amount ?? CFixedPoint.Zero;
		string ideology = CConditionLines.NameFor(words, effect.Key, scope.Country);
		if (organisation.Raw >= 0 || popularity.Raw >= 0)
		{
			string Shown(CFixedPoint figure) => figure.Raw < 0 ? R + CScriptWords.Trimmed(figure) + W : CScriptWords.Trimmed(figure);
			return words.T("ADD_ORGANISATION_POPULARITY_EFFECT", ("IDEOLOGY", ideology),
				("ORGANISATION", Shown(organisation)), ("POPULARITY", Shown(popularity)));
		}
		return words.T("REMOVE_ORGANISATION_POPULARITY_EFFECT", ("IDEOLOGY", ideology),
			("ORGANISATION", CScriptWords.Trimmed(organisation)), ("POPULARITY", CScriptWords.Trimmed(popularity)));
	}

	/// <summary>How many regiments rise: the value times the province's manpower, whole.</summary>
	private static string RevoltSize(CScriptWords words, CScriptArgument value, CEventScope scope)
	{
		long size = value.Amount.Raw * words.State.Province(scope.Province).Manpower.Raw / CFixedPoint.Scale / CFixedPoint.Scale;
		return CScriptWords.Whole(size);
	}

	/// <summary>Green above nought, red below, yellow at it.</summary>
	private static string Colour(CFixedPoint value)
	{
		return value.Raw > 0 ? G : value.Raw < 0 ? R : Y;
	}

	/// <summary>A country as the effects that take FROM's tag as it stands name it: THIS by owner, FROM, or the tag.</summary>
	private static CCountryTag? AsItStands(CGameState state, CScriptArgument value, CEventScope scope)
	{
		return value.IsThis ? CConditions.ThisByOwner(state, scope) : value.IsFrom ? scope.FromCountry : CEventScope.Known(value.Tag);
	}

	internal static CCountryTag? FieldCountry(CGameState state, CEffect effect, string key, CEventScope scope)
	{
		return CEffects.Field(effect, key) is { } named ? AsItStands(state, named, scope) : null;
	}

	/// <summary>
	/// Whether an effect names a country no words of its own name: by FROM, its value or a key of its block, or by THIS where
	/// the scope's root is no country.
	/// </summary>
	private static bool Unnamed(CEffect effect, CEventScope scope)
	{
		bool Unknown(CScriptArgument value) => value.IsFrom || (value.IsThis && scope.Root.Country is null);
		return Unknown(effect.Argument) || effect.Fields.Exists(field => Unknown(field.Argument));
	}

	/// <summary>Whether the one country guarantees the other.</summary>
	private static bool Guaranteeing(CGameState state, CCountryTag? guarantor, CCountryTag? guaranteed) =>
		guarantor is { } a && guaranteed is { } b && state.Guarantees.Exists(g => g.Guarantor == a && g.Guaranteed == b);

	private static bool HasNap(CGameState state, CCountryTag? one, CCountryTag? other) =>
		one is { } a && other is { } b && COfferRules.Nap(state, a, b) is not null;

	/// <summary>Whether the one country may pass through the other's land.</summary>
	private static bool HasAccess(CGameState state, CCountryTag? holder, CCountryTag? other) =>
		state.Country(holder) is { } a && state.Country(other) is { } b && COfferRules.HasAccess(a, b);

	/// <summary>The province and the country of a core, as the effect takes them.</summary>
	internal static (int Province, CCountryTag? Country) Core(CScriptWords words, CEffect effect, CEventScope scope)
	{
		CScriptArgument argument = effect.Argument;
		int province = argument.Province != 0 ? argument.Province : argument.IsFrom ? scope.FromProvince : scope.Province;
		CCountryTag? country = argument.IsThis ? CConditions.ThisByOwner(words.State, scope)
			: argument.Province == 0 && !argument.IsFrom ? CEventScope.Known(argument.Tag)
			: scope.Country;
		return (province, country);
	}
}
