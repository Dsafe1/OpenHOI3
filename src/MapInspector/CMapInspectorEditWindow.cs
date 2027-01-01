using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Screens;
using OpenHOI3.Sim.Weather;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.MapInspector;

/// <summary>The window's side of editing (<c>docs/mapeditor.md</c>, sections 2 and 3): the folder, the tools, undo and save, and what is asked before something is lost.</summary>
public sealed partial class CMapInspector
{
	/// <summary>The folder chosen to edit in, where another than the mod's own; a reload keeps it.</summary>
	private string? _folder;
	private string _folderText = "";
	private string? _folderProblem, _saveProblem;
	private bool _toEdit, _editInFront;
	private EMapLeave? _leaving;

	/// <summary>The answer of the system's dialog, which may come on another thread.</summary>
	private readonly System.Collections.Concurrent.ConcurrentQueue<string> _folderPicked = new();

	/// <summary>A row under the mod's name while the map is edited: undo, redo and save.</summary>
	private void DrawEditRow()
	{
		if (_editor is not { } editor)
		{
			return;
		}
		if (Button("Undo", editor.CanUndo is not null, editor.CanUndo is { } undo ? $"Undo: {undo.Title} (Ctrl+Z)" : "Nothing to undo"))
		{
			Undo();
		}
		ImGui.SameLine();
		if (Button("Redo", editor.CanRedo is not null, editor.CanRedo is { } redo ? $"Do again: {redo.Title} (Ctrl+Y)" : "Nothing to do again"))
		{
			Redo();
		}
		ImGui.SameLine();
		if (Button("Save", editor.IsUnsaved, $"Writes the changed map files into {editor.Folder} (Ctrl+S)"))
		{
			AskToSave();
		}
		ImGui.SameLine();
		CImGuiText.TextColored(editor.IsUnsaved ? Amiss : Dim, editor.IsUnsaved ? "Changes not saved" : "All saved");
		if (_saveProblem is { } problem)
		{
			Wrapped(Amiss, problem);
		}
	}

	/// <summary>A button that is greyed where it can do nothing, its tooltip said either way.</summary>
	private static bool Button(string text, bool enabled, string? tip = null)
	{
		ImGui.BeginDisabled(!enabled);
		bool pressed = ImGui.Button(text);
		ImGui.EndDisabled();
		if (tip is not null && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			CImGuiText.SetTooltip(CImGuiText.Shown(tip));
		}
		return pressed;
	}

	private static void Wrapped(Vec4 colour, string text)
	{
		ImGui.PushStyleColor(ImGuiCol.Text, colour);
		CImGuiText.TextWrapped(CImGuiText.Shown(text));
		ImGui.PopStyleColor();
	}

	/// <summary>The Edit tab: the folder first, then the tools.</summary>
	private void DrawEdit(float em)
	{
		if (_editor is null)
		{
			DrawFolder(em);
			return;
		}
		Tool(EMapTool.Choose, "Choose provinces", "The left mouse button chooses a province, as without editing.");
		ImGui.SameLine();
		Tool(EMapTool.Terrain, "Paint terrain", "The left mouse button paints terrain.bmp, which the weather and the look of the ground go by.");
		ImGui.SameLine();
		Tool(EMapTool.Climate, "Paint climate", Facts.HasClimates ? "The left mouse button paints climate.bmp with one of the mod's climates, which the weather goes by."
			: "The left mouse button paints climate.bmp, which the temperature goes by.");
		ImGui.SameLine();
		Tool(EMapTool.Points, "Move points", "The left mouse button drags a point of the province chosen: its units, its name, its buildings.");
		Tool(EMapTool.Borders, "Move borders", "The left mouse button gives pixels to the province chosen: land to land, sea to sea.");
		ImGui.SameLine();
		Tool(EMapTool.Coast, "Move the coast", "The left mouse button gives pixels to the province chosen, land made of sea and sea of land.");
		ImGui.SameLine();
		Tool(EMapTool.Split, "Split", "A part of the province chosen made a province of its own.");
		ImGui.SameLine();
		Tool(EMapTool.Merge, "Merge", "The province chosen taken in by one beside it.");
		Tool(EMapTool.River, "Draw a river", "The left mouse button sets point after point of a new river in rivers.bmp.");
		ImGui.SameLine();
		Tool(EMapTool.Stretch, "Change a river", "The left mouse button chooses a river, or a stretch of it, to be widened or erased.");
		ImGui.SameLine();
		Tool(EMapTool.Ways, "Crossings and straits", "What the border of two provinces is: a river, a strait, a canal, impassable. Written into adjacencies.csv.");
		ImGui.Separator();
		if (!ImGui.BeginChild("tool"))
		{
			ImGui.EndChild();
			return;
		}
		switch (_tool)
		{
			case EMapTool.Terrain:
				DrawTerrainBrush(em);
				break;
			case EMapTool.Climate:
				DrawClimateBrush(em);
				break;
			case EMapTool.Points:
				DrawPoints(em);
				break;
			case EMapTool.Borders or EMapTool.Coast:
				DrawBorders(em);
				break;
			case EMapTool.Split:
				DrawSplit(em);
				break;
			case EMapTool.Merge:
				DrawMerge(em);
				break;
			case EMapTool.River:
				DrawRiver(em);
				break;
			case EMapTool.Stretch:
				DrawStretch(em);
				break;
			case EMapTool.Ways:
				DrawWays(em);
				break;
			default:
				Wrapped(Dim, "Choose what to change. Everything can be undone, and nothing is written into the mod before Save is pressed. " +
					$"The files go into {_editor.Folder}; each is kept as it was before the first save in {BackupFolder}.");
				break;
		}
		ImGui.EndChild();
	}

	private void Tool(EMapTool tool, string name, string tip)
	{
		if (ImGui.RadioButton(name, _tool == tool))
		{
			Use(tool);
		}
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip(tip);
		}
	}

	private void DrawFolder(float em)
	{
		while (_folderPicked.TryDequeue(out string? picked))
		{
			_folderText = picked;
			_folderProblem = null;
		}
		if (_directories.Mods.Count == 0)
		{
			Wrapped(Dim, "No mod is chosen, and the base game's own files are never written into. Start the map editor on a mod to edit its map.");
			return;
		}
		string own = _directories.Mods[0].Folder ?? "";
		if (_folderText.Length == 0)
		{
			_folderText = CMapEditorFolders.Of(_directories.UserFolder, _directories.Mods[0].Name) ?? own.Replace('\\', '/');
		}
		Wrapped(Dim, "Which folder holds the map you work on? If the mod you play is a copy of another folder, choose that other folder here: " +
			"what is changed in the copy is lost when the mod is copied again.");
		ImGui.SetNextItemWidth(-7 * em);
		ImGui.InputText("##folder", ref _folderText, 512);
		ImGui.SameLine();
		if (Button("Choose...", DisplayServer.HasFeature(DisplayServer.Feature.NativeDialogFile)))
		{
			DisplayServer.FileDialogShow("The mod's folder", Directory.Exists(_folderText) ? _folderText : own, "", false, DisplayServer.FileDialogMode.OpenDir, Array.Empty<string>(),
				Callable.From((bool chosen, string[] paths, int _) =>
				{
					if (chosen && paths.Length > 0)
					{
						_folderPicked.Enqueue(paths[0]);
					}
				}));
		}
		if (_folderProblem is { } problem)
		{
			Wrapped(Amiss, problem);
		}
		if (ImGui.Button("Start editing"))
		{
			_startEditing = true;
		}
	}

	/// <summary>Editing to begin once the window is drawn: it may read the map anew, which takes the window away.</summary>
	private bool _startEditing;

	private void StartEditing()
	{
		_startEditing = false;
		string folder = _folderText.Trim().Trim('"');
		_folderProblem = CMapEditor.Refusal(_directories, folder);
		if (_folderProblem is not null)
		{
			return;
		}
		folder = Path.GetFullPath(folder);
		CMapEditorFolders.Remember(_directories.UserFolder, _directories.Mods[0].Name, folder);
		if (_directories.Mods[0].Folder is { } own && Path.GetFullPath(own).Equals(folder, StringComparison.OrdinalIgnoreCase))
		{
			BeginEditing();
			return;
		}
		// Another folder's map is another map: read, so that what is seen is what is edited.
		_folder = folder;
		ReloadRequested?.Invoke(Keep() with { Editing = true });
	}

	// ----------------------------------------------------------------------------------------------------------- the brushes

	private void DrawBrush(float em, bool hold = true)
	{
		ImGui.SetNextItemWidth(14 * em);
		ImGui.SliderInt("Brush", ref _brush, 1, CBrush.Largest, _brush == 1 ? "%d pixel" : "%d pixels");
		if (ImGui.IsItemHovered())
		{
			CImGuiText.SetTooltip("How many pixels across. Ctrl and the mouse wheel over the map change it too.");
		}
		if (!hold)
		{
			return;
		}
		ImGui.Checkbox("Stay in the province the stroke begins in", ref _hold);
		Wrapped(Dim, "Left button: paint. Right button: take the paint under the mouse. Middle button: move the map.");
	}

	private void DrawTerrainBrush(float em)
	{
		List<CMapColour> colours = Colours();
		CMapColour now = colours[_terrainNumber];
		Swatch(now.Priority, 3 * em);
		ImGui.SameLine();
		ImGui.BeginGroup();
		ImGui.TextUnformatted(CImGuiText.Shown($"Colour {now.Index}: {now.Terrain?.Name ?? "no terrain"}"));
		CImGuiText.TextColored(Dim, CImGuiText.Shown($"{now.Entry}, {Temperature(now)}"));
		ImGui.EndGroup();
		ImGui.SetNextItemWidth(14 * em);
		if (ImGui.BeginCombo("Terrain", CImGuiText.Shown(now.Terrain?.Name ?? "none"), ImGuiComboFlags.HeightLarge))
		{
			foreach (IGrouping<string, CMapColour> terrain in colours.Where(colour => colour.Terrain is { IsWater: false }).GroupBy(colour => colour.Terrain!.Name))
			{
				if (ImGui.Selectable(CImGuiText.Shown(terrain.Key), terrain.Key == now.Terrain?.Name))
				{
					_terrainNumber = terrain.MaxBy(colour => colour.Pixels)!.Index;
				}
			}
			ImGui.EndCombo();
		}
		CImGuiText.TextColored(Dim, "Its looks:");
		if (Looks(colours.Where(colour => ReferenceEquals(colour.Terrain, now.Terrain)).ToList(), _terrainNumber, 2.2f * em) is { } look)
		{
			_terrainNumber = look;
		}
		ImGui.Separator();
		DrawBrush(em);
		Wrapped(Dim, "Land is painted on land only and water on water only: the coast stays as it is.");
	}

	private void DrawClimateBrush(float em)
	{
		if (Facts.HasClimates)
		{
			DrawClimates(em);
		}
		else
		{
			int number = _climateNumber;
			ImGui.SetNextItemWidth(22 * em);
			if (ImGui.SliderInt("Climate", ref number, 0, 255, $"{Degrees(Facts.ClimateDegrees(number))} (number %d)"))
			{
				_climateNumber = (byte)number;
			}
		}
		ImGui.Separator();
		DrawBrush(em);
		Wrapped(Dim, "Only the one pixel a province's units stand on counts for it. Saving writes a line into terrain.txt too: without one the original game would not see the new climate.");
	}

	private string _climateFilter = "";

	/// <summary>The mod's climates by name, which the numbers of climate.bmp stand for, and what the one chosen is like.</summary>
	private void DrawClimates(float em)
	{
		CClimateSeason? now = Facts.Climates[_climateNumber];
		ImGui.SetNextItemWidth(26 * em);
		if (ImGui.BeginCombo("Climate", CImGuiText.Shown(now?.Name ?? $"number {_climateNumber}, none of the mod's"), ImGuiComboFlags.HeightLarge))
		{
			ImGui.InputTextWithHint("##climatefilter", "Part of its name", ref _climateFilter, 64);
			foreach (CClimateSeason climate in Facts.Climates.OfType<CClimateSeason>().OrderBy(climate => climate.Name, StringComparer.Ordinal))
			{
				if (_climateFilter.Length > 0 && !climate.Name.Contains(_climateFilter, StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}
				if (ImGui.Selectable(CImGuiText.Shown($"{climate.Name} ({climate.Index})"), climate.Index == _climateNumber))
				{
					_climateNumber = (byte)climate.Index;
				}
				if (ImGui.IsItemHovered())
				{
					CImGuiText.SetTooltip(CInspectorViews.YearText(climate));
				}
			}
			ImGui.EndCombo();
		}
		Wrapped(now is null ? Amiss : Dim, now is null ? "map/openhoi_climates.txt names no climate for this number: land painted with it has the original's weather."
			: CInspectorViews.YearText(now));
		if (Facts.WeatherRegions.Count > 0)
		{
			CWeatherRegion? region = Facts.OnMap(_province) ? Facts.WeatherRegion(_province) : null;
			Wrapped(region is { GivesTemperatures: true } ? Amiss : Dim, region is { GivesTemperatures: true }
				? $"{_province} {Called(_province)} is in the weather region {region.Name}, which gives temperatures of its own: another climate does not change them."
				: "What a province's weather region gives in map/openhoi_weather_regions.txt counts before its climate. The view Weather regions shows them.");
		}
	}

	private static string Degrees(double value) => value.ToString("0.0", CultureInfo.InvariantCulture) + "°";

	private static string Temperature(CMapColour colour) => colour.Terrain is not { } terrain || terrain.Temperature.Raw == 0 ? "no change to the temperature"
		: (terrain.Temperature.Raw / (double)OpenHOI3.Sim.CFixedPoint.Scale).ToString("+0.#;-0.#", CultureInfo.InvariantCulture) + "°";

	// ------------------------------------------------------------------------------------------------------------- the points

	private void DrawPoints(float em)
	{
		if (!Facts.OnMap(_province))
		{
			Wrapped(Dim, "Choose a province first: click it on the map.");
			return;
		}
		CImGuiText.TextColored(Heading, CImGuiText.Shown($"{_province} {Called(_province)}"));
		WarnOfUnits(how: false);
		Wrapped(Dim, "Drag a mark on the map. Bring back puts a point that is too far off into the province, and a port onto the water beside it.");
		(EMapPoint Kind, int Nth)? brought = null;
		if (ImGui.BeginTable("points", 4, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg))
		{
			foreach ((EMapPoint kind, int nth) in MovablePoints())
			{
				ImGui.PushID((int)kind * 1000 + nth);
				((double x, double y), bool given) = _editor!.Point(_province, kind, nth);
				double away = CMapChecks.Away(Facts.Shape(_province), x, y);
				bool far = away > CMapChecks.BuildingReach, wet = kind == EMapPoint.Units && Facts.Rivers.UnitsOnRiver(_province);
				ImGui.TableNextRow();
				ImGui.TableNextColumn();
				CImGuiText.TextColored(far || wet ? Amiss : ImGui.GetStyle().Colors[(int)ImGuiCol.Text], CImGuiText.Shown(_editor.NameOf(_province, kind, nth)));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted($"{x.ToString("0.#", CultureInfo.InvariantCulture)}, {y.ToString("0.#", CultureInfo.InvariantCulture)}");
				ImGui.TableNextColumn();
				CImGuiText.TextColored(far || wet ? Amiss : Dim, wet ? "on a river" : away > 0 ? $"{away.ToString("N0", CultureInfo.InvariantCulture)} pixels outside" : given ? "" : "not in positions.txt");
				ImGui.TableNextColumn();
				if (ImGui.SmallButton("Bring back"))
				{
					brought = (kind, nth);
				}
				ImGui.PopID();
			}
			ImGui.EndTable();
		}
		if (brought is { } point)
		{
			(double x, double y) = _editor!.PlaceFor(_province, point.Kind, point.Nth);
			MovePoint(point.Kind, point.Nth, x, y);
		}
	}

	// --------------------------------------------------------------------------------------------------- before something is lost

	/// <summary>A reload or the end, asked about first where something is not saved.</summary>
	private void Leave(EMapLeave what)
	{
		EndPainting();
		if (_editor is { IsUnsaved: true })
		{
			_leaving = what;
			return;
		}
		Go(what);
	}

	private void Go(EMapLeave what)
	{
		_leaving = null;
		if (what == EMapLeave.Quit)
		{
			GetTree().Quit();
		}
		else
		{
			ReloadRequested?.Invoke(Keep());
		}
	}

	private void DrawLeaving()
	{
		if (_leaving is not { } what)
		{
			return;
		}
		const string name = "Not saved";
		if (!ImGui.IsPopupOpen(name))
		{
			ImGui.OpenPopup(name);
		}
		ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Always, new Vec2(0.5f, 0.5f));
		EMapLeave? go = null;
		if (ImGui.BeginPopupModal(name, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove))
		{
			ImGui.TextUnformatted(what == EMapLeave.Quit ? "There are changes to the map that are not saved." : "There are changes to the map that are not saved. Reading the files again loses them.");
			if (_editor is { ChangesProvinces: true })
			{
				ImGui.TextUnformatted(OtherMap);
			}
			if (ImGui.Button(what == EMapLeave.Quit ? "Save and close" : "Save and reload"))
			{
				// Not saved, the window says why and nothing is lost.
				go = SaveMap(goesOn: false) ? what : null;
				_leaving = null;
			}
			ImGui.SameLine();
			if (ImGui.Button(what == EMapLeave.Quit ? "Close without saving" : "Reload without saving"))
			{
				go = what;
				_leaving = null;
			}
			ImGui.SameLine();
			if (ImGui.Button("Go on editing") || ImGui.IsKeyPressed(ImGuiKey.Escape))
			{
				_leaving = null;
			}
			if (_leaving is null)
			{
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndPopup();
		}
		if (go is { } to)
		{
			Go(to);
		}
	}
}
