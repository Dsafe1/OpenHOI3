using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), what a screen makes at a <c>place</c> of the window (section 11.4), and a tree that grows with a page's data.</summary>
public partial class CUiSurface
{
	private readonly List<(CUiPlacedItem Item, Control Control)> _placed = new();
	private int _placedCount;
	private bool _grown;

	/// <summary>
	/// An element its screen made, put at a place the declaration has: a child of that place's node, laid out and drawn as
	/// one the declaration names. Added to the window that holds the place; false where the declaration has no such place,
	/// and it is left where its screen puts it.
	/// </summary>
	public bool PutAtPlace(Control element, CGuiWindow holder, string place, Vector2? offset)
	{
		string window = holder.GuiType?.Name ?? _type.Name;
		string? kind = element switch
		{
			CGuiWindow => "window",
			CGuiButton { IsCheckbox: true } => "checkbox",
			CGuiButton => "button",
			CGuiIcon => "icon",
			CGuiTextBox => "text",
			_ => null,
		};
		if (kind is null || !_tree.Elements.Contains(place))
		{
			return false;
		}
		// Known by a number of its own, never used again: a list of markers is made anew at every filter.
		string name = $"{place}#{++_placedCount}";
		var item = new CUiPlacedItem(window, place, name, kind) { Offset = offset is { } at ? (at.X, at.Y) : null };
		_placed.Add((item, element));
		holder.AddChild(element);
		Adopt(window, name, element);
		element.TreeExited += () => Callable.From(LetGo).CallDeferred();
		Grown();
		return true;
	}

	/// <summary>
	/// What a screen put at a place stands in it in this order, whatever order it was put there in: rows made as they come into
	/// view, the first of them at the top.
	/// </summary>
	public void Arrange(IReadOnlyList<Control> elements)
	{
		var order = new Dictionary<Control, int>(ReferenceEqualityComparer.Instance);
		for (int i = 0; i < elements.Count; i++)
		{
			order[elements[i]] = i;
		}
		List<int> held = Enumerable.Range(0, _placed.Count).Where(i => order.ContainsKey(_placed[i].Control)).ToList();
		var sorted = held.Select(i => _placed[i]).OrderBy(placed => order[placed.Control]).ToList();
		bool changed = false;
		for (int i = 0; i < held.Count; i++)
		{
			changed |= !ReferenceEquals(_placed[held[i]].Control, sorted[i].Control);
			_placed[held[i]] = sorted[i];
		}
		if (changed)
		{
			Grown();
		}
	}

	/// <summary>
	/// How high a named part may grow with the window kept on the screen: from its top to the screen's foot, less what stands
	/// under it in the window. Null where the window has no such part, or was not laid out yet.
	/// </summary>
	public float? RoomFor(string part)
	{
		if (_layout is null || _stale || PartRect(part) is not { } rect)
		{
			return null;
		}
		double under = Placed.Bottom - rect.Bottom;
		return (float)(Screen().H - rect.Y - under);
	}

	/// <summary>Whatever was put at a place and is freed, or was taken elsewhere, let go.</summary>
	private void LetGo()
	{
		if (!IsInstanceValid(this))
		{
			return;
		}
		int before = _placed.Count;
		for (int i = _placed.Count - 1; i >= 0; i--)
		{
			Control control = _placed[i].Control;
			if (IsInstanceValid(control) && !control.IsQueuedForDeletion() && control.GetParent() is not null)
			{
				continue;
			}
			_placed.RemoveAt(i);
			if (_seatOf.Remove(control, out CUiSeat? seat))
			{
				_seats.Remove(seat);
				_told.Remove(seat);
			}
		}
		if (_placed.Count != before)
		{
			Grown();
		}
	}

	private void Grown()
	{
		_grown = true;
		_seatByNode.Clear();
		if (IsInsideTree())
		{
			_client.Animator(this).Want(this);
		}
	}

	/// <summary>The window's tree under the look: shared by every window of the declaration, until its screen puts something at a place of this one.</summary>
	private CUiTree TreeNow() => _placed.Count == 0 && _client.TreeOf(_declared, _conditions) is { Repeats.Count: 0 } shared ? shared
		: CUiTreeBuilder.Build(_client.Set, _declared, _conditions, _ => { }, Look, _placed.Select(placed => placed.Item).ToList(), Entries);

	/// <summary>What the window's <c>each</c>es repeat over now: its page's data (section 13.3).</summary>
	private CUiEntries Entries => new(Data, _sources, Look);

	/// <summary>
	/// The tree made again with what now stands at its places. The nodes that stayed keep their states and whatever is
	/// easing: what the declaration names is the same nodes in the same order, what a screen put there is known by its name, and
	/// what an <c>each</c> made by its entry's key.
	/// </summary>
	private void Grow()
	{
		CUiTree was = _tree;
		_tree = TreeNow();
		_seatByNode.Clear();
		var now = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach ((string known, CUiTreeNode node) in Known(_tree))
		{
			now[known] = node.Id;
		}
		var moved = new Dictionary<int, int>();
		foreach ((string known, CUiTreeNode node) in Known(was))
		{
			if (now.TryGetValue(known, out int id))
			{
				moved[node.Id] = id;
			}
		}
		var lives = _life.ToList();
		_life.Clear();
		foreach ((int id, CUiNodeLife life) in lives)
		{
			if (moved.TryGetValue(id, out int to))
			{
				_life[to] = life;
			}
		}
		List<int> active = _active.Where(moved.ContainsKey).Select(id => moved[id]).ToList();
		_active.Clear();
		_active.UnionWith(active);
		_targets.Clear();
		_hover = moved.GetValueOrDefault(_hover, -1);
		_held = moved.GetValueOrDefault(_held, -1);
		Watch();
	}

	/// <summary>Every node of a tree by what it is known by from one making of it to the next.</summary>
	private static IEnumerable<(string Known, CUiTreeNode Node)> Known(CUiTree tree)
	{
		var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiTreeNode node in tree.Nodes)
		{
			if (node.IsPlaced)
			{
				yield return (node.Name, node);
				continue;
			}
			int nth = counts.GetValueOrDefault(node.Entry);
			counts[node.Entry] = nth + 1;
			yield return ($"{node.Entry}.{nth}", node);
		}
	}

	private string _ownKeys = "";

	/// <summary>The keys the window declares for the <c>free</c> of a window it is put in, as they stand now (section 11.4).</summary>
	public CUiProps OwnKeys { get; private set; } = CUiProps.Empty;

	private void TakeOwnKeys()
	{
		var keys = new CUiProps(_tree.Root.EffectiveProps(_conditions).All
			.Where(prop => CUiLayoutBuilder.OwnKeys.Contains(prop.Key, StringComparer.OrdinalIgnoreCase)).ToList());
		string written = string.Join(" ", keys.All.Select(prop => $"{prop.Key}={prop.Value}"));
		if (written != _ownKeys)
		{
			_ownKeys = written;
			OwnKeys = keys;
			_window.TellSurface();
		}
	}
}
