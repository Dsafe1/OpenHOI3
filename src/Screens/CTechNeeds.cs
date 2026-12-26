using System;
using System.Collections.Generic;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, where a mod declares it: the technologies the one shown asks for, a line each at the place
/// <c>openhoi_tech_needs</c> of the panel for one technology, a press of which goes to it
/// (<c>docs/mechanics/technologyscreen.md</c>, section 7).
/// </summary>
public sealed class CTechNeeds
{
	public const string PlaceName = "openhoi_tech_needs";
	public const string LineName = "openhoi_tech_need_entry";
	private const string LineKey = "open";

	/// <summary>What a line says: the technology, the level had of the one asked for, whether that is met, and whether another
	/// will do in its place; and the panel, whether it asks for none, for few or for more.</summary>
	private const string NameFact = "technology", LevelFact = "level", MetFact = "met", OneOfFact = "one_of", AnyFact = "asks";

	/// <summary>So many lines or less: a declaration may have less room for them.</summary>
	private const int Few = 2;

	private readonly CGuiContext _context;
	private readonly CGuiWindow _panel;
	private readonly List<CGuiWindow> _lines = new();

	/// <summary>Raised when a line is pressed.</summary>
	public event Action<CTechnology>? Chosen;

	private CTechNeeds(CGuiContext context, CGuiWindow panel)
	{
		_context = context;
		_panel = panel;
	}

	/// <summary>Null where the panel's declaration has no such place, or the mod no line for it.</summary>
	public static CTechNeeds? Create(CGuiContext context, CGuiWindow panel) =>
		panel.HasPlace(PlaceName) && context.Types.FindWindow(LineName) is not null ? new CTechNeeds(context, panel) : null;

	public void Show(CGameState state, CCountry country, CTechnology technology)
	{
		foreach (CGuiWindow old in _lines)
		{
			old.QueueFree();
		}
		_lines.Clear();
		foreach (CTechnologyNeed need in CTechnologyNeed.Of(state, country, technology))
		{
			if (CGuiWindow.CreateEntry(_context, LineName) is not { } line)
			{
				break;
			}
			line.Publish(NameFact, _context.Localisation.Localise(need.Technology.Name));
			line.Publish(LevelFact, need.Figure);
			line.Publish(MetFact, need.IsMet ? "yes" : "no");
			line.Publish(OneOfFact, need.OneOf ? "yes" : "no");
			if (line.FindButton(LineKey) is { } key)
			{
				key.Pressed += () => Chosen?.Invoke(need.Technology);
			}
			_panel.AddBeside(line, PlaceName);
			_lines.Add(line);
		}
		_panel.Publish(AnyFact, _lines.Count == 0 ? "no" : _lines.Count <= Few ? "few" : "yes");
	}
}
