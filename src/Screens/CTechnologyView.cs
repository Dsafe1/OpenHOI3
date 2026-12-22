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
	/// Each folder's entries once made, kept hidden while another folder is open: a folder's tree is made once - behind the
	/// loading screen where the screen is made there - not again each time it is chosen.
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
		foreach (CGuiObject? part in new CGuiObject?[] { _treeWindow, _skillsWindow, _queueList, _home, _bar })
		{
			if (part is not null)
			{
				part.Greying = usable;
			}
		}
		_sliders?.SetGreying(sliders ? EGreying.Greyed : usable);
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
			_details.StartPressed += () => ToggleResearch(_selected);
			_details.ClosePressed += () => Select(null);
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

		BuildHome(window);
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
		foreach ((string folder, CGuiButton? button, CGuiIcon? _) in _folders)
		{
			if (button is not null)
			{
				button.Visible = false;
			}
			if (home.TryFindButton(HomeTilePrefix + folder) is { } tile)
			{
				tile.Pressed += () => _folder = folder;
				_homeTiles.Add(tile);
			}
		}
		_folder = "";
		window.View?.Show(false, quietly: true);
	}

	/// <summary>The home shown or the open folder's tree, zooming one into the other as the mod's looks say.</summary>
	private void ShowHome()
	{
		if (_home is null)
		{
			return;
		}
		bool home = _folder.Length == 0;
		if (home == _homeShown)
		{
			return;
		}
		_homeShown = home;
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
		if (!home && _folderTitle is not null)
		{
			_folderTitle.Text = Context.Localisation.Find(FolderNamePrefix + _folder) ?? Context.Localisation.Localise(_folder);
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
			_skillsWindow.AddBeside(entry.Window, category.Name + PositionSuffix);
			entry.Window.SetTooltips(_ => new CTooltip
			{
				Text = CTechnologyTooltips.Skill(Context.Localisation.Localise, category),
				Delayed = CTechnologyTooltips.SkillShared(Context.Localisation.Localise, Player, category),
			});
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
		foreach (CTechTreeEntry old in _tree)
		{
			old.Window.Visible = false;
		}
		_tree = Folder(_folder);
		foreach (CTechTreeEntry entry in _tree)
		{
			entry.Window.Visible = true;
		}
	}

	/// <summary>A folder's entries - every technology of it, at the position named after it - made the first time it is asked for.</summary>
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
		foreach (CTechnology technology in Simulation.State.Technologies.Values)
		{
			if (!technology.Folder.Equals(folder, StringComparison.OrdinalIgnoreCase)
				|| CTechTreeEntry.Create(Context, technology) is not { } entry)
			{
				continue;
			}
			Place(entry.Window, technology.Name);
			entry.Window.Visible = false;
			_treeWindow.AddChild(entry.Window);
			entry.Pressed += () => Select(technology);
			entry.DoublePressed += () => ToggleResearch(technology);
			// The whole entry answers alike, whichever of its elements is under the mouse.
			entry.Window.SetTooltips(_ => CTechnologyTooltips.TreeEntry(Context.Localisation.Localise, Simulation.State, Player, technology));
			entry.Update(Simulation.State, Player, Context.Localisation.Localise);
			tree.Add(entry);
		}
		return tree;
	}

	/// <summary>Every folder's tree made behind the loading screen, so that none is made as it is first opened.</summary>
	protected override void FilledUnseen()
	{
		foreach ((string folder, CGuiButton? _, CGuiIcon? _) in _folders)
		{
			Folder(folder);
		}
	}

	protected override void Refresh()
	{
		CGameState state = Simulation.State;
		CCountry country = Player;
		Func<string, string> localise = Context.Localisation.Localise;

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

		ShowQueue(state, country, localise);
		foreach (CTechTreeEntry entry in _tree)
		{
			entry.Update(state, country, localise);
		}

		// The panel for one technology stands where the skills do.
		bool detailed = _selected is not null && _details is not null;
		if (_skillsWindow is not null)
		{
			_skillsWindow.Visible = !detailed;
		}
		if (_details is not null)
		{
			_details.Visible = detailed;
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

	/// <summary>The queue's lines, made again when the queue is not the one shown and filled every frame.</summary>
	private void ShowQueue(CGameState state, CCountry country, Func<string, string> localise)
	{
		if (_queueList is null)
		{
			return;
		}
		if (!_queue.Select(line => line.Technology.Name).SequenceEqual(country.ResearchQueue, StringComparer.OrdinalIgnoreCase))
		{
			// The original puts the research queue's scrollbar back where it was (docs/mechanics/interface.md, section 2).
			_queueList.ClearKeepingPlace();
			_queue.Clear();
			foreach (string name in country.ResearchQueue)
			{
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
				_queueList.Add(line.Window);
				_queue.Add(line);
			}
		}

		Dictionary<string, CFixedPoint> given = CResearch.ShareOut(state, country,
			CLeadership.Allocated(country, ELeadershipCategory.Research));
		foreach (CCurrentResearchEntry line in _queue)
		{
			line.Update(state, country, given.GetValueOrDefault(line.Technology.Name), localise);
		}
	}

	/// <summary>Chooses a technology by its key, as clicking it in the tree would. An unknown key chooses none.</summary>
	public void SelectByKey(string key)
	{
		Make();
		Select(Simulation.State.Technologies.GetValueOrDefault(key));
	}

	/// <summary>Chooses the technology the panel is about, or none; a press makes the panel again, the same technology's too.</summary>
	private void Select(CTechnology? technology)
	{
		_selected = technology;
		// A mod's view over the panel (its description scrolled) back at its top for another technology.
		_detailsWindow?.ResetView();
		_detailsAsked = technology is not null;
		if (technology is not null && technology.Folder.Length > 0
			&& _folders.Any(folder => folder.Folder.Equals(technology.Folder, StringComparison.OrdinalIgnoreCase)))
		{
			_folder = technology.Folder;                     // chosen from the queue, its folder comes up
		}
	}

	/// <summary>Puts a technology at the end of the queue, or takes it off.</summary>
	private void ToggleResearch(CTechnology? technology)
	{
		if (technology is null)
		{
			return;
		}
		List<string> queue = Player.ResearchQueue.ToList();
		if (!queue.Remove(technology.Name))
		{
			if (!CResearch.MayResearchNext(Simulation.State, Player, technology))
			{
				return;
			}
			queue.Add(technology.Name);
		}
		Simulation.Post(new CSetResearchQueueCommand(Player.Tag, queue));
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
	private bool SlidersOwned => Simulation.TakesCommands && Simulation.State.Automation.Technology is not (1 or 3);

	/// <summary>What the player set, posted - nothing while the AI holds the sliders, under Ai Control or Slider AI [exe].</summary>
	private void Send(CFixed15[]? shares)
	{
		if (shares is not null && Simulation.State.Automation.Technology is not (1 or 3))
		{
			Simulation.Post(new CSetLeadershipSharesCommand(Player.Tag, shares));
		}
	}
}
