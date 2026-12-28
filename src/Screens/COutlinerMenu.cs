using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>
/// What a right click on a group of the outliner opens beside the mouse: the mod's window <c>openhoi_outliner_menu</c>,
/// with buttons to rename the group, sort its units and delete it; or on a headquarters <c>openhoi_outliner_hq_menu</c>,
/// with those that sort alone. A press elsewhere or Escape shuts it. See
/// <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public partial class COutlinerMenu : Control
{
	private CGuiWindow? _window;
	private readonly Dictionary<string, Action> _actions = new();
	private Vector2 _mouse;

	/// <param name="name">Which of the two windows it is.</param>
	public void Setup(CGuiContext context, string name)
	{
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (context.Types.FindWindow(name) is null
			|| CGuiWindow.CreateEntry(context, name) is not { } window)
		{
			return;
		}
		_window = window;
		AddChild(window);
		window.Visible = false;
		Wire(context, COutlinerGroupText.SortNameButton, COutlinerGroupText.SortNameKey);
		Wire(context, COutlinerGroupText.SortSizeButton, COutlinerGroupText.SortSizeKey);
		if (name == COutlinerGroupText.MenuWindow)
		{
			Wire(context, COutlinerGroupText.RenameButton, COutlinerGroupText.RenameKey);
			Wire(context, COutlinerGroupText.DeleteButton, COutlinerGroupText.DeleteKey);
		}
	}

	private void Wire(CGuiContext context, string name, string key)
	{
		if (_window!.FindButton(name) is { } button)
		{
			button.SetText(context.Localisation.Localise(key));
			button.Pressed += () =>
			{
				Shut();
				_actions.GetValueOrDefault(name)?.Invoke();
			};
		}
	}

	/// <summary>Opened beside the mouse, with what each of its buttons does.</summary>
	public void Open(params (string Button, Action Action)[] actions)
	{
		if (_window is null)
		{
			return;
		}
		_actions.Clear();
		foreach ((string button, Action action) in actions)
		{
			_actions[button] = action;
		}
		_window.Visible = true;
		Vector2 screen = GetViewportRect().Size;
		_window.Position = new Vector2(Mathf.Min(_mouse.X, screen.X - _window.Size.X), Mathf.Min(_mouse.Y, screen.Y - _window.Size.Y));
	}

	public bool IsOpen => _window is { Visible: true };

	public void Shut()
	{
		if (_window is not null)
		{
			_window.Visible = false;
		}
	}

	public override void _Input(InputEvent input)
	{
		if (input is InputEventMouse mouse)
		{
			_mouse = mouse.Position;
		}
		if (_window is not { Visible: true } window || !IsVisibleInTree())
		{
			return;
		}
		if (input is InputEventMouseButton { Pressed: true } press && !window.GetGlobalRect().HasPoint(press.Position))
		{
			Shut();
		}
		else if (input is InputEventKey { Pressed: true, Keycode: Key.Escape })
		{
			Shut();
			GetViewport().SetInputAsHandled();
		}
	}
}
