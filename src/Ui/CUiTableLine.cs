using Godot;

namespace OpenHOI3.Ui;

/// <summary>One of the lines a <see cref="CUiTableView"/> draws its rows in: moved as the table scrolls, drawn again only as it takes another row.</summary>
public partial class CUiTableLine : Control
{
	private CUiCanvasPainter? _painter;

	public CUiTableLine()
	{
		MouseFilter = MouseFilterEnum.Ignore;
		TreeExiting += () =>
		{
			_painter?.Free();
			_painter = null;
			Row = -1;
		};
	}

	/// <summary>The row it was last drawn for, -1 for none.</summary>
	public int Row { get; set; } = -1;

	/// <summary>Whether it is to be drawn again though it keeps its row: the pointer came to it, or columns to its cells.</summary>
	public bool Refresh { get; set; }

	public CUiCanvasPainter Painter(CUiClient client) =>
		_painter ??= new CUiCanvasPainter(client, GetCanvasItem());
}
