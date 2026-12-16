using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Screens;
using OpenHOI3.Sim.Provinces;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.MapInspector;

/// <summary>
/// The Colours tab (<c>docs/mapeditor.md</c>, section 4): every palette number of terrain.bmp with the picture the ground is drawn
/// with, the colour a paint program shows it in, the terrain it stands for and how much of the map has it.
/// </summary>
public sealed partial class CMapInspector
{
	/// <summary>The texture sheet's pictures a row and a column, as terrain_2_0.fx reads it.</summary>
	private const int SheetSide = 16;

	private bool _toColours;
	private List<CMapColour>? _colours;
	private int _coloursOf = -1;
	private string? _onlyTerrain;
	private bool _onlySpare;
	private int _sort;
	private byte? _colour;
	private CTerrain? _newTerrain;
	private int _newPriority;
	private Texture2D? _sheetPicture;

	/// <summary>The overview as the map stands now.</summary>
	private List<CMapColour> Colours()
	{
		if (_colours is null || _coloursOf != MapVersion && !_painting)
		{
			_coloursOf = MapVersion;
			_colours = CMapColours.Of(_content.Report);
		}
		return _colours;
	}

	/// <summary>A picture of the texture sheet, by the <c>priority</c> that names it.</summary>
	private void Swatch(int priority, float size)
	{
		_sheetPicture ??= SheetAsDrawn();
		int picture = priority * (256 / Math.Max(1, Facts.Definition.PaletteSize));
		if (priority < 0 || picture >= SheetSide * SheetSide || _sheetPicture is null)
		{
			ImGui.Dummy(new Vec2(size, size));
			return;
		}
		// A little inside its edges, where the neighbours' pictures would show.
		const float side = 1f / SheetSide, inset = 0.002f;
		var at = new Vec2(picture % SheetSide * side, picture / SheetSide * side);
		ImGuiGodot.Widgets.Image(_sheetPicture, new Vec2(size, size), at + new Vec2(inset, inset), at + new Vec2(side - inset, side - inset));
	}

	/// <summary>
	/// The texture sheet as the ground shows it: terrain_2_0.fx takes 1.3 of it and halves the sum with the colour map, of which
	/// the middle is taken here. As it lies in the file it is far darker than anything on the map.
	/// </summary>
	private Texture2D? SheetAsDrawn()
	{
		if (_content.Gui.Textures.LoadImage("map/terrain/texturesheet.tga") is not { } sheet || sheet.IsCompressed() && sheet.Decompress() != Error.Ok)
		{
			return null;
		}
		sheet.Resize(SheetSide * 64, SheetSide * 64, Image.Interpolation.Bilinear);
		sheet.Convert(Image.Format.Rgb8);
		Color map = new(0.5f, 0.5f, 0.45f);
		if (_content.Gui.Textures.LoadImage("map/terrain/colormap.dds") is { } colours && (!colours.IsCompressed() || colours.Decompress() == Error.Ok))
		{
			colours.Resize(1, 1, Image.Interpolation.Lanczos);
			map = colours.GetPixel(0, 0);
		}
		byte[] pixels = sheet.GetData();
		for (int i = 0; i + 2 < pixels.Length; i += 3)
		{
			pixels[i] = Drawn(pixels[i], map.R);
			pixels[i + 1] = Drawn(pixels[i + 1], map.G);
			pixels[i + 2] = Drawn(pixels[i + 2], map.B);
		}
		return ImageTexture.CreateFromImage(Image.CreateFromData(SheetSide * 64, SheetSide * 64, false, Image.Format.Rgb8, pixels));
		static byte Drawn(byte value, float over) => (byte)Math.Clamp(0.5f * (1.3f * value + over * 255f), 0f, 255f);
	}

	/// <summary>Some colours' looks side by side to choose of; answers the one clicked.</summary>
	private byte? Looks(IReadOnlyList<CMapColour> colours, int chosen, float size)
	{
		byte? clicked = null;
		float right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
		for (int i = 0; i < colours.Count; i++)
		{
			CMapColour colour = colours[i];
			if (i > 0 && ImGui.GetItemRectMax().X + size + 6 < right)
			{
				ImGui.SameLine(0, 4);
			}
			ImGui.PushID(colour.Index);
			Swatch(colour.Priority, size);
			if (ImGui.IsItemHovered())
			{
				CImGuiText.SetTooltip(CImGuiText.Shown($"Colour {colour.Index}: {colour.Entry}, {colour.Terrain?.Name ?? "no terrain"}\n{Number(colour.Pixels)} pixels"));
			}
			if (ImGui.IsItemClicked())
			{
				clicked = colour.Index;
			}
			if (colour.Index == chosen)
			{
				ImGui.GetWindowDrawList().AddRect(ImGui.GetItemRectMin() - Vec2.One, ImGui.GetItemRectMax() + Vec2.One, ImGui.GetColorU32(Heading), 0, ImDrawFlags.None, 3);
			}
			ImGui.PopID();
		}
		return clicked;
	}

	private void DrawColours(float em)
	{
		List<CMapColour> colours = Colours();
		Wrapped(Dim, "The 256 colours of terrain.bmp: terrain.txt says which terrain each stands for (type) and which picture it is drawn with (priority).");
		DrawColourFilter(colours, em);
		if (_colour is { } chosen)
		{
			DrawColour(colours, colours[chosen], em);
		}
		IEnumerable<CMapColour> listed = colours.Where(colour => (_onlyTerrain is null || colour.Terrain?.Name == _onlyTerrain) && (!_onlySpare || colour.Pixels == 0));
		listed = _sort switch
		{
			1 => listed.OrderBy(colour => colour.Terrain?.Name ?? "~", StringComparer.Ordinal).ThenBy(colour => colour.Index),
			2 => listed.OrderByDescending(colour => colour.Pixels),
			_ => listed,
		};
		float size = 1.9f * em;
		if (ImGui.BeginTable("colours", 7, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg | ImGuiTableFlags.ScrollY | ImGuiTableFlags.BordersInnerV))
		{
			ImGui.TableSetupScrollFreeze(0, 1);
			foreach (string column in new[] { "No.", "Looks like", "In the file", "Terrain", "Weather", "Entry" })
			{
				ImGui.TableSetupColumn(column);
			}
			ImGui.TableSetupColumn("Pixels", ImGuiTableColumnFlags.WidthStretch);
			ImGui.TableHeadersRow();
			foreach (CMapColour colour in listed.ToList())
			{
				DrawColourRow(colour, size);
			}
			ImGui.EndTable();
		}
	}

	private void DrawColourRow(CMapColour colour, float size)
	{
		ImGui.PushID(colour.Index);
		ImGui.TableNextRow();
		ImGui.TableNextColumn();
		if (ImGui.Selectable($"{colour.Index}", _colour == colour.Index, ImGuiSelectableFlags.SpanAllColumns | ImGuiSelectableFlags.AllowOverlap, new Vec2(0, size)))
		{
			ChooseColour(_colour == colour.Index ? null : colour);
		}
		ImGui.TableNextColumn();
		Swatch(colour.Priority, size);
		ImGui.TableNextColumn();
		Vec2 at = ImGui.GetCursorScreenPos();
		(byte red, byte green, byte blue) = colour.Shown;
		ImGui.GetWindowDrawList().AddRectFilled(at, at + new Vec2(size * 1.6f, size), ImGui.GetColorU32(new Vec4(red / 255f, green / 255f, blue / 255f, 1f)));
		ImGui.Dummy(new Vec2(size * 1.6f, size));
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip($"{red} {green} {blue}");
		}
		ImGui.TableNextColumn();
		ImGui.TextUnformatted(CImGuiText.Shown(colour.Terrain?.Name ?? "none"));
		ImGui.TableNextColumn();
		CImGuiText.TextColored(Dim, colour.Terrain is { Temperature.Raw: not 0 } ? Temperature(colour) : "");
		ImGui.TableNextColumn();
		ImGui.TextUnformatted(CImGuiText.Shown(colour.Entry));
		ImGui.TableNextColumn();
		CImGuiText.TextColored(colour.Pixels == 0 ? Heading : ImGui.GetStyle().Colors[(int)ImGuiCol.Text], colour.Pixels == 0 ? "painted nowhere" : Number(colour.Pixels));
		ImGui.PopID();
	}

	private void DrawColourFilter(List<CMapColour> colours, float em)
	{
		ImGui.SetNextItemWidth(12 * em);
		if (ImGui.BeginCombo("##terrain", CImGuiText.Shown(_onlyTerrain ?? "All terrains"), ImGuiComboFlags.HeightLarge))
		{
			if (ImGui.Selectable("All terrains", _onlyTerrain is null))
			{
				_onlyTerrain = null;
			}
			foreach (string name in colours.Where(colour => colour.Terrain is not null).Select(colour => colour.Terrain!.Name).Distinct().OrderBy(name => name, StringComparer.Ordinal))
			{
				if (ImGui.Selectable(CImGuiText.Shown(name), name == _onlyTerrain))
				{
					_onlyTerrain = name;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.SameLine();
		ImGui.SetNextItemWidth(9 * em);
		ImGui.Combo("##sort", ref _sort, "By number\0By terrain\0By pixels\0");
		ImGui.SameLine();
		ImGui.Checkbox("Painted nowhere", ref _onlySpare);
		string without = string.Join(", ", Facts.Definition.Categories.Where(terrain => !colours.Any(colour => ReferenceEquals(colour.Terrain, terrain))).Select(terrain => terrain.Name));
		if (without.Length > 0)
		{
			Wrapped(Dim, $"Terrains no colour stands for: {without}.");
		}
	}

	private void ChooseColour(CMapColour? colour)
	{
		_colour = colour?.Index;
		(_newTerrain, _newPriority) = (colour?.Terrain, colour?.Priority ?? 0);
		if (_onlyNumber is not null)
		{
			ShowOnly(_colour);
		}
	}

	/// <summary>One number alone shown on the map, or every one again.</summary>
	private void ShowOnly(byte? number)
	{
		_onlyNumber = number;
		Look(EInspectorView.TerrainPixels);
	}

	/// <summary>Every colour on the map again, where one alone was shown.</summary>
	private void ShowAll()
	{
		if (_onlyNumber is not null)
		{
			_onlyNumber = null;
			Look(_view);
		}
	}

	/// <summary>What can be done with the colour chosen.</summary>
	private void DrawColour(List<CMapColour> colours, CMapColour colour, float em)
	{
		ImGui.Separator();
		CImGuiText.TextColored(Heading, CImGuiText.Shown($"Colour {colour.Index}, {colour.Entry}{(colour.Line > 0 ? $" (terrain.txt, line {colour.Line})" : "")}"));
		if (Button("Paint with it", _editor is not null && colour.Terrain is not null, _editor is null ? "Switch editing on first, in the Edit tab." : null))
		{
			_terrainNumber = colour.Index;
			Use(EMapTool.Terrain);
			_toEdit = true;
		}
		ImGui.SameLine();
		bool only = _onlyNumber == colour.Index;
		if (ImGui.Checkbox("Show where it is painted", ref only))
		{
			ShowOnly(only ? colour.Index : null);
		}
		if (_editor is null || colour.Priority < 0 || colour.Terrain is null)
		{
			ImGui.Separator();
			return;
		}
		ImGui.SetNextItemWidth(12 * em);
		if (ImGui.BeginCombo("Stands for", CImGuiText.Shown(_newTerrain?.Name ?? ""), ImGuiComboFlags.HeightLarge))
		{
			// The coast hangs on what is water.
			foreach (CTerrain terrain in Facts.Definition.Categories.Where(terrain => terrain.IsWater == colour.Terrain.IsWater).OrderBy(terrain => terrain.Name, StringComparer.Ordinal))
			{
				if (ImGui.Selectable(CImGuiText.Shown(terrain.Name), ReferenceEquals(terrain, _newTerrain)))
				{
					_newTerrain = terrain;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.SameLine();
		Swatch(_newPriority, ImGui.GetFrameHeight());
		ImGui.SameLine();
		if (ImGui.Button("Look..."))
		{
			ImGui.OpenPopup("looks");
		}
		if (ImGui.BeginPopup("looks"))
		{
			if (ImGui.BeginChild("grid", new Vec2(16 * (1.9f * em + 4) + 12, 26 * em))
				&& Looks(colours.Where(one => one.Priority >= 0 && one.Terrain is { IsWater: false }).ToList(), colours.FirstOrDefault(one => one.Priority == _newPriority)?.Index ?? -1, 1.9f * em) is { } look)
			{
				_newPriority = colours[look].Priority;
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndChild();
			ImGui.EndPopup();
		}
		bool changed = !ReferenceEquals(_newTerrain, colour.Terrain) || _newPriority != colour.Priority;
		ImGui.SameLine();
		string? why = changed ? _editor.MayRecolour(colour.Index) : "Choose another terrain or another look first.";
		if (Button("Change it", why is null, why) && _newTerrain is { } to)
		{
			Recolour(colour.Index, to, _newPriority);
		}
		if (changed && colour.Pixels > 0)
		{
			Wrapped(Amiss, $"{Number(colour.Pixels)} pixels of the map have this colour and change with it.");
		}
		ImGui.Separator();
	}
}
