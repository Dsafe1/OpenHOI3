using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>
/// The original's <c>DefaultConfirm</c>: a title, a text, and a button that agrees and
/// one that declines. Either takes it down; only the first does what was asked. What
/// raises the leader window's is in <c>docs/mechanics/leaders.md</c>, section 12.
/// </summary>
public sealed class CConfirmDialog
{
	private readonly CGuiWindow _window;

	/// <summary>Raised when the player agrees, just before the dialog goes.</summary>
	public event Action? Agreed;

	/// <summary>What a dialog is about, told to what declares its window; nothing where its opener has nothing to say.</summary>
	public static void Tell(CGuiWindow window, CDialogSubject? about)
	{
		if (about is null)
		{
			return;
		}
		foreach ((string fact, string value) in about.Facts())
		{
			window.Publish(fact, value);
		}
	}

	private CConfirmDialog(Node parent, CGuiWindow window, string title, string text, CDialogSubject? about)
	{
		_window = window;
		Tell(window, about);
		// Where a mod gives the dialog a motion it is put up hidden and then shown, so its way in plays
		// (frontendlook.md, section 8).
		if (window.HasMotion)
		{
			window.ShowQuietly(false);
			parent.AddChild(window);
			window.Visible = true;
		}
		else
		{
			CGuiWindow.PutUp(parent, window);
		}
		if (window.FindTextBox("Title") is { } titleBox)
		{
			titleBox.Text = title;
		}
		if (window.FindTextBox("Description") is { } textBox)
		{
			textBox.Text = text;
		}
		if (window.FindButton("AgreeButton") is { } agree)
		{
			agree.Pressed += () =>
			{
				Agreed?.Invoke();
				Close();
			};
		}
		// DefaultInfoDialog has the one button.
		if (window.TryFindButton("DeclineButton") is { } decline)
		{
			decline.Pressed += Close;
		}
	}

	/// <param name="about">What it is asked of, for a mod that declares the window: its keys' words and what it shows under the question.</param>
	/// <param name="overVeil">Whether its opener has a veil up already that it stands over, in the place of its own.</param>
	public static CConfirmDialog? Open(Node parent, CGuiContext context, string windowName, string title, string text, CDialogSubject? about = null,
		bool overVeil = false)
	{
		CGuiWindow? window = CGuiWindow.Create(context, windowName);
		if (overVeil)
		{
			window?.OwnSurface?.LeaveVeil();
		}
		return window is null ? null : new CConfirmDialog(parent, window, title, text, about);
	}

	public bool IsOpen => GodotObject.IsInstanceValid(_window) && !_window.IsQueuedForDeletion() && !_window.IsLeaving;

	/// <summary>The dialog's window, for what else its opener puts on it - the shields of a <c>DefaultDialog</c>.</summary>
	public CGuiWindow Window => _window;

	public void Close()
	{
		if (IsOpen && _window.IsDeclared)
		{
			// A mod's declared window goes its own way out, where it gives one, and is freed after (uilanguage.md, section 14).
			CGuiWindow.FreeGoing(_window, _window);
			return;
		}
		if (IsOpen)
		{
			// Hidden first, so a way out a mod gives it plays: the picture of it goes on its own as the window goes.
			if (_window.HasMotion && _window.Visible)
			{
				_window.Visible = false;
			}
			_window.QueueFree();
		}
	}
}
