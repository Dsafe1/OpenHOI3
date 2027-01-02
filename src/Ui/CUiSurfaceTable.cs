using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>table</c>s of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 10.2): each a view of its own, kept
/// through a switch of look with what it shows and where it was scrolled to, put where layout has its node and given what its
/// screen gave under its name (<see cref="Gui.CGuiWindow.ShowTable"/>).
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _tables = new();
	private readonly Dictionary<string, CUiTableView> _tableViews = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>Whether the declaration has a table of that name.</summary>
	public bool HasTable(string name) => _tables.Exists(node => node.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>Its screen gave a table another content.</summary>
	public void TableGiven(string name)
	{
		if (_tableViews.TryGetValue(name, out CUiTableView? view))
		{
			view.Show(_window.TableOf(name));
		}
	}

	private void LayTables()
	{
		foreach (CUiTreeNode node in _tables)
		{
			_tableViews.TryGetValue(node.Name, out CUiTableView? view);
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				if (view is not null)
				{
					view.Visible = false;
				}
				continue;
			}
			(Control into, Vector2 origin) = StandsIn(node, null);
			if (view is null)
			{
				view = new CUiTableView(_client, node.Name);
				_tableViews[node.Name] = view;
				into.AddChild(view);
				UnderLaterWindows(view, node);
				view.Show(_window.TableOf(node.Name));
			}
			else if (view.GetParent() != into)
			{
				view.Reparent(into, false);
			}
			view.Position = new Vector2((float)box.Rect.X, (float)box.Rect.Y) - origin;
			view.Size = new Vector2((float)box.Rect.W, (float)box.Rect.H);
			view.Visible = true;
			view.Ground = GroundOf(node);
			view.Style(node.EffectiveProps(_conditions));
		}
	}
}
