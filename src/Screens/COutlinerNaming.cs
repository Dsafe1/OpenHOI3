using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim.Construction;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Screens;

/// <summary>
/// The box a group's name is typed in, put over the row it is for: the mod's window <c>openhoi_outliner_naming</c>. Enter
/// or a click elsewhere keeps the name, Escape does not. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public partial class COutlinerNaming : Control
{
	private CGuiWindow? _window;
	private CGuiTextBox? _box;
	private Func<Control?>? _over;
	private Action<string>? _named;

	public void Setup(CGuiContext context)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (context.Types.FindWindow(COutlinerGroupText.NamingWindow) is null)
		{
			return;
		}
		_window = CGuiWindow.CreateEntry(context, COutlinerGroupText.NamingWindow);
		_box = _window?.FindTextBox(COutlinerGroupText.NamingBox);
		if (_window is null || _box?.Editor is not { } editor)
		{
			return;
		}
		AddChild(_window);
		_window.Visible = false;
		editor.AlsoRefused = CProductionNote.Refused;
		editor.MostCharacters = COutlinerGroup.MostCharacters;
		_box.GivesUpKeyboard = true;
		_box.Tooltip = () => new CTooltip { Text = context.Localisation.Localise(COutlinerGroupText.NamingKey) };
		_box.Entered += () => Close(keep: true);
	}

	/// <summary>A name asked for, over the row <paramref name="over"/> gives while there is one.</summary>
	public void Ask(string name, Func<Control?> over, Action<string> named)
	{
		if (_window is null || _box is null)
		{
			return;
		}
		Close(keep: true);
		_over = over;
		_named = named;
		_box.Text = name;
		_window.Visible = true;
		Follow();
		_box.TakeKeyboard();
		_box.Editor!.SelectAll();
	}

	private void Close(bool keep)
	{
		if (_named is not { } named || _box is null)
		{
			return;
		}
		_named = null;
		_over = null;
		_window!.Visible = false;
		_box.DropKeyboard();
		if (keep && _box.Text.Trim().Length > 0)
		{
			named(_box.Text);
		}
	}

	/// <summary>Each frame: the box over its row, and what is typed kept once the player is done or the row out of sight.</summary>
	public void Update()
	{
		if (_named is not null && (!Follow() || !_box!.HasKeyboard))
		{
			Close(keep: true);
		}
	}

	/// <summary>The outliner is shut: what was typed is kept.</summary>
	public void Done() => Close(keep: true);

	private bool Follow()
	{
		if (_over?.Invoke() is not { } row || !row.IsVisibleInTree())
		{
			return false;
		}
		_window!.Position = row.GlobalPosition;
		return true;
	}

	public override void _Input(InputEvent input)
	{
		if (_named is not null && input is InputEventKey { Pressed: true, Keycode: Key.Escape })
		{
			Close(keep: false);
			GetViewport().SetInputAsHandled();
		}
	}
}
