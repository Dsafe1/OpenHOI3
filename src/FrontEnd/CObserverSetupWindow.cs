using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.FrontEnd;

/// <summary>
/// The window an observer game asks its set-up's choices in before it starts (<c>docs/mechanics/observer.md</c>, section 2).
/// It is the mod's: <c>openhoi_observer_setup</c> with the list <c>list</c> and the buttons <c>start</c>, <c>back</c> and
/// <c>reset</c>, and a row <c>openhoi_observer_setup_entry</c> for each event, with the texts <c>event</c> and <c>option</c>
/// and the buttons <c>previous</c> and <c>next</c>. With either undeclared nothing is asked.
/// </summary>
public sealed partial class CObserverSetupWindow : Control
{
	public const string WindowName = "openhoi_observer_setup";
	public const string RowName = "openhoi_observer_setup_entry";

	private CGuiContext _context = null!;
	private CGuiWindow? _window;
	private CObserverSetup? _setup;

	/// <summary>Start pressed, with the choices as they stand.</summary>
	public event Action<CObserverSetup>? Started;

	/// <summary>Whether a new game may still be begun: the lobby behind the window can be turned to a save or to nothing.</summary>
	private Func<bool> _mayStart = () => true;

	public void Setup(CGuiContext context, Func<bool> mayStart)
	{
		_context = context;
		_mayStart = mayStart;
	}

	public override void _Process(double delta)
	{
		if (_window is { Visible: true } && !_mayStart())
		{
			Shut();
		}
	}

	private Func<string, string> Localise => _context.Localisation.Localise;

	public override void _Ready()
	{
		Name = "ObserverSetup";
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		if (_context.Types.FindWindow(WindowName) is null || _context.Types.FindWindow(RowName) is null
			|| CGuiWindow.Create(_context, WindowName) is not { } window || window.FindListBox("list") is null)
		{
			return;
		}
		_window = window;
		_window.Visible = false;
		AddChild(_window);
		if (Button("start", CObserverText.StartKey, CObserverText.Start) is { } start)
		{
			start.Pressed += () =>
			{
				if (_setup is { } chosen && _mayStart())
				{
					Shut();
					Started?.Invoke(chosen);
				}
			};
		}
		if (Button("back", CObserverText.BackKey, CObserverText.Back) is { } back)
		{
			back.Pressed += Shut;
		}
		if (Button("reset", CObserverText.ResetKey, CObserverText.Reset) is { } reset)
		{
			string tip = CReplayText.Text(Localise, CObserverText.ResetTipKey, CObserverText.ResetTip);
			reset.Tooltip = () => new CTooltip { Text = tip };
			reset.Pressed += () =>
			{
				_setup?.Reset();
				ShowOptions();
			};
		}
	}

	private CGuiButton? Button(string name, string key, string words)
	{
		CGuiButton? button = _window!.TryFindButton(name);
		button?.SetText(CReplayText.Text(Localise, key, words));
		return button;
	}

	/// <summary>Opened on the choices given; false where the mod declares no window for them.</summary>
	public bool Open(CObserverSetup setup)
	{
		if (_window?.FindListBox("list") is not { } list)
		{
			return false;
		}
		_setup = setup;
		list.Clear();
		foreach (CObserverRow row in setup.Rows)
		{
			if (CGuiWindow.CreateEntry(_context, RowName) is not { } entry)
			{
				continue;
			}
			CGuiTextBox? option = entry.FindTextBox("option");
			if (entry.FindTextBox("event") is { } title)
			{
				title.Text = Localise(row.Event.Title);
			}
			void Step(int by)
			{
				row.Step(by);
				ShowOption(option, row);
			}
			if (entry.TryFindButton("previous") is { } previous)
			{
				previous.Pressed += () => Step(-1);
			}
			if (entry.TryFindButton("next") is { } next)
			{
				next.Pressed += () => Step(1);
			}
			if (row.Event.Description.Length > 0)
			{
				string about = Localise(row.Event.Description);
				entry.SetTooltips(_ => new CTooltip { Text = about }, "event", "option");
			}
			list.Add(entry);
		}
		ShowOptions();
		_window.Visible = true;
		return true;
	}

	private void ShowOptions()
	{
		if (_window?.FindListBox("list") is not { } list || _setup is null)
		{
			return;
		}
		for (int index = 0; index < list.Entries.Count && index < _setup.Rows.Count; index++)
		{
			ShowOption((list.Entries[index] as CGuiWindow)?.FindTextBox("option"), _setup.Rows[index]);
		}
	}

	private void ShowOption(CGuiTextBox? box, CObserverRow row)
	{
		if (box is not null)
		{
			box.Text = Localise(row.Event.Options[row.Chosen].Name);
		}
	}

	public void Shut()
	{
		if (_window is not null)
		{
			_window.Visible = false;
		}
	}
}
