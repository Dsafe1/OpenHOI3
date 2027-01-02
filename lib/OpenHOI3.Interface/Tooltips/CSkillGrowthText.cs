using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Combat;
using OpenHOI3.Sim.Provinces;
using OpenHOI3.Sim.Research;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Interface.Tooltips;

/// <summary>
/// Ours, where a mod words it: how a theory or practical grows, for its tooltip and its page
/// (<c>docs/mechanics/technologyscreen.md</c>, section 5). The four ways the game raises one (<c>research.md</c>, sections 4
/// and 10) - a level finished of a technology that adds to it, a brigade or a building finished that does, a battle of its
/// kind - each with what does it, and how many technologies it makes cheaper. All of it the files', the same all game long.
/// </summary>
public static class CSkillGrowthText
{
	/// <summary>The heading, which switches the text on: a localisation without it says nothing here.</summary>
	public const string HeadKey = "OPENHOI_SKILL_GROWS";

	/// <summary><c>$LIST$</c>: the technologies whose every level adds to it.</summary>
	public const string ResearchKey = "OPENHOI_SKILL_GROWS_RESEARCH";

	/// <summary><c>$LIST$</c>: the brigades, ships, wings and buildings that add to it as they are finished.</summary>
	public const string BuildKey = "OPENHOI_SKILL_GROWS_BUILD";

	/// <summary>Battles on land, at sea, in the air, and bombing: an hour of one adds to it.</summary>
	public const string LandKey = "OPENHOI_SKILL_GROWS_LAND";
	public const string NavalKey = "OPENHOI_SKILL_GROWS_NAVAL";
	public const string AirKey = "OPENHOI_SKILL_GROWS_AIR";
	public const string BombingKey = "OPENHOI_SKILL_GROWS_BOMBING";

	/// <summary><c>$COUNT$</c>: how many technologies it makes cheaper.</summary>
	public const string HelpsKey = "OPENHOI_SKILL_HELPS";

	/// <summary>Under it all: every month takes a little of it away.</summary>
	public const string FadesKey = "OPENHOI_SKILL_FADES";

	/// <summary><c>$COUNT$</c>: how many more there are than a list names.</summary>
	public const string MoreKey = "OPENHOI_SKILL_MORE";

	/// <summary>The most names a list gives.</summary>
	private const int MostNamed = 8;

	/// <summary>The whole text, or nothing where the mod does not word it.</summary>
	/// <param name="find">Answers the text of a key, or null when there is none.</param>
	public static string For(Func<string, string?> find, CGameState state, CTechnologyCategory category)
	{
		if (find(HeadKey) is not { Length: > 0 } head)
		{
			return "";
		}
		var text = new StringBuilder(head);
		string name = category.Name;
		string Word(string key) => find(key) ?? key;
		bool Is(string other) => other.Equals(name, StringComparison.OrdinalIgnoreCase);

		List(ResearchKey, state.Technologies.Values.Where(technology => Is(technology.OnCompletion) && technology.Folder.Length > 0)
			.Select(technology => Word(technology.Name)));
		List(BuildKey, state.SubUnitTypes.Values.Where(type => Is(type.OnCompletion)).Select(type => Word(type.Key))
			.Concat(state.Buildings.Where(building => Is(building.OnCompletion)).Select(building => Word(building.Key))));
		foreach ((string define, string key) in new[]
		{
			(CCombatPractical.LandCategory, LandKey), (CCombatPractical.NavalCategory, NavalKey),
			(CCombatPractical.AirCategory, AirKey), (CCombatPractical.BombingCategory, BombingKey),
		})
		{
			if (string.Equals(state.Defines.Text("", define), name, StringComparison.Ordinal))
			{
				Add(Word(key));
			}
		}
		int helped = state.Technologies.Values.Count(technology => technology.Folder.Length > 0
			&& technology.ResearchBonusFrom.Any(from => Is(from.Category)));
		if (helped > 0)
		{
			Add(CTextTemplate.Fill(Word(HelpsKey), ("COUNT", helped.ToString(System.Globalization.CultureInfo.InvariantCulture))));
		}
		Add(Word(FadesKey));
		return text.ToString();

		void Add(string line) => text.Append('\n').Append(line);

		void List(string key, IEnumerable<string> of)
		{
			List<string> names = of.Distinct(StringComparer.CurrentCultureIgnoreCase).ToList();
			if (names.Count == 0)
			{
				return;
			}
			string named = string.Join(", ", names.Take(MostNamed));
			if (names.Count > MostNamed)
			{
				named += CTextTemplate.Fill(Word(MoreKey),
					("COUNT", (names.Count - MostNamed).ToString(System.Globalization.CultureInfo.InvariantCulture)));
			}
			Add(CTextTemplate.Fill(Word(key), ("LIST", named)));
		}
	}
}
