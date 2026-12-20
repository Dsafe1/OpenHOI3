using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Tests.Lua;

/// <summary>
/// A canvas that draws nothing and writes down what it was asked, for the tests of a mod's pages: every widget a line,
/// and the answers a test sets beforehand - which buttons are pressed, what is typed, which scopes are open.
/// </summary>
public sealed class CRecordingCanvas : IModWindowCanvas
{
	public List<string> Calls { get; } = new();

	/// <summary>The labels of the buttons that answer pressed.</summary>
	public HashSet<string> Pressed { get; } = new();

	/// <summary>What an input box of a label answers as typed; one not named is left as it was.</summary>
	public Dictionary<string, string> Typed { get; } = new();

	/// <summary>Whether a table, a tab bar, a tab, a child or a tree node answers open.</summary>
	public bool ScopesOpen { get; set; } = true;

	public void Text(string text) => Calls.Add("Text " + text);
	public void TextDisabled(string text) => Calls.Add("TextDisabled " + text);
	public void TextWrapped(string text) => Calls.Add("TextWrapped " + text);
	public void TextColored(float red, float green, float blue, float alpha, string text) => Calls.Add($"TextColored {red} {green} {blue} {alpha} {text}");
	public void Separator() => Calls.Add("Separator");
	public void SeparatorText(string label) => Calls.Add("SeparatorText " + label);
	public void SameLine() => Calls.Add("SameLine");
	public void Spacing() => Calls.Add("Spacing");
	public void NewLine() => Calls.Add("NewLine");
	public void SetNextItemWidth(float width) => Calls.Add("SetNextItemWidth " + width);

	public bool Button(string label)
	{
		Calls.Add("Button " + label);
		return Pressed.Contains(label);
	}

	public bool SmallButton(string label)
	{
		Calls.Add("SmallButton " + label);
		return Pressed.Contains(label);
	}

	public bool Selectable(string label, bool selected)
	{
		Calls.Add($"Selectable {label} {selected}");
		return Pressed.Contains(label);
	}

	public bool Checkbox(string label, ref bool value)
	{
		Calls.Add($"Checkbox {label} {value}");
		if (!Pressed.Contains(label))
		{
			return false;
		}
		value = !value;
		return true;
	}

	public bool InputText(string label, ref string value, int maxLength)
	{
		Calls.Add($"InputText {label} '{value}' {maxLength}");
		if (!Typed.TryGetValue(label, out string? typed))
		{
			return false;
		}
		value = typed;
		return true;
	}

	public bool InputTextMultiline(string label, ref string value, float width, float height, bool readOnly)
	{
		Calls.Add($"InputTextMultiline {label} '{value}' {width} {height} {readOnly}");
		if (readOnly || !Typed.TryGetValue(label, out string? typed))
		{
			return false;
		}
		value = typed;
		return true;
	}

	public (float Width, float Height) ContentRegionAvail() => (400f, 300f);

	/// <summary>What an integer box of a label answers as typed; one not named is left as it was.</summary>
	public Dictionary<string, int> TypedNumbers { get; } = new();

	public bool InputInt(string label, ref int value)
	{
		Calls.Add($"InputInt {label} {value}");
		if (!TypedNumbers.TryGetValue(label, out int typed))
		{
			return false;
		}
		value = typed;
		return true;
	}

	public bool SliderInt(string label, ref int value, int min, int max)
	{
		Calls.Add($"SliderInt {label} {value} {min} {max}");
		return false;
	}

	public bool SliderFloat(string label, ref float value, float min, float max)
	{
		Calls.Add($"SliderFloat {label} {value} {min} {max}");
		return false;
	}

	public bool Combo(string label, ref int index, IReadOnlyList<string> items)
	{
		Calls.Add($"Combo {label} {index} [{string.Join(",", items)}]");
		if (!Pressed.Contains(label))
		{
			return false;
		}
		index = items.Count - 1;
		return true;
	}

	public bool CollapsingHeader(string label)
	{
		Calls.Add("CollapsingHeader " + label);
		return ScopesOpen;
	}

	public bool IsItemHovered() => false;
	public bool IsItemActive() => false;
	public bool IsItemDeactivatedAfterEdit() => Released;

	/// <summary>Whether an item answers let go of after an edit.</summary>
	public bool Released { get; set; }

	/// <summary>The step a plot of several lines answers as under the mouse.</summary>
	public int? PlotStep { get; set; }

	public int? PlotMany(string id, IReadOnlyList<CPlotSeries> series, float height, CPlotAxes axes)
	{
		Calls.Add($"PlotMany {id} {(int)height} " + string.Join(" | ", series.Select(one =>
			$"{one.First}:{one.Red}/{one.Green}/{one.Blue}/{one.Alpha}:{string.Join(',', one.Values.Select(value => (int)value))}"))
			+ (axes.IsEmpty ? "" : $" axes {axes.Across}/{axes.Up}/{axes.From}/{axes.To}"));
		return PlotStep;
	}

	public void BeginTooltip() => Calls.Add("BeginTooltip");
	public void EndTooltip() => Calls.Add("EndTooltip");

	public void PlotLines(string label, IReadOnlyList<float> values, float width, float height, string overlay) =>
		Calls.Add($"PlotLines {label} {string.Join(',', values.Select(value => (int)value))} {(int)height} {overlay}");

	/// <summary>The window's settings as a test left them.</summary>
	public Dictionary<string, string> Settings { get; } = new() { ["scale"] = "1", ["theme"] = "dark", ["themes"] = "dark light classic", ["key"] = "Insert", ["capturing"] = "no" };

	public string WindowSetting(string name) => Settings.TryGetValue(name, out string? value) ? value : "";

	public void SetWindowSetting(string name, string value)
	{
		Calls.Add($"SetWindowSetting {name} {value}");
		Settings[name] = value;
	}

	public void ProgressBar(float fraction, float width, string text) => Calls.Add($"ProgressBar {(int)(fraction * 100)} {text}");

	public bool InputFloat(string label, ref double value, int decimals)
	{
		Calls.Add($"InputFloat {label} {(long)(value * 1000)} {decimals}");
		if (!TypedNumbers.TryGetValue(label, out int typed))
		{
			return false;
		}
		value = typed;
		return true;
	}
	public void SetTooltip(string text) => Calls.Add("SetTooltip " + text);

	public bool BeginTable(string id, int columns, ETableKind kind)
	{
		Calls.Add($"BeginTable {id} {columns}" + (kind == ETableKind.Panes ? " panes" : kind == ETableKind.Sorted ? " sorted" : ""));
		return ScopesOpen;
	}

	public void TableSetupColumn(string label, float width, ETableColumnSort sort) =>
		Calls.Add("TableSetupColumn " + label + (width > 0f ? " " + width : "") + (sort != ETableColumnSort.Plain ? " " + sort : ""));

	/// <summary>What a table answers it is sorted by.</summary>
	public (int Column, bool Descending) Sort { get; set; } = (-1, false);

	public (int Column, bool Descending) TableSort() => Sort;

	public bool Focused { get; set; }

	/// <summary>The keys that answer pressed.</summary>
	public HashSet<string> Keys { get; } = new();

	public bool IsWindowFocused() => Focused;
	public bool IsKeyPressed(string key) => Keys.Contains(key);
	public void SetScrollHereY(float ratio) => Calls.Add("SetScrollHereY " + ratio);
	public void SetClipboardText(string text) => Calls.Add("SetClipboardText " + text);
	public (float Width, float Height) ImageSize(string path) => path.EndsWith(".tga", System.StringComparison.Ordinal) ? (64f, 32f) : (0f, 0f);
	public void Image(string path, float width, float height) => Calls.Add($"Image {path} {width} {height}");
	public void TableHeadersRow() => Calls.Add("TableHeadersRow");
	public void TableNextRow() => Calls.Add("TableNextRow");

	public bool TableNextColumn()
	{
		Calls.Add("TableNextColumn");
		return true;
	}

	public void EndTable() => Calls.Add("EndTable");

	public bool BeginTabBar(string id)
	{
		Calls.Add("BeginTabBar " + id);
		return ScopesOpen;
	}

	public void EndTabBar() => Calls.Add("EndTabBar");

	public bool BeginTabItem(string label)
	{
		Calls.Add("BeginTabItem " + label);
		return ScopesOpen;
	}

	public void EndTabItem() => Calls.Add("EndTabItem");

	public bool BeginChild(string id, float width, float height)
	{
		Calls.Add($"BeginChild {id} {width} {height}");
		return ScopesOpen;
	}

	public void EndChild() => Calls.Add("EndChild");

	public bool TreeNode(string label)
	{
		Calls.Add("TreeNode " + label);
		return ScopesOpen;
	}

	public void TreePop() => Calls.Add("TreePop");
	public void PushId(string id) => Calls.Add("PushID " + id);
	public void PopId() => Calls.Add("PopID");
	/// <summary>The list clippers begun, the innermost on top: how many rows, and whether its one run - all of them - was given.</summary>
	private readonly Stack<(int Rows, bool Given)> _clippers = new();

	public void ListClipperBegin(int count, float rowHeight)
	{
		Calls.Add($"ListClipperBegin {count} {rowHeight}");
		_clippers.Push((count, false));
	}

	public bool ListClipperStep(out int first, out int end)
	{
		first = 0;
		end = 0;
		if (_clippers.Count == 0)
		{
			return false;
		}
		(int rows, bool given) = _clippers.Pop();
		if (given)
		{
			Calls.Add("ListClipperStep done");
			return false;
		}
		_clippers.Push((rows, true));
		end = rows;
		Calls.Add($"ListClipperStep 0 {rows}");
		return true;
	}

	public void ListClipperEnd()
	{
		Calls.Add("ListClipperEnd");
		if (_clippers.Count != 0)
		{
			_clippers.Pop();
		}
	}

	/// <summary>What <see cref="GetScrollY"/> and <see cref="GetScrollMaxY"/> answer.</summary>
	public (float Y, float Most) Scroll { get; set; }

	public float GetScrollY() => Scroll.Y;

	public float GetScrollMaxY() => Scroll.Most;

	public void BeginDisabled(bool disabled) => Calls.Add("BeginDisabled " + disabled);
	public void EndDisabled() => Calls.Add("EndDisabled");

	/// <summary>A colour pushed under any name but this one, which stands for one the library has not.</summary>
	public const string NoSuchColour = "NoSuchColour";

	public bool PushStyleColor(string element, float red, float green, float blue, float alpha)
	{
		Calls.Add(System.FormattableString.Invariant($"PushStyleColor {element} {red} {green} {blue} {alpha}"));
		return element != NoSuchColour;
	}

	public void PopStyleColor() => Calls.Add("PopStyleColor");
}
