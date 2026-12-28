using System;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>
/// The row of one of the player's groups in the outliner, or of a headquarters where the section is by those: the mod's window <c>openhoi_outliner_group</c>, its button the
/// whole row, an arrow that shows whether the group is open, its name, how many it holds, and on a closed one a mark while
/// units in it fight or move. See <c>docs/mechanics/outliner.md</c>, section 10.
/// </summary>
public sealed class COutlinerGroupEntry
{
	private readonly COutlinerRow _row;
	private readonly CGuiTextBox? _name;
	private readonly CGuiTextBox? _count;
	private readonly CGuiIcon? _arrow;
	private readonly CGuiIcon? _mark;

	/// <summary>Raised when the row is pressed, with whether Ctrl was held: the group is opened or closed, or its units selected.</summary>
	public event Action<bool>? Chosen;

	/// <summary>Raised as the row's button goes down: a drag of the group may follow.</summary>
	public event Action? DragStarted;

	/// <summary>Raised by the right button: what may be done with the group.</summary>
	public event Action? MenuAsked;

	private COutlinerGroupEntry(CGuiContext context, CGuiWindow window, COutlinerRow row)
	{
		Window = window;
		_row = row;
		_name = window.FindTextBox(COutlinerGroupText.NameName);
		_count = window.FindTextBox(COutlinerGroupText.CountName);
		_arrow = window.FindIcon(COutlinerGroupText.ArrowName);
		_mark = window.FindIcon(COutlinerGroupText.MarkName);
		window.SetTooltips(_ => COutlinerGroupText.Group(context.Localisation.Localise, row));
		if (window.FindButton(COutlinerGroupText.RowName) is { } button)
		{
			button.Pressed += () => Chosen?.Invoke(button.LastPressCtrl);
			button.HeldDown += () => DragStarted?.Invoke();
			button.RightPressed += () => MenuAsked?.Invoke();
		}
		Update();
	}

	public CGuiWindow Window { get; }

	public static COutlinerGroupEntry? Create(CGuiContext context, COutlinerRow row)
	{
		return CGuiWindow.CreateEntry(context, COutlinerGroupText.GroupWindow) is { } window
			? new COutlinerGroupEntry(context, window, row) : null;
	}

	/// <summary>Each frame: the name, which the player may have changed, the figures, the arrow and the mark.</summary>
	public void Update()
	{
		if (_name is not null)
		{
			_name.Text = _row.GroupName;
		}
		if (_count is not null)
		{
			_count.Text = COutlinerGroupText.Count(_row.Held!);
		}
		_arrow?.SetFrame(_row.IsGroupOpen ? 2 : 1);
		ShowMark(_mark, _row.IsGroupOpen ? 0 : COutlinerGroupText.Mark(_row.Held!));
	}

	/// <summary>A mark's picture of two frames, or none of it.</summary>
	public static void ShowMark(CGuiIcon? icon, int frame)
	{
		if (icon is null)
		{
			return;
		}
		icon.Visible = frame > 0;
		if (frame > 0)
		{
			icon.SetFrame(frame);
		}
	}
}
