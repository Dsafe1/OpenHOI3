using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Leaders;
using static OpenHOI3.Interface.Wiki.CWikiLinks;

namespace OpenHOI3.Interface.Wiki;

/// <summary>
/// How a battle earns a trait, in words (<c>docs/mechanics/wiki.md</c>, section 4; <c>docs/mechanics/leaders.md</c>,
/// section 11): a definition of <c>common/gainable_traits.txt</c> - its kind of battle, its hours and its condition -
/// "In land battles: 710 hours fought in desert." A condition is told as what it asks of the side being counted, a
/// group's tests joined by "and" or "or", a <c>NOT</c> by turning each test it holds - "under no commander with Old
/// Guard or Bad General" - and tests of one kind and sense in a group said once, their names listed.
/// </summary>
public static class CWikiTraitEarning
{
	/// <summary>The kind of battle, plural and lower case: "land battles", "bombing raids".</summary>
	public static string Battles(CWikiWords w, ECombatKind kind) => kind switch
	{
		ECombatKind.Land => w.Text("WIKI_TRAIT_LAND_BATTLES", "land battles"),
		ECombatKind.Naval => w.Text("WIKI_TRAIT_NAVAL_BATTLES", "naval battles"),
		ECombatKind.Air => w.Text("WIKI_TRAIT_AIR_BATTLES", "air battles"),
		ECombatKind.GroundBombing => w.Text("WIKI_TRAIT_GROUND_BOMBING", "bombing raids"),
		ECombatKind.LandBombing => w.Text("WIKI_TRAIT_LAND_BOMBING", "ground attacks"),
		_ => w.Text("WIKI_TRAIT_NAVAL_BOMBING", "attacks on ships"),
	};

	/// <summary>A definition whole: "In land battles: 710 hours fought in desert."; "… any hours …" where it wants none.</summary>
	public static List<CWikiRun> Says(CWikiRecord r, CGainableTrait gainable)
	{
		CWikiWords w = r.Words;
		string hours = gainable.HoursRequired > 0 ? w.Counted(gainable.HoursRequired, "WIKI_N_HOURS", "hour", "hours") : w.Text("WIKI_TRAIT_ANY_HOURS", "any hours");
		List<CWikiRun> condition = gainable.Condition is { } c ? Phrase(r, c, negated: false) : new();
		return condition.Count > 0
			? w.Runs("WIKI_TRAIT_EARNED_IF", "In $KIND$: $HOURS$ fought $CONDITION$.", ("KIND", Plain(Battles(w, gainable.Combat))), ("HOURS", Plain(hours)),
				("CONDITION", condition))
			: w.Runs("WIKI_TRAIT_EARNED", "In $KIND$: $HOURS$ fought.", ("KIND", Plain(Battles(w, gainable.Combat))), ("HOURS", Plain(hours)));
	}

	/// <summary>A definition short, as the infobox has it: "Land battles (710 hours)".</summary>
	public static string Short(CWikiWords w, CGainableTrait gainable) => w.Text("WIKI_TRAIT_EARNED_SHORT", "$KIND$ ($HOURS$)",
		("KIND", CWikiWords.Capital(Battles(w, gainable.Combat))),
		("HOURS", gainable.HoursRequired > 0 ? w.Counted(gainable.HoursRequired, "WIKI_N_HOURS", "hour", "hours") : w.Text("WIKI_TRAIT_ANY_HOURS", "any hours")));

	/// <summary>
	/// What a condition asks, turned where <paramref name="negated"/>: a group's tests one after another, a <c>NOT</c> the
	/// turn of an <c>OR</c> of them. Nothing for a group that holds nothing.
	/// </summary>
	private static List<CWikiRun> Phrase(CWikiRecord r, CCombatCondition c, bool negated) => c.Kind switch
	{
		ECombatCondition.All => Join(r, c.Children, negated ? Conjunction.Or : Conjunction.And, negated),
		ECombatCondition.Any => Join(r, c.Children, negated ? Conjunction.And : Conjunction.Or, negated),
		ECombatCondition.None => Join(r, c.Children, negated ? Conjunction.Or : Conjunction.And, !negated),
		_ => Leaf(r, c.Kind, Wanted(r, c) != negated, new List<CCombatCondition> { c }, Conjunction.And),
	};

	private enum Conjunction
	{
		And,
		Or,
	}

	/// <summary>The kinds told once for several in a group, their names listed: "in woods or forest".</summary>
	private static bool Listed(ECombatCondition kind) => kind is ECombatCondition.Terrain or ECombatCondition.Trait or ECombatCondition.HasCombatModifier;

	/// <summary>What a test asks for, as it is read: the kinds that read nothing after their key always a yes.</summary>
	private static bool Wanted(CWikiRecord r, CCombatCondition c) => c.Kind switch
	{
		ECombatCondition.IsAttacker or ECombatCondition.FrontageFull or ECombatCondition.Reserves or ECombatCondition.HasArmourUnit
			or ECombatCondition.IsConvoy or ECombatCondition.IsWinner => c.Wanted,
		// The original reads nothing after the key; an enhanced game's fix reads it (leaders.md, section 11).
		ECombatCondition.HasCombinedArms => !r.State.Rules.Has(OpenHOI3.Sim.Rules.EFix.CombinedArmsCondition) || c.Wanted,
		_ => true,
	};

	private static List<CWikiRun> Join(CWikiRecord r, List<CCombatCondition> children, Conjunction conjunction, bool negated)
	{
		CWikiWords w = r.Words;
		var parts = new List<List<CWikiRun>>();
		var told = new HashSet<CCombatCondition>();
		for (int i = 0; i < children.Count; i++)
		{
			CCombatCondition c = children[i];
			if (told.Contains(c))
			{
				continue;
			}
			if (c.Kind is ECombatCondition.All or ECombatCondition.Any or ECombatCondition.None)
			{
				List<CWikiRun> group = Phrase(r, c, negated);
				if (group.Count > 0)
				{
					parts.Add(group);
				}
				continue;
			}
			bool wanted = Wanted(r, c) != negated;
			// The tests of its kind and its sense in the group, wherever they stand in it, told with the first.
			var same = Listed(c.Kind)
				? children.Skip(i).Where(x => x.Kind == c.Kind && Wanted(r, x) != negated == wanted).ToList()
				: new List<CCombatCondition> { c };
			told.UnionWith(same);
			// The names of tests turned are listed with the other word: "under no commander with A or B", neither of them.
			parts.Add(Leaf(r, c.Kind, wanted, same, wanted ? conjunction : conjunction == Conjunction.And ? Conjunction.Or : Conjunction.And));
		}
		return Listing(w, parts, conjunction);
	}

	private static List<CWikiRun> Listing(CWikiWords w, List<List<CWikiRun>> parts, Conjunction conjunction)
	{
		var runs = new List<CWikiRun>();
		for (int i = 0; i < parts.Count; i++)
		{
			if (i > 0)
			{
				runs.Add(CWikiRun.Plain(i < parts.Count - 1 ? ", "
					: conjunction == Conjunction.And ? w.Text("WIKI_LIST_AND", " and ") : w.Text("WIKI_LIST_OR", " or ")));
			}
			runs.AddRange(parts[i]);
		}
		return runs;
	}

	/// <summary>One test, or several of a kind and sense in a group, as what the side fought with or under.</summary>
	private static List<CWikiRun> Leaf(CWikiRecord r, ECombatCondition kind, bool wanted, List<CCombatCondition> same, Conjunction conjunction)
	{
		CWikiWords w = r.Words;
		CCombatCondition c = same[0];
		string amount = c.Amount.ToString(CultureInfo.InvariantCulture);
		List<CWikiRun> Names(System.Func<CCombatCondition, List<CWikiRun>> name) => Listing(w, same.Select(name).ToList(), conjunction);
		return kind switch
		{
			ECombatCondition.IsAttacker => Plain(wanted ? w.Text("WIKI_TRAIT_IF_ATTACKING", "attacking") : w.Text("WIKI_TRAIT_IF_DEFENDING", "defending")),
			ECombatCondition.FrontageFull => Plain(wanted ? w.Text("WIKI_TRAIT_IF_FRONT_FULL", "with a full front")
				: w.Text("WIKI_TRAIT_IF_FRONT_ROOM", "with room on the front")),
			ECombatCondition.Reserves => Plain(wanted ? w.Text("WIKI_TRAIT_IF_RESERVES", "with units in reserve")
				: w.Text("WIKI_TRAIT_IF_NO_RESERVES", "with no unit in reserve")),
			ECombatCondition.SkillAdvantage => Plain(wanted
				? w.Text("WIKI_TRAIT_IF_SKILL_ADVANTAGE", "under a commander $N$ skill or more above the enemy's", ("N", amount))
				: w.Text("WIKI_TRAIT_IF_NO_SKILL_ADVANTAGE", "under a commander less than $N$ skill above the enemy's", ("N", amount))),
			ECombatCondition.Skill => Plain(wanted ? w.Text("WIKI_TRAIT_IF_SKILL", "under a commander of skill $N$ or more", ("N", amount))
				: w.Text("WIKI_TRAIT_IF_LESS_SKILL", "under a commander below skill $N$", ("N", amount))),
			ECombatCondition.HasArmourUnit => Plain(wanted ? w.Text("WIKI_TRAIT_IF_ARMOUR", "with armour on the front")
				: w.Text("WIKI_TRAIT_IF_NO_ARMOUR", "with no armour on the front")),
			ECombatCondition.Trait => wanted
				? w.Runs("WIKI_TRAIT_IF_TRAIT", "under a commander with $TRAIT$", ("TRAIT", Names(x => Trait(r, x.Name))))
				: w.Runs("WIKI_TRAIT_IF_NO_TRAIT", "under no commander with $TRAIT$", ("TRAIT", Names(x => Trait(r, x.Name)))),
			ECombatCondition.Terrain => wanted
				? w.Runs("WIKI_TRAIT_IF_TERRAIN", "in $TERRAIN$", ("TERRAIN", Names(x => Plain(Lower(w.Game(x.Name))))))
				: w.Runs("WIKI_TRAIT_IF_NOT_TERRAIN", "not in $TERRAIN$", ("TERRAIN", Names(x => Plain(Lower(w.Game(x.Name)))))),
			ECombatCondition.ProvinceTemperature => Plain(wanted ? w.Text("WIKI_TRAIT_IF_COLDER", "below $N$ °C", ("N", Degrees(c.Amount)))
				: w.Text("WIKI_TRAIT_IF_NOT_COLDER", "at $N$ °C or above", ("N", Degrees(c.Amount)))),
			ECombatCondition.HasCombinedArms => Plain(wanted ? w.Text("WIKI_TRAIT_IF_COMBINED_ARMS", "with combined arms")
				: w.Text("WIKI_TRAIT_IF_NO_COMBINED_ARMS", "without combined arms")),
			ECombatCondition.HasCombatModifier => wanted
				? w.Runs("WIKI_TRAIT_IF_MODIFIER", "with $MODIFIER$", ("MODIFIER", Names(x => Plain("“" + w.Game(x.Name) + "”"))))
				: w.Runs("WIKI_TRAIT_IF_NO_MODIFIER", "without $MODIFIER$", ("MODIFIER", Names(x => Plain("“" + w.Game(x.Name) + "”")))),
			ECombatCondition.IsConvoy => Plain(wanted ? w.Text("WIKI_TRAIT_IF_CONVOY", "against convoys") : w.Text("WIKI_TRAIT_IF_NOT_CONVOY", "not against convoys")),
			ECombatCondition.IsWinner => Plain(wanted ? w.Text("WIKI_TRAIT_IF_WON", "in battles won") : w.Text("WIKI_TRAIT_IF_NOT_WON", "in battles not won")),
			_ => Plain(wanted ? w.Text("WIKI_TRAIT_IF_NEVER", "under a condition that never holds") : w.Text("WIKI_TRAIT_IF_ALWAYS", "under any condition")),
		};
	}

	/// <summary>A temperature with its sign: "−4".</summary>
	private static string Degrees(int amount) => amount < 0 ? "−" + (-amount).ToString(CultureInfo.InvariantCulture) : amount.ToString(CultureInfo.InvariantCulture);

	/// <summary>A name in running text: "Desert" as "desert", "USA" kept.</summary>
	private static string Lower(string name) => name.Length > 1 && char.IsUpper(name[0]) && char.IsLower(name[1]) ? char.ToLowerInvariant(name[0]) + name[1..] : name;
}
