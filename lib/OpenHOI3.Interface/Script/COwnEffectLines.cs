using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Politics;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Script;

/// <summary>
/// What each of an enhanced game's own effects writes of itself (<c>docs/mechanics/scripttext.md</c>, section 4): one
/// line, its words the localisation's under a key of ours, and nothing where the localisation has not got it. As with the
/// original's lines, an effect that would change nothing - a unit nobody has, a law already in force - says nothing. The
/// arithmetic on variables is never told, as the original's is not.
/// </summary>
public static class COwnEffectLines
{
	private const string Y = CScriptWords.Yellow;
	private const string W = CScriptWords.White;

	/// <summary><c>$DAYS$</c>: after the line of an event that comes later.</summary>
	public const string EventDelayKey = "OPENHOI_EFFECT_EVENT_DELAY";

	/// <summary><c>$BUILDING$</c>, <c>$PROVINCE$</c> and <c>$VALUE$</c>, levels.</summary>
	public const string DamageBuildingKey = "OPENHOI_EFFECT_DAMAGE_BUILDING";

	/// <summary>The same, <c>$VALUE$</c> a percentage.</summary>
	public const string DamageBuildingShareKey = "OPENHOI_EFFECT_DAMAGE_BUILDING_SHARE";

	/// <summary>What <c>$BUILDING$</c> is for every building.</summary>
	public const string AllBuildingsKey = "OPENHOI_EFFECT_ALL_BUILDINGS";

	/// <summary><c>$COUNTRY$</c>, <c>$RESOURCE$</c> and <c>$VALUE$</c>, a percentage.</summary>
	public const string DamageStockpileKey = "OPENHOI_EFFECT_DAMAGE_STOCKPILE";

	/// <summary>What <c>$RESOURCE$</c> is for all the goods.</summary>
	public const string AllResourcesKey = "OPENHOI_EFFECT_ALL_RESOURCES";

	/// <summary><c>$PROVINCE$</c>, <c>$STRENGTH$</c> and <c>$ORGANISATION$</c>, percentages.</summary>
	public const string DamageUnitsKey = "OPENHOI_EFFECT_DAMAGE_UNITS";

	/// <summary><c>$NAME$</c>.</summary>
	public const string RemoveUnitKey = "OPENHOI_EFFECT_REMOVE_UNIT";

	/// <summary><c>$NAME$</c>, <c>$TYPE$</c> and <c>$NEWNAME$</c>, the name it has already where it gets no new one.</summary>
	public const string ConvertBrigadeKey = "OPENHOI_EFFECT_CONVERT_BRIGADE";

	/// <summary>The same for one also given a new name.</summary>
	public const string ConvertBrigadeRenamedKey = "OPENHOI_EFFECT_CONVERT_BRIGADE_RENAMED";

	/// <summary>Put after either of the two where the effect gives a strength: <c>$STRENGTH$</c>, a percentage with its sign.</summary>
	public const string ConvertBrigadeStrengthKey = "OPENHOI_EFFECT_CONVERT_BRIGADE_STRENGTH";

	/// <summary>The same for an organisation, after the strength: <c>$ORGANISATION$</c>.</summary>
	public const string ConvertBrigadeOrganisationKey = "OPENHOI_EFFECT_CONVERT_BRIGADE_ORGANISATION";

	public const string UpgradeBrigadeKey = "OPENHOI_EFFECT_UPGRADE_BRIGADE";
	public const string UpgradeBrigadeRenamedKey = "OPENHOI_EFFECT_UPGRADE_BRIGADE_RENAMED";

	/// <summary><c>$TECH$</c> and <c>$LEVEL$</c>.</summary>
	public const string SetTechnologyKey = "OPENHOI_EFFECT_SET_TECHNOLOGY";

	/// <summary><c>$NAME$</c> and <c>$TRAIT$</c>.</summary>
	public const string AddTraitKey = "OPENHOI_EFFECT_ADD_LEADER_TRAIT";
	public const string RemoveTraitKey = "OPENHOI_EFFECT_REMOVE_LEADER_TRAIT";

	/// <summary>The same two for <c>leader = all</c>: <c>$TRAIT$</c> alone.</summary>
	public const string AddTraitAllKey = "OPENHOI_EFFECT_ADD_LEADER_TRAIT_ALL";
	public const string RemoveTraitAllKey = "OPENHOI_EFFECT_REMOVE_LEADER_TRAIT_ALL";

	/// <summary><c>$NAME$</c> and <c>$VALUE$</c>, with its sign.</summary>
	public const string LeaderSkillKey = "OPENHOI_EFFECT_CHANGE_LEADER_SKILL";

	/// <summary>The same for <c>leader = all</c>: <c>$VALUE$</c> alone.</summary>
	public const string LeaderSkillAllKey = "OPENHOI_EFFECT_CHANGE_LEADER_SKILL_ALL";

	/// <summary><c>$LAW$</c> and <c>$GROUP$</c>.</summary>
	public const string ChangeLawKey = "OPENHOI_EFFECT_CHANGE_LAW";

	/// <summary><c>$VALUE$</c>, with its sign, as the two after it.</summary>
	public const string AddNukesKey = "OPENHOI_EFFECT_ADD_NUKES";
	public const string AddTransportsKey = "OPENHOI_EFFECT_ADD_TRANSPORTS";
	public const string AddEscortsKey = "OPENHOI_EFFECT_ADD_ESCORTS";

	/// <summary>The effect's line, or nothing for one that is not an enhanced game's own or says nothing.</summary>
	public static string For(CScriptWords words, CEffect effect, CEventScope scope)
	{
		CGameState state = words.State;
		CCountry? country = state.Country(scope.Country);
		bool told = words.AsWritten;
		CScriptArgument? Field(string key) => CEffects.Field(effect, key);
		CFixedPoint Amount(string key) => Field(key)?.Amount ?? CFixedPoint.Zero;
		switch (effect.Keyword)
		{
			case "damage_building":
			{
				bool share = Field("share") is not null;
				CScriptArgument? building = Field("building");
				if (building is null || scope.Province == 0)
				{
					return "";
				}
				return Line(words, share ? DamageBuildingShareKey : DamageBuildingKey,
					("BUILDING", Named(words, building.IsWord(CDamageEffects.All) ? AllBuildingsKey : building.Text)),
					("PROVINCE", Y + words.Province(scope.Province) + W),
					("VALUE", share ? Percent(Amount("share")) : Y + CScriptWords.Trimmed(Amount("damage")) + W));
			}
			case "damage_stockpile":
				return Field("resource") is not { } resource ? "" : Line(words, DamageStockpileKey, ("COUNTRY", words.Country(scope.Country)),
					("RESOURCE", Named(words, resource.IsWord(CDamageEffects.All) ? AllResourcesKey : resource.Text.ToUpperInvariant())),
					("VALUE", Percent(Amount("share"))));
			case "damage_units":
				return scope.Province == 0 ? "" : Line(words, DamageUnitsKey, ("PROVINCE", Y + words.Province(scope.Province) + W),
					("STRENGTH", Percent(Amount("strength"))), ("ORGANISATION", Percent(Amount("organisation"))));
			case "remove_unit":
				return !told && CUnitEffects.Unit(country, effect.Argument.Text) is null ? ""
					: Line(words, RemoveUnitKey, ("NAME", Y + effect.Argument.Text + W));
			case "convert_brigade":
			{
				string line = Brigade(words, effect, country, ConvertBrigadeKey, ConvertBrigadeRenamedKey);
				line = WithShare(words, line, ConvertBrigadeStrengthKey, "STRENGTH", Field("strength"));
				return WithShare(words, line, ConvertBrigadeOrganisationKey, "ORGANISATION", Field("organisation"));
			}
			case "upgrade_brigade":
				return Brigade(words, effect, country, UpgradeBrigadeKey, UpgradeBrigadeRenamedKey);
			case "set_technology":
			{
				if (Field("name") is not { } name || !state.Technologies.TryGetValue(name.Text, out CTechnology? technology) || Field("level") is not { } wanted)
				{
					return "";
				}
				if (told && wanted.Variable.Length != 0)
				{
					return CEffectScript.Written(effect) + "\n";
				}
				long level = System.Math.Clamp(CConditions.WholeOf(CScriptValue.Of(state, wanted, scope)), 0, technology.HighestLevel);
				return !told && country?.TechnologyLevels.GetValueOrDefault(technology.Name) == level ? ""
					: Line(words, SetTechnologyKey, ("TECH", Named(words, technology.Name)), ("LEVEL", Y + CScriptWords.Whole(level) + W));
			}
			case "add_leader_trait":
			case "remove_leader_trait":
			{
				bool adds = effect.Keyword == "add_leader_trait";
				return CLeaderEffects.Trait(state, effect) is not { } trait ? ""
					: Leaders(words, effect, country, adds ? AddTraitKey : RemoveTraitKey, adds ? AddTraitAllKey : RemoveTraitAllKey,
						("TRAIT", Named(words, trait.Key)));
			}
			case "change_leader_skill":
				return Leaders(words, effect, country, LeaderSkillKey, LeaderSkillAllKey, ("VALUE", Signed(Amount("value"))));
			case "change_law":
				return CGrantEffects.Law(state, effect.Argument.Text) is not var (law, group)
					|| (!told && country is not null && country.Laws.TryGetValue(group, out CLaw? held) && held == law) ? ""
					: Line(words, ChangeLawKey, ("LAW", Named(words, law.Name)), ("GROUP", Named(words, group)));
			case "add_nukes":
				return Gained(words, AddNukesKey, effect.Argument.Amount);
			case "add_convoys":
				return Gained(words, AddTransportsKey, Amount("transports")) + Gained(words, AddEscortsKey, Amount("escorts"));
			default:
				return "";
		}
	}

	/// <summary>An event's own line with when it comes after it, where the effect orders it for a later day and a mod words it.</summary>
	public static string Delayed(CScriptWords words, CEffect effect, string line)
	{
		long days = CConditions.WholeOf(CEffects.Field(effect, "days")?.Amount ?? CFixedPoint.Zero);
		if (days <= 0 || words.Localise(EventDelayKey) == EventDelayKey)
		{
			return line;
		}
		string body = line.TrimEnd('\n');
		return body + words.T(EventDelayKey, ("DAYS", Y + CScriptWords.Whole(days) + W)) + line[body.Length..];
	}

	private static string Line(CScriptWords words, string key, params (string Key, string Value)[] values)
	{
		return words.Localise(key) == key ? "" : words.T(key, values) + "\n";
	}

	private static string Brigade(CScriptWords words, CEffect effect, CCountry? country, string key, string renamedKey)
	{
		if (CEffects.Field(effect, "name") is not { } name || CEffects.Field(effect, "type") is not { } type
			|| (!words.AsWritten && CUnitEffects.Brigade(words.State, effect, country) is null))
		{
			return "";
		}
		string renamed = CEffects.Field(effect, "new_name")?.Text ?? "";
		return Line(words, renamed.Length > 0 ? renamedKey : key, ("NAME", Y + name.Text + W), ("TYPE", Named(words, type.Text)),
			("NEWNAME", Y + (renamed.Length > 0 ? renamed : name.Text) + W));
	}

	/// <summary>
	/// The line for the leader a block names, or for all of them; nothing where it would change none. Told as written, any
	/// leader of the game's is named.
	/// </summary>
	private static string Leaders(CScriptWords words, CEffect effect, CCountry? country, string key, string allKey, (string, string) what)
	{
		if (CLeaderEffects.IsForAll(effect))
		{
			return !words.AsWritten && !CLeaderEffects.Changed(words.State, country, effect).Any() ? "" : Line(words, allKey, what);
		}
		CLeader? leader;
		if (words.AsWritten)
		{
			words.State.Leaders.TryGetValue((int)CConditions.WholeOf(CEffects.Field(effect, "leader")?.Amount ?? CFixedPoint.Zero), out leader);
		}
		else
		{
			leader = CLeaderEffects.Changed(words.State, country, effect).FirstOrDefault();
		}
		return leader is null ? "" : Line(words, key, ("NAME", Y + leader.Name + W), what);
	}

	/// <summary>A line with a share the effect gives put after it, where it gives one and a mod words it.</summary>
	private static string WithShare(CScriptWords words, string line, string key, string place, CScriptArgument? share)
	{
		return share is null || line.Length == 0 || words.Localise(key) == key ? line
			: line.TrimEnd('\n') + words.T(key, (place, Percent(CFixedPoint.Clamp(share.Amount, CFixedPoint.Zero, CFixedPoint.One)))) + "\n";
	}

	private static string Gained(CScriptWords words, string key, CFixedPoint amount)
	{
		return amount == CFixedPoint.Zero ? "" : Line(words, key, ("VALUE", Signed(amount)));
	}

	private static string Named(CScriptWords words, string key) => Y + words.Localise(key) + W;

	private static string Percent(CFixedPoint share) => Y + CScriptWords.Trimmed(CScriptWords.Percent(share)) + "%" + W;

	private static string Signed(CFixedPoint amount)
	{
		return (amount.Raw < 0 ? CScriptWords.Red : CScriptWords.Green + "+") + CScriptWords.Trimmed(amount) + W;
	}
}
