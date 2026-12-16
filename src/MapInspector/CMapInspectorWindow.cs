using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Screens;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.MapInspector;

/// <summary>The map inspector's window (<c>docs/mapinspector.md</c>, sections 3 to 5): the search, the views, the province's sheet and the list.</summary>
public sealed partial class CMapInspector
{
	private static readonly Vec4 Amiss = new(1f, 0.7f, 0.3f, 1f), Dim = new(0.72f, 0.72f, 0.66f, 1f), Heading = new(0.93f, 0.72f, 0.3f, 1f);

	private readonly CImGuiWindowFrame _frame = new();
	private string _search = "", _searched = "", _regionFilter = "";
	private List<(int Id, string Name)> _matches = new();
	private IReadOnlyList<(OpenHOI3.Sim.CColor Colour, string Text)> _legend = Array.Empty<(OpenHOI3.Sim.CColor, string)>();
	private bool _showsOld, _showsSilenced, _points = true;
	private bool _toProvince, _toList, _listInFront;

	/// <summary>The kind of finding whose group is to be opened.</summary>
	private EMapCheck? _opens;
	private string _note = "";
	private double _noteFor;

	private void DrawWindow()
	{
		float em = ImGui.GetFontSize();
		Vec2 screen = ImGui.GetIO().DisplaySize;
		ImGui.SetNextWindowPos(new Vec2(12, 12), ImGuiCond.FirstUseEver);
		ImGui.SetNextWindowSize(new Vec2(Math.Min(44 * em, screen.X * 0.45f), screen.Y - 24), ImGuiCond.FirstUseEver);
		bool open = true;
		if (_frame.Begin("Map editor###openhoi_mapinspector", ref open))
		{
			DrawTop(em);
			if (ImGui.BeginTabBar("parts"))
			{
				if (Tab("Province", ref _toProvince))
				{
					_listInFront = false;
					DrawSheet(em);
					ImGui.EndTabItem();
				}
				if (Tab($"To look at ({_content.Report.New.Count})###list", ref _toList))
				{
					_listInFront = true;
					DrawList();
					ImGui.EndTabItem();
				}
				_editInFront = Tab("Edit", ref _toEdit);
				if (_editInFront)
				{
					DrawEdit(em);
					ImGui.EndTabItem();
				}
				_mendInFront = Tab("Mend", ref _toMend);
				if (_mendInFront)
				{
					DrawMend(em);
					ImGui.EndTabItem();
				}
				if (Tab("Colours", ref _toColours))
				{
					DrawColours(em);
					ImGui.EndTabItem();
				}
				ImGui.EndTabBar();
			}
		}
		else
		{
			_mendInFront = false;
		}
		DrawLeaving();
		DrawSaving();
		ImGui.End();
		DrawPointer();
		if (!open)
		{
			// The window is the program: shut, there is nothing left to do here.
			Leave(EMapLeave.Quit);
		}
		else if (_startEditing)
		{
			StartEditing();
		}
	}

	private static bool Tab(string name, ref bool front)
	{
		bool shown = CModWindows.BeginTab(name, front ? ImGuiTabItemFlags.SetSelected : ImGuiTabItemFlags.None);
		front = false;
		return shown;
	}

	/// <summary>The mod, Reload, the search and the view with its legend.</summary>
	private void DrawTop(float em)
	{
		string of = _directories.Mods.Count == 0 ? "Their Finest Hour" : string.Join(", ", _directories.Mods.Select(mod => mod.Name));
		CImGuiText.TextColored(Heading, of);
		ImGui.SameLine(ImGui.GetWindowWidth() - ImGui.GetStyle().WindowPadding.X - ImGui.CalcTextSize("Reload the map files").X - ImGui.GetStyle().FramePadding.X * 2);
		if (ImGui.Button("Reload the map files"))
		{
			Leave(EMapLeave.Reload);
		}
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip("Reads the map and the history files again, for changes made in another program.");
		}
		DrawEditRow();

		ImGui.SetNextItemWidth(16 * em);
		bool enter = ImGui.InputTextWithHint("##find", "Number or name of a province", ref _search, 64, ImGuiInputTextFlags.EnterReturnsTrue);
		if (_search != _searched)
		{
			_searched = _search;
			_matches = Find(_search);
		}
		if (enter && _matches.Count > 0)
		{
			Take(_matches[0].Id);
		}
		ImGui.SameLine();
		if (ImGui.Checkbox("Mark its points", ref _points))
		{
			Mark();
		}
		if (_matches.Count > 0)
		{
			// Gone to once the box is closed: going there empties the matches, and a box left open ends the program.
			int taken = 0;
			if (ImGui.BeginChild("matches", new Vec2(0, Math.Min(_matches.Count, 6) * ImGui.GetTextLineHeightWithSpacing() + 2 * ImGui.GetStyle().WindowPadding.Y), ImGuiChildFlags.Borders))
			{
				foreach ((int id, string name) in _matches)
				{
					if (ImGui.Selectable(CImGuiText.Shown($"{id} {name}") + $"##{id}"))
					{
						taken = id;
					}
				}
			}
			ImGui.EndChild();
			if (taken > 0)
			{
				Take(taken);
			}
		}

		ImGui.SetNextItemWidth(22 * em);
		if (ImGui.BeginCombo("Colour the map by", CInspectorViews.Title(_view), ImGuiComboFlags.HeightLargest))
		{
			foreach (EInspectorView view in Enum.GetValues<EInspectorView>())
			{
				if (ImGui.Selectable(CInspectorViews.Title(view), view == _view))
				{
					_onlyNumber = null;
					Look(view);
				}
				if (ImGui.IsItemHovered())
				{
					CImGuiText.SetTooltip(CInspectorViews.Explanation(view));
				}
			}
			ImGui.EndCombo();
		}
		if (_view == EInspectorView.Region)
		{
			DrawRegions(em);
		}
		ImGui.PushStyleColor(ImGuiCol.Text, Dim);
		CImGuiText.TextWrapped(CInspectorViews.Explanation(_view));
		ImGui.PopStyleColor();
		DrawLegend(em);
		ImGui.Separator();
	}

	private void Take(int id)
	{
		_search = _searched = "";
		_matches = new List<(int, string)>();
		GoTo(id);
	}

	/// <summary>The provinces of a number or whose name - the game's, the file's or the row's - holds a text, those that begin with it first.</summary>
	private List<(int, string)> Find(string text)
	{
		text = text.Trim();
		if (text.Length == 0)
		{
			return new List<(int, string)>();
		}
		if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number))
		{
			return number > 0 && number < Facts.Map.ProvinceCount ? new List<(int, string)> { (number, Called(number)) } : new List<(int, string)>();
		}
		if (text.Length < 2)
		{
			return new List<(int, string)>();
		}
		return Enumerable.Range(1, Facts.Map.ProvinceCount - 1)
			.Select(id => (Id: id, Names: new[] { _content.World.Provinces[id].Name, Facts.Name(id), Facts.Defined(id).Name }))
			.Select(one => (one.Id, Rank: one.Names.Min(name => name.StartsWith(text, StringComparison.CurrentCultureIgnoreCase) ? 0
				: name.Contains(text, StringComparison.CurrentCultureIgnoreCase) ? 1 : 2)))
			.Where(one => one.Rank < 2).OrderBy(one => one.Rank).ThenBy(one => one.Id).Take(60).Select(one => (one.Id, Called(one.Id))).ToList();
	}

	private void DrawRegions(float em)
	{
		ImGui.SetNextItemWidth(22 * em);
		if (!ImGui.BeginCombo("Region", CImGuiText.Shown(_region), ImGuiComboFlags.HeightLarge))
		{
			return;
		}
		ImGui.InputTextWithHint("##regionfilter", "Part of its name", ref _regionFilter, 64);
		foreach (string region in _regions ??= _views.Regions)
		{
			if ((_regionFilter.Length == 0 || region.Contains(_regionFilter, StringComparison.OrdinalIgnoreCase))
				&& ImGui.Selectable(CImGuiText.Shown(region), region == _region))
			{
				ShowRegion(region);
			}
		}
		ImGui.EndCombo();
	}

	private IReadOnlyList<string>? _regions;

	private void ShowRegion(string region)
	{
		_region = region;
		Look(EInspectorView.Region);
	}

	private void DrawLegend(float em)
	{
		float right = ImGui.GetWindowWidth() - ImGui.GetStyle().WindowPadding.X;
		bool first = true;
		foreach (((float r, float g, float b, _), string text) in _legend.Select(one => ((one.Colour.R, one.Colour.G, one.Colour.B, 1f), one.Text)))
		{
			float wide = em + 6 + ImGui.CalcTextSize(text).X;
			if (!first)
			{
				ImGui.SameLine(0, 12);
				if (ImGui.GetCursorPosX() + wide > right)
				{
					ImGui.NewLine();
				}
			}
			first = false;
			Vec2 at = ImGui.GetCursorScreenPos();
			ImGui.GetWindowDrawList().AddRectFilled(at + new Vec2(0, em * 0.15f), at + new Vec2(em * 0.8f, em * 0.95f), ImGui.GetColorU32(new Vec4(r, g, b, 1f)));
			ImGui.SetCursorScreenPos(at + new Vec2(em + 4, 0));
			ImGui.TextUnformatted(CImGuiText.Shown(text));
		}
	}

	/// <summary>The sheet of the province chosen: every line with the place it is said at, which a click copies.</summary>
	private void DrawSheet(float em)
	{
		if (_sheet is not { } sheet)
		{
			CImGuiText.TextWrapped("Click a province on the map, or find one above by its number or name.");
			return;
		}
		if (!ImGui.BeginChild("sheet"))
		{
			ImGui.EndChild();
			return;
		}
		CImGuiText.TextColored(Heading, CImGuiText.Shown(sheet.Title));
		int line = 0;
		foreach (CSheetPart part in sheet.Parts)
		{
			ImGui.PushID(part.Title);
			string title = part.Title is "Neighbours" or "Belongs to" or "Places" ? $"{part.Title} ({part.Rows.Count})###{part.Title}" : part.Title;
			if (ImGui.CollapsingHeader(title, part.Title is "Belongs to" or "Places" ? ImGuiTreeNodeFlags.None : ImGuiTreeNodeFlags.DefaultOpen))
			{
				DrawRows(part, em, ref line);
			}
			ImGui.PopID();
		}
		ImGui.EndChild();
	}

	private void DrawRows(CSheetPart part, float em, ref int line)
	{
		if (!ImGui.BeginTable("rows", 2, ImGuiTableFlags.SizingStretchProp))
		{
			return;
		}
		ImGui.TableSetupColumn("label", ImGuiTableColumnFlags.WidthFixed, 10.5f * em);
		ImGui.TableSetupColumn("value", ImGuiTableColumnFlags.WidthStretch);
		int goes = 0;
		foreach (CSheetRow row in part.Rows)
		{
			ImGui.PushID(line++);
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			ImGui.PushStyleColor(ImGuiCol.Text, row.Amiss ? Amiss : Dim);
			CImGuiText.TextWrapped(row.Label);
			ImGui.PopStyleColor();
			ImGui.TableNextColumn();
			if (row.Goes > 0)
			{
				if (ImGui.Selectable(CImGuiText.Shown(row.Value)))
				{
					goes = row.Goes;
				}
				if (ImGui.IsItemHovered())
				{
					CImGuiText.SetTooltip("Go to it");
				}
			}
			else
			{
				if (row.Amiss)
				{
					ImGui.PushStyleColor(ImGuiCol.Text, Amiss);
				}
				CImGuiText.TextWrapped(CImGuiText.Shown(row.Value));
				if (row.Amiss)
				{
					ImGui.PopStyleColor();
				}
			}
			if (row.Place is { } place)
			{
				DrawPlace(place);
			}
			ImGui.PopID();
		}
		ImGui.EndTable();
		if (goes > 0)
		{
			GoTo(goes);
		}
	}

	/// <summary>Where a thing is said, small and quiet: a click copies it, a Ctrl and a click opens the file.</summary>
	private void DrawPlace(CFilePlace place)
	{
		ImGui.PushStyleColor(ImGuiCol.Text, new Vec4(0.55f, 0.7f, 0.85f, 1f));
		bool clicked = ImGui.Selectable(CImGuiText.Shown(Facts.Say(place)) + "##place");
		ImGui.PopStyleColor();
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(CImGuiText.Shown($"{place}\nClick to copy where it is. Ctrl+click to open the file."));
		}
		if (!clicked)
		{
			return;
		}
		if (ImGui.GetIO().KeyCtrl)
		{
			Error opened = File.Exists(place.Path) ? OS.ShellOpen(place.Path) : Error.FileNotFound;
			Note(opened == Error.Ok ? $"Opened {Path.GetFileName(place.Path)}" : $"Could not open {place.Path}");
			return;
		}
		Copy(place);
	}

	private void Copy(CFilePlace place)
	{
		string copied = place.Pixel is { } at ? $"{at.X}, {at.Y}" : place.ToString();
		Copy(copied, $"Copied {copied}");
	}

	private void Copy(string text, string note)
	{
		DisplayServer.ClipboardSet(text);
		Note(note);
	}

	/// <summary>The findings, kind by kind; a click on one goes to its province or its pixel.</summary>
	private void DrawList()
	{
		CMapCheckReport report = _content.Report;
		if (_directories.Mods.Count > 0)
		{
			ImGui.Checkbox($"The base game's too ({report.Old.Count})", ref _showsOld);
			ImGui.SameLine();
		}
		ImGui.Checkbox($"Silenced ones ({report.Silenced.Count})", ref _showsSilenced);
		foreach (string problem in report.Silence.Problems)
		{
			ImGui.PushStyleColor(ImGuiCol.Text, Amiss);
			CImGuiText.TextWrapped(CImGuiText.Shown(problem));
			ImGui.PopStyleColor();
		}
		if (!ImGui.BeginChild("findings"))
		{
			ImGui.EndChild();
			return;
		}
		CMapFinding? goes = null;
		int number = 0;
		if (_listed is null || _listedWith != (_showsOld, _showsSilenced, MapVersion))
		{
			_listedWith = (_showsOld, _showsSilenced, MapVersion);
			_listed = report.All.Where(one => report.Old.Contains(one) ? _showsOld : !report.Silenced.Contains(one) || _showsSilenced)
				.GroupBy(one => one.Check).ToList();
		}
		foreach (IGrouping<EMapCheck, CMapFinding> kind in _listed)
		{
			if (_opens == kind.Key)
			{
				_opens = null;
				ImGui.SetNextItemOpen(true);
			}
			if (!ImGui.CollapsingHeader($"{CMapChecks.Title(kind.Key)} ({kind.Count()})###{kind.Key}"))
			{
				continue;
			}
			foreach (CMapFinding one in kind)
			{
				ImGui.PushID(number++);
				bool quiet = report.Old.Contains(one) || report.Silenced.Contains(one);
				if (quiet)
				{
					ImGui.PushStyleColor(ImGuiCol.Text, Dim);
				}
				string name = one.Province > 0 ? $"{one.Province} {Called(one.Province)}" : one.Text;
				if (ImGui.Selectable(CImGuiText.Shown(name) + "##one", ReferenceEquals(one, _finding)))
				{
					goes = one;
				}
				if (quiet)
				{
					ImGui.PopStyleColor();
				}
				bool hovered = ImGui.IsItemHovered();
				DrawFindingMenu(one);
				if (one.Province > 0)
				{
					// What is said of it beside it, as much as the window is wide; all of it under the pointer.
					ImGui.SameLine(Math.Max(14 * ImGui.GetFontSize(), ImGui.CalcTextSize(CImGuiText.Shown(name)).X + ImGui.GetFontSize()));
					CImGuiText.TextColored(Dim, CImGuiText.Shown(one.Text));
				}
				if (hovered)
				{
					ImGui.BeginTooltip();
					ImGui.PushTextWrapPos(ImGui.GetFontSize() * 34);
					CImGuiText.TextWrapped(CImGuiText.Shown($"{one.Text}\n{Facts.Say(one.Place)}"));
					ImGui.PopTextWrapPos();
					ImGui.EndTooltip();
				}
				ImGui.PopID();
			}
		}
		ImGui.EndChild();
		if (goes is not null)
		{
			GoTo(goes.Province, goes);
			// The list stays in front, to go on to the next.
			_toProvince = false;
		}
	}

	/// <summary>The findings as the list has them, gathered again as a tick of it changes.</summary>
	private List<IGrouping<EMapCheck, CMapFinding>>? _listed;
	private (bool, bool, int) _listedWith;

	private void DrawFindingMenu(CMapFinding finding)
	{
		if (!ImGui.BeginPopupContextItem("menu"))
		{
			return;
		}
		if (finding.Province > 0 && ImGui.MenuItem("Show its sheet"))
		{
			GoTo(finding.Province, finding);
			_toProvince = true;
		}
		if (ImGui.MenuItem("Copy where it is"))
		{
			Copy(finding.Place);
		}
		if (CMapSilence.LineFor(finding) is { } line && ImGui.MenuItem("Copy the line that silences it"))
		{
			Copy(line, $"Copied '{line}': it goes into {CMapSilence.RelativePath} of the mod");
		}
		ImGui.EndPopup();
	}

	private void Note(string text)
	{
		// What a change did to the river crossings is said with it.
		string crossed = _crossedAt == Engine.GetProcessFrames() ? _crossed : "";
		_note = text.Length > 0 && crossed.Length > 0 ? $"{text}. {crossed}" : text + crossed;
		_noteFor = 4 + _note.Length / 25.0;
	}

	/// <summary>What lies under the pointer on the map, in a line at the screen's foot, and what was last copied.</summary>
	private void DrawPointer()
	{
		string text = "";
		if (_noteFor > 0)
		{
			_noteFor -= ImGui.GetIO().DeltaTime;
			text = _note;
		}
		else if (!ImGui.GetIO().WantCaptureMouse)
		{
			(float east, float north) = _mapView.WorldAt(_mouse);
			CMap map = Facts.Map;
			int x = ((int)MathF.Floor(east) % map.Width + map.Width) % map.Width, y = (int)MathF.Floor(north);
			if (y >= 0 && y < map.Height)
			{
				int id = Facts.ProvinceAt(x, y);
				text = $"{(id > 0 ? $"{id} {Called(id)}" : "No province")}    pixel {x}, {y}";
				if (Facts.TerrainBitmap is { } terrain)
				{
					int index = terrain.StoredRow(map.Height - 1 - y)[x];
					int category = Facts.Definition.CategoryOfIndex[index];
					text += $"    terrain {index} {(category >= 0 ? Facts.Definition.Categories[category].Name : "unknown")}";
				}
				if (Facts.ClimateBitmap is { } climate)
				{
					int index = climate.StoredRow(map.Height - 1 - y)[x];
					text += $"    climate {index}, {CInspectorViews.ClimateDegrees(index).ToString("0.0", CultureInfo.InvariantCulture)}\u00b0";
				}
			}
		}
		if (text.Length == 0)
		{
			return;
		}
		text = CImGuiText.Shown(text);
		Vec2 screen = ImGui.GetIO().DisplaySize;
		Vec2 size = ImGui.CalcTextSize(text);
		ImDrawListPtr draw = ImGui.GetForegroundDrawList();
		var at = new Vec2(screen.X - size.X - 22, screen.Y - size.Y - 18);
		draw.AddRectFilled(at - new Vec2(10, 6), at + size + new Vec2(10, 6), ImGui.GetColorU32(new Vec4(0.08f, 0.09f, 0.07f, 0.88f)), 4f);
		draw.AddText(at, ImGui.GetColorU32(ImGuiCol.Text), text);
	}
}
