using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Gui;

/// <summary>
/// A window put away for good whose list holds many rows, freed over some frames as such rows are made: a few rows a frame,
/// then the window and this. Freed whole, the leader window's hundred and fifty rows held the frame it shut in some 35 ms.
/// The window is hidden already and nothing of a screen's holds it any more, and its list lets go of the rows before the first
/// is freed: the window is in the tree until the last, and is laid out there where the look is switched. What holds the
/// window going takes it whole.
/// </summary>
public sealed partial class CFreeBySteps : Node
{
	/// <summary>Rows freed a frame.</summary>
	private const int RowsAFrame = 8;

	private readonly CGuiWindow _window;
	private readonly Queue<Control> _rows;

	private CFreeBySteps(CGuiWindow window, IEnumerable<Control> rows)
	{
		Name = "FreeBySteps";
		_window = window;
		_rows = new Queue<Control>(rows);
	}

	/// <summary>The window freed by steps where it is hidden in the tree; at once where it is in none.</summary>
	public static void Take(CGuiWindow window, CGuiListBox? list)
	{
		if (list is null || list.Count <= RowsAFrame || !window.IsInsideTree() || window.IsQueuedForDeletion())
		{
			window.QueueFree();
			return;
		}
		window.GetParent().AddChild(new CFreeBySteps(window, list.HandOver()));
	}

	public override void _Process(double delta)
	{
		if (!IsInstanceValid(_window) || _window.IsQueuedForDeletion())
		{
			QueueFree();
			return;
		}
		for (int i = 0; i < RowsAFrame && _rows.Count > 0; i++)
		{
			Control row = _rows.Dequeue();
			if (IsInstanceValid(row))
			{
				row.QueueFree();
			}
		}
		if (_rows.Count == 0)
		{
			_window.QueueFree();
			QueueFree();
		}
	}
}
