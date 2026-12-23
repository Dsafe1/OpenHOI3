using System;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim.Construction;

namespace OpenHOI3.Screens;

/// <summary>
/// One of an enhanced game's boxes for the player's note on a unit he orders: the mod's window put into one of the
/// original's, and what is in its box. See <c>docs/mechanics/buildqueue.md</c>, section 10.
/// </summary>
public sealed class CProductionNoteBox
{
	private readonly CGuiTextBox _box;

	private CProductionNoteBox(CGuiTextBox box, Func<string, string> localise, string tipKey)
	{
		_box = box;
		box.Tooltip = () => CProductionNoteText.Box(localise, tipKey, box.Text, Fits(box.Text));
		if (box.Editor is not { } editor)
		{
			return;
		}
		editor.AlsoRefused = CProductionNote.Refused;
		editor.MostCharacters = CProductionNote.MostCharacters;
		box.GivesUpKeyboard = true;
		box.Typed += () => Typed?.Invoke();
		box.Entered += GiveUpKeyboard;
	}

	/// <summary>Raised when what the box holds is changed by typing.</summary>
	public event Action? Typed;

	/// <summary>The mod's window of that name put into another, or null where no file declares it.</summary>
	/// <param name="tipKey">The key of what the box is for, in the mod's words.</param>
	public static CProductionNoteBox? Create(CGuiContext context, CGuiWindow into, string windowName, string tipKey)
	{
		if (context.Types.FindWindow(windowName) is null || CGuiWindow.Create(context, windowName) is not { } window)
		{
			return null;
		}
		into.AddChild(window);
		return window.FindTextBox(CProductionNoteText.TextName) is { } box
			? new CProductionNoteBox(box, context.Localisation.Localise, tipKey) : null;
	}

	/// <summary>The note in the box. Set by code it is shown from its beginning.</summary>
	public string Text
	{
		get => _box.Text;
		set
		{
			if (_box.Text == value)
			{
				return;
			}
			_box.Text = value;
			ShowStart();
		}
	}

	public bool ReadOnly
	{
		get => _box.ReadOnly;
		set
		{
			if (_box.ReadOnly != value)
			{
				// Pressed while it was read-only it has the keyboard and types nothing: it is not to begin to unasked.
				_box.DropKeyboard();
				_box.ReadOnly = value;
			}
		}
	}

	/// <summary>Whether the player is typing in it.</summary>
	public bool HasKeyboard => _box.HasKeyboard;

	/// <summary>Whether a note is shown whole in the box's one line.</summary>
	public bool Fits(string note)
	{
		var type = (CGuiTextBoxType)_box.GuiType;
		return _box.Measure(note) <= type.MaxWidth - 2f * type.BorderSize.X;
	}

	/// <summary>The player starts typing in it, after what it holds.</summary>
	public void TakeKeyboard()
	{
		_box.Editor?.CaretToEnd();
		_box.TakeKeyboard();
	}

	/// <summary>The player is done typing in it: the note is shown from its beginning again.</summary>
	public void GiveUpKeyboard()
	{
		_box.DropKeyboard();
		ShowStart();
	}

	/// <summary>A note longer than the box shows its first words and not its last, which is where a set text leaves the caret.</summary>
	public void ShowStart()
	{
		_box.Editor?.CaretToStart();
		_box.QueueRedraw();
	}
}
