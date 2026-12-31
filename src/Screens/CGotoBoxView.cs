using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.Screens;

/// <summary>
/// The go-to box beside the minimap, <c>goto_box</c>: a province's name typed, or its number, and the map moved there. The list is made again as the text changes; a click on a row goes at once. Nothing is selected,
/// and the game goes on. See <c>docs/mechanics/convoywindows.md</c>, section 8.
/// </summary>
public sealed partial class CGotoBoxView : Control
{
	private CGuiContext _context = null!;
	private CGameState _state = null!;
	private CGuiWindow? _window;
	private CGuiListBox? _list;
	private CGuiTextBox? _edit;
	private CGuiButton? _goTo;
	private string _shown = "";

	public void Setup(CGuiContext context, CGameState state)
	{
		_context = context;
		_state = state;
	}

	/// <summary>The map shown at this province.</summary>
	public event Action<int>? ProvinceChosen;

	public bool IsOpen => _window is { IsUp: true };

	public override void _Ready()
	{
		Name = "GotoBox";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, CGotoBoxText.WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_list = _window.FindListBox("provinces");
		_edit = _window.FindTextBox("goto_edit");
		_edit?.MakeEditable();
		if (_edit is not null)
		{
			_edit.Entered += () => Go(exact: false);
		}
		_goTo = _window.TryFindButton("goto");
		if (_goTo is not null)
		{
			_goTo.Pressed += () => Go(exact: false);
		}
		if (_window.TryFindButton("cancel") is { } cancel)
		{
			cancel.Pressed += () => _window.HideGoing();
		}
		_window.PutAwayBy(_window.HideGoing);
		_window.Visible = false;
	}

	public void Show()
	{
		if (_window is null)
		{
			return;
		}
		_window.ShowAgain();
		_edit?.TakeKeyboard();
		ShowList();
	}

	private string Typed => _edit?.Editor?.Text ?? "";

	public override void _Process(double delta)
	{
		if (IsOpen && Typed != _shown)
		{
			ShowList();
		}
	}

	public override void _Input(InputEvent input)
	{
		if (IsOpen && _edit?.HasKeyboard != false && input is InputEventKey { Pressed: true, Keycode: Key.Enter or Key.KpEnter })
		{
			Go(exact: false);
			GetViewport().SetInputAsHandled();
		}
	}

	private void ShowList()
	{
		if (_list is null)
		{
			return;
		}
		_shown = Typed;
		_list.Clear();
		if (_window is { IsDeclared: true } declared)
		{
			ShowFound(declared, _list);
			return;
		}
		(var rows, bool mayGo) = CGotoBoxText.Filter(_state, _shown);
		foreach (CProvince province in rows)
		{
			if (CGuiWindow.CreateEntry(_context, CGotoBoxText.RowName, CGotoBoxText.WindowName) is not { } row || row.TryFindButton("game") is not { } button)
			{
				continue;
			}
			int id = province.Id;
			button.SetText(province.Name);
			button.Pressed += () => Leave(id);
			_list.Add(row);
		}
		if (_goTo is not null)
		{
			_goTo.Disabled = !mayGo;
		}
	}

	/// <summary>What a mod's list offers, the best first: Go and Enter take that one.</summary>
	private List<CProvince> _found = new();

	/// <summary>
	/// Ours, where a mod declares the box: the provinces found in the order <see cref="CGotoBoxText.Found"/> has them, a row told
	/// by facts where it is - <c>region</c>, <c>country</c> and its flag as a text draws one, <c>owner</c> -, each made as it comes near the view.
	/// </summary>
	private void ShowFound(CGuiWindow window, CGuiListBox list)
	{
		(_found, bool more) = CGotoBoxText.Found(_state, _shown);
		window.Publish("found", _found.Count > 0 ? "yes" : _shown.Trim().Length > 1 ? "no" : "none");
		window.Publish("more", more ? "yes" : "no");
		if (_goTo is not null)
		{
			_goTo.Disabled = _found.Count == 0;
		}
		List<CProvince> found = _found;
		list.Fill(() =>
		{
			float height = 0f;
			for (int at = 0; at < found.Count; at++)
			{
				CProvince province = found[at];
				if (at > 0)
				{
					list.AddLater(height, () => FoundRow(province));
				}
				else if (FoundRow(province) is { } first)
				{
					list.Add(first);
					height = first.Size.Y;
				}
			}
		});
		list.ScrollTo(0);
	}

	private CGuiWindow? FoundRow(CProvince province)
	{
		if (CGuiWindow.CreateEntry(_context, CGotoBoxText.RowName, CGotoBoxText.WindowName) is not { } row || row.TryFindButton("game") is not { } button)
		{
			return null;
		}
		Func<string, string> localise = _context.Localisation.Localise;
		CCountry? owner = _state.Country(province.Owner);
		row.Publish("province", province.Name);
		row.Publish("region", CGotoBoxText.Region(localise, _state, province) is { Length: > 0 } region ? region : "none");
		row.Publish("owner", owner is null ? "none" : "@" + owner.Tag.Value);
		row.Publish("country", owner?.Name ?? "none");
		int id = province.Id;
		button.Pressed += () => Leave(id);
		return row;
	}

	private void Go(bool exact)
	{
		if (_window is { IsDeclared: true })
		{
			if (Typed != _shown)
			{
				ShowList();                                 // typed and entered within one frame
			}
			Leave(_found.Count > 0 ? _found[0].Id : 0);
			return;
		}
		int province = CGotoBoxText.Target(_state, Typed, exact);
		if (province != 0)
		{
			Leave(province);
		}
		else
		{
			Leave(0);
		}
	}

	/// <summary>The map moved, and the box emptied and put away.</summary>
	private void Leave(int province)
	{
		if (province != 0)
		{
			ProvinceChosen?.Invoke(province);
		}
		if (_edit is not null)
		{
			_edit.Text = "";
			if (_edit.Editor is { } editor)
			{
				editor.Text = "";
			}
		}
		_shown = "";
		_list?.Clear();
		// One a mod declares with a way out takes it first (uilanguage.md, section 14).
		_window?.HideGoing();
	}
}
