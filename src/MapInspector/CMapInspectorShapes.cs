using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Screens;

namespace OpenHOI3.MapInspector;

/// <summary>The tools for the provinces' shapes (<c>docs/mapshapes.md</c>, section 2): borders, the coast, a split and a merge.</summary>
public sealed partial class CMapInspector
{
	private const string OtherMap = "Provinces were split or merged, so this is another map: games saved before will not fit it, in the original as here.";

	/// <summary>Whether a drag cuts with a straight line, or the brush takes the part up.</summary>
	private bool _cutting = true;
	private HashSet<int> _part = new();
	private int _partOf;
	private (double X, double Y)? _cutFrom;
	private bool _takingOff;
	private string _splitName = "";
	private int _into;
	private bool _askSave;
	private List<int> _takers = new();
	private (int Province, int Version) _takersOf;

	/// <summary>Where the province to be merged is named, once searched for.</summary>
	private (int Province, Task<List<CProvinceMention>> Found)? _mentions;

	/// <summary>The pieces each province lay in before a stroke, to tell of one cut apart.</summary>
	private readonly Dictionary<int, int> _piecesBefore = new();

	private void ShowBorders() => _layer.ShowBorders(_editor?.Reshaped ?? (IEnumerable<int>)Array.Empty<int>(),
		_tool is EMapTool.Borders or EMapTool.Coast or EMapTool.Split or EMapTool.Merge ? _province : 0);

	private bool ShapeInput(InputEvent input)
	{
		(float x, float y) = input is InputEventMouse mouse ? _mapView.WorldAt(mouse.Position) : default;
		switch (input)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right } when _tool != EMapTool.Split || _cutting:
				Choose(Facts.ProvinceAt((int)MathF.Floor(x), (int)MathF.Floor(y)));
				return true;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right } press when _tool != EMapTool.Merge:
				if (!Facts.OnMap(_province))
				{
					Note("Choose a province first: click it with the right mouse button.");
					return true;
				}
				_paintedTo = (x, y);
				if (_tool == EMapTool.Split && _cutting)
				{
					_cutFrom = (x, y);
					return true;
				}
				_painting = true;
				_takingOff = press.ButtonIndex == MouseButton.Right;
				if (_tool != EMapTool.Split)
				{
					_piecesBefore.Clear();
					foreach (int id in Facts.Neighbours(_province).Append(_province))
					{
						_piecesBefore[id] = Facts.Pieces(id).Count;
					}
					_editor!.BeginShaping(_province, _tool == EMapTool.Coast);
				}
				ShapeAt(x, y);
				return true;
			case InputEventMouseButton { Pressed: false } when _cutFrom is { } from:
				_cutFrom = null;
				Cut(from, (x, y));
				return true;
			case InputEventMouseButton { Pressed: false } when _painting:
				EndShapes();
				return true;
			case InputEventMouseMotion when _painting:
				foreach ((double at, double up) in CBrush.Between(_paintedTo, (x, y)))
				{
					ShapeAt(at, up);
				}
				_paintedTo = (x, y);
				return false;
			default:
				// In Merge a click of the left button chooses, as with no tool.
				return false;
		}
	}

	private void EndShapes()
	{
		bool borders = _tool is EMapTool.Borders or EMapTool.Coast;
		EndPainting();
		if (borders && _piecesBefore.Where(one => Facts.Pieces(one.Key).Count > one.Value).Select(one => $"{one.Key} {Called(one.Key)} is in {Facts.Pieces(one.Key).Count} pieces now").ToList() is { Count: > 0 } apart)
		{
			Note(string.Join("; ", apart));
		}
	}

	/// <summary>The brush set down with a tool for shapes.</summary>
	private void ShapeAt(double x, double y)
	{
		CMap map = Facts.Map;
		IEnumerable<int> places = CBrush.Pixels(x, y, _brush).Where(at => at.Y >= 0 && at.Y < map.Height)
			.Select(at => at.Y * map.Width + (at.X % map.Width + map.Width) % map.Width);
		if (_tool != EMapTool.Split)
		{
			Show(_editor!.Shape(places), whole: false);
			return;
		}
		KeepPart();
		List<int> own = places.Where(at => Facts.Raster[at] == _province).ToList();
		var part = new HashSet<int>(_part);
		if (_takingOff)
		{
			part.ExceptWith(own);
		}
		else
		{
			part.UnionWith(own);
		}
		_part = part;
	}

	/// <summary>The part kept only while it is the same province's.</summary>
	private void KeepPart()
	{
		if (_partOf != _province || _part.Any(at => Facts.Raster[at] != _province))
		{
			(_partOf, _part) = (_province, new HashSet<int>());
		}
	}

	/// <summary>The province chosen cut along a line: the part on its left as it was drawn is the new one.</summary>
	private void Cut((double X, double Y) from, (double X, double Y) to)
	{
		KeepPart();
		if (!Facts.OnMap(_province) || Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y) < 0.5)
		{
			return;
		}
		int width = Facts.Map.Width;
		_part = Facts.Pixels(_province).Where(at => (to.X - from.X) * (at / width + 0.5 - from.Y) - (to.Y - from.Y) * (at % width + 0.5 - from.X) > 0).ToHashSet();
	}

	private bool DrawChosen()
	{
		if (!Facts.OnMap(_province))
		{
			Wrapped(Dim, "Choose a province first: click it on the map with the right mouse button.");
			return false;
		}
		CImGuiText.TextColored(Heading, CImGuiText.Shown($"{_province} {Called(_province)}"));
		ImGui.SameLine();
		CImGuiText.TextColored(Dim, $"{(Facts.IsSea(_province) ? "sea" : "land")}, {CountOf(Facts.Shape(_province).PixelCount, "pixel")}" +
			(Facts.Pieces(_province).Count > 1 ? $" in {Facts.Pieces(_province).Count} pieces" : ""));
		return true;
	}

	private static string CountOf(int count, string what) => $"{Number(count)} {what}{(count == 1 ? "" : "s")}";

	private void DrawBorders(float em)
	{
		if (DrawChosen())
		{
			Wrapped(Dim, _tool == EMapTool.Borders ? "Paint to give it pixels of the provinces beside it. Land takes land only, and sea takes sea only."
				: "Paint to give it any pixels: land grows into the sea, and the sea into the land. terrain.bmp is painted along with it.");
		}
		DrawBrush(em, hold: false);
		Wrapped(Dim, "Left button: give pixels to the province chosen. Right button: choose another. Middle button: move the map.");
		Wrapped(Dim, "The new borders are drawn in yellow. The map draws its own again once it is saved and reloaded.");
	}

	private void DrawSplit(float em)
	{
		if (!DrawChosen())
		{
			return;
		}
		KeepPart();
		if (ImGui.RadioButton("Cut with a line", _cutting))
		{
			_cutting = true;
		}
		ImGui.SameLine();
		if (ImGui.RadioButton("Paint the part", !_cutting))
		{
			_cutting = false;
		}
		Wrapped(Dim, _cutting ? "Drag a line across the province. Right button: choose another province." : "Left button: add to the part. Right button: take off it.");
		if (!_cutting)
		{
			DrawBrush(em, hold: false);
		}
		int whole = Facts.Shape(_province).PixelCount;
		ImGui.TextUnformatted($"The new province: {CountOf(_part.Count, "pixel")} of {Number(whole)}");
		ImGui.SameLine();
		if (Button("The other part", _part.Count > 0))
		{
			_part = Facts.Pixels(_province).Where(at => !_part.Contains(at)).ToHashSet();
		}
		ImGui.SetNextItemWidth(16 * em);
		ImGui.InputTextWithHint("Name", "Of the new province", ref _splitName, 64);
		string? why = _editor!.MaySplit(_province, _part, _splitName);
		if (Button("Split it off", why is null, why))
		{
			int from = _province;
			Show(_editor.Split(from, _part, _splitName), whole: true);
			CNewProvince made = _editor.NewProvinces[^1];
			_part = new HashSet<int>();
			_splitName = "";
			Choose(made.Id);
			ShowBorders();
			_toEdit = true;
			Note($"{made.Id} {made.Name} split off {from}");
		}
		Wrapped(Dim, "It gets the owner, the controller, the cores, the terrain and the infrastructure. Industry, resources, manpower, victory points and buildings stay with the old province.");
	}

	private void DrawMerge(float em)
	{
		if (!DrawChosen())
		{
			return;
		}
		if (_takersOf != (_province, MapVersion))
		{
			_takersOf = (_province, MapVersion);
			_takers = _editor!.Takers(_province);
		}
		List<int> beside = _takers;
		if (!beside.Contains(_into))
		{
			_into = beside.FirstOrDefault();
		}
		if (beside.Count == 0)
		{
			Wrapped(Dim, "No province of its kind touches it.");
			return;
		}
		ImGui.SetNextItemWidth(20 * em);
		if (ImGui.BeginCombo("takes it in", CImGuiText.Shown($"{_into} {Called(_into)}")))
		{
			foreach (int id in beside)
			{
				if (ImGui.Selectable(CImGuiText.Shown($"{id} {Called(id)}"), id == _into))
				{
					_into = id;
				}
			}
			ImGui.EndCombo();
		}
		if (_mentions?.Province != _province)
		{
			int id = _province;
			_mentions = (id, Task.Run(() => CProvinceMentions.Find(_directories, new HashSet<int> { id })[id]));
		}
		Task<List<CProvinceMention>> search = _mentions!.Value.Found;
		List<CProvinceMention> named = search.IsCompletedSuccessfully ? search.Result : new List<CProvinceMention>();
		string? why = _editor!.MayMerge(_province, _into) ?? (!search.IsCompleted ? "The mod's files are being searched for it." : search.IsFaulted ? "The mod's files could not be searched for it."
			: named.Count > 0 ? "The mod's files name it. Change those places first." : null);
		if (Button($"Merge {_province} into {_into}", why is null, why))
		{
			(int gone, int into) = (_province, _into);
			Show(_editor.Merge(gone, into), whole: true);
			Choose(into);
			ShowBorders();
			_toEdit = true;
			Note($"{gone} merged into {into}");
			return;
		}
		if (!search.IsCompleted)
		{
			Wrapped(Dim, "Searching the mod's files for it...");
			return;
		}
		if (named.Count == 0)
		{
			Wrapped(Dim, "No event, decision, order of battle or script names it. Its history file, its points and its place in the lists go. " + (_province == Facts.Count - 1 ? "So does its number, which is the last."
				: "Its number stays without a pixel, and the next province split off takes it."));
			return;
		}
		Wrapped(Amiss, $"{CountOf(named.Count, "place")} in the mod's files name{(named.Count == 1 ? "s" : "")} it, and would name nothing once it is gone. Change {(named.Count == 1 ? "it" : "them")} first.");
		if (ImGui.BeginChild("mentions"))
		{
			foreach ((CProvinceMention mention, int line) in named.Take(500).Select((one, line) => (one, line)))
			{
				ImGui.PushID(line);
				ImGui.TextUnformatted(CImGuiText.Shown(mention.Text));
				ImGui.SameLine(15 * em);
				DrawPlace(mention.Place);
				ImGui.PopID();
			}
			if (named.Count > 500)
			{
				Wrapped(Dim, $"And {Number(named.Count - 500)} more.");
			}
		}
		ImGui.EndChild();
	}

	// ------------------------------------------------------------------------------------------------------------- saving

	/// <summary>Save, asked about first where it makes another map of it.</summary>
	private void AskToSave()
	{
		EndPainting();
		if (_editor is { ChangesProvinces: true, IsUnsaved: true })
		{
			_askSave = true;
			return;
		}
		SaveMap();
	}

	private void DrawSaving()
	{
		if (!_askSave)
		{
			return;
		}
		const string name = "Save another map";
		if (!ImGui.IsPopupOpen(name))
		{
			ImGui.OpenPopup(name);
		}
		ImGui.SetNextWindowPos(ImGui.GetIO().DisplaySize / 2, ImGuiCond.Always, new System.Numerics.Vector2(0.5f, 0.5f));
		bool saves = false;
		if (ImGui.BeginPopupModal(name, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoMove))
		{
			ImGui.TextUnformatted(OtherMap);
			ImGui.TextUnformatted("The map is read again once it is saved, and what is done so far can then no longer be undone.");
			if (ImGui.Button("Save"))
			{
				(saves, _askSave) = (true, false);
			}
			ImGui.SameLine();
			if (ImGui.Button("Go on editing") || ImGui.IsKeyPressed(ImGuiKey.Escape))
			{
				_askSave = false;
			}
			if (!_askSave)
			{
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndPopup();
		}
		if (saves)
		{
			SaveMap();
		}
	}
}
