using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Commands;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Screens;

/// <summary>
/// The window the attach button brings up, <c>attachment_selection_panel</c>: every unit of the country that may take the
/// selected one, and a click on a row puts it there. It goes with the panel it came from. See
/// <c>docs/mechanics/attaching.md</c>, section 2. What declares the window (<c>uilanguage.md</c>) is told by the fact
/// <c>unit</c> whose commander is chosen, and a row by <c>province</c> and <c>distance</c> where its headquarters is and how far.
/// Where the mod places <see cref="SearchWindowName"/> in it, the list may be searched and put in another order, the nearest first
/// to begin with; without it, it stands in the original's.
/// </summary>
public sealed class CAttachmentPanel
{
	/// <summary>The mod's window put into this one: a box to type a name or a province in, and the keys the list is put in order by.</summary>
	public const string SearchWindowName = "openhoi_attachment_search";

	private readonly CGuiWindow _window;
	private readonly CGuiContext _context;
	private readonly CSimulation _simulation;
	private readonly CCountry _owner;
	private readonly CUnit _unit;
	private readonly CGuiListBox? _list;
	private readonly IReadOnlyList<CUnit> _candidates;
	private readonly CGuiWindow? _search;
	private EAttachmentOrder _order = EAttachmentOrder.AsGiven;
	private string _sought = "";

	private CAttachmentPanel(Node parent, CGuiWindow window, CGuiContext context, CSimulation simulation, CCountry owner, CUnit unit)
	{
		_window = window;
		_context = context;
		_simulation = simulation;
		_owner = owner;
		_unit = unit;
		window.Publish("unit", unit.Name);
		parent.AddChild(window);
		if (window.FindButton("back_button") is { } back)
		{
			back.Pressed += Hide;
		}
		window.PutAwayBy(Hide);
		_list = window.FindListBox("list");
		_candidates = CAttachText.Candidates(simulation.State, owner, unit);
		if (_list is null)
		{
			return;
		}
		if (window.PutsIn(SearchWindowName) && context.Types.FindWindow(SearchWindowName) is not null
			&& CGuiWindow.Create(context, SearchWindowName) is { } search)
		{
			window.AddChild(search);
			_search = search;
			_order = EAttachmentOrder.Distance;
			if (search.FindTextBox("search_text") is { } box)
			{
				box.Searches = true;
				box.Typed += () =>
				{
					_sought = box.Text.Trim();
					Fill();
				};
			}
			OrderKey("by_distance", EAttachmentOrder.Distance);
			OrderKey("by_name", EAttachmentOrder.Name);
			OrderKey("by_rank", EAttachmentOrder.Rank);
			ShowOrder();
		}
		Fill();
	}

	private void OrderKey(string name, EAttachmentOrder order)
	{
		if (_search?.TryFindButton(name) is { } key)
		{
			key.Pressed += () =>
			{
				_order = order;
				ShowOrder();
				Fill();
			};
		}
	}

	private void ShowOrder()
	{
		foreach ((string name, EAttachmentOrder order) in new[]
			{ ("by_distance", EAttachmentOrder.Distance), ("by_name", EAttachmentOrder.Name), ("by_rank", EAttachmentOrder.Rank) })
		{
			if (_search?.TryFindButton(name) is { } key)
			{
				key.Chosen = order == _order;
			}
		}
	}

	/// <summary>
	/// The rows made afresh. A country may have a hundred headquarters and more: the first row tells how high one is, the rest are
	/// made as they come near.
	/// </summary>
	private void Fill()
	{
		if (_list is not { } list)
		{
			return;
		}
		list.Clear();
		List<CUnit> shown = CAttachText.Ordered(_simulation.State, _unit, _candidates, _order)
			.Where(candidate => _sought.Length == 0 || CSearchMatch.Holds(candidate.Name, _sought)
				|| CSearchMatch.Holds(_simulation.State.Province(candidate.Location).Name, _sought)).ToList();
		list.Fill(() =>
		{
			float height = 0f;
			foreach (CUnit candidate in shown)
			{
				if (height > 0f)
				{
					list.AddLater(height, () => Row(candidate));
				}
				else if (Row(candidate) is { } first)
				{
					list.Add(first);
					height = first.Size.Y;
				}
			}
		});
		_window.Publish("found", shown.Count > 0 ? "yes" : "no");
	}

	private CGuiWindow? Row(CUnit candidate)
	{
		if (CGuiWindow.CreateEntry(_context, CAttachText.RowName) is not { } row)
		{
			return null;
		}
		Fill(row, _context, _simulation.State, _unit, candidate);
		if (row.TryFindButton("assign") is { } assign)
		{
			assign.Pressed += () =>
			{
				_simulation.Post(new CAttachUnitCommand(_owner.Tag, _unit.Id, candidate.Id));
				Hide();
			};
		}
		return row;
	}

	private static void Fill(CGuiWindow row, CGuiContext context, CGameState state, CUnit unit, CUnit candidate)
	{
		if (row.FindTextBox("name") is { } name)
		{
			name.Text = candidate.Name;
		}
		if (row.FindTextBox("location") is { } location)
		{
			location.Text = CAttachText.Location(state, unit, candidate);
		}
		row.Publish("province", state.Province(candidate.Location).Name);
		row.Publish("distance", CAttachText.Distance(state, unit, candidate).ToString(CultureInfo.InvariantCulture));
		row.FindIcon("counter_size")?.SetFrame(COobBrowserText.SizeFrame(candidate));
		if (candidate.SubUnits.Count == 0)
		{
			return;
		}
		string sprite = CUnitPanelText.BrigadeSprite(candidate.SubUnits[0]);
		if (context.Sprites.Find(sprite) is not null)
		{
			row.FindIcon("counter_type")?.SetSprite(sprite);
		}
		if (candidate.SubUnits[0].IsPride)
		{
			row.TryFindIcon("unit_pride_star")?.SetFrame(3);
		}
	}

	public static CAttachmentPanel? Open(Node parent, CGuiContext context, CSimulation simulation, CCountry owner, CUnit unit)
	{
		CGuiWindow? window = CGuiWindow.Create(context, CAttachText.WindowName);
		return window is null ? null : new CAttachmentPanel(parent, window, context, simulation, owner, unit);
	}

	private void Hide()
	{
		_window.HideGoing();
	}

	/// <summary>Taken away for good, with the strip of buttons it came from or for a new one.</summary>
	public void Close()
	{
		_window.Leave();
	}
}
