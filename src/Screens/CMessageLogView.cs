using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Messages;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Interface.Wiki;

namespace OpenHOI3.Screens;

/// <summary>
/// The message log on the bottom bar: <c>messagelog_window</c> of the <c>menubar</c> window, its list
/// of rows - a <c>logtext</c> each, the newest at the bottom - its six category boxes, a ticked one
/// hiding its category, and the buttons that close it and open it again - and the button by the minimap
/// that opens the Strategic Effects window, which it hands on. The rest of the bar - the minimap, the
/// map modes' buttons, the chat of a game of several players - is not built and not shown. See
/// <c>docs/mechanics/messages.md</c>, section 5, and <c>docs/mechanics/strategiceffects.md</c>.
/// </summary>
public sealed partial class CMessageLogView : Control
{
	public const string BarName = "menubar";
	public const string RowName = "logtext";

	private static readonly (string Box, EMessageCategory Category)[] Boxes =
	{
		("messagecat_combat", EMessageCategory.Combat),
		("messagecat_diplomacy", EMessageCategory.Diplomacy),
		("messagecat_units", EMessageCategory.Units),
		("messagecat_provinces", EMessageCategory.Province),
		("messagecat_events", EMessageCategory.Events),
		("messagecat_others", EMessageCategory.Other),
	};

	private CGuiContext _context = null!;
	private CGuiWindow? _log;
	private CGuiListBox? _list;
	private CGuiButton? _open;

	public CMessageLog Log { get; private set; } = null!;

	/// <summary>
	/// The six category filters, from the player's <c>categories</c>: which categories the log shows and which boxes
	/// are ticked as the game is entered (<c>messages.md</c>, section 5.1). Set before the view enters the tree.
	/// </summary>
	public CMessageLogFilter Filter { get; set; } = new(Content.Settings.CUserSettings.DefaultCategories);

	/// <summary>Raised with the six numbers when a box changes one, for the player's settings.</summary>
	public event Action<IReadOnlyList<int>>? CategoriesChanged;

	/// <summary>Raised with a map mode button's number, from one, when it is pressed.</summary>
	public event Action<int>? ModeButtonPressed;

	/// <summary>
	/// Raised with a map mode button's number and where it stands on the screen when it is right clicked, where
	/// <see cref="ModeButtonsTakeRightClicks"/>: an enhanced game's list of the mode's sources (custommapmodes.md).
	/// </summary>
	public event Action<int, Rect2>? ModeButtonRightPressed;

	/// <summary>
	/// A game watched with nobody played: the bar with the map modes' buttons, the zoom and the way to a province, without
	/// the log and with the buttons of a player's windows greyed (docs/replay.md, section 6). Set before the view enters the tree.
	/// </summary>
	public bool MapOnly { get; set; }

	/// <summary>Whether the map mode buttons answer a right click. Set before the view enters the tree.</summary>
	public bool ModeButtonsTakeRightClicks { get; set; }

	/// <summary>Asked with a map mode button's number for a line its tooltip gains, or none: that a right click lists more.</summary>
	public Func<int, string?>? ModeButtonHint { get; set; }

	/// <summary>Raised when the bar's zoom-in button is pressed, or Page Down: <c>minimap.md</c>, section 4.</summary>
	public event Action? ZoomInPressed;
	public event Action? GotoPressed;

	/// <summary>Raised with a row's message when the row is pressed: it does what the message's Goto does.</summary>
	public event Action<CMessage>? RowPressed;

	/// <summary>A row right clicked: the settings of its message's type (<c>messages.md</c>, section 4.2).</summary>
	public event Action<CMessage>? RowRightPressed;

	/// <summary>
	/// An enhanced game's page of a row's message, which an Alt and a click on the row opens in the Wiki: its battle, unit,
	/// province or country (wiki.md, section 1). Null in a faithful game.
	/// </summary>
	public Func<CMessage, CWikiAddress?>? WikiPage { get; set; }

	/// <summary>Raised when the bar's zoom-out button is pressed, or Page Up.</summary>
	public event Action? ZoomOutPressed;

	private readonly CGuiButton?[] _modeButtons = new CGuiButton?[Interface.Map.CMapModeButtons.Count];

	/// <summary>
	/// Shows a map mode button down - its second frame - and every other up, as the original's does by the button's own
	/// number. Nothing is ever hidden, and only the supply mode's is ever greyed (<see cref="GreyModeButtons"/>).
	/// </summary>
	public void ShowModeButton(int number)
	{
		for (int index = 0; index < _modeButtons.Length; index++)
		{
			_modeButtons[index]?.SetFrame(index + 1 == number
				? Interface.Map.CMapModeButtons.PressedFrame
				: Interface.Map.CMapModeButtons.ReleasedFrame);
		}
	}

	/// <summary>
	/// Greys the map mode buttons the game's play settings grey - the supply mode's in the Arcade game mode - and lets the
	/// rest be pressed, each frame as the original does (<c>minimap.md</c>, section 4).
	/// </summary>
	public void GreyModeButtons(Sim.Settings.CGamePlaySettings play)
	{
		for (int index = 0; index < _modeButtons.Length; index++)
		{
			if (_modeButtons[index] is { } button)
			{
				bool greyed = Interface.Map.CMapModeButtons.IsGreyed(index + 1, play);
				if (button.Disabled != greyed)
				{
					button.Disabled = greyed;
				}
			}
		}
	}

	/// <summary>The button by the minimap that opens and shuts the Strategic Effects window (<c>strategiceffects.md</c>).</summary>
	public const string ModifiersButtonName = "menubar_modifiers_button";

	/// <summary>The bar's two zoom buttons, by the minimap.</summary>
	public const string ZoomInName = "map_zoom_in";
	public const string ZoomOutName = "map_zoom_out";

	/// <summary>Raised when that button is pressed.</summary>
	public event System.Action? ModifiersPressed;

	/// <summary>The two buttons of battle plans, by the minimap (battleplans.md, section 1).</summary>
	private CGuiButton? _plansToggle;

	public event System.Action? PlansTogglePressed;

	public event System.Action? PlansOpenPressed;

	/// <summary>The toggle's frame by whether plans are drawn, and greyed while the window is up.</summary>
	public void ShowPlans(bool onMap, bool windowUp)
	{
		if (_plansToggle is not null)
		{
			_plansToggle.SetFrame(onMap ? 1 : 2);
			_plansToggle.Disabled = windowUp;
		}
	}

	/// <summary>Raised when the button that opens and shuts the victory conditions' window is pressed.</summary>
	public event System.Action? GoalsPressed;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context)
	{
		_context = context;
		// A row's text is as wide as its button less 10, in the button's font.
		float width = 420f;
		CGuiFont? font = context.Fonts.Find("Arial12_alpha");
		if (context.Types.FindWindow(RowName)?.Children is { } row)
		{
			foreach (CGuiType child in row)
			{
				if (child is CGuiButtonType button && child.Name == "messagelogbutton")
				{
					width = button.Size.X - 10f;
					font = context.Fonts.Find(button.Font) ?? font;
				}
			}
		}
		Log = new CMessageLog(context.Localisation.Localise, width, text => font?.Width(text) ?? text.Length,
			context.Fonts.Chinese ? context.Fonts.Shown : null);
	}

	public override void _Ready()
	{
		Name = "MessageLog";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (CGuiWindow.Create(_context, BarName) is not { } bar)
		{
			return;
		}
		AddChild(bar);
		// The bar holds the chat as well, which is not built, so it is not shown; the log, the Strategic Effects button, the
		// map modes' buttons, the zoom buttons and the minimap's shadow are (minimap.md).
		foreach (Node child in bar.GetChildren())
		{
			string name = child.Name.ToString();
			bool ofMap = name is "minimap_bg_shadow" or "menubar_panel_bg" or ZoomInName or ZoomOutName or "button_goto"
				|| name.StartsWith("mapmode_", StringComparison.Ordinal);
			bool ofPlayer = name is ModifiersButtonName or "menubar_plans_toggle" or "menubar_plans_open" or Interface.Screens.CVictoryWindowText.ButtonName;
			bool ofLog = !MapOnly && (name is "messagelog_window" or "OPENbutton");
			if (MapOnly && ofPlayer && child is CGuiButton unused)
			{
				unused.Disabled = true;
			}
			if (child is Control shown && !ofMap && !ofPlayer && !ofLog)
			{
				shown.Visible = false;
			}
		}
		_plansToggle = bar.TryFindButton("menubar_plans_toggle");
		if (_plansToggle is not null)
		{
			_plansToggle.Pressed += () => PlansTogglePressed?.Invoke();
			_plansToggle.Tooltip = () => new Interface.Tooltips.CTooltip { Text = _context.Localisation.Localise("BP_TOGGLE_TOOLTIP") };
		}
		if (bar.TryFindButton("menubar_plans_open") is { } plansOpen)
		{
			plansOpen.Pressed += () => PlansOpenPressed?.Invoke();
			plansOpen.Tooltip = () => new Interface.Tooltips.CTooltip { Text = _context.Localisation.Localise("BP_OPEN_TOOLTIP") };
		}
		for (int number = 1; number <= Interface.Map.CMapModeButtons.Count; number++)
		{
			if (bar.TryFindButton(Interface.Map.CMapModeButtons.Name(number)) is not { } button)
			{
				continue;
			}
			int pressed = number;
			button.Pressed += () => ModeButtonPressed?.Invoke(pressed);
			if (ModeButtonsTakeRightClicks)
			{
				button.RightPressed += () => ModeButtonRightPressed?.Invoke(pressed, button.GetGlobalRect());
			}
			string tooltip = _context.Localisation.Localise(Interface.Map.CMapModeButtons.TooltipKey(number));
			if (ModeButtonHint?.Invoke(number) is { Length: > 0 } hint)
			{
				tooltip += "\n" + hint;
			}
			button.Tooltip = () => new Interface.Tooltips.CTooltip { Text = tooltip };
			_modeButtons[number - 1] = button;
		}
		if (bar.TryFindButton("button_goto") is { } goTo)
		{
			goTo.Pressed += () => GotoPressed?.Invoke();
		}
		if (bar.TryFindButton(ZoomInName) is { } zoomIn)
		{
			zoomIn.Pressed += () => ZoomInPressed?.Invoke();
		}
		if (bar.TryFindButton(ZoomOutName) is { } zoomOut)
		{
			zoomOut.Pressed += () => ZoomOutPressed?.Invoke();
		}
		if (bar.TryFindButton(ModifiersButtonName) is { } modifiers)
		{
			modifiers.Pressed += () => ModifiersPressed?.Invoke();
			modifiers.Tooltip = () => new Interface.Tooltips.CTooltip
			{
				Text = _context.Localisation.Localise(Interface.Screens.CStrategicEffectsText.ButtonTooltip),
			};
		}
		if (bar.TryFindButton(Interface.Screens.CVictoryWindowText.ButtonName) is { } goals)
		{
			goals.Pressed += () => GoalsPressed?.Invoke();
			goals.Tooltip = () => new Interface.Tooltips.CTooltip
			{
				Text = _context.Localisation.Localise(Interface.Screens.CVictoryWindowText.ButtonTooltip),
			};
		}
		_log = bar.FindWindow("messagelog_window");
		_list = _log?.FindListBox("messagelog");
		foreach ((string box, EMessageCategory category) in Boxes)
		{
			// The category as the player's settings have it, whether its box is found or not.
			Log.SetHidden(category, !Filter.Shown(category));
			if (_log?.TryFindButton(box) is { } shown)
			{
				shown.Checked = Filter.Ticked(category);
				shown.Pressed += () =>
				{
					// The original asks each box each frame and changes a number only where the two disagree.
					if (!Filter.BoxSet(category, shown.Checked))
					{
						return;
					}
					Log.SetHidden(category, !Filter.Shown(category));
					Refill();
					CategoriesChanged?.Invoke(Filter.Values);
				};
				// The original answers for the boxes by name, the message settings' tabs' names (ingamemenu.md, section 4).
				if (CMessageSettingsText.TabTooltip(_context.Localisation.Localise, box) is { } tooltip)
				{
					shown.Tooltip = () => new Interface.Tooltips.CTooltip { Text = tooltip };
				}
			}
		}
		if (_log?.TryFindButton("closebutton") is { } close)
		{
			close.Pressed += () => SetOpen(false);
		}
		_open = bar.TryFindButton("OPENbutton");
		if (_open is not null)
		{
			_open.Pressed += () => SetOpen(true);
		}
		if (!MapOnly)
		{
			SetOpen(true);
		}
	}

	/// <summary>A message of a type that is logged.</summary>
	public void Add(CMessage message)
	{
		Log.Add(message);
		// Ours: the rows are made again once a frame however many messages it brought, where each made them all again -
		// fifty units detached together were fifty lists of a hundred rows. What the list ends as is the same.
		_stale = true;
	}

	private bool _stale;

	private static readonly int FrameSection = Debug.CFrameSections.Register("message log");

	public override void _Process(double delta)
	{
		if (_stale)
		{
			var started = Debug.CFrameSections.Start();
			Refill();
			Debug.CFrameSections.Stop(FrameSection, started);
		}
	}

	/// <summary>The rows in the list, oldest first, each with the message and the text it was made for.</summary>
	private List<(CMessage Message, string Text, CGuiWindow Window)> _made = new();

	/// <summary>Ours: the open button shows only while the log is shut, which was not read.</summary>
	private void SetOpen(bool open)
	{
		if (_log is not null)
		{
			_log.Visible = open;
		}
		if (_open is not null)
		{
			_open.Visible = !open;
		}
	}

	/// <summary>
	/// The list made as the log's rows now are. A row that is still there is kept and only moved, as the original adds a
	/// message's rows at the end and takes one off the front: made again whole, a full log cost its hundred rows a message
	/// (<c>docs/performance.md</c>, section 41).
	/// </summary>
	private void Refill()
	{
		_stale = false;
		if (_list is null)
		{
			return;
		}
		var made = new List<(CMessage Message, string Text, CGuiWindow Window)>(Log.Rows.Count);
		int from = 0;
		foreach ((CMessage message, string text) in Log.Rows)
		{
			// The rows keep their order, so what is still there is found further on in the old list or not at all.
			int kept = _made.FindIndex(from, row => ReferenceEquals(row.Message, message) && row.Text == text);
			if (kept >= 0)
			{
				made.Add(_made[kept]);
				from = kept + 1;
				continue;
			}
			if (CGuiWindow.CreateEntry(_context, RowName) is not { } row)
			{
				break;
			}
			if (row.TryFindButton("messagelogbutton") is { } button)
			{
				button.SetText(text);
				CMessage pressed = message;
				button.Pressed += () => RowPressed?.Invoke(pressed);
				button.RightPressed += () => RowRightPressed?.Invoke(pressed);
			}
			CWikiClicks.Mark(row, () => WikiPage?.Invoke(message));
			made.Add((message, text, row));
		}
		_made = made;
		_list.Arrange(made.ConvertAll(row => (Control)row.Window));
		_list.ShowLast();
	}
}
