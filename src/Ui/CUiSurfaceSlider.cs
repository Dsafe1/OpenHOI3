using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>slider</c>s of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 10.2): each a bar of its own under its
/// <c>name</c>, put where layout has its node, set at what its <c>value</c> says whenever that says something else, and telling the
/// window where it stands by the fact of its name.
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _sliders = new();
	private readonly Dictionary<string, CUiBar> _bars = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>What each slider's <c>value</c> last said: what a hand set stands until it says something else.</summary>
	private readonly Dictionary<string, double> _barSaid = new(StringComparer.OrdinalIgnoreCase);

	private void LaySliders()
	{
		foreach (CUiTreeNode node in _sliders)
		{
			string name = node.Entry + node.Name;
			_bars.TryGetValue(name, out CUiBar? bar);
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? box))
			{
				if (bar is not null)
				{
					bar.Visible = false;
				}
				continue;
			}
			(Control into, Vector2 origin) = StandsIn(node, null);
			if (bar is null)
			{
				_bars[name] = bar = new CUiBar(_client);
				into.AddChild(bar);
				UnderLaterWindows(bar, node);
				bar.Moved += value => _window.Publish(NodeNamed(name)?.Name ?? "", Written(value));
				bar.Released += value =>
				{
					if (NodeNamed(name) is { } now)
					{
						_window.Publish(now.Name, Written(value));
						if (now.EffectiveProps(_conditions).Get("press") is { } action)
						{
							Act(action, now);
						}
					}
				};
				bar.Words = () => NodeNamed(name) is { } said ? TipOf(said) : "";
			}
			else if (bar.GetParent() != into)
			{
				bar.Reparent(into, false);
			}
			bar.Position = new Vector2((float)box.Rect.X, (float)box.Rect.Y) - origin;
			bar.Size = new Vector2((float)box.Rect.W, (float)box.Rect.H);
			bool back = !bar.Visible;
			bar.Visible = true;
			CUiProps props = node.EffectiveProps(_conditions);
			bar.Face.Style(props);
			double? says = Figure(props.Get("value"), node);
			bool other = says is { } figure && (!_barSaid.TryGetValue(name, out double said_) || said_ != figure) && !bar.Held;
			bar.Set(Figure(props.Get("least"), node) ?? 0, Figure(props.Get("most"), node) ?? 100, props.Get("step") is { } step ? Look.NumberOf(step) : 1,
				other ? says : null);
			if (other)
			{
				_barSaid[name] = says!.Value;
			}
			// One that comes back tells its fact too: another entry's slider of the name has told its own meanwhile.
			if (other || back)
			{
				if (_window.FactOf(node.Name) != Written(bar.Value))
				{
					_window.Publish(node.Name, Written(bar.Value));
				}
			}
		}
		// One whose entry the page's data has no more.
		foreach ((string name, CUiBar bar) in _bars)
		{
			if (bar.Visible && NodeNamed(name) is null)
			{
				bar.Visible = false;
			}
		}
	}

	private CUiTreeNode? NodeNamed(string name) => _sliders.Find(node => (node.Entry + node.Name).Equals(name, StringComparison.OrdinalIgnoreCase));

	private double? Figure(CUiValue? value, CUiTreeNode node) => value is null ? null
		: value.Bindings.Count > 0 ? CUiBindingEval.Number(value, _sources.Within(node.Window), Look) : Look.NumberOf(value);

	private static string Written(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
