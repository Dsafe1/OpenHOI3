using System.Collections.Generic;
using System.Linq;
using ImGuiNET;
using OpenHOI3.Content.Windows;

namespace OpenHOI3.Screens;

/// <summary>
/// What a mod's page draws with, answered by Dear ImGui itself (<c>docs/mechanics/modwindows.md</c>, section 4): each
/// widget handed on as it is. The pairing of what is begun and ended is kept on the Lua's side (<c>CLuaImGui</c>).
/// </summary>
public sealed class CImGuiCanvas : IModWindowCanvas
{
	public void Text(string text) => ImGui.TextUnformatted(S(text));

	/// <summary>
	/// A text as the library's format: these four take a format in the C manner, in which a percent sign begins a
	/// place to fill, and a page's text is no format - a percentage lost its sign and what stood behind it.
	/// </summary>
	private static string Plain(string text) => CImGuiText.Plain(S(text));

	/// <summary>
	/// A page's text as it is drawn: in a Chinese game read as its characters, as the interface reads the game's text
	/// (<see cref="CImGuiText"/>; <c>docs/mechanics/modwindows.md</c>, section 1). What a page reads back - an input's
	/// value - is left as the page holds it.
	/// </summary>
	private static string S(string text) => CImGuiText.Shown(text);

	public void TextDisabled(string text) => ImGui.TextDisabled(Plain(text));

	public void TextWrapped(string text) => ImGui.TextWrapped(Plain(text));

	public void TextColored(float red, float green, float blue, float alpha, string text) =>
		ImGui.TextColored(new System.Numerics.Vector4(red, green, blue, alpha), Plain(text));

	public void Separator() => ImGui.Separator();

	public void SeparatorText(string label) => ImGui.SeparatorText(S(label));

	public void SameLine() => ImGui.SameLine();

	public void Spacing() => ImGui.Spacing();

	public void NewLine() => ImGui.NewLine();

	public void SetNextItemWidth(float width) => ImGui.SetNextItemWidth(width);

	public bool Button(string label) => ImGui.Button(S(label));

	public bool SmallButton(string label) => ImGui.SmallButton(S(label));

	public bool Selectable(string label, bool selected) => ImGui.Selectable(S(label), selected);

	public bool Checkbox(string label, ref bool value) => ImGui.Checkbox(S(label), ref value);

	public bool InputText(string label, ref string value, int maxLength) => ImGui.InputText(S(label), ref value, (uint)maxLength);

	public bool InputInt(string label, ref int value) => ImGui.InputInt(S(label), ref value);

	public bool InputFloat(string label, ref double value, int decimals) =>
		ImGui.InputDouble(S(label), ref value, 0.0, 0.0, "%." + System.Math.Clamp(decimals, 0, 6) + "f");

	public bool SliderInt(string label, ref int value, int min, int max) => ImGui.SliderInt(S(label), ref value, min, max);

	public bool SliderFloat(string label, ref float value, float min, float max) => ImGui.SliderFloat(S(label), ref value, min, max);

	public bool Combo(string label, ref int index, IReadOnlyList<string> items)
	{
		string[] choices = items.Select(S).ToArray();
		return ImGui.Combo(S(label), ref index, choices, choices.Length);
	}

	public bool CollapsingHeader(string label) => ImGui.CollapsingHeader(S(label));

	public bool IsItemHovered() => ImGui.IsItemHovered();

	public bool IsItemActive() => ImGui.IsItemActive();

	public bool IsItemDeactivatedAfterEdit() => ImGui.IsItemDeactivatedAfterEdit();

	public void PlotLines(string label, IReadOnlyList<float> values, float width, float height, string overlay)
	{
		float[] points = values.Count > 0 ? values.ToArray() : new[] { 0f };
		ImGui.PlotLines(S(label), ref points[0], points.Length, 0, S(overlay), float.MaxValue, float.MaxValue,
			new System.Numerics.Vector2(width > 0f ? width : -1f, height));
	}

	/// <summary>
	/// Several lines in one frame, drawn by hand on the window's own drawing list: the frame filled and outlined in the
	/// look's own colours, each line a pixel and a half thick, two pixels kept clear at the top and the foot. With axes,
	/// what runs up stands over the frame, the most and the least value left of its top and foot, and a line under it
	/// holds the first step's name at the left, the last's at the right and what runs across in the middle. The mouse
	/// over the frame draws an upright line at the nearest step, which is the answer.
	/// </summary>
	public int? PlotMany(string id, IReadOnlyList<CPlotSeries> series, float height, CPlotAxes axes)
	{
		axes = axes with { Up = S(axes.Up), Across = S(axes.Across), From = S(axes.From), To = S(axes.To) };
		int first = int.MaxValue;
		int last = int.MinValue;
		float least = float.MaxValue;
		float most = float.MinValue;
		foreach (CPlotSeries one in series)
		{
			if (one.Values.Count == 0)
			{
				continue;
			}
			first = System.Math.Min(first, one.First);
			last = System.Math.Max(last, one.First + one.Values.Count - 1);
			foreach (float value in one.Values)
			{
				least = System.MathF.Min(least, value);
				most = System.MathF.Max(most, value);
			}
		}
		bool any = last >= first;
		bool drawAxes = !axes.IsEmpty;
		uint faint = ImGui.GetColorU32(ImGuiCol.TextDisabled);
		ImDrawListPtr list = ImGui.GetWindowDrawList();

		if (drawAxes && axes.Up.Length > 0)
		{
			ImGui.TextDisabled(Plain(axes.Up));
		}
		// The room left of the frame is as wide as the wider of the two values written there.
		string top = any ? PlotValue(most) : "";
		string foot = any ? PlotValue(least) : "";
		float gutter = 0f;
		System.Numerics.Vector2 left = ImGui.GetCursorScreenPos();
		if (drawAxes && any)
		{
			gutter = System.MathF.Max(ImGui.CalcTextSize(top).X, ImGui.CalcTextSize(foot).X) + 6f;
			ImGui.Dummy(new System.Numerics.Vector2(gutter, System.MathF.Max(1f, height)));
			ImGui.SameLine(0f, 0f);
		}
		var size = new System.Numerics.Vector2(System.MathF.Max(1f, ImGui.GetContentRegionAvail().X), System.MathF.Max(1f, height));
		System.Numerics.Vector2 corner = ImGui.GetCursorScreenPos();
		// It takes its room as a button nothing presses, so that what follows stands under it.
		ImGui.InvisibleButton(id, size);
		bool over = ImGui.IsItemHovered();
		list.AddRectFilled(corner, corner + size, ImGui.GetColorU32(ImGuiCol.FrameBg));
		list.AddRect(corner, corner + size, ImGui.GetColorU32(ImGuiCol.Border));
		float line = ImGui.GetTextLineHeight();
		if (gutter > 0f)
		{
			list.AddText(new System.Numerics.Vector2(left.X + gutter - 6f - ImGui.CalcTextSize(top).X, corner.Y), faint, top);
			list.AddText(new System.Numerics.Vector2(left.X + gutter - 6f - ImGui.CalcTextSize(foot).X, corner.Y + size.Y - line), faint, foot);
		}
		if (drawAxes && (axes.Across.Length > 0 || axes.From.Length > 0 || axes.To.Length > 0))
		{
			// One line under the frame: the first step's name, what runs across, the last step's name.
			System.Numerics.Vector2 under = ImGui.GetCursorScreenPos();
			ImGui.Dummy(new System.Numerics.Vector2(1f, line));
			list.AddText(new System.Numerics.Vector2(corner.X, under.Y), faint, axes.From);
			list.AddText(new System.Numerics.Vector2(corner.X + size.X - ImGui.CalcTextSize(axes.To).X, under.Y), faint, axes.To);
			list.AddText(new System.Numerics.Vector2(corner.X + (size.X - ImGui.CalcTextSize(axes.Across).X) / 2f, under.Y), faint, axes.Across);
		}
		if (!any)
		{
			return null;
		}
		int steps = last - first;
		float span = most > least ? most - least : 1f;
		const float Margin = 2f;
		foreach (CPlotSeries one in series)
		{
			if (one.Values.Count < 2)
			{
				continue;
			}
			var points = new System.Numerics.Vector2[one.Values.Count];
			for (int index = 0; index < points.Length; index++)
			{
				float across = (float)(one.First + index - first) / steps;
				float up = (one.Values[index] - least) / span;
				points[index] = new System.Numerics.Vector2(corner.X + across * size.X, corner.Y + size.Y - Margin - up * (size.Y - 2f * Margin));
			}
			uint colour = ImGui.GetColorU32(new System.Numerics.Vector4(one.Red, one.Green, one.Blue, one.Alpha));
			list.AddPolyline(ref points[0], points.Length, colour, ImDrawFlags.None, 1.5f);
		}
		if (!over)
		{
			return null;
		}
		// The step nearest the mouse, and an upright line at it.
		float part = System.Math.Clamp((ImGui.GetMousePos().X - corner.X) / size.X, 0f, 1f);
		int step = first + (int)System.MathF.Round(part * steps);
		float x = corner.X + (steps > 0 ? (float)(step - first) / steps : 0.5f) * size.X;
		list.AddLine(new System.Numerics.Vector2(x, corner.Y), new System.Numerics.Vector2(x, corner.Y + size.Y), ImGui.GetColorU32(ImGuiCol.Text, 0.5f));
		return step;
	}

	/// <summary>A value beside a plot: whole where it is whole, else to two places.</summary>
	private static string PlotValue(float value) =>
		value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

	public void BeginTooltip() => ImGui.BeginTooltip();

	public void EndTooltip() => ImGui.EndTooltip();

	/// <summary>The window's own settings, answered and set by the screen that draws it.</summary>
	public System.Func<string, string>? Setting { get; set; }

	public System.Action<string, string>? SetSetting { get; set; }

	public string WindowSetting(string name) => Setting?.Invoke(name) ?? "";

	public void SetWindowSetting(string name, string value) => SetSetting?.Invoke(name, value);

	public void ProgressBar(float fraction, float width, string text) =>
		ImGui.ProgressBar(fraction, new System.Numerics.Vector2(width > 0f ? width : -1f, 0f), S(text));

	public void SetTooltip(string text) => ImGui.SetTooltip(Plain(text));

	/// <summary>
	/// The tables open, the innermost last: whether each is a sorted one, which alone has a sort to ask the library for; its
	/// columns; and how many of them a page has set up.
	/// </summary>
	private readonly List<(bool Sorted, int Columns, int SetUp)> _tables = new();

	public bool BeginTable(string id, int columns, ETableKind kind)
	{
		// The library stops the program on a table of no columns or of 512, and on a column set up past its count: a page's
		// table has one column at least and OpenHOI3.Interface.Wiki.CWikiTable.MostColumns at most, and a column past them
		// is not set up.
		columns = System.Math.Clamp(columns, 1, OpenHOI3.Interface.Wiki.CWikiTable.MostColumns);
		const ImGuiTableFlags rows = ImGuiTableFlags.Borders | ImGuiTableFlags.RowBg | ImGuiTableFlags.Resizable;
		bool open = ImGui.BeginTable(id, columns, kind switch
		{
			ETableKind.Panes => ImGuiTableFlags.Resizable | ImGuiTableFlags.BordersInnerV | ImGuiTableFlags.NoSavedSettings,
			ETableKind.Sorted => rows | ImGuiTableFlags.Sortable,
			_ => rows,
		});
		if (open)
		{
			_tables.Add((kind == ETableKind.Sorted, columns, 0));
		}
		return open;
	}

	public void TableSetupColumn(string label, float width, ETableColumnSort sort)
	{
		if (_tables.Count == 0 || _tables[^1].SetUp >= _tables[^1].Columns)
		{
			return;
		}
		_tables[^1] = _tables[^1] with { SetUp = _tables[^1].SetUp + 1 };
		ImGuiTableColumnFlags flags = width > 0f ? ImGuiTableColumnFlags.WidthFixed : ImGuiTableColumnFlags.None;
		if (sort.HasFlag(ETableColumnSort.LargestFirst))
		{
			flags |= ImGuiTableColumnFlags.PreferSortDescending;
		}
		if (sort.HasFlag(ETableColumnSort.Starts))
		{
			flags |= ImGuiTableColumnFlags.DefaultSort;
		}
		if (sort.HasFlag(ETableColumnSort.Never))
		{
			flags |= ImGuiTableColumnFlags.NoSort;
		}
		ImGui.TableSetupColumn(S(label), flags, width > 0f ? width : 0f);
	}

	public (int Column, bool Descending) TableSort()
	{
		// The library answers nothing for a table that is not sorted, so it is asked only in one that is.
		if (_tables.Count == 0 || !_tables[^1].Sorted)
		{
			return (-1, false);
		}
		ImGuiTableSortSpecsPtr sort = ImGui.TableGetSortSpecs();
		if (sort.SpecsCount <= 0)
		{
			return (-1, false);
		}
		ImGuiTableColumnSortSpecsPtr first = sort.Specs;
		return (first.ColumnIndex, first.SortDirection == ImGuiSortDirection.Descending);
	}

	public bool IsWindowFocused() => ImGui.IsWindowFocused(ImGuiFocusedFlags.ChildWindows);

	public bool IsKeyPressed(string key) => System.Enum.TryParse(key, out ImGuiKey found) && ImGui.IsKeyPressed(found);

	public void SetScrollHereY(float ratio) => ImGui.SetScrollHereY(ratio);

	public void SetClipboardText(string text) => Godot.DisplayServer.ClipboardSet(text);

	/// <summary>A picture by its path below the install, a mod's among them; set by the screen, which has the textures.</summary>
	public System.Func<string, Godot.Texture2D?>? Texture { get; set; }

	public (float Width, float Height) ImageSize(string path) =>
		Texture?.Invoke(path) is { } texture ? (texture.GetWidth(), texture.GetHeight()) : (0f, 0f);

	public void Image(string path, float width, float height)
	{
		if (Texture?.Invoke(path) is { } texture)
		{
			ImGuiGodot.Widgets.Image(texture, new System.Numerics.Vector2(width, height));
		}
	}

	public void TableHeadersRow() => ImGui.TableHeadersRow();

	public void TableNextRow() => ImGui.TableNextRow();

	public bool TableNextColumn() => ImGui.TableNextColumn();

	public void EndTable()
	{
		if (_tables.Count != 0)
		{
			_tables.RemoveAt(_tables.Count - 1);
		}
		ImGui.EndTable();
	}

	public bool BeginTabBar(string id) => ImGui.BeginTabBar(id);

	public void EndTabBar() => ImGui.EndTabBar();

	public bool BeginTabItem(string label) => ImGui.BeginTabItem(S(label));

	public void EndTabItem() => ImGui.EndTabItem();

	public bool InputTextMultiline(string label, ref string value, float width, float height, bool readOnly) =>
		ImGui.InputTextMultiline(label, ref value, (uint)System.Math.Max(value.Length * 4 + 4096, 65536), new System.Numerics.Vector2(width, height),
			readOnly ? ImGuiInputTextFlags.ReadOnly : ImGuiInputTextFlags.None);

	public (float Width, float Height) ContentRegionAvail()
	{
		System.Numerics.Vector2 left = ImGui.GetContentRegionAvail();
		return (left.X, left.Y);
	}

	public bool BeginChild(string id, float width, float height) => ImGui.BeginChild(id, new System.Numerics.Vector2(width, height));

	public void EndChild() => ImGui.EndChild();

	public bool TreeNode(string label) => ImGui.TreeNode(S(label));

	public void TreePop() => ImGui.TreePop();

	public void PushId(string id) => ImGui.PushID(id);

	public void PopId() => ImGui.PopID();

	/// <summary>The list clippers being asked for runs, the innermost on top; each made by the library and freed here.</summary>
	private readonly Stack<ImGuiListClipperPtr> _clippers = new();

	public unsafe void ListClipperBegin(int count, float rowHeight)
	{
		var clipper = new ImGuiListClipperPtr(ImGuiNative.ImGuiListClipper_ImGuiListClipper());
		clipper.Begin(System.Math.Max(0, count), rowHeight > 0f ? rowHeight : -1f);
		_clippers.Push(clipper);
	}

	public bool ListClipperStep(out int first, out int end)
	{
		first = 0;
		end = 0;
		if (_clippers.Count == 0)
		{
			return false;
		}
		ImGuiListClipperPtr clipper = _clippers.Peek();
		if (clipper.Step())
		{
			first = clipper.DisplayStart;
			end = clipper.DisplayEnd;
			return true;
		}
		// The library has ended it with its last run.
		_clippers.Pop();
		clipper.Destroy();
		return false;
	}

	public void ListClipperEnd()
	{
		if (_clippers.Count == 0)
		{
			return;
		}
		ImGuiListClipperPtr clipper = _clippers.Pop();
		clipper.End();
		clipper.Destroy();
	}

	public float GetScrollY() => ImGui.GetScrollY();

	public float GetScrollMaxY() => ImGui.GetScrollMaxY();

	public void BeginDisabled(bool disabled) => ImGui.BeginDisabled(disabled);

	public void EndDisabled() => ImGui.EndDisabled();

	public bool PushStyleColor(string element, float red, float green, float blue, float alpha)
	{
		// By its name only: a number would let a page name the count that ends the list, which is no colour.
		if (int.TryParse(element, out _) || !System.Enum.TryParse(element, ignoreCase: false, out ImGuiCol colour) || colour == ImGuiCol.COUNT)
		{
			return false;
		}
		ImGui.PushStyleColor(colour, new System.Numerics.Vector4(red, green, blue, alpha));
		return true;
	}

	public void PopStyleColor() => ImGui.PopStyleColor();
}
