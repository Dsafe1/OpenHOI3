using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, where a mod declares it: what a theatre asks for, each kind of unit a line in words, with the order for all of it - the
/// window <c>openhoi_theatre_needs</c> that a row of the production screen's needs opens in place of ordering at once. See
/// <c>docs/mechanics/productionscreen.md</c>, section 10.
/// </summary>
public sealed class CTheatreNeedsWindow
{
	private const string WindowName = "openhoi_theatre_needs";
	private const string RowName = "openhoi_theatre_need";
	private const string CounterPrefix = "GFX_counter_";

	private readonly CGuiContext _context;
	private readonly CGuiWindow _window;
	private readonly CGuiListBox? _list;
	private readonly CGuiTextBox? _title;
	private readonly CGuiButton? _build;
	private CAiNeedEntry? _of;
	private List<(string Type, int Count)> _shown = new();

	private CTheatreNeedsWindow(CGuiContext context, CGuiWindow window)
	{
		_context = context;
		_window = window;
		_list = window.FindListBox("needs");
		_title = window.FindTextBox("title");
		_build = window.FindButton("build");
		if (_build is not null)
		{
			_build.Pressed += () =>
			{
				_of?.Order();
				Hide();
			};
		}
		if (window.TryFindButton("close") is { } close)
		{
			close.Pressed += Hide;
		}
		window.PutAwayBy(Hide);
	}

	/// <summary>The window, made and hidden; null where no mod declares it.</summary>
	public static CTheatreNeedsWindow? Create(Godot.Node parent, CGuiContext context)
	{
		if (CGuiWindow.CreateDeclared(context, WindowName) is not { } window)
		{
			return null;
		}
		parent.AddChild(window);
		window.ShowQuietly(false);
		return new CTheatreNeedsWindow(context, window);
	}

	public bool IsOpen => _window.IsUp;

	/// <summary>Up with a row's theatre.</summary>
	public void Show(CAiNeedEntry of)
	{
		_of = of;
		_shown = new List<(string, int)>();
		_list?.Clear();
		_window.ShowAgain();
		_window.MoveToFront();
		Refresh();
	}

	public void Hide()
	{
		_of = null;
		if (_window.IsUp)
		{
			_window.HideGoing();
		}
	}

	/// <summary>Filled again where what its theatre wants has changed; gone where the theatre has.</summary>
	/// <param name="rows">The rows that stand now, one of them the one it was opened from.</param>
	public void Refresh(IReadOnlyList<CAiNeedEntry>? rows = null)
	{
		if (_of is null || !_window.IsUp)
		{
			return;
		}
		if (rows is not null && !rows.Contains(_of))
		{
			// The rows were made again as a theatre came or went: the same theatre's new row, if it has one.
			if (rows.FirstOrDefault(row => row.IsOf(_of)) is not { } again)
			{
				Hide();
				return;
			}
			_of = again;
		}
		if (_title is not null)
		{
			_title.Text = _of.Title;
		}
		List<(string Type, int Count)> wanted = _of.Wanted();
		if (_build is not null)
		{
			_build.Disabled = wanted.Count == 0;
		}
		if (_list is null || wanted.SequenceEqual(_shown))
		{
			return;
		}
		_shown = wanted;
		_list.Fill(() =>
		{
			_list.ClearKeepingPlace();
			foreach ((string type, int count) in wanted)
			{
				if (CGuiWindow.CreateEntry(_context, RowName) is not { } row)
				{
					return;
				}
				row.TryFindIcon("counter_type")?.SetSprite(CounterPrefix + type);
				if (row.FindTextBox("name") is { } name)
				{
					name.Text = _context.Localisation.Localise(type);
				}
				if (row.FindTextBox("count") is { } figure)
				{
					figure.Text = count.ToString(CultureInfo.InvariantCulture);
				}
				_list.Add(row);
			}
		});
	}
}
