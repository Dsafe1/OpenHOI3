using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// A row of the window a leader is chosen in: <c>leader_entry_land</c>,
/// <c>leader_entry_naval</c> or <c>leader_entry_air</c> by his kind, with his portrait,
/// name, skill, rank and traits, the button that gives him the unit - which may be
/// pressed only where the unit may take him - and the two that promote and demote him.
/// See <c>docs/mechanics/leaders.md</c>, section 12.
/// </summary>
public sealed class CLeaderEntry
{
	private readonly CGuiButton? _choose;
	private readonly CGuiIcon? _rank;
	private readonly CUnit _unit;
	private readonly CGuiContext _context;
	private int _shownRank;

	/// <summary>An enhanced game's search's: whether deployed leaders are listed, which the button and the two lines follow.</summary>
	private bool _deployed;
	private CGameState? _state;
	private CGuiWindow? _deployment;
	private CGuiTextBox? _deployedUnit;
	private CGuiTextBox? _deployedLocation;

	/// <summary>Raised when the row's leader is chosen for the unit.</summary>
	public event Action<CLeader>? Chosen;

	/// <summary>Raised when one of the promotion buttons is pressed: true for down.</summary>
	public event Action<CLeader, bool>? Promoted;

	private CLeaderEntry(CGuiWindow window, CGuiContext context, CLeader leader, CUnit unit, string skill)
	{
		Window = window;
		Leader = leader;
		_context = context;
		// An enhanced game's Alt and a click on the row: the leader's page (wiki.md, section 1).
		CWikiClicks.Mark(window, () => CWikiTargets.Leader(leader.Id));
		_unit = unit;
		SetText(window.FindTextBox("leader_name"), leader.Name);
		SetText(window.FindTextBox("leader_skill"), skill);
		_rank = window.FindIcon("leader_rank");
		_choose = window.FindButton("leader_button");
		if (_choose is not null)
		{
			_choose.Pressed += () => Chosen?.Invoke(Leader);
		}
		if (window.FindButton("promote") is { } promote)
		{
			promote.Pressed += () => Promoted?.Invoke(Leader, false);
		}
		if (window.FindButton("demote") is { } demote)
		{
			demote.Pressed += () => Promoted?.Invoke(Leader, true);
		}
		CTraitIconEntry.Fill(context, window.FindBox("leader_traits"), leader);
		ShowPortrait(context, window.FindIcon("photo"), leader);
		// For a mod's declaration: whether he commands the unit now, and whether he is on the way to a trait.
		window.Publish("commands", unit.Leader == leader ? "yes" : "no");
		window.Publish("gains", CLeaderTooltip.IsGaining(leader) ? "yes" : "no");
		ShowRank();
	}

	public CGuiWindow Window { get; }

	public CLeader Leader { get; }

	/// <param name="tooltip">What each element says, by its name. The name and the skill answer too where the mouse is over them, as the original's topmost element does - with nothing.</param>
	/// <param name="skill">His skill as the window writes it; his plain skill where none is given.</param>
	public static CLeaderEntry? Create(CGuiContext context, CLeader leader, CUnit unit, Func<string, CTooltip> tooltip,
		string? skill = null)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, CLeaderWindowText.EntryName(leader));
		if (window is null)
		{
			return null;
		}
		// Before the trait icons are put in, which answer for themselves.
		window.SetTooltips(tooltip, "leader_name", "leader_skill");
		return new CLeaderEntry(window, context, leader, unit, skill ?? CLeaderWindowText.Skill(leader));
	}

	/// <summary>
	/// What the original writes again each frame: where his rank is not the one shown,
	/// the strip, and whether the button may be pressed.
	/// </summary>
	public void Update()
	{
		if (Leader.Rank != _shownRank)
		{
			ShowRank();
		}
		ShowDeployment();
	}

	/// <summary>
	/// An enhanced game's search's deployed leaders listed or not (<see cref="CLeaderSearch.ListsDeployed"/>): with them,
	/// the button may give the unit a leader who commands another, and where the mod declares the window, his unit and
	/// where it is stand under his name.
	/// </summary>
	public void SetDeployed(CGameState state, bool deployed)
	{
		_state = state;
		if (deployed && _deployment is null && state.Rules.Enhanced
			&& _context.Types.FindWindow(CLeaderSearch.DeploymentWindowName) is not null
			&& CGuiWindow.Create(_context, CLeaderSearch.DeploymentWindowName) is { } lines)
		{
			Window.AddChild(lines);
			_deployment = lines;
			_deployedUnit = lines.FindTextBox(CLeaderSearch.UnitName);
			_deployedLocation = lines.FindTextBox(CLeaderSearch.LocationName);
		}
		if (deployed != _deployed)
		{
			_deployed = deployed;
			ShowRank();
		}
		ShowDeployment();
	}

	/// <summary>The two lines, kept to what he commands now and where it is - the unit may move while the window is up.</summary>
	private void ShowDeployment()
	{
		if (_deployment is null)
		{
			return;
		}
		bool shown = _deployed && Leader.Unit is not null && _state is not null;
		_deployment.Visible = shown;
		if (shown)
		{
			(string unit, string location) = CLeaderSearch.Deployment(_state!, Leader);
			SetChanged(_deployedUnit, unit);
			SetChanged(_deployedLocation, location);
		}
	}

	private static void SetChanged(CGuiTextBox? box, string text)
	{
		if (box is not null && box.Text != text)
		{
			box.Text = text;
		}
	}

	private void ShowRank()
	{
		_shownRank = Leader.Rank;
		SetRankFrame(_rank, _shownRank);
		if (_choose is not null)
		{
			_choose.Disabled = !CLeaderWindowText.MayChoose(Leader, _unit, _deployed);
		}
		Window.Publish("rank_name", CLeaderTooltip.RankName(_context.Localisation.Localise, Leader));
	}

	/// <summary>
	/// The rank strip at a rank, counted from one. *Ours:* rank 0, which the original hands
	/// the strip as frame 0, draws nothing.
	/// </summary>
	public static void SetRankFrame(CGuiIcon? strip, int rank)
	{
		if (strip is null)
		{
			return;
		}
		strip.Visible = rank > 0;
		if (rank > 0)
		{
			strip.SetFrame(rank);
		}
	}

	/// <summary>A leader's portrait in the shape of the icon's own sprite, where the install has the file.</summary>
	public static void ShowPortrait(CGuiContext context, CGuiIcon? icon, CLeader leader)
	{
		string path = CUnitPanelText.Portrait(leader);
		if (icon is not null && context.Textures.Exists(path) && context.Textures.LoadFromGamePath(path) is { } picture)
		{
			icon.ShowPicture(picture);
		}
	}

	private static void SetText(CGuiTextBox? box, string text)
	{
		if (box is not null)
		{
			box.Text = text;
		}
	}
}
