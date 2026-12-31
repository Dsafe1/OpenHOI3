using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The header of a selected unit's panel: the <c>unitpanel</c> window, with the unit's
/// name, the picture of its kind and the mark of its size, what it is doing, its men,
/// its leader, and its organisation and its strength as two bars. The original makes a
/// row of the list of several selected units of the same window. See
/// <c>docs/mechanics/unitpanel.md</c>, section 3.
/// </summary>
public sealed class CUnitHeaderEntry : CUnitPanelEntry
{
	private readonly CGuiContext _context;
	private readonly CGameState _state;
	private readonly CCountry _owner;
	private readonly CUnit _unit;

	private readonly CGuiTextBox? _name;
	private readonly CGuiTextBox? _strength;
	private readonly CGuiTextBox? _leader;
	private readonly CGuiIcon? _photo;
	private readonly CGuiIcon? _background;

	/// <summary>The leader whose portrait is up, so that it is loaded again only when he changes.</summary>
	private CLeader? _shownLeader;
	private readonly CGuiIcon? _activity;
	private readonly CGuiIcon? _size;
	private readonly CGuiIcon? _organisationBar;
	private readonly CGuiIcon? _strengthBar;

	private readonly CCountryTag? _player;
	private readonly CGuiButton? _leaderButton;
	private readonly CGuiIcon? _leaderTypes;

	/// <summary>Raised when the button that takes the unit out of the selection is pressed.</summary>
	public event Action? Deselected;

	/// <summary>
	/// Raised by the button that opens the window a leader is chosen in, and by a click on
	/// the portrait - which the original registers with the same handler and never
	/// disables, so it opens the window where the button cannot be pressed.
	/// </summary>
	public event Action? LeaderPressed;

	/// <summary>Raised as the leader button goes down on a unit with a leader: a drag of him may follow.</summary>
	public event Action<CLeader>? LeaderDragStarted;

	/// <summary>A row's "select this" button, and where its file puts it: a row marked with Shift has it 15 pixels right.</summary>
	private readonly CGuiButton? _only;
	private readonly Godot.Vector2 _onlyHome;

	/// <summary>Raised by a row's "select this" button (selection.md, section 5.1).</summary>
	public event Action? OnlyPressed;

	private CUnitHeaderEntry(CGuiWindow window, CGuiContext context, CGameState state, CCountry owner, CUnit unit,
		CCountryTag? player, bool row)
		: base(window)
	{
		_context = context;
		_state = state;
		_owner = owner;
		_unit = unit;
		_player = player;
		// Which of the two the window is here, for a mod's declaration of it: they are one window of the files.
		window.Publish("row", row ? "yes" : "no");

		_name = window.FindTextBox("unitname");
		// The name is filled once, here, with the caret at its start, held to one line, and never filled again while the
		// header is up. In the single panel, the player's own unit's, it may be typed into, and what is typed goes out as the
		// header goes (TakeRename); a row of several selected units is marked read-only, and shows it and takes nothing
		// (FINDINGS-unitrename.md, section 3).
		if (_name is not null)
		{
			_name.Text = unit.Name;
			if (_name.Editor is { } editor)
			{
				editor.AlsoRefused = "\"";
				editor.MaxLines = 1;
				editor.CaretToStart();
				_name.ReadOnly = row;
				_editable = !row && player is { } playing && unit.Owner == playing;
			}
		}
		_strength = window.FindTextBox("unitstrength");
		_leader = window.FindTextBox("unitleader");
		_photo = window.FindIcon("leader_photo");
		_background = window.FindIcon("unitpanel_bg");
		_activity = window.FindIcon("unit_activity");
		_size = window.FindIcon("counter_size");
		_organisationBar = window.FindIcon("org_bar");
		_strengthBar = window.FindIcon("str_bar");

		// What does not change while the unit is the one shown.
		string sprite = CDeployMenuText.CounterSprite(unit);
		if (sprite.Length != 0)
		{
			window.FindIcon("counter_type")?.SetSprite(sprite);
			// The counter, given its picture, lies over what is beside it, and the original puts the activity's mark in front
			// of it again: else the mark's tooltip is the counter's (unitpanel.md, section 2).
			_activity?.BringToFront();
		}
		if (window.FindIcon("exp_force") is { } lent)
		{
			Show(lent, unit.Lender is not null);
			if (unit.Lender is { } lender && state.Country(lender) is { } lentBy)
			{
				lent.SetCountry(lentBy);
			}
		}

		if (window.FindButton("remove_unit_from_selection_button") is { } remove)
		{
			remove.Pressed += () => Deselected?.Invoke();
		}
		// With one unit selected the original disables and hides this one; a row of several has it.
		_only = window.FindButton("only_unit_from_selection_button");
		if (_only is not null)
		{
			_onlyHome = _only.Position;
			if (row)
			{
				_only.Pressed += () => OnlyPressed?.Invoke();
			}
			else
			{
				_only.Disabled = true;
				_only.Visible = false;
			}
		}
		_leaderButton = window.FindButton("leader_button");
		if (_leaderButton is not null)
		{
			_leaderButton.Pressed += () => LeaderPressed?.Invoke();
			// Held, the unit's leader is picked up for the order of battle browser, as the original's OnLeaderButton does
			// (oobbrowser.md, section 6).
			_leaderButton.HeldDown += () =>
			{
				if (unit.Leader is { } leader)
				{
					LeaderDragStarted?.Invoke(leader);
				}
			};
		}
		if (_photo is not null)
		{
			_photo.Clicked += () =>
			{
				if (unit.Lender is null)
				{
					LeaderPressed?.Invoke();
				}
			};
		}
		_leaderTypes = window.FindIcon("leader_types");
		// An enhanced game's Alt and a click: the leader's page on his portrait and his button, the unit's on the rest
		// (wiki.md, section 1).
		CWikiClicks.Mark(window, () => CWikiTargets.Unit(unit.Id));
		CWikiClicks.Mark(_photo, () => CWikiTargets.Leader(unit.Leader?.Id ?? 0));
		CWikiClicks.Mark(_leaderButton, () => CWikiTargets.Leader(unit.Leader?.Id ?? 0));
		AnswerFor(name => CUnitHeaderTooltips.Header(context.Localisation.Localise, state, owner, unit, name),
			"unitname", "unitstrength", "unitleader", "org_bar", "str_bar");
		Update();
	}

	/// <summary>The window the header is: the single panel's and each row of several selected units.</summary>
	public const string WindowName = "unitpanel";

	/// <param name="row">A row of the list of several selected units, whose "select this" button is up.</param>
	public static CUnitHeaderEntry? Create(CGuiContext context, CGameState state, CCountry owner, CUnit unit, CCountryTag? player,
		bool row = false)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, WindowName);
		return window is null ? null : new CUnitHeaderEntry(window, context, state, owner, unit, player, row);
	}

	/// <summary>Whether the name box takes typing: the single panel's, for the player's own unit.</summary>
	private readonly bool _editable;

	/// <summary>
	/// The rename what was typed makes, for when the header is taken down, or none (<see cref="CUnitPanelText.Rename"/>).
	/// </summary>
	public Sim.Commands.CRenameUnitCommand? TakeRename()
	{
		return _editable && _name?.Editor is { } editor ? CUnitPanelText.Rename(_unit.Owner, _unit, editor.Text) : null;
	}

	/// <summary>A row marked with Shift shows its "select this" button 15 pixels right of its place.</summary>
	public void SetKept(bool kept)
	{
		if (_only is not null)
		{
			_only.PutAt(_onlyHome + (kept ? new Godot.Vector2(15f, 0f) : Godot.Vector2.Zero));
			_only.Chosen = kept;
		}
	}

	public override void Update()
	{
		_size?.SetFrame(CDeployMenuText.SizeFrame(_unit));
		_activity?.SetFrame(CUnitPanelText.ActivityFrame(_unit));
		if (_background is { } background)
		{
			background.SetFrame(Interface.Screens.CUnitTint.Frame(1, 1, background.FrameCount, _unit));
		}
		Set(_strength, CUnitPanelText.Strength(_state, _unit));
		Set(_leader, CUnitPanelText.Leader(_state, _unit, _context.Localisation.Localise));
		_organisationBar?.SetProgress(CUnitPanelText.OrganisationBar(_owner, _unit));
		_strengthBar?.SetProgress(CUnitPanelText.StrengthBar(_unit));
		ShowPortrait();
		if (_leaderButton is not null)
		{
			_leaderButton.Disabled = !CUnitPanelText.MayChangeLeader(_state, _unit, _player);
		}
		_leaderTypes?.SetFrame(CUnitPanelText.LeaderTypeFrame(_unit));
		Window.Publish("leader", _unit.Leader is null ? "no" : "yes");
		// The strip's cross is of a unit that gets ready again after an attack and of one that has nothing to act with: which, for its word.
		Window.Publish("regrouping", CUnitPanelText.IsRegrouping(_unit) ? "yes" : "no");
	}

	/// <summary>
	/// The leader's portrait, made again only when the leader changes, as the original
	/// does; with none, or with a portrait the install has not got, the file's own picture.
	/// </summary>
	private void ShowPortrait()
	{
		if (_photo is null || _unit.Leader == _shownLeader)
		{
			return;
		}
		_shownLeader = _unit.Leader;
		string? path = CUnitPanelText.LeaderPortrait(_unit);
		if (path is not null && _context.Textures.Exists(path) && _context.Textures.LoadFromGamePath(path) is { } picture)
		{
			_photo.ShowPicture(picture);
		}
		else
		{
			_photo.ShowSprite();
		}
	}
}
