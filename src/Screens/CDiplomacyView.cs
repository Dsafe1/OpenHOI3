using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Diplomacy;
using OpenHOI3.Sim.Events;
using OpenHOI3.Sim.Script;
using OpenHOI3.Sim.Wars;

namespace OpenHOI3.Screens;

/// <summary>
/// The diplomacy screen, <c>country_diplomacy</c>: the country list with its tabs and sorts, the
/// alignment triangle's markers and the faction boxes, the chosen country's panel, and the decision
/// list. See <c>docs/mechanics/diplomacyscreen.md</c>, and <c>docs/mechanics/events.md</c>, section 12,
/// for the decisions.
/// </summary>
public sealed partial class CDiplomacyView : CCountryView
{
	private const string DecisionListName = "decisions_listbox";
	private const string RequestPosition = "diplo_request_pos";
	private CGuiButton? _automateTrade;

	/// <summary>The sort buttons, each with what it sorts by.</summary>
	private static readonly (string Name, EDiplomacySort Sort)[] SortButtons =
	{
		("sortby_name_button", EDiplomacySort.Name),
		("sortby_threat_button", EDiplomacySort.Threat),
		("sortby_energy_button", EDiplomacySort.Energy),
		("sortby_metal_button", EDiplomacySort.Metal),
		("sortby_raremet_button", EDiplomacySort.RareMaterials),
		("sortby_oil_button", EDiplomacySort.CrudeOil),
		("sortby_supplies_button", EDiplomacySort.Supplies),
		("sortby_fuel_button", EDiplomacySort.Fuel),
		("sortby_money_button", EDiplomacySort.Money),
	};

	private readonly List<CDecisionEntry> _decisions = new();
	private readonly List<CDecisionGroupEntry> _decisionGroups = new();
	private readonly Dictionary<(bool IsQuietGroup, string Id), bool> _collapsedGroups = new(CGroupKeyComparer.Instance);
	private readonly Dictionary<string, (bool Quiet, long ExecutedAtPost, long PostedAtMs)> _askedQuiet = new(StringComparer.Ordinal);
	private readonly HashSet<string> _offeredQuiet = new(StringComparer.Ordinal);
	private CCountryTag? _decisionsPlayer;
	private long _decisionsExecuted = long.MinValue;

	/// <summary>How long the decision list stands still after a decision taken or another order, before it is made again.</summary>
	private const long DecisionsDelayMs = 2000;

	/// <summary>When the list next asks what is offered, on the machine's own clock; null where nothing waits.</summary>
	private long? _decisionsDueMs;

	/// <summary>
	/// How long, at the least, a tick asked of a game this one follows stands before it is given up for what the game
	/// has (<see cref="EffectiveQuiet"/>): there the order comes back from the host among everybody's, and nothing says
	/// which of the orders run since was it.
	/// </summary>
	private const long RemoteQuietExpiryMs = 2000;

	/// <summary>The decisions the list was last made from, each taken or not as it then was.</summary>
	private List<CDecisionOffer> _offered = new();
	private CGuiListBox? _decisionList;

	// The actions towards the chosen country, and the request dialog one of them opened.
	private readonly List<CDiplomacyActionEntry> _actions = new();
	private CGuiListBox? _actionList;
	/// <summary>Closes the request window one of the rows opened, where one is open.</summary>
	private Action? _request;

	// The country list: who it holds, and its rows in the order last made.
	private readonly List<CCountry> _countries = new();
	/// <summary>The countries' rows that are made (<see cref="MakeRows"/>), and every country in the order the list has them.</summary>
	private readonly List<CDiplomacyCountryEntry> _rows = new();
	private readonly List<CCountry> _listed = new();
	private CGuiListBox? _countryList;
	private bool _sortFlag;

	/// <summary>The rows made so far, kept from one filling to the next, and each row's window with its nation's name, for the search.</summary>
	private readonly Dictionary<CCountry, CDiplomacyCountryEntry> _made = new();
	private readonly Dictionary<Control, string> _rowNames = new();

	// Ours, where a mod declares them: a search over the list, and its filters in a window of their own.
	private const string SearchName = "openhoi_diplomacy_search";
	private const string FiltersName = "openhoi_diplomacy_filters";
	private const string FactionFilterName = "openhoi_diplomacy_filter_faction";
	private CNationSearch? _search;
	private CGuiWindow? _filters;

	// The triangle.
	private CGuiWindow? _alignment;
	private CGuiButtonType? _markerType;
	private Vector2 _origin;
	private readonly List<(CCountry Country, CGuiButton Marker)> _markers = new();
	private long _nextMarkers = long.MinValue;

	/// <summary>The hour the action list was last made for.</summary>
	private long _actionsHour = long.MinValue;
	private long _rowsHour = long.MinValue;

	/// <summary>Frames left in which the action list is made again, after a request is closed.</summary>
	private int _remakeFrames;
	private readonly List<CFactionBox> _factionBoxes = new();

	// The panel.
	private CCountry _chosen = null!;

	public override CCountry? ChosenCountry => _chosen;
	private CGuiWindow? _info;
	private CGuiListBox? _statusList;
	private List<string> _statusShown = new();

	/// <summary>How many commands had run, and which country was chosen, when the status lines were last worked out.</summary>
	private long _statusExecuted = -1;
	private CCountry? _statusChosen;

	/// <summary>The same for the war goals' two boxes.</summary>
	private long _goalsExecuted = -1;
	private CCountry? _goalsChosen;
	private CGuiWindow? _relationWindow;
	private CGuiListBox? _relationList;
	private bool _relationFlag = true;
	private bool _nameFlag;
	private CGuiWindow? _goalWindow;
	private List<CWarGoal> _goalsByShown = new(), _goalsAtShown = new();
	private List<CDriftRow> _driftShown = new();
	private CGuiListBox? _driftList;
	private CGuiIcon? _flag;
	private CGuiIcon? _threatFlag;
	private CCountry? _flagShown;
	private CCountry? _threatFlagShown;

	protected override string WindowName => "country_diplomacy";
	protected override string TopColourName => "topcolor_diplomacy";

	protected override Sim.Settings.EAutomation? AutomationArea => Sim.Settings.EAutomation.Diplomacy;

	/// <summary>The AI running diplomacy greys the decisions and the actions alone; the country list stays usable.</summary>
	protected override void ApplyAutomation(Sim.Settings.CPlayerAutomation automation)
	{
		bool ai = automation.Has(Sim.Settings.EAutomation.Diplomacy);
		Grey(_decisionList, ai);
		Grey(_actionList, ai);
	}

	/// <summary>The province selected on the map, or 0: opening the screen chooses its owner.</summary>
	public Func<int>? SelectedProvince { get; set; }

	private CGameState State => Simulation.State;
	private bool DecisionGroupingEnabled => State.Rules.Enhanced
		&& Context.Types.FindWindow(CDecisionGroupText.WindowName) is not null;

	private string Localise(string key) => Context.Localisation.Localise(key);

	protected override void Build(CGuiWindow window)
	{
		_chosen = Player;
		_decisionList = window.FindListBox(DecisionListName);
		// The picture of a custom game's own controls, which the file lays under the decisions; the original hides it in any other game.
		if (window.TryFindIcon("cgm_diplo_bg") is { } customGamePanel)
		{
			customGamePanel.Visible = false;
		}
		_actionList = window.FindListBox("diploaction_list");
		_countryList = window.FindListBox("country_listbox");
		_driftList = window.FindListBox("drift_list");

		// Automate Trade: a command here, where the original writes its local player's own flag (trade.md, section 12).
		_automateTrade = window.TryFindButton("trade_automate_checkbox");
		if (_automateTrade is not null)
		{
			_automateTrade.Pressed += () => Simulation.Post(new CSetAutomateTradeCommand(Player.Tag,
				!State.AutomateTrade.Contains(Player.Tag)));
		}

		_alignment = window.FindWindow("alignment");
		BuildSearch(window);
		if (_alignment is not null)
		{
			Tab("majors_button", "majors", () => CDiplomacyLists.Majors(State));
			Tab("neighbours_button", "neighbours", () => CDiplomacyLists.Neighbours(State, Player));
			Tab("unaligned_button", "unaligned", () => CDiplomacyLists.Unaligned(State));
			Tab("self_button", "self", () => new List<CCountry> { _chosen });
			Tab("all_button", AllFilter, () => CDiplomacyLists.All(State));
		}
		foreach ((string name, EDiplomacySort sort) in SortButtons)
		{
			if (window.FindButton(name) is { } button)
			{
				EDiplomacySort pressed = sort;
				button.Pressed += () => Sort(pressed);
			}
		}
		_markerType = Context.Types.Find("alignment_button") as CGuiButtonType;
		_origin = Named("alignment_origo");

		BuildFactionButtons(window);
		BuildContinentButtons(window);
		BuildFactionBoxes(window);
		BuildPanel(window);
	}

	/// <summary>
	/// Ours, where a mod declares them (diplomacyscreen.md, section 3.5): the search over the list, put into the screen's
	/// window, and the window its filters stand in, which a key of the search's opens and a filter pressed, or its own key, shuts.
	/// </summary>
	private void BuildSearch(CGuiWindow window)
	{
		_search = CNationSearch.Create(Context, window, SearchName);
		if (_search is null)
		{
			return;
		}
		_search.Changed += () => _search.Narrow(_countryList, _rowNames);
		if (_search.Filters is not { } opener || CGuiWindow.CreateDeclared(Context, FiltersName) is not { } filters)
		{
			return;
		}
		_filters = filters;
		window.AddChild(filters);
		filters.ShowQuietly(false);
		opener.Pressed += () =>
		{
			filters.ShowAgain();
			filters.MoveToFront();
		};
		if (filters.TryFindButton("close") is { } close)
		{
			close.Pressed += filters.HideGoing;
		}
		filters.PutAwayBy(filters.HideGoing);
	}

	/// <summary>A tab, from the filters' window where a mod has one: the list emptied and filled, its rows made, and the markers.</summary>
	private void Tab(string name, string filter, Func<List<CCountry>> fill)
	{
		if ((_filters?.TryFindButton(name) ?? _alignment?.FindButton(name)) is { } button)
		{
			Lists(button, filter);
			button.Pressed += () => Fill(fill());
		}
	}

	/// <summary>The buttons that each fill the country list with countries of their own: a tab, a continent, a faction's.</summary>
	private readonly List<(CGuiButton Button, string Filter)> _listers = new();

	/// <summary>The filter that leaves every country in the list.</summary>
	private const string AllFilter = "all";

	/// <summary>
	/// Ours: the button the list was last filled by marked the chosen one of them, and what it fills the list with told as the fact
	/// <c>filter</c> - two buttons may fill it with one faction. Nothing of the original's shows it; a mod's look may
	/// (<see cref="CGuiButton.Chosen"/>).
	/// </summary>
	private void Lists(CGuiButton lister, string filter)
	{
		_listers.Add((lister, filter));
		lister.Pressed += () =>
		{
			MarkLister(filter);
			_filters?.HideGoing();
		};
	}

	private void MarkLister(string filter)
	{
		foreach ((CGuiButton button, string of) in _listers)
		{
			button.Chosen = of == filter;
		}
		Window?.Publish("filter", filter);
	}

	/// <summary>A faction's button for each faction, listing its members by name.</summary>
	private void BuildFactionButtons(CGuiWindow window)
	{
		Vector2 at = Named("diplomacy_sort_faction_start");
		Vector2 step = Named("diplomacy_sort_faction_offset");
		foreach (CIdeologyGroup group in State.IdeologyGroups.Where(group => group.Faction.Length > 0))
		{
			if (_filters is not null && AddFactionFilter(group))
			{
				continue;
			}
			if (CGuiWindow.CreateEntry(Context, "diplomacy_faction_sort_window") is not { } sorter)
			{
				continue;
			}
			window.AddBeside(sorter, "diplomacy_sort_faction_start");
			sorter.MoveTo(at);
			at += step;
			CIdeologyGroup faction = group;
			CGuiButton? button = sorter.FindButton(CFactionBox.BigSymbolName);
			if (button is not null)
			{
				button.SetSprite("GFX_sort_" + faction.Faction);
				button.SetText(Localise(faction.Faction));
				button.Tooltip = () => CDiplomacyTooltips.Faction(Localise, faction);
			}
			// The click is the window's faction_symbol_button's where it has one, else the big button's: one glue for
			// these windows and the faction boxes (CFactionBox).
			if ((sorter.TryFindButton("faction_symbol_button") ?? button) is { } lister)
			{
				Lists(lister, faction.Faction);
				lister.Pressed += () => Fill(CDiplomacyLists.FactionMembers(State, faction.Faction));
			}
		}
	}

	/// <summary>
	/// A faction's filter in the filters' window, from the mod's own row <c>openhoi_diplomacy_filter_faction</c>: the screen's
	/// window for it has in BlackICE a button with no font, which draws nothing and takes no press.
	/// </summary>
	private bool AddFactionFilter(CIdeologyGroup faction)
	{
		if (CGuiWindow.CreateDeclared(Context, FactionFilterName) is not { } row || row.FindButton("faction") is not { } button)
		{
			return false;
		}
		_filters!.AddBeside(row, "diplomacy_sort_faction_start");
		button.SetText(Localise(faction.Faction));
		button.Tooltip = () => CDiplomacyTooltips.Faction(Localise, faction);
		Lists(button, faction.Faction);
		button.Pressed += () => Fill(CDiplomacyLists.FactionMembers(State, faction.Faction));
		return true;
	}

	/// <summary>A continent's button for each continent but the lake and Greenland, listing the countries whose capital is on it.</summary>
	private void BuildContinentButtons(CGuiWindow window)
	{
		if (Context.Types.Find("continent_button") is not CGuiButtonType type)
		{
			return;
		}
		List<string> continents = CDiplomacyLists.ListedContinents(State).ToList();
		// The file's names are the wrong way round: the offset is the first place and the start the step.
		Vector2 first = Named("continent_offset");
		Vector2 step = Named("continent_start");
		Vector2 end = Named("continent_end");
		List<(int X, int Y)> places = CDiplomacyScreenText.ContinentPlaces(continents.Count,
			((int)first.X, (int)first.Y), ((int)step.X, (int)step.Y), ((int)end.X, (int)end.Y));
		for (int i = 0; i < continents.Count; i++)
		{
			var button = new CGuiButton();
			button.Initialise(type, Context);
			button.Name = "cont_button_" + i;
			(_filters ?? window).AddBeside(button, "continent_offset");
			PutAt(button, places[i].X, places[i].Y);
			string continent = continents[i];
			button.SetText(Localise(continent));
			Lists(button, continent);
			button.Pressed += () => Fill(CDiplomacyLists.OnContinent(State, continent));
		}
	}

	/// <summary>A box for each faction, one under another.</summary>
	private void BuildFactionBoxes(CGuiWindow window)
	{
		Vector2 at = Named("faction_start");
		Vector2 step = Named("faction_offset");
		foreach (CIdeologyGroup group in State.IdeologyGroups.Where(group => group.Faction.Length > 0))
		{
			if (CFactionBox.Create(Context, State, group) is not { } box)
			{
				continue;
			}
			window.AddBeside(box.Window, "faction_start");
			box.Window.MoveTo(at);
			at += step;
			box.Chosen += Choose;
			if (box.Lister is { } boxLister)
			{
				Lists(boxLister, group.Faction);
			}
			box.Listed += faction => Fill(CDiplomacyLists.FactionMembers(State, faction.Faction));
			_factionBoxes.Add(box);
		}
	}

	private void BuildPanel(CGuiWindow window)
	{
		_info = window.FindWindow("country_info");
		if (_info is null)
		{
			return;
		}
		_flag = _info.FindIcon("country_flag");
		_threatFlag = _info.FindIcon("highest_threat_flag");
		// An enhanced game's Alt and a click on a flag: its country's page (wiki.md, section 1).
		CWikiClicks.Mark(_flag, () => CWikiTargets.Country(_flagShown?.Tag));
		CWikiClicks.Mark(_threatFlag, () => CWikiTargets.Country(_threatFlagShown?.Tag));
		_statusList = _info.FindListBox("diplostatus_list");
		_goalWindow = _info.FindWindow("goal_list_window");
		_relationWindow = _info.FindWindow("relation_list_window");
		if (_relationWindow is not null)
		{
			_relationList = _relationWindow.FindListBox("domestictext_relationlist");
			if (_relationWindow.FindButton("sortby_relation_button") is { } byRelation)
			{
				byRelation.Pressed += () =>
				{
					_relationFlag = !_relationFlag;
					FillRelations(byName: false);
				};
			}
			if (_relationWindow.FindButton("sortby_nation_button") is { } byName)
			{
				byName.Pressed += () =>
				{
					_nameFlag = !_nameFlag;
					FillRelations(byName: true);
				};
			}
		}
		if (_info.FindButton("toggle_diploview_button_country") is { } info)
		{
			info.Pressed += ShowInfo;
		}
		if (_info.FindButton("toggle_diploview_button_relation") is { } relations)
		{
			relations.Pressed += () =>
			{
				HidePanels();
				FillRelations(byName: false);
				SetVisible(_relationWindow, true);
				MarkPanel(relations);
			};
		}
		if (_info.FindButton("toggle_diploview_button_goals") is { } goals)
		{
			goals.Pressed += () =>
			{
				HidePanels();
				SetVisible(_goalWindow, true);
				MarkPanel(goals);
			};
		}

		Tooltip("highest_threat_flag", () => CDiplomacyTooltips.HighestThreat(Localise, State, _chosen));
		Tooltip("label_highest_threat_value", () => CDiplomacyTooltips.HighestThreat(Localise, State, _chosen));
		Tooltip("label_highest_threat", () => CDiplomacyTooltips.HighestThreat(Localise, State, _chosen));
		Tooltip("label_neutrality_value", () => CDiplomacyTooltips.Neutrality(Localise, _chosen));
		Tooltip("label_our_neutrality_value", () => CDiplomacyTooltips.OurNeutrality(Localise, State, _chosen, Player));
		if (_info.TryFindIcon("surrender_progress") is { } surrender)
		{
			surrender.PassiveTooltip = () => CDiplomacyTooltips.Surrender(Localise, State, _chosen, Player);
		}
	}

	private void Tooltip(string name, Func<CTooltip> tooltip)
	{
		if (_info?.TryFindElement(name) is { } element)
		{
			element.Tooltip = tooltip;
		}
	}

	/// <summary>A country to open on, in the place of the selected province's owner; taken as the screen opens.</summary>
	private CCountry? _openOn;

	/// <summary>
	/// Ours: the screen on a country - a province's owner the right button asked for (CSession): chosen at once where the
	/// screen is open, else as it opens.
	/// </summary>
	public void ShowCountry(CCountry country)
	{
		if (IsOpen)
		{
			Choose(country);
			ShowRowOfChosen();
			return;
		}
		_openOn = country;
	}

	protected override void Opened()
	{
		bool onAnother = _openOn is not null;
		if (_openOn is { } asked)
		{
			_chosen = asked;
			_openOn = null;
		}
		else if (SelectedProvince?.Invoke() is > 0 and var province
			&& State.Country(State.Province(province).Owner) is { } owner)
		{
			_chosen = owner;
			onAnother = true;
		}
		if (_countries.Count == 0)
		{
			MarkLister(AllFilter);
			Fill(CDiplomacyLists.All(State));
		}
		else
		{
			MakeMarkers();
		}
		foreach (CFactionBox box in _factionBoxes)
		{
			box.Refresh();
		}
		ShowChosen();
		FillDecisions();
		if (onAnother)
		{
			ShowRowOfChosen();
		}
	}

	/// <summary>
	/// Ours, in a list a mod declares: opened on a country - the one selected on the map, or asked for - the list is moved to
	/// that country's row.
	/// </summary>
	private void ShowRowOfChosen()
	{
		if (Window is not { IsDeclared: true } || _countryList is null)
		{
			return;
		}
		int at = _listed.IndexOf(_chosen);
		if (at >= 0)
		{
			_countryList.ScrollTo(System.Math.Max(0, at - _countryList.Rows / 2));
		}
	}

	/// <summary>Which countries own a province, as <see cref="CRelations.Owning"/> gave it when so many commands had run.</summary>
	private bool[]? _owns;
	private long _ownsExecuted;

	protected override void Refresh()
	{
		if (_automateTrade is not null)
		{
			_automateTrade.Checked = State.AutomateTrade.Contains(Player.Tag);
		}
		foreach (CFactionBox box in _factionBoxes)
		{
			box.Refresh(Simulation.Executed);
		}
		long now = State.TotalHours;
		if (now > _nextMarkers)
		{
			MakeMarkers();
			_nextMarkers = now + State.Defines[CAlignment.Section, CAlignment.Interval].Raw / 1000 * 24;
		}

		// A row whose country owns no province any more is taken off the list. Who owns any is a walk of every province,
		// made again only where a command has run since (docs/performance.md, section 14).
		if (_owns is null || _ownsExecuted != Simulation.Executed)
		{
			_owns = CRelations.Owning(State);
			_ownsExecuted = Simulation.Executed;
		}
		bool[] owns = _owns;
		if (_countries.RemoveAll(country => !owns[country.Index]) > 0)
		{
			MakeRows(_countries);
			MakeMarkers();
		}
		bool again = now != _rowsHour && State.Rules.Has(Sim.Rules.EFix.FreshScreens);
		_rowsHour = now;
		foreach (CDiplomacyCountryEntry row in _rows)
		{
			if (again)
			{
				row.WriteAgain();
			}
			if (row.Window.IsVisibleInTree())
			{
				row.Refresh();
			}
		}

		FillPanel();
		// The original's view is refreshed by every diplomatic change; here the list is made again each hour, and
		// for a few frames after a request closes, while the command it posted is run.
		if (now != _actionsHour || _remakeFrames > 0)
		{
			_actionsHour = now;
			_remakeFrames = System.Math.Max(_remakeFrames - 1, 0);
			MakeActions();
		}
		foreach (CDiplomacyActionEntry row in _actions)
		{
			row.Refresh();
		}
		// An enhanced game's fix fresh_screens: each hour, and a moment after an order has run, the list is made again where
		// the decisions offered are others, or one may now be taken that might not - the original's rows only ever grey,
		// until the screen is opened again.
		bool grouped = DecisionGroupingEnabled;
		if (grouped && _decisionsPlayer != Player.Tag)
		{
			FillDecisions();
		}
		else
		{
			bool commandsRan = Simulation.Executed != _decisionsExecuted;
			if (commandsRan)
			{
				_decisionsExecuted = Simulation.Executed;
			}
			// An order runs while the clock stands too: a decision taken, or an event answered, changes what is offered.
			// The list then stands still for DecisionsDelayMs, begun again by every decision taken, so that no row moves
			// under the pointer of a player taking several; an hour that turns meanwhile waits with it. Only with that
			// fix: without it the list is the one the screen opened with, as the original's, whatever is folded or
			// ticked in it.
			bool checkOffer = false;
			if (State.Rules.Has(Sim.Rules.EFix.FreshScreens))
			{
				long nowMs = System.Environment.TickCount64;
				if (commandsRan && !again)
				{
					_decisionsDueMs ??= nowMs + DecisionsDelayMs;
				}
				checkOffer = _decisionsDueMs is { } due ? nowMs >= due : again;
				if (checkOffer)
				{
					_decisionsDueMs = null;
				}
			}
			if (checkOffer && !CDecisions.SameOffer(_offered, CDecisions.Offered(State, Player.Tag)))
			{
				FillDecisions(keepScroll: true);
			}
			else if (grouped && !CDecisionGrouping.SameQuietState(_offered, _offeredQuiet, EffectiveQuiet()))
			{
				FillDecisions(keepScroll: true, keepOffer: true);
			}
		}
		foreach (CDecisionEntry row in _decisions)
		{
			row.Refresh();
		}
	}

	protected override void Closing()
	{
		base.Closing();
		if (_search?.Clear() == true)
		{
			_search.Narrow(_countryList, _rowNames);
		}
		_filters?.ShowQuietly(false);
		_askedQuiet.Clear();
		_request?.Invoke();
	}

	/// <summary>The country list filled anew: its rows in its order, and the markers.</summary>
	private void Fill(List<CCountry> countries)
	{
		_countries.Clear();
		_countries.AddRange(countries);
		MakeRows(_countries);
		MakeMarkers();
	}

	/// <summary>A sort button: the shared flag turned over, the rows made again in that order - the list stays as it was.</summary>
	private void Sort(EDiplomacySort sort)
	{
		_sortFlag = !_sortFlag;
		MakeRows(CDiplomacyLists.Sorted(State, Player, _countries, sort, _sortFlag));
	}

	/// <summary>
	/// The list made of these countries' rows, at its top as the original's emptied and filled again is. A row the list already
	/// holds is taken again, written as if made, and only given its new place (ours): made anew, the 130 rows of every
	/// country stalled each sort and each filter. In a list a mod declares the first filling makes only the rows that show, the others as they are
	/// scrolled to (ours): all of them were 60 ms and more of the page's first opening.
	/// </summary>
	private void MakeRows(IReadOnlyList<CCountry> countries)
	{
		if (_countryList is null)
		{
			_rows.Clear();
			return;
		}
		_listed.Clear();
		_listed.AddRange(countries);
		if (_made.Count == 0 && Window is { IsDeclared: true } && countries.Count > 0 && Row(countries[0]) is { } first)
		{
			_countryList.Fill(() =>
			{
				_countryList.Clear();
				_countryList.Add(first.Window);
				float height = first.Window.Size.Y;
				foreach (CCountry country in countries.Skip(1))
				{
					_countryList.AddLater(height, () => Row(country)?.Window, first.Window);
				}
			});
			_countryList.ScrollTo(0);
			_search?.Narrow(_countryList, _rowNames);
			return;
		}
		_countryList.MakeAll();
		_rows.Clear();
		var windows = new List<Control>(countries.Count);
		var listed = new HashSet<CCountry>(countries);
		foreach (CCountry gone in _made.Keys.Where(country => !listed.Contains(country)).ToList())
		{
			_rowNames.Remove(_made[gone].Window);
			_made.Remove(gone);
		}
		foreach (CCountry country in countries)
		{
			if (_made.TryGetValue(country, out CDiplomacyCountryEntry? row))
			{
				row.Renew();
			}
			if (Row(country) is { } listing)
			{
				windows.Add(listing.Window);
			}
		}
		_countryList.Arrange(windows);
		_countryList.ScrollTo(0);
		_countryList.Relayout();
		_search?.Narrow(_countryList, _rowNames);
	}

	/// <summary>A country's row, made where it has none, and listed; null where the files declare none.</summary>
	private CDiplomacyCountryEntry? Row(CCountry country)
	{
		if (!_made.TryGetValue(country, out CDiplomacyCountryEntry? row))
		{
			row = CDiplomacyCountryEntry.Create(Context, country, Player);
			if (row is null)
			{
				return null;
			}
			row.Chosen += Choose;
			_made[country] = row;
		}
		row.Mark(country == _chosen);
		_rows.Add(row);
		_rowNames[row.Window] = country.Name;
		return row;
	}

	/// <summary>A marker for each country of the list but the chosen one, and then the chosen one's, made last.</summary>
	private void MakeMarkers()
	{
		foreach ((CCountry _, CGuiButton marker) in _markers)
		{
			marker.QueueFree();
		}
		_markers.Clear();
		if (_alignment is null || _markerType is null)
		{
			return;
		}
		foreach (CCountry country in _countries)
		{
			if (country != _chosen)
			{
				AddMarker(country);
			}
		}
		AddMarker(_chosen);
	}

	private void AddMarker(CCountry country)
	{
		var marker = new CGuiButton();
		marker.Initialise(_markerType!, Context);
		marker.Name = country.Tag.Value + "_aligner";
		(int fromX, int fromY) = CDiplomacyScreenText.MarkerPosition(0, 0, country);
		_alignment!.AddBeside(marker, "alignment_origo", new Vector2(fromX, fromY));
		marker.SetCountry(country);
		marker.Chosen = country == _chosen;
		(int x, int y) = CDiplomacyScreenText.MarkerPosition((int)_origin.X, (int)_origin.Y, country);
		PutAt(marker, x, y);
		marker.Pressed += () => Choose(country);
		marker.Tooltip = () => CDriftTooltip.For(Localise, State, country);
		_markers.Add((country, marker));
	}

	/// <summary>A country chosen: its marker brought to the front, the drift list made again, the panel filled and back to Info.</summary>
	private void Choose(CCountry country)
	{
		_chosen = country;
		foreach ((CCountry marked, CGuiButton marker) in _markers)
		{
			marker.Chosen = marked == country;
			if (marked == country)
			{
				marker.MoveToFront();
			}
		}
		ShowChosen();
	}

	private void ShowChosen()
	{
		foreach (CDiplomacyCountryEntry row in _rows)
		{
			row.Mark(row.Country == _chosen);
		}
		foreach (CFactionBox box in _factionBoxes)
		{
			box.Mark(_chosen);
		}
		FillPanel();
		ShowInfo();
		MakeActions();
	}

	/// <summary>
	/// The action list for the chosen country, made again only where its rows have changed - each row's
	/// kind, countries and value - so that it keeps its scroll.
	/// </summary>
	private void MakeActions()
	{
		if (_actionList is null)
		{
			return;
		}
		List<Sim.Agreements.COffer> rows = CDiplomacyActions.Rows(State, Player, _chosen);
		bool same = rows.Count == _actions.Count && rows.Select((row, i) => (row, shown: _actions[i].Offer))
			.All(pair => pair.row.Kind == pair.shown.Kind && pair.row.Actor == pair.shown.Actor
				&& pair.row.Recipient == pair.shown.Recipient && pair.row.Value == pair.shown.Value);
		if (same)
		{
			return;
		}
		_actions.Clear();
		// The original puts the action list's scrollbar back where it was (docs/mechanics/interface.md, section 2).
		_actionList.ClearKeepingPlace();
		foreach (Sim.Agreements.COffer offer in rows)
		{
			if (CDiplomacyActionEntry.Create(Context, () => State, offer) is { } row)
			{
				row.Chosen += OpenRequest;
				_actions.Add(row);
				_actionList.Add(row.Window);
			}
		}
		_actionList.Relayout();
	}

	/// <summary>A row pressed: its request dialog, in place of any other; closing it makes the list again.</summary>
	private void OpenRequest(Sim.Agreements.COffer offer)
	{
		_request?.Invoke();
		Control window;
		Action close;
		Func<CGuiWindow?> made;
		if (offer.Kind == Sim.Agreements.EOfferKind.Trade)
		{
			// Trade has a window of its own, with a slider for each good.
			var trade = new CTradeRequestDialog();
			trade.Setup(Context, Simulation, offer);
			trade.Closed += () => Closed(trade.Close);
			(window, close, made) = (trade, trade.Close, () => trade.Window);
		}
		else if (offer.Kind == Sim.Agreements.EOfferKind.Expedition)
		{
			var expedition = new CExpeditionDialog();
			expedition.Setup(Context, Simulation, offer, Player);
			expedition.Closed += () => Closed(expedition.Close);
			(window, close, made) = (expedition, expedition.Close, () => expedition.Window);
		}
		else if (offer.Kind == Sim.Agreements.EOfferKind.Licence)
		{
			var licence = new CLicenceDialog();
			licence.Setup(Context, Simulation, offer);
			licence.Closed += () => Closed(licence.Close);
			(window, close, made) = (licence, licence.Close, () => licence.Window);
		}
		else if (offer.Kind is Sim.Agreements.EOfferKind.DeclareWar or Sim.Agreements.EOfferKind.AddWarGoal)
		{
			// Both declarations and an added goal choose their goal in the declare-war dialog (war.md, section 10).
			var war = new CWarGoalDialog();
			war.Setup(Context, Simulation, offer);
			war.Closed += () => Closed(war.Close);
			(window, close, made) = (war, war.Close, () => war.Window);
		}
		else if (offer.Kind == Sim.Agreements.EOfferKind.ShareTechnology && offer.Value)
		{
			// Sharing chooses its theory in a window of its own; stopping is the plain dialog.
			var share = new CShareTechnologyDialog();
			share.Setup(Context, Simulation, offer);
			share.Closed += () => Closed(share.Close);
			(window, close, made) = (share, share.Close, () => share.Window);
		}
		else
		{
			var dialog = new CDiplomacyRequestDialog();
			dialog.Setup(Context, Simulation, offer);
			dialog.Closed += () => Closed(dialog.Close);
			(window, close, made) = (dialog, dialog.Close, () => dialog.Window);
		}
		_request = close;
		AddChild(window);
		// It stands at the screen's middle and diplo_request_pos from it, not where its own file puts it.
		if (made() is { } placed)
		{
			placed.Position = GetViewportRect().Size / 2f + Named(RequestPosition);
		}

		void Closed(Action closing)
		{
			if (_request == closing)
			{
				_request = null;
			}
			MakeActions();
			_remakeFrames = 3;
		}
	}

	/// <summary>The Info view: the relation and goal windows hidden, the status list shown.</summary>
	private void ShowInfo()
	{
		HidePanels();
		SetVisible(_statusList, true);
		MarkPanel(_info?.TryFindButton("toggle_diploview_button_country"));
	}

	/// <summary>Ours, for a mod's look: the button of the panel's part that is shown marked the chosen of the three.</summary>
	private void MarkPanel(CGuiButton? shown)
	{
		foreach (string name in PanelButtons)
		{
			if (_info?.TryFindButton(name) is { } button)
			{
				button.Chosen = button == shown;
			}
		}
	}

	private static readonly string[] PanelButtons =
		{ "toggle_diploview_button_country", "toggle_diploview_button_relation", "toggle_diploview_button_goals" };

	private void HidePanels()
	{
		SetVisible(_relationWindow, false);
		SetVisible(_goalWindow, false);
		SetVisible(_statusList, false);
	}

	private static void SetVisible(Control? control, bool visible)
	{
		if (control is not null)
		{
			CGuiObject.Show(control, visible);
		}
	}

	/// <summary>The chosen country's panel, every frame.</summary>
	private void FillPanel()
	{
		if (_info is null)
		{
			return;
		}
		if (!ReferenceEquals(_flagShown, _chosen))
		{
			_flagShown = _chosen;
			_flag?.SetCountry(_chosen);
		}
		if (_info.TryFindIcon("faction_symbol_icon") is { } symbol)
		{
			int frame = CDiplomacyScreenText.FactionFrame(State, _chosen);
			symbol.Visible = frame > 0;
			if (frame > 0)
			{
				symbol.SetFrame(frame);
			}
		}
		Set(_info.FindTextBox("label_nation"), _chosen.Name);
		Set(_info.FindTextBox("ruler_value"), CDiplomacyScreenText.Ruler(Localise, _chosen));
		Set(_info.FindTextBox("label_relation_value"), CDiplomacyScreenText.Relation(_chosen, Player));
		Set(_info.FindTextBox("label_threat_us_value"), CDiplomacyScreenText.ThreatUs(_chosen, Player));
		Set(_info.FindTextBox("label_threat_them_value"), CDiplomacyScreenText.ThreatThem(_chosen, Player));
		Set(_info.FindTextBox("label_neutrality_value"), CDiplomacyScreenText.Neutrality(_chosen));
		Set(_info.FindTextBox("label_our_neutrality_value"), CDiplomacyScreenText.OurNeutrality(State, _chosen, Player));
		Set(_info.FindTextBox("label_highest_threat_value"),
			CNumberText.Format(CDiplomacyScreenText.HighestThreat(State, _chosen), 1));

		CCountry? feared = State.Country(_chosen.MostThreatening);
		if (_threatFlag is not null && !ReferenceEquals(_threatFlagShown, feared))
		{
			_threatFlagShown = feared;
			_threatFlag.Visible = feared is not null;
			if (feared is not null)
			{
				_threatFlag.SetCountry(feared);
			}
		}
		// Ours, for a mod's look: the original's panel has no place for it.
		Window?.Publish("unity", CNumberText.Format(_chosen.NationalUnity, 0) + "%");
		_info.TryFindIcon("surrender_progress")?.SetProgress(
			CDiplomacyScreenText.SurrenderBar(CSurrender.Progress(State, _chosen)));

		FillStatus();
		FillGoals();
		FillDrift();
	}

	/// <summary>The two lists of war goals, each a flag on its goal's icon, made again only where they have changed.</summary>
	private void FillGoals()
	{
		if (_goalWindow is null)
		{
			return;
		}
		if (_goalsExecuted == Simulation.Executed && ReferenceEquals(_goalsChosen, _chosen))
		{
			return;
		}
		_goalsExecuted = Simulation.Executed;
		_goalsChosen = _chosen;
		List<CWarGoal> by = CDiplomacyPanelLists.GoalsBy(State, _chosen);
		List<CWarGoal> at = CDiplomacyPanelLists.GoalsAt(State, _chosen);
		if (by.SequenceEqual(_goalsByShown) && at.SequenceEqual(_goalsAtShown))
		{
			return;
		}
		_goalsByShown = by;
		_goalsAtShown = at;
		Window?.Publish("goals_by", by.Count > 0 ? "yes" : "no");
		Window?.Publish("goals_at", at.Count > 0 ? "yes" : "no");
		FillGoalBox("goals_by_us", by, goal => goal.Recipient);
		FillGoalBox("goals_at_us", at, goal => goal.Actor);
	}

	private void FillGoalBox(string name, List<CWarGoal> goals, Func<CWarGoal, CCountryTag> flagged)
	{
		if (_goalWindow?.FindBox(name) is not { } box)
		{
			return;
		}
		box.Clear();
		foreach (CWarGoal goal in goals)
		{
			if (CGuiWindow.CreateEntry(Context, CDiplomacyPanelLists.GoalRowName) is not { } row)
			{
				continue;
			}
			if (row.TryFindIcon("wargoal_icon") is { } icon)
			{
				icon.SetFrame(goal.Type.SpriteIndex);
				icon.Tooltip = () => CDiplomacyPanelLists.GoalTooltip(Localise, State, goal);
			}
			// Its name, which the original gives in the icon's tooltip alone, for a mod's look to write.
			row.Publish("goal", Localise(goal.Type.Name));
			if (State.Country(flagged(goal)) is { } country && row.TryFindIcon("wargoal_flag") is { } flag)
			{
				flag.SetCountry(country);
				row.Publish("country", country.Name);
			}
			box.Add(row);
		}
	}

	/// <summary>The list of influence, made again only where it has changed; a row chooses its country.</summary>
	private void FillDrift()
	{
		if (_driftList is null)
		{
			return;
		}
		List<CDriftRow> rows = CDiplomacyPanelLists.Drift(Localise, State, _chosen);
		if (rows.SequenceEqual(_driftShown))
		{
			return;
		}
		_driftShown = rows;
		_driftList.Clear();
		foreach (CDriftRow row in rows)
		{
			if (CGuiWindow.CreateEntry(Context, CDiplomacyPanelLists.DriftRowName) is not { } window)
			{
				continue;
			}
			Set(window.FindTextBox("name"), row.Name);
			Set(window.FindTextBox("influence"), row.Influence);
			if (window.TryFindButton("bg_button") is { } background)
			{
				background.Pressed += () => Choose(row.Country);
			}
			_driftList.Add(window);
		}
	}

	/// <summary>The status list, made again only where its lines have changed, so that it keeps its scroll.</summary>
	private void FillStatus()
	{
		if (_statusList is null)
		{
			return;
		}
		// The lines are the game's and the chosen country's alone: worked out again only where a command has run since, or
		// another country is chosen (docs/performance.md, section 14).
		if (_statusExecuted == Simulation.Executed && ReferenceEquals(_statusChosen, _chosen))
		{
			return;
		}
		_statusExecuted = Simulation.Executed;
		_statusChosen = _chosen;
		List<string> lines = CDiplomacyScreenText.StatusLines(Localise, State, _chosen);
		if (lines.SequenceEqual(_statusShown))
		{
			return;
		}
		_statusShown = lines;
		// The original puts diplostatus_list's scrollbar back where it was (docs/mechanics/interface.md, section 2).
		_statusList.ClearKeepingPlace();
		if (Context.Types.FindWindow(StatusRowName) is not null && StatusRow("")?.Window is { } first)
		{
			bool declared = first.IsDeclared;
			first.QueueFree();
			if (declared)
			{
				// A row of a mod's own is as wide as its list and breaks its words itself: a row a line. A line said twice - two
				// wars against the same countries, which the original gives a line each - stands once there.
				_statusList.Fill(() =>
				{
					foreach (string line in CDiplomacyScreenText.Once(lines))
					{
						if (StatusRow(line) is { } row)
						{
							_statusList.Add(row.Window);
						}
					}
				});
				return;
			}
		}
		CGuiTextBox? measure = null;
		foreach (string line in lines)
		{
			string colour = line[..2];
			IEnumerable<string> pieces = new[] { line };
			if (measure is not null)
			{
				pieces = measure.Pieces(line);
			}
			else if (StatusRow(line) is { } probe)
			{
				// The first row's box gives the font and the width every line is broken to.
				measure = probe.Text;
				probe.Window.QueueFree();
				pieces = measure.Pieces(line);
			}
			foreach (string piece in pieces)
			{
				string shown = piece.Contains(CColouredText.Escape) ? piece : colour + piece;
				if (StatusRow(shown) is { } row)
				{
					_statusList.Add(row.Window);
				}
			}
		}
		_statusList.Relayout();
	}

	private const string StatusRowName = "diplo_status_entry";

	private (CGuiWindow Window, CGuiTextBox Text)? StatusRow(string text)
	{
		if (CGuiWindow.CreateEntry(Context, StatusRowName) is not { } window
			|| window.FindTextBox("text") is not { } box)
		{
			return null;
		}
		box.Text = text;
		return (window, box);
	}

	/// <summary>The relation list, by relation or by name in the direction of that sort's own flag.</summary>
	private void FillRelations(bool byName)
	{
		if (_relationList is null)
		{
			return;
		}
		_relationList.Clear();
		foreach ((CCountry country, long value) in CDiplomacyScreenText.RelationRows(State, _chosen, byName,
			byName ? _nameFlag : _relationFlag))
		{
			if (CRelationListEntry.Create(Context, State, _chosen, country, value) is { } row)
			{
				_relationList.Add(row.Window);
			}
		}
		_relationList.Relayout();
	}

	/// <summary>
	/// The decision list, made when the screen opens or the decisions or their groups have changed.
	/// </summary>
	/// <param name="keepOffer">
	/// The list made of the decisions it was last made of, where only its folding or its ticks have changed: the offer is
	/// asked again by <see cref="Refresh"/> alone, so that folding a group brings no decision in or out where the fix
	/// <c>fresh_screens</c> is off, and asks nothing twice where it is on.
	/// </param>
	private void FillDecisions(bool keepScroll = false, bool keepOffer = false)
	{
		_decisions.Clear();
		_decisionGroups.Clear();
		if (_decisionsPlayer != Player.Tag)
		{
			_collapsedGroups.Clear();
			_askedQuiet.Clear();
			_decisionsPlayer = Player.Tag;
			keepOffer = false;
		}
		if (!keepOffer)
		{
			// The orders run so far are those this offer has seen; a list made of the old offer has seen no more of them.
			_decisionsExecuted = Simulation.Executed;
			_decisionsDueMs = null;
		}
		if (_decisionList is not { } list)
		{
			return;
		}
		if (keepScroll)
		{
			list.ClearKeepingPlace();
		}
		else
		{
			list.Clear();
		}
		if (!keepOffer)
		{
			_offered = CDecisions.Offered(State, Player.Tag);
		}
		if (!DecisionGroupingEnabled)
		{
			AddDecisionRows(list, _offered);
			return;
		}

		IReadOnlySet<string> effectiveQuiet = EffectiveQuiet();
		_offeredQuiet.Clear();
		_offeredQuiet.UnionWith(effectiveQuiet);
		bool allowAlert = Context.Types.FindWindow(CDecisionAlertText.WindowName) is not null;
		// A list's rows are all its first row's height apart (CGuiListBox), so a header is made as high as a decision's row.
		float? rowHeight = Context.Types.FindWindow(CDecisionEntry.WindowName)?.Size.Y;
		foreach (CDecisionGroup group in CDecisionGrouping.Build(Context.Types.DecisionCategories, _offered, effectiveQuiet))
		{
			var key = (group.IsQuietGroup, group.Id);
			bool collapsed = _collapsedGroups.TryGetValue(key, out bool saved) ? saved : group.DefaultCollapsed;
			bool showRows = !collapsed;
			if (CDecisionGroupEntry.Create(Context, group, collapsed, allowAlert, rowHeight) is { } header)
			{
				showRows = !header.IsCollapsed;
				header.TogglePressed += entry =>
				{
					_collapsedGroups[(entry.Group.IsQuietGroup, entry.Group.Id)] = !entry.IsCollapsed;
					FillDecisions(keepScroll: true, keepOffer: true);
				};
				header.AlertPressed += SetGroupDecisionAlert;
				_decisionGroups.Add(header);
				list.Add(header.Window);
			}
			if (showRows)
			{
				AddDecisionRows(list, group.Items);
			}
		}
		if (keepOffer)
		{
			// Rows made of an offer asked earlier grey at once where their decision may no longer be taken, as the rows they
			// stand for had.
			foreach (CDecisionEntry row in _decisions)
			{
				row.Refresh();
			}
		}
	}

	/// <summary>
	/// The decisions left out of the alert as the list shows them: the country's, with what was just asked of them and
	/// the game has not yet taken up laid over. What was asked stands until the game has it. It is given up for what the
	/// game has where the game is seen not to take it up: in a game of this machine's own once an order has run since -
	/// the queue is drained whole, so the order asked was among them - and in a game that follows another's once orders
	/// have run since and <see cref="RemoteQuietExpiryMs"/> is over, which is the best that can be known there: a fellow
	/// player's order for the same decision may run after this one's in one batch, and the game is then never seen as
	/// asked. While nothing comes from the host at all the asked state stands, and does not flip back and forth.
	/// With nothing asked it is the country's own set, and nothing is made.
	/// </summary>
	private IReadOnlySet<string> EffectiveQuiet()
	{
		IReadOnlySet<string> actual = Player.QuietDecisions;
		if (_askedQuiet.Count == 0)
		{
			return actual;
		}
		long nowMs = System.Environment.TickCount64;
		bool local = Simulation.ToHost is null;
		var settled = new List<string>();
		foreach (KeyValuePair<string, (bool Quiet, long ExecutedAtPost, long PostedAtMs)> pair in _askedQuiet)
		{
			bool ordersRan = Simulation.Executed > pair.Value.ExecutedAtPost;
			if (actual.Contains(pair.Key) == pair.Value.Quiet
				|| (ordersRan && (local || nowMs - pair.Value.PostedAtMs >= RemoteQuietExpiryMs)))
			{
				settled.Add(pair.Key);
			}
		}
		foreach (string name in settled)
		{
			_askedQuiet.Remove(name);
		}
		if (_askedQuiet.Count == 0)
		{
			return actual;
		}
		var effective = new HashSet<string>(actual, StringComparer.Ordinal);
		foreach (KeyValuePair<string, (bool Quiet, long ExecutedAtPost, long PostedAtMs)> pair in _askedQuiet)
		{
			if (pair.Value.Quiet)
			{
				effective.Add(pair.Key);
			}
			else
			{
				effective.Remove(pair.Key);
			}
		}
		return effective;
	}

	private void AddDecisionRows(CGuiListBox list, IReadOnlyList<CDecisionOffer> items)
	{
		foreach (CDecisionOffer offer in items)
		{
			bool? askedCounts = _askedQuiet.TryGetValue(offer.Decision.Name, out var asked) ? !asked.Quiet : null;
			if (CDecisionEntry.Create(Context, Simulation, offer, Player.Tag, askedCounts) is { } row)
			{
				row.AlertPressed += SetDecisionAlert;
				row.Taken += () => _decisionsDueMs = System.Environment.TickCount64 + DecisionsDelayMs;
				_decisions.Add(row);
				list.Add(row.Window);
			}
		}
	}

	/// <summary>
	/// Changes whether this decision counts for the alert. With Ctrl, one order changes all rows of a flat list or
	/// every offered decision in a grouped list. The ticks show the request at once.
	/// </summary>
	private void SetDecisionAlert(CDecisionEntry pressed, bool counts, bool all)
	{
		// A decision with a target has a row for each, and one tick speaks for them all.
		List<CDecisionEntry> rows = all ? _decisions : _decisions.FindAll(row => row.DecisionName == pressed.DecisionName);
		List<string> names = (all && DecisionGroupingEnabled
			? _offered.Select(item => item.Decision.Name)
			: rows.Select(row => row.DecisionName)).Distinct().ToList();
		if (names.Count == 0)
		{
			return;
		}
		bool quiet = !counts;
		long executedAtPost = Simulation.Executed;
		if (!Simulation.Post(new CQuietDecisionsCommand(Player.Tag, names, quiet)))
		{
			pressed.Refresh();
			return;
		}
		foreach (CDecisionEntry row in rows)
		{
			row.AskAlert(counts);
		}
		if (DecisionGroupingEnabled)
		{
			long nowMs = System.Environment.TickCount64;
			foreach (string name in names)
			{
				_askedQuiet[name] = (quiet, executedAtPost, nowMs);
			}
			FillDecisions(keepScroll: true, keepOffer: true);
		}
	}

	private void SetGroupDecisionAlert(CDecisionGroupEntry entry, bool counts, bool all)
	{
		IReadOnlyList<CDecisionOffer> items = all ? _offered : entry.Group.Items;
		if (items.Count == 0)
		{
			return;
		}
		bool quiet = !counts;
		var names = new List<string>(items.Count);
		foreach (string name in items.Select(item => item.Decision.Name).Distinct())
		{
			names.Add(name);
		}
		long executedAtPost = Simulation.Executed;
		if (!Simulation.Post(new CQuietDecisionsCommand(Player.Tag, names, quiet)))
		{
			entry.SyncAlert();
			return;
		}
		long nowMs = System.Environment.TickCount64;
		foreach (string name in names)
		{
			_askedQuiet[name] = (quiet, executedAtPost, nowMs);
		}
		FillDecisions(keepScroll: true, keepOffer: true);
	}

	private sealed class CGroupKeyComparer : IEqualityComparer<(bool IsQuietGroup, string Id)>
	{
		public static readonly CGroupKeyComparer Instance = new();

		public bool Equals((bool IsQuietGroup, string Id) x, (bool IsQuietGroup, string Id) y)
		{
			return x.IsQuietGroup == y.IsQuietGroup && StringComparer.OrdinalIgnoreCase.Equals(x.Id, y.Id);
		}

		public int GetHashCode((bool IsQuietGroup, string Id) obj)
		{
			return HashCode.Combine(obj.IsQuietGroup, StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Id));
		}
	}

	/// <summary>A named position of the interface files, or nought where none is declared.</summary>
	private Vector2 Named(string name)
	{
		CGuiPoint? point = Context.Types.FindPosition(name)?.Position;
		if (point is null)
		{
			CDiagnostics.Problem($"interface: no file declares a position named '{name}'");
			return Vector2.Zero;
		}
		return new Vector2(point.Value.X, point.Value.Y);
	}

	/// <summary>Puts an element's upper left corner at a point of its parent, keeping its size.</summary>
	private static void PutAt(Control control, int x, int y)
	{
		Vector2 size = control.Size;
		control.AnchorLeft = 0f;
		control.AnchorRight = 0f;
		control.AnchorTop = 0f;
		control.AnchorBottom = 0f;
		control.OffsetLeft = x;
		control.OffsetTop = y;
		control.OffsetRight = x + size.X;
		control.OffsetBottom = y + size.Y;
	}
}
