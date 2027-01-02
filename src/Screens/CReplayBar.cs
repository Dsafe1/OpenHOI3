using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// The bar over a game played back (<c>docs/replay.md</c>, section 16): that it is a replay, the country looked
/// through, and a button that lists the countries to look through instead. Both windows are the mod's -
/// <c>openhoi_replay_bar</c> with the texts <c>title</c> and <c>country</c> and the button <c>choose</c>, and
/// <c>openhoi_replay_countries</c> with the list <c>list</c> of <c>openhoi_replay_country_entry</c> rows, each a button
/// <c>pick</c> - and with neither declared there is no bar. Where the mod's file says <c>moveable</c> the bar is dragged,
/// and comes up again where it was left (section 16). It stands under the HUD, so it is not processed while hours run
/// beside the frame.
/// </summary>
public sealed partial class CReplayBar : Control
{
	public const string BarWindowName = "openhoi_replay_bar";
	public const string ListWindowName = "openhoi_replay_countries";
	public const string EntryWindowName = "openhoi_replay_country_entry";

	/// <summary>The search over the countries, where the mod declares it and its list has a place for it.</summary>
	public const string SearchWindowName = "openhoi_replay_search";

	private CGuiContext _context = null!;
	private CSimulation _simulation = null!;
	private CCountry? _looked;
	private CGuiWindow? _bar;
	private CGuiWindow? _list;

	/// <summary>
	/// Where on the screen the player last dragged the bar, where the mod's file lets it be dragged: kept from one bar to
	/// the next, which a change of country makes anew with its session. Nothing until it is dragged, and the bar comes up
	/// where its file puts it.
	/// </summary>
	private static Vector2? s_place;

	/// <summary>Where this bar came up: one that is elsewhere as it goes was dragged.</summary>
	private Vector2 _cameUpAt;

	/// <summary>Where the bar stood when its open list was last put beside it.</summary>
	private Vector2 _placedBy;

	/// <summary>Another country chosen to look through.</summary>
	public event Action<CCountryTag>? Chosen;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CCountry? looked)
	{
		_context = context;
		_simulation = simulation;
		_looked = looked;
	}

	private Func<string, string> Localise => _context.Localisation.Localise;

	public override void _Ready()
	{
		Name = "ReplayBar";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_bar = _context.Types.FindWindow(BarWindowName) is null ? null : CGuiWindow.Create(_context, BarWindowName);
		if (_bar is null)
		{
			return;
		}
		AddChild(_bar);
		if (s_place is { } place && !_bar.IsDeclared)      // a declared one remembers its place itself
		{
			_bar.DragTo(place);
		}
		_cameUpAt = _bar.GlobalPosition;
		if (_bar.TryFindElement("title") is CGuiTextBox title)
		{
			title.Text = CReplayText.Text(Localise, CReplayBarText.TitleKey, CReplayBarText.Title);
		}
		if (_bar.TryFindElement("country") is CGuiTextBox country && _looked is not null)
		{
			country.Text = CReplayBarText.Country(_looked);
		}
		if (_bar.TryFindButton("choose") is { } choose)
		{
			choose.SetText(CReplayText.Text(Localise, CReplayBarText.ChooseKey, CReplayBarText.Choose));
			string tip = CReplayText.Text(Localise, CReplayBarText.ChooseTipKey, CReplayBarText.ChooseTip);
			choose.Tooltip = () => new CTooltip { Text = tip };
			choose.Pressed += ToggleList;
		}
		// The previous and the next save (docs/replay.md, section 18): the mod's buttons, where it declares them.
		_previous = SeekButton("previous_save", -1, CReplayBarText.PreviousKey, CReplayBarText.Previous,
			CReplayBarText.PreviousTipKey, CReplayBarText.PreviousTip);
		_next = SeekButton("next_save", +1, CReplayBarText.NextKey, CReplayBarText.Next,
			CReplayBarText.NextTipKey, CReplayBarText.NextTip);
	}

	public const string SavesWindowName = "openhoi_replay_saves";
	public const string SaveEntryWindowName = "openhoi_replay_save_entry";

	/// <summary>Where the playback stands among its places and where its buttons would go; null where it cannot be moved.</summary>
	public Func<CReplaySeekView?>? Seek { get; set; }

	/// <summary>The previous save asked for (-1), or the next (+1).</summary>
	public event Action<int>? SeekRequested;

	/// <summary>A save chosen from the list a right click opens, by the number of its place.</summary>
	public event Action<int>? SeekToRequested;

	private CGuiButton? _previous;
	private CGuiButton? _next;
	private CGuiWindow? _saves;

	private CGuiButton? SeekButton(string name, int direction, string key, string words, string tipKey, string tipWords)
	{
		if (_bar!.TryFindButton(name) is not { } button)
		{
			return null;
		}
		button.SetText(CReplayText.Text(Localise, key, words));
		string tip = CReplayText.Text(Localise, tipKey, tipWords);
		button.Tooltip = () =>
		{
			CReplaySeekView? seek = Seek?.Invoke();
			int? target = direction > 0 ? seek?.Next : seek?.Previous;
			if (target is null && _bar.IsDeclared)
			{
				return CTooltip.Empty;                       // nowhere to go: the mod's bar says why it is off
			}
			return new CTooltip { Text = seek is null ? tip : CReplayBarText.SeekTip(Localise, tip, target, seek) };
		};
		button.Pressed += () => SeekRequested?.Invoke(direction);
		// A right click lists every save to go to, from either button - greyed or not.
		button.RightWhileGreyed = true;
		button.RightPressed += ToggleSaves;
		return button;
	}

	public override void _ExitTree()
	{
		if (_bar is not null && _bar.GlobalPosition.DistanceSquaredTo(_cameUpAt) > 0.25f)
		{
			s_place = _bar.GlobalPosition;
		}
	}

	/// <summary>
	/// A list the bar opens, put under it with its left edge on the bar's - or over it, where under it would run past
	/// the screen's foot, as it may once the bar is dragged down - and held inside the screen's sides.
	/// </summary>
	private void PlaceBeside(CGuiWindow window)
	{
		if (window.IsDeclared)
		{
			return;                                         // it stands by the bar where its declaration says
		}
		Rect2 screen = GetViewport().GetVisibleRect();
		Rect2 bar = _bar!.GetGlobalRect();
		Vector2 size = window.GetGlobalRect().Size;
		float y = bar.End.Y + size.Y <= screen.End.Y || bar.Position.Y - size.Y < screen.Position.Y
			? bar.End.Y
			: bar.Position.Y - size.Y;
		float x = Mathf.Clamp(bar.Position.X, screen.Position.X, Mathf.Max(screen.Position.X, screen.End.X - size.X));
		window.GlobalPosition = new Vector2(x, y);
	}

	public override void _Process(double delta)
	{
		// An open list goes with the bar as it is dragged.
		if (_bar is not null && _bar.GlobalPosition != _placedBy)
		{
			_placedBy = _bar.GlobalPosition;
			if (_list is not null)
			{
				PlaceBeside(_list);
			}
			if (_saves is not null)
			{
				PlaceBeside(_saves);
			}
		}
		CReplaySeekView? seek = Seek?.Invoke();
		if (_previous is not null)
		{
			_previous.Disabled = seek?.Previous is null;
		}
		if (_next is not null)
		{
			_next.Disabled = seek?.Next is null;
		}
	}

	/// <summary>
	/// The list of the playback's saves, under the bar: the start and every save, each with when it stands and the saves
	/// that name it - the one it stands at greyed. The mod's windows <c>openhoi_replay_saves</c>, with the list
	/// <c>list</c>, and <c>openhoi_replay_save_entry</c>, with the button <c>pick</c>; with neither declared there is none.
	/// </summary>
	private void ToggleSaves()
	{
		if (_saves is not null)
		{
			CloseSaves();
			return;
		}
		CloseList();
		if (_bar is null || Seek?.Invoke() is not { } seek || _context.Types.FindWindow(SavesWindowName) is null
			|| CGuiWindow.Create(_context, SavesWindowName) is not { } window)
		{
			return;
		}
		_saves = window;
		window.PutAwayBy(CloseSaves);
		AddChild(window);
		if (window.FindListBox("list") is { } list)
		{
			for (int place = 0; place <= seek.Count; place++)
			{
				if (CGuiWindow.CreateEntry(_context, SaveEntryWindowName) is not { } entry || entry.TryFindButton("pick") is not { } pick)
				{
					break;
				}
				pick.SetText(CReplayBarText.SaveRow(Localise, seek, place));
				bool here = place == seek.At && seek.Previous != seek.At;
				pick.Disabled = here;
				(string when, string names) = CReplayBarText.SaveParts(Localise, seek, place);
				entry.Publish("when", when);
				entry.Publish("names", names);
				entry.Publish("here", here ? "yes" : "no");
				entry.Publish("at_once", seek.AtOnce(place) ? "yes" : "no");
				int chosen = place;
				pick.Pressed += () =>
				{
					CloseSaves();
					SeekToRequested?.Invoke(chosen);
				};
				list.Add(entry);
			}
		}
		PlaceBeside(window);
	}

	private void CloseSaves()
	{
		_saves?.Leave();
		_saves = null;
	}

	private void ToggleList()
	{
		if (_list is not null)
		{
			CloseList();
			return;
		}
		CloseSaves();
		if (_bar is null || CGuiWindow.Create(_context, ListWindowName) is not { } window)
		{
			return;
		}
		_list = window;
		window.PutAwayBy(CloseList);
		AddChild(window);
		if (window.FindListBox("list") is { } list)
		{
			CGameState state = _simulation.State;
			var names = new Dictionary<Control, string>();
			if (CNationSearch.Create(_context, window, SearchWindowName) is { } search)
			{
				search.Changed += () => search.Narrow(list, names);
			}
			foreach (CCountry country in CReplayBarText.Countries(state))
			{
				if (CGuiWindow.CreateEntry(_context, EntryWindowName) is not { } entry || entry.TryFindButton("pick") is not { } pick)
				{
					break;
				}
				pick.SetText(CReplayBarText.Row(country, state.Played.Contains(country.Tag)));
				CCountryTag tag = country.Tag;
				entry.Publish("country", country.Name);
				entry.Publish("flag", "@" + tag.Value);
				entry.Publish("played", state.Played.Contains(tag) ? "yes" : "no");
				pick.Chosen = window.IsDeclared && tag == _looked?.Tag;
				names[entry] = country.Name;
				pick.Pressed += () =>
				{
					CloseList();
					if (tag != _looked?.Tag)
					{
						Chosen?.Invoke(tag);
					}
				};
				list.Add(entry);
			}
		}
		PlaceBeside(window);
	}

	private void CloseList()
	{
		_list?.Leave();
		_list = null;
	}
}
