
using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// A theory or practical along the foot of the technology screen: a
/// <c>tech_category_skill_entry</c> window with the category's picture, how much of it
/// the country has as a number, and the same as a bar of twenty steps. See
/// <c>docs/mechanics/technologyscreen.md</c>, section 5.
/// </summary>
public sealed class CTechSkillEntry
{
	private readonly CGuiTextBox? _skill;
	private readonly CGuiIcon? _indicator;

	/// <summary>What a declared window may say beside its picture and its figure: its name, and whether it is a theory or a practical.</summary>
	private const string NameFact = "skill_name", KindFact = "skill_kind";

	private readonly Func<string, string?> _find;
	private string? _grows;

	private CTechSkillEntry(CGuiContext context, CGuiWindow window, CTechnologyCategory category)
	{
		_find = context.Localisation.Find;
		window.Publish(NameFact, context.Localisation.Localise(category.Name));
		window.Publish(KindFact, category.IsTheory ? "theory" : "practical");
		Window = window;
		Category = category;
		_skill = window.FindTextBox("skill");
		_indicator = window.FindIcon("tech_skill_indicator");
		window.FindIcon("tech_cat_icon")?.SetSprite("icon_" + category.Name);
	}

	public CGuiWindow Window { get; }

	public CTechnologyCategory Category { get; }

	public static CTechSkillEntry? Create(CGuiContext context, CTechnologyCategory category)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "tech_category_skill_entry");
		return window is null ? null : new CTechSkillEntry(context, window, category);
	}

	/// <summary>How it grows, in the mod's words, under a blank line; nothing where it has none. The same all game long.</summary>
	public string Grows(CGameState state)
	{
		return _grows ??= CSkillGrowthText.For(_find, state, Category) is { Length: > 0 } said ? "\n\n" + said : "";
	}

	public void Update(CCountry country)
	{
		// Green where the figure is the sharer's, above the country's own (aid.md, section 2).
		CFixedPoint level = country.Ability(Category.Name);
		if (_skill is not null)
		{
			_skill.Text = CTechnologyScreenText.Skill(level, shared: level > country.OwnAbility(Category.Name));
		}

		// The bar's first frame is the empty one, so a level of n is frame n + 1 of the sheet.
		_indicator?.SetFrame(CTechnologyScreenText.SkillFrame(level) + 1);
	}
}
