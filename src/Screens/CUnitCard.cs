using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The card of a whole unit, in <c>brigade_view</c>: an enhanced game's, opened from the ribbon over a unit's brigades.
/// Filled once as it opens; it goes when it is shut or its unit can no longer be found. See
/// <c>docs/mechanics/brigadecard.md</c>, section 7.
/// </summary>
public sealed class CUnitCard
{
	private readonly CSimulation _simulation;
	private readonly CCountryTag _owner;
	private readonly CGuiWindow _window;
	private bool _closed;

	/// <summary>Raised when the card goes.</summary>
	public event Action? Closed;

	private CUnitCard(Node parent, CGuiWindow window, CGuiContext context, CSimulation simulation, CCountry owner, CUnit unit)
	{
		_window = window;
		_simulation = simulation;
		_owner = unit.Owner;
		UnitId = unit.Id;
		// Put up hidden, and shown once it is filled, so that a mod's motion plays its way in (frontendlook.md, section 8).
		window.ShowQuietly(false);
		parent.AddChild(window);

		Func<string, string> localise = context.Localisation.Localise;
		CGameState state = simulation.State;
		CSubUnit? shown = CUnitCardText.Shown(unit);
		if (shown is not null)
		{
			foreach (string path in CBrigadeCardText.Pictures(state, owner, shown))
			{
				if (context.Textures.Exists(path) && context.Textures.LoadFromGamePath(path) is { } picture)
				{
					window.FindIcon("photo")?.ShowPicture(picture);
					break;
				}
			}
		}
		string stars = shown is null ? "" : CBrigadeCardText.ExperienceIcon(shown);
		foreach (string icon in new[] { "unit_experience_land", "unit_experience_air", "unit_experience_naval" })
		{
			if (window.FindIcon(icon) is not { } found)
			{
				continue;
			}
			found.Visible = icon == stars;
			if (icon == stars)
			{
				found.SetFrame(CUnitPanelText.ExperienceFrame(CUnitTotals.AverageExperienceWithPride(state, unit)));
			}
		}
		if (window.FindTextBox("label") is { } label)
		{
			label.Text = localise(CUnitCardText.EntireUnit);
		}
		if (window.FindTextBox("subunit_name") is { } name)
		{
			name.Text = unit.Name;
		}
		_ = new CCardFigures(context, window, CUnitCardText.Rows(localise, state, owner, unit));
		// What the card says at a glance beside the picture, for a mod's declaration.
		window.Publish("ship", "no");
		window.Publish("strength", CUnitPanelText.Strength(state, unit));
		window.Publish("organisation", CNumberText.Format(CUnitTotals.AverageOrganisation(unit), 0));
		window.Publish("experience", CNumberText.Format(CUnitTotals.AverageExperienceWithPride(state, unit), 1));
		if (window.FindButton("close") is { } close)
		{
			close.Pressed += () => _closed = true;
		}
		window.PutAwayBy(() => _closed = true);
		// A ship's two buttons are a ship's card's.
		foreach (string button in new[] { "sunk", "make_pride" })
		{
			if (window.FindButton(button) is { } ships)
			{
				ships.Visible = false;
			}
		}
	}

	public int UnitId { get; }

	public static CUnitCard? Open(Node parent, CGuiContext context, CSimulation simulation, CCountry owner, CUnit unit)
	{
		CGuiWindow? window = CGuiWindow.Create(context, CBrigadeCardText.WindowName);
		if (window is null)
		{
			return null;
		}
		var made = new CUnitCard(parent, window, context, simulation, owner, unit);
		window.Visible = true;
		return made;
	}

	/// <summary>Each frame, while it is up; goes if it was shut or its unit cannot be found.</summary>
	public void Update()
	{
		if (_closed || CUnitFinder.Find(_simulation.State, _owner, UnitId) is null)
		{
			_window.Leave();
			Closed?.Invoke();
		}
	}
}
