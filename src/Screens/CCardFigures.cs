using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>
/// The figures of a brigade's or a unit's card, <c>brigade_detail</c>'s rows. In a window a mod declares the rows come as they
/// near view, the original's empty rows between the parts are left out and a part's head is told by the fact <c>head</c>; and
/// where it places <see cref="SearchWindowName"/>, the figures whose names hold what is typed there are kept alone. See
/// <c>docs/mechanics/brigadecard.md</c>, section 7.
/// </summary>
public sealed class CCardFigures
{
	/// <summary>The mod's window with a box to type in, put into the card, and the box.</summary>
	public const string SearchWindowName = "openhoi_card_search";
	public const string SearchTextName = "search_text";

	private readonly CGuiContext _context;
	private readonly CGuiWindow _window;
	private readonly CGuiListBox? _list;
	private readonly IReadOnlyList<(string Label, string Value)> _rows;

	public CCardFigures(CGuiContext context, CGuiWindow window, IReadOnlyList<(string Label, string Value)> rows)
	{
		_context = context;
		_window = window;
		_list = window.FindListBox("list");
		_rows = window.IsDeclared ? rows.Where(row => row.Label.Length > 0 || row.Value.Length > 0).ToList() : rows;
		Fill("");
		if (window.PutsIn(SearchWindowName) && context.Types.FindWindow(SearchWindowName) is not null
			&& CGuiWindow.Create(context, SearchWindowName) is { } search)
		{
			window.AddChild(search);
			if (search.FindTextBox(SearchTextName) is { } box)
			{
				box.Searches = true;
				box.Typed += () => Fill(box.Text.Trim());
			}
		}
	}

	private void Fill(string sought)
	{
		if (_list is not { } list)
		{
			return;
		}
		list.Clear();
		int found = 0;
		list.Fill(() =>
		{
			float height = 0f;
			foreach ((string Label, string Value) figure in _rows)
			{
				if (!CBrigadeCardText.Found(figure, sought))
				{
					continue;
				}
				found++;
				if (height > 0f && _window.IsDeclared)
				{
					list.AddLater(height, () => Row(figure));
				}
				else if (Row(figure) is { } row)
				{
					list.Add(row);
					height = row.Size.Y;
				}
			}
		});
		_window.Publish("found", found > 0 ? "yes" : "no");
	}

	private CGuiWindow? Row((string Label, string Value) figure)
	{
		if (CGuiWindow.CreateEntry(_context, CBrigadeCardText.RowName) is not { } row)
		{
			return null;
		}
		row.Publish("head", figure.Value.Length == 0 ? "yes" : "no");
		// What the figure is worth, for its colour; and which is the brigade's own organisation, before all that moves the most it may have.
		row.Publish("worth", CBrigadeCardText.Worth(_context.Localisation.Localise, figure));
		row.Publish("own_organisation", figure.Label == _context.Localisation.Localise("DEFAULT_ORG") ? "yes" : "no");
		if (row.FindTextBox("label") is { } label)
		{
			label.Text = figure.Label;
		}
		if (row.FindTextBox("value") is { } value)
		{
			value.Text = figure.Value;
		}
		return row;
	}
}
