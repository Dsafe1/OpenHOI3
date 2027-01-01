using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Economy;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// The technology screen: the window <c>country_technology</c> from the original's
/// interface files. Four leadership sliders, a folder of the technology tree, the
/// country's theories and practicals, the research queue and a panel for whichever
/// technology is chosen. What goes in each element is
/// <see cref="CTechnologyScreenText"/>; this finds the elements and keeps them filled.
/// See <c>docs/mechanics/technologyscreen.md</c>.
/// </summary>
public partial class CTechnologyView : CCountryView
{
	private const string PositionSuffix = "_position";

	/// <summary>
	/// The played country's production slider locks as they stood when this view was made for it - as a game is entered
	/// or the played country changes, which is when the original builds the screen and reads them.
	/// </summary>
	public int[] LocksAsEntered { get; init; } = System.Array.Empty<int>();

	/// <summary>The four sliders down the screen, from the top: the shares in the reverse of their own order.</summary>
	private static readonly int[] SliderOrder =
	{
		(int)ELeadershipCategory.Research, (int)ELeadershipCategory.Espionage,
		(int)ELeadershipCategory.Diplomacy, (int)ELeadershipCategory.Officers,
	};

	private readonly List<(string Folder, CGuiButton? Button, CGuiIcon? Picture)> _folders = new();
	private List<CTechTreeEntry> _tree = new();

	/// <summary>
	/// The entries of the folder that is open, and of no other once it is shown (<see cref="LetGo"/>): a folder's tree is made as
	/// it is opened, as the original makes it. Every folder's kept was 851 entries of BlackICE's for the dozen or fifty one
	/// sees, some 360 MB (docs/performance.md, section 58).
	/// </summary>
	private readonly Dictionary<string, List<CTechTreeEntry>> _trees = new(StringComparer.OrdinalIgnoreCase);
	private readonly List<CTechSkillEntry> _skills = new();
	private readonly List<CCurrentResearchEntry> _queue = new();
	private CSliderPanel? _sliders;
	private CGuiTextBox? _leadership;
	private CGuiTextBox? _projects;
	private CGuiWindow? _treeWindow;
	private CGuiWindow? _skillsWindow;
	private CGuiListBox? _queueList;
	private CTechDetails? _details;
	private CGuiWindow? _detailsWindow;
	private CTechnology? _selected;

	/// <summary>Whether a press has asked for the panel to be made again, which is the only time it is.</summary>
	private bool _detailsAsked;
	private long _detailsHour = long.MinValue;
	private string _folder = "";
	private string _treeFolder = "\0";

	/// <summary>
	/// Ours: a mod's home of the folders, the window <see cref="HomeWindowName"/> (technologyscreen.md, section 8;
	/// frontendlook.md, section 8.2) - the screen opening on it, no folder chosen, and a folder's tile opening its tree,
	/// with <see cref="BarWindowName"/>'s back key to leave it. Null: the original's folders, one always open.
	/// </summary>
	public const string HomeWindowName = "openhoi_tech_home";

	public const string BarWindowName = "openhoi_tech_bar";
	public const string HomeTilePrefix = "openhoi_techhome_";
	public const string BackButtonName = "openhoi_tech_back";
	public const string FolderTitleName = "openhoi_tech_folder";

	/// <summary>A folder's name a mod gives it for its home's bar, before the game's own - the folder's key, <c>nation_folder</c>.</summary>
	public const string FolderNamePrefix = "openhoi_techfolder_";

	/// <summary>The folder whose tree stands on the screen, for a declared window: it stays as the home comes up over it.</summary>
	private const string TreeFact = "tree_folder";

	/// <summary>The country's leadership alone, of the heading's words and figure.</summary>
	private const string LeadershipFact = "leadership";

	/// <summary>
	/// Ours, in a mod's home whose folders stand in branches (<see cref="CTechBranch"/>): the window of the keys over the screen -
	/// one a branch, and one each for the tree and the theories and practicals, which then have a page of their own - and the
	/// windows that draw each folder's tree, the technologies put at its places in place of the files' positions.
	/// </summary>
	public const string TabsWindowName = "openhoi_tech_tabs";
	public const string BranchPrefix = "openhoi_tech_branch_";
	public const string BranchTabPrefix = "openhoi_tech_tab_";
	public const string TreePageName = "openhoi_tech_page_tree";
	public const string SkillsPageName = "openhoi_tech_page_skills";
	public const string TreePrefix = "openhoi_techtree_";

	/// <summary>Where a folder's own window has a technology its declaration names no place for: one a file added since.</summary>
	public const string OthersPlace = "openhoi_tech_others";

	/// <summary>What the screen tells of itself: which page and which branch are up, and whether a folder is open.</summary>
	private const string PageFact = "tech_page", BranchFact = "tech_branch", OpenFact = "tech_open";

	private readonly List<CTechBranch> _branches = new();
	private readonly Dictionary<string, CGuiWindow> _treeWindows = new(StringComparer.OrdinalIgnoreCase);
	private CGuiWindow? _tabs;
	private CGuiButton? _treePage;
	private CGuiButton? _skillsPage;
	private CTechFinder? _finder;
	private int _branch;
	private bool _onSkills;
	private int _countedDay = int.MinValue;
	private string _countedFor = "";

	private CGuiWindow? _home;
	private CGuiWindow? _bar;
	private CGuiTextBox? _folderTitle;
	private readonly List<CGuiButton> _homeTiles = new();

	/// <summary>Whether the home was last shown, so that it comes and goes only as the folder does.</summary>
	private bool? _homeShown;

	protected override string WindowName => "country_technology";
	protected override string TopColourName => "topcolor_technology";

	protected override Sim.Settings.EAutomation? AutomationArea => Sim.Settings.EAutomation.Technology;

	/// <summary>
	/// The technology screen goes by the Technology setting itself and greys two parts apart (frontend.md, section 4.4):
	/// Ai Control and Research AI the screen, with the folders, the tree, the skills and the queue enabled again; Ai
	/// Control and Slider AI the leadership sliders.
	/// </summary>
	protected override void ApplyAutomation(Sim.Settings.CPlayerAutomation automation)
	{
		bool screen = automation.Technology is 1 or 2;
		bool sliders = automation.Technology is 1 or 3;
		if (Window is not null)
		{
			Window.Greying = screen ? EGreying.Greyed : EGreying.Inherit;
		}
		EGreying usable = screen ? EGreying.Enabled : EGreying.Inherit;
		foreach ((string _, CGuiButton? button, CGuiIcon? _) in _folders)
		{
			if (button is not null)
			{
				button.Greying = usable;
			}
		}
		foreach (CGuiObject? part in new CGuiObject?[] { _treeWindow, _skillsWindow, _queueList, _home, _bar, _tabs })
		{
			if (part is not null)
			{
				part.Greying = usable;
			}
		}
		_sliders?.SetGreying(sliders ? EGreying.Greyed : usable);
		if (_renew is not null)
		{
			_renew.Greying = CAutoRenew.LeftToAi(Simulation.State, Player.Tag) ? EGreying.Greyed : EGreying.Enabled;
		}
	}

	protected override void Build(CGuiWindow window)
	{
		_leadership = window.FindTextBox("leader_ship_label");
		_projects = window.FindTextBox("current_research_label");
		_treeWindow = window.FindWindow("tech_tree");
		_skillsWindow = window.FindWindow("tech_categories");
		_queueList = window.FindListBox("current_research");

		if (window.FindWindow("tech_details") is { } details)
		{
			_detailsWindow = details;
			_details = new CTechDetails(Context, details) { Visible = false };
			_details.StartPressed += StartOrStop;
			_details.ClosePressed += () => Select(null);
			_details.NeedPressed += Select;
			details.PutsAway = () =>
			{
				bool chosen = _selected is not null;
				Select(null);
				return chosen;
			};
		}

		// A folder is a button named after it and a picture named after it; a mod's
		// folder with neither is in no one's way.
		foreach (string folder in Simulation.State.TechnologyFolders)
		{
			CGuiButton? button = window.TryFindButton("techtree_" + folder);
			CGuiIcon? picture = window.TryFindIcon("bg_tech_" + folder);
			_folders.Add((folder, button, picture));
			if (button is not null)
			{
				button.Pressed += () => _folder = folder;
				if (_folder.Length == 0)
				{
					_folder = folder;
				}
			}
		}

		foreach ((string folder, CGuiButton? button, CGuiIcon? _) in _folders)
		{
			if (button is null && window.HasPlace(OtherFoldersPlace) && FolderKey(folder) is { } key)
			{
				window.AddBeside(key, OtherFoldersPlace);
			}
		}
		BuildHome(window);
		BuildRenew(window);
		BuildSkills();

		CSliderPanel sliders = Sliders();
		sliders.Attach(Context, window, "tech_slider", "leadership_slider_start",
			"leadership_slider_offset", SliderOrder,
			share => Context.Localisation.Localise(CSliderText.TitleKey((ELeadershipCategory)share)));
		sliders.NeedPressed += share => sliders.PinAtNeed(share, Need((ELeadershipCategory)share));

		Func<string, string> localise = Context.Localisation.Localise;
		sliders.SetTooltips(
			(share, amount) => CShareTooltips.Leadership(localise, Simulation.State, Player, (ELeadershipCategory)share,
				CShareTooltips.LeadershipShareAt(amount, Player.TotalLeadership)),
			locked => CShareTooltips.LockLine(localise, locked));
		if (_leadership is not null)
		{
			_leadership.Tooltip = () => new CTooltip { Text = CTechnologyTooltips.LeadershipLabel(localise, Simulation.State, Player) };
		}
	}

	/// <summary>
	/// Ours: whether a finished level's next one stays on the queue, as the player's settings have it, and what keeps his
	/// choice - the session's, which acts on it with the screen shut too (<see cref="CAutoRenew"/>).
	/// </summary>
	public Func<bool>? Renews { get; init; }

	public Action<bool>? RenewsChanged { get; init; }

	private CGuiButton? _renew;

	/// <summary>The tick "Auto renew" beside the queue, where the mod declares its window (technologyscreen.md, section 6.1).</summary>
	private void BuildRenew(CGuiWindow window)
	{
		if (Renews is not { } renews || CGuiWindow.CreateDeclared(Context, CAutoRenew.WindowName) is not { } holder)
		{
			return;
		}
		window.AddChild(holder);
		_renew = holder.TryFindButton(CAutoRenew.BoxName);
		if (_renew is not null)
		{
			_renew.Pressed += () => RenewsChanged?.Invoke(!renews());
		}
	}

	/// <summary>
	/// A mod's home of the folders and the bar over an open one, where it declares them: made as parts of the screen's
	/// window, the original's folder buttons put away, and the screen opening on the home.
	/// </summary>
	private void BuildHome(CGuiWindow window)
	{
		if (Context.Types.FindWindow(HomeWindowName) is null || CGuiWindow.Create(Context, HomeWindowName) is not { } home)
		{
			return;
		}
		_home = home;
		window.AddChild(home);
		if (Context.Types.FindWindow(BarWindowName) is not null && CGuiWindow.Create(Context, BarWindowName) is { } bar)
		{
			_bar = bar;
			window.AddChild(bar);
			bar.Visible = false;
			_folderTitle = bar.FindTextBox(FolderTitleName);
			if (bar.TryFindButton(BackButtonName) is { } back)
			{
				back.Pressed += () => _folder = "";
			}
		}
		BuildBranches(window, home);
		foreach ((string folder, CGuiButton? button, CGuiIcon? _) in _folders)
		{
			if (button is not null)
			{
				button.Visible = false;
			}
			CGuiWindow holder = _branches.FirstOrDefault(branch => branch.Window.TryFindButton(HomeTilePrefix + folder) is not null)?.Window ?? home;
			if (holder.TryFindButton(HomeTilePrefix + folder) is { } tile)
			{
				tile.Pressed += () => _folder = folder;
				_homeTiles.Add(tile);
				_branches.FirstOrDefault(branch => branch.Window == holder)?.Add(folder,
					Simulation.State.Technologies.Values.Where(technology => technology.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)));
			}
			else if (_branches.FirstOrDefault(branch => branch.Window.HasPlace(OtherFoldersPlace)) is { } gathers && FolderKey(folder) is { } key)
			{
				gathers.Window.AddBeside(key, OtherFoldersPlace);
				gathers.Window.Publish("more_folders", "yes");
				gathers.Add(folder, Simulation.State.Technologies.Values.Where(technology => technology.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)));
			}
		}
		_finder = CTechFinder.Create(Context, window, Simulation.State.Technologies.Values.Where(technology => technology.Folder.Length > 0),
			FolderName, Standing);
		if (_finder is not null)
		{
			_finder.Chosen += Select;
		}
		_panelShortcut = _detailsWindow?.TryFindButton("close")?.ShortcutText ?? "";
		SetPanelShortcut();
		_folder = "";
		window.View?.Show(false, quietly: true);
	}

	/// <summary>
	/// Ours: the place in one of the home's branches for the folders none of them has a tile for - a submod's - and the window of a key made for each,
	/// its button <c>open</c>. In a declaration of the whole screen the same, for a theme that has the folders' own keys and none for that one.
	/// </summary>
	private const string OtherFoldersPlace = "openhoi_tech_other_folders", OtherFolderWindow = "openhoi_tech_other_folder";

	private CGuiWindow? FolderKey(string folder)
	{
		if (Context.Types.FindWindow(OtherFolderWindow) is null || CGuiWindow.CreateEntry(Context, OtherFolderWindow) is not { } key)
		{
			return null;
		}
		key.Publish("folder_name", FolderName(folder));
		if (key.TryFindButton("open") is { } open)
		{
			open.Pressed += () => _folder = folder;
		}
		return key;
	}

	/// <summary>The branches a mod's home stands in, and the window of the keys that bring them up; nothing where it has none.</summary>
	private void BuildBranches(CGuiWindow window, CGuiWindow home)
	{
		if (home.GuiType is not Content.Gui.CGuiWindowType type || CGuiWindow.CreateDeclared(Context, TabsWindowName) is not { } tabs)
		{
			return;
		}
		_tabs = tabs;
		window.AddChild(tabs);
		foreach (Content.Gui.CGuiType child in type.Children)
		{
			if (!child.Name.StartsWith(BranchPrefix, StringComparison.OrdinalIgnoreCase) || home.FindWindow(child.Name) is not { } held)
			{
				continue;
			}
			string name = child.Name[BranchPrefix.Length..];
			int place = _branches.Count;
			var branch = new CTechBranch(name, held, tabs.TryFindButton(BranchTabPrefix + name));
			_branches.Add(branch);
			held.Visible = place == 0;
			if (branch.Tab is { } tab)
			{
				tab.Pressed += () => (_branch, _folder, _onSkills) = (place, "", false);
			}
		}
		_treePage = tabs.TryFindButton(TreePageName);
		_skillsPage = tabs.TryFindButton(SkillsPageName);
		if (_treePage is not null)
		{
			_treePage.Pressed += () => _onSkills = false;
		}
		if (_skillsPage is not null)
		{
			_skillsPage.Pressed += () => _onSkills = true;
		}
	}

	/// <summary>Whether the theories and practicals have a page of their own, the panel for one technology lying over the screen.</summary>
	private bool HasPages => _skillsPage is not null && !_plain;

	/// <summary>
	/// Whether the screen stands as the original's though the mod has a home for it: the theme chosen has the window whole for itself
	/// (uilanguage.md, section 8.4) and no home in it. Then its folders' own keys are there, one folder always open, and the panel for
	/// one technology in the skills' place.
	/// </summary>
	private bool _plain;

	/// <summary>The arrangement of the theme chosen taken: at the start, and as the player chooses another.</summary>
	private void TakeArrangement()
	{
		bool plain = _home is not null && Window?.HasNow(HomeWindowName) == false;
		if (plain != _plain)
		{
			Select(null);                                   // its panel stands elsewhere, and over other things, in the other arrangement
			_plain = plain;
			_homeShown = null;
			_onSkills = false;
			foreach ((string _, CGuiButton? button, CGuiIcon? _) in _folders)
			{
				if (button is not null)
				{
					button.Visible = plain;
				}
			}
			SetPanelShortcut();
			if (!plain)
			{
				_folder = "";
			}
		}
		if (plain && _folder.Length == 0)
		{
			_folder = _folders.FirstOrDefault(folder => folder.Button is not null).Folder ?? "";
		}
	}

	private string _panelShortcut = "";

	/// <summary>The panel over the screen is what Escape shuts first; in the skills' place it keeps the key its files give it.</summary>
	private void SetPanelShortcut()
	{
		if (_skillsPage is not null && _detailsWindow?.TryFindButton("close") is { } shut)
		{
			shut.SetShortcut(HasPages ? "ESCAPE" : _panelShortcut);
		}
	}

	/// <summary>Whether that panel lies over the screen now.</summary>
	public bool PanelOver => HasPages && _selected is not null;

	/// <summary>A folder in the mod's words, or the game's.</summary>
	private string FolderName(string folder) => Context.Localisation.Find(FolderNamePrefix + folder) ?? Context.Localisation.Localise(folder);

	/// <summary>How a technology stands, for a window that says it in the mod's words: <c>done</c>, <c>queued</c>, <c>open</c> or <c>locked</c>.</summary>
	private (string Level, string Standing) Standing(CTechnology technology)
	{
		int level = Player.TechnologyLevels.GetValueOrDefault(technology.Name);
		return (CTechnologyScreenText.EntryLevel(Context.Localisation.Localise, technology, level),
			CTechnologyScreenText.Standing(technology, level, Player.ResearchQueue.Contains(technology.Name),
				CResearch.MayResearchNext(Simulation.State, Player, technology)));
	}

	/// <summary>The branch, the page and the keys as they were last pressed; how the branch's folders stand, counted a folder a frame.</summary>
	private void ShowBranches()
	{
		if (_branches.Count == 0 || _plain)
		{
			return;
		}
		if (_folder.Length > 0)
		{
			int holds = _branches.FindIndex(branch => branch.Has(_folder));
			_branch = holds >= 0 ? holds : _branch;
		}
		for (int place = 0; place < _branches.Count; place++)
		{
			CTechBranch branch = _branches[place];
			branch.Window.Visible = place == _branch;       // said though it is hidden already: a theme may leave it out (CGuiObject.Visible)
			if (branch.Tab is { } tab)
			{
				tab.Chosen = place == _branch;
			}
		}
		if (_treePage is not null)
		{
			_treePage.Chosen = !_onSkills;
		}
		if (_skillsPage is not null)
		{
			_skillsPage.Chosen = _onSkills;
		}
		Window?.Publish(PageFact, _onSkills ? "skills" : "tree");
		Window?.Publish(BranchFact, _branches[_branch].Name);
		Window?.Publish(OpenFact, _folder.Length > 0 ? "yes" : "no");
		CountBranches(all: false);
	}

	/// <summary>
	/// How the folders stand counted again as a day turns, the queue changes or a level is had: a folder a frame, those in sight
	/// first, so that nothing waits for it.
	/// </summary>
	private void CountBranches(bool all)
	{
		CGameState state = Simulation.State;
		int day = state.Date.DayNumber;
		if (day != _countedDay || _countedFor != Player.Tag.Value + _queueSaid)
		{
			(_countedDay, _countedFor) = (day, Player.Tag.Value + _queueSaid);
			foreach (CTechBranch branch in _branches)
			{
				branch.Recount();
			}
		}
		if (all)
		{
			foreach (CTechBranch branch in _branches)
			{
				branch.Count(state, Player, all: true);
			}
		}
		else if (!_branches[_branch].Count(state, Player))
		{
			foreach (CTechBranch branch in _branches)
			{
				if (branch.Count(state, Player))
				{
					break;
				}
			}
		}
	}

	/// <summary>The queue as it was last shown, in words: another says that the folders stand otherwise.</summary>
	private string _queueSaid = "";

	/// <summary>The home shown or the open folder's tree, zooming one into the other as the mod's looks say.</summary>
	private void ShowHome()
	{
		if (_home is null || _plain)
		{
			return;
		}
		bool home = _folder.Length == 0;
		if (home == _homeShown)
		{
			return;
		}
		_homeShown = home;
		if (!home && _folderTitle is not null)
		{
			_folderTitle.Text = FolderName(_folder);
		}
		if (home)
		{
			_home.ShowAgain();                              // called back while it went, from where it had got to
		}
		else
		{
			_home.HideGoing();                              // by a mod's way out of it, where it declares one
		}
		if (_bar is not null)
		{
			if (home)
			{
				_bar.HideGoing();
			}
			else
			{
				_bar.ShowAgain();
			}
		}
		Window?.View?.Show(!home);
	}

	/// <summary>One entry for each theory and practical, where the files give its name a position.</summary>
	private void BuildSkills()
	{
		if (_skillsWindow is null)
		{
			return;
		}
		foreach (CTechnologyCategory category in Simulation.State.TechnologyCategories)
		{
			if (CTechSkillEntry.Create(Context, category) is not { } entry)
			{
				return;
			}
			Place(entry.Window, category.Name);
			string own = category.Name + PositionSuffix;
			bool more = !_skillsWindow.HasPlace(own) && _skillsWindow.HasPlace(OthersPlace);
			_skillsWindow.AddBeside(entry.Window, more ? OthersPlace : own);
			if (more)
			{
				_skillsWindow.Publish("more_skills", "yes");    // a submod's own, whatever the declaration has places for
			}
			CTooltip Said() => new()
			{
				Text = CTechnologyTooltips.Skill(Context.Localisation.Localise, category) + entry.Grows(Simulation.State),
				Delayed = CTechnologyTooltips.SkillShared(Context.Localisation.Localise, Player, category),
			};
			entry.Window.SetTooltips(_ => Said());
			if (entry.Window.OwnSurface is not null)
			{
				entry.Window.Tooltip = Said;                 // a card of the mod's says it wherever the pointer is on it
			}
			_skills.Add(entry);
		}
	}

	/// <summary>Moves a window to the <c>positionType</c> named after a key. With none, it stays at its parent's corner.</summary>
	private void Place(CGuiWindow window, string key)
	{
		if (Context.Types.FindPosition(key + PositionSuffix) is { } position)
		{
			window.MoveTo(new Vector2(position.Position.X, position.Position.Y));
		}
	}

	/// <summary>The tree shows one folder: every technology of it, at the position named after it.</summary>
	private void BuildTree()
	{
		if (_treeWindow is null || _folder == _treeFolder || _folder.Length == 0)
		{
			return;
		}
		if (_treeFolder.Length > 0)
		{
			// Another folder: a mod's change for the tree plays, the folder that was fading over the one that comes, and a
			// mod's view of the tree goes back to its corner.
			_treeWindow.PlayChange();
			Window?.ResetView();
		}
		_treeFolder = _folder;
		Window?.Publish(TreeFact, _folder);
		if (_folderTitle is not null && _home is not null)
		{
			_folderTitle.Text = FolderName(_folder);
		}
		foreach (CTechTreeEntry old in _tree)
		{
			old.Window.Visible = old.Placed;
		}
		foreach (CGuiWindow drawn in _treeWindows.Values)
		{
			drawn.Visible = false;
		}
		_tree = Folder(_folder);
		foreach (CTechTreeEntry entry in _tree)
		{
			entry.Window.Visible = true;
		}
		if (_treeWindows.TryGetValue(_folder, out CGuiWindow? shown))
		{
			shown.Visible = true;
		}
		LetGo(but: _folder);
	}

	/// <summary>The trees of every folder but one let go, their entries and their own windows freed; every one for an empty name.</summary>
	private void LetGo(string but)
	{
		foreach (string folder in _trees.Keys.Where(folder => !folder.Equals(but, StringComparison.OrdinalIgnoreCase)).ToList())
		{
			foreach (CTechTreeEntry entry in _trees[folder])
			{
				if (entry.Window == _lookedAt)
				{
					_lookedAt = null;
				}
				if (!entry.Placed)
				{
					entry.Window.QueueFree();               // one that is goes with the window it is placed in
				}
			}
			_trees.Remove(folder);
			if (_treeWindows.Remove(folder, out CGuiWindow? drawn))
			{
				drawn.QueueFree();
			}
		}
	}

	/// <summary>In how many frames the pointer is looked at again, and how many the panel takes to be laid out.</summary>
	private int _pointerIn;

	private const int PanelLaid = 3;

	/// <summary>When a press of a tree's entry last brought the panel up over the screen.</summary>
	private ulong _openedByCard;

	/// <summary>So long after it a second press is a double press's: the system's own usual limit, in thousandths of a second.</summary>
	private const ulong DoublePress = 500;

	/// <summary>
	/// A double press of the tree's entry where the panel lies over the screen: its first press brought that up under the
	/// pointer, so the second never reaches the entry. It starts or stops the research as ever, and the panel goes.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		if (PanelOver && @event is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true }
			&& Time.GetTicksMsec() - _openedByCard < DoublePress)
		{
			CTechnology? technology = _selected;
			Select(null);
			ToggleResearch(technology);
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>What each project on the queue is given of a day's research leadership, as this pass of the screen worked it out: for the queue's lines and the tree's cards alike.</summary>
	private Dictionary<string, CFixedPoint> _given = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>A folder's entries - every technology of it, at the position named after it - made where they are not the ones that stand.</summary>
	private List<CTechTreeEntry> Folder(string folder)
	{
		if (_trees.TryGetValue(folder, out List<CTechTreeEntry>? made))
		{
			return made;
		}
		var tree = new List<CTechTreeEntry>();
		_trees[folder] = tree;
		if (_treeWindow is null)
		{
			return tree;
		}
		// A mod's own window for the folder, its technologies at the places it has for them; else each where the files put it.
		CGuiWindow? drawn = _home is null ? null : CGuiWindow.CreateDeclared(Context, TreePrefix + folder);
		if (drawn is not null)
		{
			drawn.MoveTo(Vector2.Zero);
			drawn.Visible = false;
			_treeWindow.AddChild(drawn);
			_treeWindows[folder] = drawn;
		}
		foreach (CTechnology technology in Simulation.State.Technologies.Values)
		{
			if (!technology.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)
				|| CTechTreeEntry.Create(Context, technology) is not { } entry)
			{
				continue;
			}
			string place = technology.Name + PositionSuffix;
			if (drawn is not null && (drawn.HasPlace(place) || drawn.HasPlace(OthersPlace)))
			{
				entry.Placed = true;
				drawn.AddBeside(entry.Window, drawn.HasPlace(place) ? place : OthersPlace);
			}
			else
			{
				Place(entry.Window, technology.Name);
				entry.Window.Visible = false;
				_treeWindow.AddChild(entry.Window);
			}
			entry.Pressed += () =>
			{
				Select(technology);
				_openedByCard = Time.GetTicksMsec();
			};
			entry.DoublePressed += () => ToggleResearch(technology);
			// The whole entry answers alike, whichever of its elements is under the mouse.
			entry.Window.SetTooltips(_ => CTechnologyTooltips.TreeEntry(Context.Localisation.Localise, Simulation.State, Player, technology));
			entry.Update(Simulation.State, Player, Context.Localisation.Localise, _given);
			tree.Add(entry);
		}
		return tree;
	}

	/// <summary>
	/// A folder's tree made and drawn once behind the loading screen, and let go again: what every tree draws with - its
	/// letters, its shaders - is then had, and one takes ten to fifty thousandths of a second to make as it is opened.
	/// </summary>
	protected override void FilledUnseen()
	{
		if (_branches.Count > 0)
		{
			CountBranches(all: true);
			// One of them drawn there, and the search's lines: the first of either drew its letters for the first time, which
			// held that frame some 150 ms.
			_folder = _branches[0].Folders.FirstOrDefault() ?? "";
			_finder?.DrawUnseen(true);
			Refresh();
		}
	}

	protected override void DrawnUnseen()
	{
		if (_branches.Count > 0)
		{
			(_folder, _branch) = ("", 0);
			_finder?.DrawUnseen(false);
			Refresh();
			_tree = new List<CTechTreeEntry>();
			LetGo(but: "");
			_treeFolder = "\0";
		}
	}

	protected override void Refresh()
	{
		CGameState state = Simulation.State;
		CCountry country = Player;
		Func<string, string> localise = Context.Localisation.Localise;

		_given = CResearch.ShareOut(state, country, CLeadership.Allocated(country, ELeadershipCategory.Research));
		TakeArrangement();
		// At a mod's home the last folder's picture stays where the tree was, unseen, for the tree to zoom back into.
		string shown = _folder.Length > 0 || _home is null ? _folder : _treeFolder;
		foreach ((string folder, CGuiButton? button, CGuiIcon? picture) in _folders)
		{
			bool chosen = folder.Equals(shown, StringComparison.OrdinalIgnoreCase);
			if (picture is not null)
			{
				picture.Visible = chosen;
			}
			button?.SetFrame(chosen ? 2 : 1);
		}
		BuildTree();
		ShowBranches();
		ShowHome();

		foreach (CTechSkillEntry skill in _skills)
		{
			skill.Update(country);
		}

		ShowSliders(country);
		Set(_leadership, CTechnologyScreenText.LeadershipLabel(localise, country));
		Window?.Publish(LeadershipFact, CTechnologyScreenText.Leadership(country));
		CFixedPoint research = _sliders?.Group[(int)ELeadershipCategory.Research] ?? CFixedPoint.Zero;
		Set(_projects, CTechnologyScreenText.ProjectsLabel(localise, country.ResearchQueue.Count, research));

		if (_renew is not null)
		{
			_renew.Checked = Renews?.Invoke() != false;
		}
		ShowQueue(state, country, localise);
		foreach (CTechTreeEntry entry in _tree)
		{
			entry.Update(state, country, localise, _given);
		}

		// The panel for one technology stands where the skills do.
		bool detailed = _selected is not null && _details is not null;
		if (_skillsWindow is not null)
		{
			_skillsWindow.Visible = HasPages ? _onSkills : !detailed;
		}
		if (_details is not null)
		{
			if (_details.Visible != detailed)
			{
				_pointerIn = PanelLaid;
			}
			_details.Visible = detailed;
			// What stands under a pointer at rest is another thing once the panel has come over the screen or gone: told here,
			// the engine finding out only as the pointer moves, so that the tooltip of the card pressed does not stay over it.
			if (_pointerIn > 0 && --_pointerIn == 0 && HasPages)
			{
				GetViewport().UpdateMouseCursorState();
			}
			// Made only when a technology is pressed - the original's, so a level finished leaves the old rows up; with
			// the fix made again each hour of the game too (technologyscreen.md, section 7).
			if (_selected is not null && (_detailsAsked
				|| state.TotalHours != _detailsHour && state.Rules.Has(Sim.Rules.EFix.FreshScreens)))
			{
				_detailsAsked = false;
				_detailsHour = state.TotalHours;
				_details.Show(state, country, _selected);
			}
			else if (_selected is not null)
			{
				_details.Update(state, country);
			}
		}
	}

	private void ShowSliders(CCountry country)
	{
		if (_sliders is null)
		{
			return;
		}
		_sliders.Follow(country.TotalLeadership, country.LeadershipShares, SlidersOwned);
		foreach (int share in SliderOrder)
		{
			var category = (ELeadershipCategory)share;
			CFixedPoint amount = _sliders.Group[share];
			CFixedPoint need = Need(category);
			Func<string, string> localise = Context.Localisation.Localise;
			switch (category)
			{
				case ELeadershipCategory.Research:
					// A need and no colour: the need is the number of projects.
					_sliders.Show(share, CSliderText.Value(amount), CSliderText.Need(localise, need));
					break;
				case ELeadershipCategory.Diplomacy:
					_sliders.Show(share, CSliderText.Value(amount, need), CSliderText.Need(localise, need));
					break;
				default:
					_sliders.Show(share, CSliderText.Value(amount), "");
					break;
			}
		}
	}

	/// <summary>What a share wants, in leadership: see <see cref="CLeadership.Needed"/>.</summary>
	private CFixedPoint Need(ELeadershipCategory category)
	{
		return CLeadership.Needed(Simulation.State, Player, category);
	}

	/// <summary>
	/// The queue's lines, put in the queue's order when it is not the one shown and filled every frame. A project still on it
	/// keeps its line, and the list stays where it is scrolled to, as the original puts the research queue's scrollbar back
	/// (docs/mechanics/interface.md, section 2).
	/// </summary>
	private void ShowQueue(CGameState state, CCountry country, Func<string, string> localise)
	{
		if (_queueList is null)
		{
			return;
		}
		if (!_queue.Select(line => line.Technology.Name).SequenceEqual(country.ResearchQueue, StringComparer.OrdinalIgnoreCase))
		{
			var had = new Dictionary<string, CCurrentResearchEntry>(StringComparer.OrdinalIgnoreCase);
			foreach (CCurrentResearchEntry line in _queue)
			{
				had.TryAdd(line.Technology.Name, line);
			}
			_queue.Clear();
			_queueSaid = string.Join(' ', country.ResearchQueue);
			foreach (string name in country.ResearchQueue)
			{
				if (had.Remove(name, out CCurrentResearchEntry? kept))
				{
					_queue.Add(kept);
					continue;
				}
				if (!state.Technologies.TryGetValue(name, out CTechnology? technology)
					|| CCurrentResearchEntry.Create(Context, technology) is not { } line)
				{
					continue;
				}
				line.Pressed += () => Select(technology);
				line.Cancelled += () => ToggleResearch(technology);
				line.Reordered += by => Reorder(technology, by);
				line.Window.SetTooltips(element => new CTooltip
				{
					Text = CTechnologyTooltips.QueueLine(localise, Player, technology, element, Simulation.State,
						CResearch.ShareOut(Simulation.State, Player, CLeadership.Allocated(Player, ELeadershipCategory.Research))
							.GetValueOrDefault(technology.Name)),
				});
				_queue.Add(line);
			}
			_queueList.Arrange(_queue.ConvertAll(line => (Control)line.Window));
		}

		foreach (CCurrentResearchEntry line in _queue)
		{
			line.Update(state, country, _given.GetValueOrDefault(line.Technology.Name), localise);
		}
	}

	/// <summary>Chooses a technology by its key, as clicking it in the tree would. An unknown key chooses none.</summary>
	public void SelectByKey(string key)
	{
		Make();
		Select(Simulation.State.Technologies.GetValueOrDefault(key));
	}

	/// <summary>The tree's entry the panel is about, told so.</summary>
	private CGuiWindow? _lookedAt;

	private const string LookedAtFact = "looked_at";

	/// <summary>Chooses the technology the panel is about, or none; a press makes the panel again, the same technology's too.</summary>
	private void Select(CTechnology? technology)
	{
		if (HasPages)
		{
			_lookedAt?.Publish(LookedAtFact, "no");          // which card the panel is about: none once it is shut
			_lookedAt = technology is null ? null : Folder(technology.Folder).Find(entry => entry.Technology == technology)?.Window;
			_lookedAt?.Publish(LookedAtFact, "yes");
		}
		_selected = technology;
		// A mod's view over the panel (its description scrolled) back at its top for another technology.
		_detailsWindow?.ResetView();
		_detailsAsked = technology is not null;
		if (technology is not null && technology.Folder.Length > 0
			&& _folders.Any(folder => folder.Folder.Equals(technology.Folder, StringComparison.OrdinalIgnoreCase)))
		{
			_folder = technology.Folder;                     // chosen from the queue, its folder comes up
			_onSkills = false;
		}
	}

	/// <summary>
	/// The panel's own key: the research started or stopped, and with that done the panel shut where a mod declares the screen's
	/// home (technologyscreen.md, section 7). A press that was not taken leaves it up.
	/// </summary>
	private void StartOrStop()
	{
		if (ToggleResearch(_selected) && _home is not null)
		{
			Select(null);
		}
	}

	/// <summary>Puts a technology at the end of the queue, or takes it off, and answers whether the order was taken.</summary>
	private bool ToggleResearch(CTechnology? technology)
	{
		if (technology is null)
		{
			return false;
		}
		List<string> queue = Player.ResearchQueue.ToList();
		if (!queue.Remove(technology.Name))
		{
			if (!CResearch.MayResearchNext(Simulation.State, Player, technology))
			{
				return false;
			}
			queue.Add(technology.Name);
		}
		return Simulation.Post(new CSetResearchQueueCommand(Player.Tag, queue));
	}

	private void Reorder(CTechnology technology, int by)
	{
		List<string> queue = Player.ResearchQueue.ToList();
		int from = queue.IndexOf(technology.Name);
		if (from < 0)
		{
			return;
		}
		int to = by == int.MinValue ? 0 : by == int.MaxValue ? queue.Count - 1 : Math.Clamp(from + by, 0, queue.Count - 1);
		if (to == from)
		{
			return;
		}
		queue.RemoveAt(from);
		queue.Insert(to, technology.Name);
		Simulation.Post(new CSetResearchQueueCommand(Player.Tag, queue));
	}

	protected override void Tick(double delta)
	{
		Send(_sliders?.Due(delta));
	}

	/// <summary>While the screen is not up, a change of the total is followed as it is when it is - ours (sliders.md, section 3).</summary>
	protected override void Unseen(double delta)
	{
		CSliderPanel sliders = Sliders();
		sliders.Follow(Player.TotalLeadership, Player.LeadershipShares, SlidersOwned);
		Send(sliders.Due(delta));
	}

	protected override void Closing()
	{
		Send(_sliders?.Flush());
		_finder?.Clear();                                   // opened again it is about nothing searched for, as the screens of nations are
	}

	/// <summary>
	/// The sliders' amounts and locks, made the first time they are asked for - the first frame of the game, the screen up
	/// or not - and their windows attached when the screen is made. The screen keeps no locks of its own: its sliders start
	/// locked as the production screen's first four entries said when the game was entered - when the original builds
	/// this screen - officers by the fourth and research by the first, and it never writes them (sliders.md, section 3).
	/// Not as they stand when the screen is first opened, which once let a lock set on the production screen in play come
	/// up here, which the original's never does.
	/// </summary>
	private CSliderPanel Sliders()
	{
		if (_sliders is null)
		{
			_sliders = new CSliderPanel(SliderOrder.Length);
			_sliders.LoadLocks(share => CTechnologyScreenText.StartsLocked(LocksAsEntered, share));
		}
		return _sliders;
	}

	/// <summary>Whether what the sliders hold is the player's to send: not under Ai Control or Slider AI, and not a game played back.</summary>
	private bool SlidersOwned => Simulation.TakesCommands && Simulation.State.AutomationOf(Player.Tag).Technology is not (1 or 3);

	/// <summary>What the player set, posted - nothing while the AI holds the sliders, under Ai Control or Slider AI [exe].</summary>
	private void Send(CFixed15[]? shares)
	{
		if (shares is not null && Simulation.State.AutomationOf(Player.Tag).Technology is not (1 or 3))
		{
			Simulation.Post(new CSetLeadershipSharesCommand(Player.Tag, shares));
		}
	}
}
