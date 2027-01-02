using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Console;
using OpenHOI3.Sim;

namespace OpenHOI3.Screens;

/// <summary>
/// The console: <c>console_wnd</c>, a list of what has been answered above a line to type on, opened by <c>§</c> and
/// <c>`</c>. The up and down arrows go through what has been typed, and Tab completes a word. See <c>docs/mechanics/console.md</c>.
/// </summary>
public sealed partial class CConsoleView : Control
{
	private const string WindowName = "console_wnd";
	private const string EntryName = "console_entry_wnd";

	private readonly List<string> _lines = new();
	private CGuiContext _context = null!;
	private CConsoleRunner _runner = null!;
	private CConsoleHistory _history = null!;
	private System.Func<CGameState> _state = null!;
	private CGuiWindow? _window;
	private CGuiListBox? _list;
	private CGuiTextBox? _edit;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CConsoleRunner runner, CConsoleHistory history, System.Func<CGameState> state)
	{
		_context = context;
		_runner = runner;
		_history = history;
		_state = state;
	}

	public override void _Ready()
	{
		Name = "Console";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_window = CGuiWindow.Create(_context, WindowName);
		if (_window is null)
		{
			return;
		}
		AddChild(_window);
		_list = _window.FindListBox("console_list");
		_edit = _window.FindTextBox("console_edit");
		if (_edit is not null)
		{
			_edit.MakeEditable();
			if (_edit.Editor is { } editor)
			{
				editor.AlsoRefused = "§`";
				editor.Text = "";
			}
			_edit.Entered += Submit;
		}
		Visible = false;
	}

	public bool IsOpen => Visible;

	/// <summary>What has been answered, as printed.</summary>
	public IReadOnlyList<string> Lines => _lines;

	public IReadOnlyList<string> History => _history.Lines;

	/// <summary>What the console of the session before held, when that one gives the game over to this.</summary>
	public void Restore(IReadOnlyList<string> lines, IReadOnlyList<string> history, bool open)
	{
		_history.Replace(history);
		foreach (string line in lines)
		{
			Add(line);
		}
		_list?.ShowLast();
		if (open)
		{
			Toggle();
		}
	}

	/// <summary>Opens it where it is shut, with the keyboard, and shuts it where it is open.</summary>
	public void Toggle()
	{
		Visible = !Visible;
		if (Visible)
		{
			_edit?.TakeKeyboard();
		}
	}

	public static bool IsConsoleKey(InputEventKey key)
	{
		return key.Unicode == 0xA7 || key.Unicode == '`' || key.Keycode == Key.Quoteleft;
	}

	public override void _Input(InputEvent input)
	{
		if (!Visible || input is not InputEventKey { Pressed: true } key)
		{
			return;
		}
		if (key.Keycode == Key.Escape)
		{
			Toggle();
			GetViewport().SetInputAsHandled();
		}
		else if (key.Keycode is Key.Up or Key.Down && _edit?.Editor is { } editor)
		{
			if ((key.Keycode == Key.Up ? _history.Older() : _history.Newer()) is { } typed)
			{
				editor.Text = typed;
				_edit.QueueRedraw();
			}
			GetViewport().SetInputAsHandled();
		}
		// Not while a window of the library's is typed into, the Wiki's or the mod's: the line keeps the keyboard under it.
		else if (key.Keycode == Key.Tab && !key.CtrlPressed && !key.AltPressed && _edit is { HasKeyboard: true }
			&& _context.TypingElsewhere?.Invoke() != true)
		{
			// Held down it would list the same words over and over.
			if (!key.Echo)
			{
				Complete();
			}
			GetViewport().SetInputAsHandled();
		}
	}

	/// <summary>The word before the caret filled in as far as it is clear, and what fits listed where that is no further.</summary>
	private void Complete()
	{
		if (_edit?.Editor is not { } editor || CConsoleCompleter.Complete(_state(), editor.Text, editor.Caret) is not { } completion)
		{
			return;
		}
		editor.ReplaceBeforeCaret(completion.From, completion.Word);
		_edit.QueueRedraw();
		if (completion.Choices.Count == 0)
		{
			return;
		}
		foreach (string row in CConsoleCompleter.Rows(completion.Choices, RowWidth(out float room), room))
		{
			Add("§W" + row);
		}
		_list?.ShowLast();
	}

	/// <summary>How wide a text is in a row of the list, and how much room a row has; every word a row of its own where neither is known.</summary>
	private System.Func<string, float> RowWidth(out float room)
	{
		room = 0;
		if (CGuiWindow.CreateEntry(_context, EntryName) is not { } row)
		{
			return _ => 1;
		}
		var type = row.FindTextBox("console_text")?.GuiType as CGuiTextBoxType;
		row.Free();
		if (type is null || _context.Fonts.Find(type.Font) is not { } font)
		{
			return _ => 1;
		}
		room = type.MaxWidth - 2f * type.BorderSize.X;
		return font.Width;
	}

	private void Submit()
	{
		if (_edit?.Editor is not { } editor)
		{
			return;
		}
		string line = editor.Text.Trim();
		editor.Text = "";
		_edit.QueueRedraw();
		if (line.Length == 0)
		{
			return;
		}
		_history.Add(line);
		CConsoleReply reply = _runner.Run(line);
		if (reply.Text.Length == 0)
		{
			return;
		}
		foreach (string answer in reply.Text.Split('\n'))
		{
			Add((reply.Ok ? "§W" : "§R") + answer);
		}
		_list?.ShowLast();
	}

	private void Add(string text)
	{
		_lines.Add(text);
		if (_list is null || CGuiWindow.CreateEntry(_context, EntryName) is not { } row)
		{
			return;
		}
		if (row.FindTextBox("console_text") is { } box)
		{
			box.Text = text;
		}
		_list.Add(row);
	}
}
