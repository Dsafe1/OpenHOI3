using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Screens;
using OpenHOI3.Sim.Provinces;

namespace OpenHOI3.MapInspector;

/// <summary>The tools for rivers and for the ways between provinces (<c>docs/maprivers.md</c>, section 3).</summary>
public sealed partial class CMapInspector
{
	private static readonly Color Drawn = new(0.15f, 0.5f, 1f, 0.95f), Next = new(0.5f, 0.85f, 1f, 0.8f), Spring = new(0.15f, 0.9f, 0.25f), Joint = new(1f, 0.15f, 0.15f), Picked = new(1f, 0.9f, 0.15f, 0.65f);

	private CRiverDraft? _draft;

	/// <summary>The stretch from the draft's end to the mouse, and the place it was found for.</summary>
	private CRiverLeg? _leg;
	private (int Place, bool Along, int Length) _legOf;
	private bool _alongBorders = true;
	private int _widthFrom = CRiverFacts.First, _widthTo = CRiverFacts.First + 4;

	/// <summary>The places of a river clicked: the first chooses it whole, the second cuts a stretch out of it.</summary>
	private int? _pickedA, _pickedB;
	private (CRiverCourse River, int First, int Last)? _stretch;
	private int _stretchOf = -1;

	/// <summary>The province at the other end of the way looked at.</summary>
	private int _other;

	/// <summary>The borders' lines on the map, each kept until a province of it changes.</summary>
	private readonly Dictionary<(int, int), (Vector2[] Line, Color Colour, Rect2 Box, bool Plain)> _borderLines = new();
	private bool _borderLinesStale = true;

	private static bool IsRiverTool(EMapTool tool) => tool is EMapTool.River or EMapTool.Stretch;

	/// <summary>The place under a point of the map, <c>y * width + x</c>, or null off its north and south.</summary>
	private int? PlaceAt(float x, float y) => y < 0 || y >= Facts.Map.Height ? null
		: (int)MathF.Floor(y) * Facts.Map.Width + ((int)MathF.Floor(x) % Facts.Map.Width + Facts.Map.Width) % Facts.Map.Width;

	private bool RiverInput(InputEvent input)
	{
		if (input is not InputEventMouseButton { Pressed: true } press || press.ButtonIndex is not (MouseButton.Left or MouseButton.Right))
		{
			return false;
		}
		(float x, float y) = _mapView.WorldAt(press.Position);
		bool left = press.ButtonIndex == MouseButton.Left;
		if (PlaceAt(x, y) is not { } place)
		{
			return true;
		}
		if (_tool == EMapTool.Ways)
		{
			// The left button chooses, as with no tool.
			if (!left)
			{
				_other = Facts.Raster[place];
			}
			return !left;
		}
		if (_tool == EMapTool.Stretch)
		{
			Pick(left ? Facts.Rivers.Nearest(place, 2) : null);
			return true;
		}
		if (!left)
		{
			if (_draft is null)
			{
				Choose(Facts.Raster[place]);
			}
			else
			{
				PointBack();
			}
			return true;
		}
		SetPoint(place);
		return true;
	}

	/// <summary>A point of a river being drawn: its source, or one it goes on to.</summary>
	private void SetPoint(int place)
	{
		if (_draft is null)
		{
			(_draft, string? problem) = CRiverDraft.Begin(Facts, place);
			Note(problem ?? (_draft!.GoesOn ? "The river goes on from here." : "Its source is here. Click where it goes on to."));
			return;
		}
		CRiverLeg leg = _draft.Reach(place, _alongBorders);
		if (leg.Problem is { } why)
		{
			Note(why);
			return;
		}
		_draft.Add(leg);
		if (_draft.Ended)
		{
			FinishRiver();
		}
	}

	private void PointBack()
	{
		if (_draft is { } draft && !draft.Back())
		{
			_draft = null;
		}
		_leg = null;
	}

	private void FinishRiver()
	{
		if (_draft is not { } draft)
		{
			return;
		}
		(CMapTouched? touched, string? problem) = _editor!.Draw(draft, _widthFrom, _widthTo);
		if (problem is not null)
		{
			// The last point is the one to be set elsewhere.
			draft.Back();
			Note(problem);
			return;
		}
		(_draft, _leg) = (null, null);
		Show(touched, whole: true);
		Note(draft.Goal switch
		{
			ERiverGoal.River => "A river drawn, with a junction at its end",
			ERiverGoal.Water => "A river drawn to the water",
			ERiverGoal.Source => "The river lengthened upstream",
			_ => "A river drawn that ends on land",
		});
	}

	/// <summary>A pixel of a river chosen.</summary>
	private void Pick(int? place)
	{
		_stretchOf = -1;
		if (place is not { } at || Facts.Rivers.CourseAt(at) is not { } river)
		{
			(_pickedA, _pickedB) = (null, null);
			return;
		}
		bool second = _pickedA is { } first && _pickedB is null && Facts.Rivers.CourseAt(first) is { } had && ReferenceEquals(had, river) && first != at;
		(_pickedA, _pickedB) = second ? (_pickedA, (int?)at) : ((int?)at, null);
		if (Stretch() is { } stretch)
		{
			byte[] widths = Enumerable.Range(stretch.First, stretch.Last - stretch.First + 1).Select(nth => Facts.Rivers.At(stretch.River.Places[nth]))
				.Where(number => number is >= CRiverFacts.First and <= CRiverFacts.LastRiver).ToArray();
			if (widths.Length > 0)
			{
				(_widthFrom, _widthTo) = (CRiverFacts.WidthOf(widths[0]), CRiverFacts.WidthOf(widths[^1]));
			}
		}
	}

	/// <summary>The stretch chosen of the rivers as they are now, or null.</summary>
	private (CRiverCourse River, int First, int Last)? Stretch()
	{
		if (_stretchOf == MapVersion)
		{
			return _stretch;
		}
		_stretchOf = MapVersion;
		_stretch = null;
		if (_pickedA is { } first && Facts.Rivers.CourseAt(first) is { } river)
		{
			List<int> places = river.Places.ToList();
			int a = places.IndexOf(first), b = _pickedB is { } second ? places.IndexOf(second) : -1;
			_stretch = b < 0 ? (river, 0, places.Count - 1) : (river, Math.Min(a, b), Math.Max(a, b));
		}
		return _stretch;
	}

	// ------------------------------------------------------------------------------------------------------- on the map

	/// <summary>What the river tools and the view of the rivers mark on the map.</summary>
	private void MarkRivers(bool over, float x, float y)
	{
		var pixels = new List<(int, Color)>();
		if (_editor is not null && _tool == EMapTool.River && _draft is { } draft)
		{
			if (over && PlaceAt(x, y) is { } place && _legOf != (place, _alongBorders, draft.Places.Count))
			{
				_legOf = (place, _alongBorders, draft.Places.Count);
				_leg = draft.Reach(place, _alongBorders);
			}
			pixels.AddRange(draft.Places.Select((at, nth) => (at, nth == 0 && !draft.GoesOn ? Spring : Drawn)));
			if (_leg is { Problem: null } leg)
			{
				pixels.AddRange(leg.Places.Select((at, nth) => (at, nth == leg.Places.Count - 1 && leg.Goal == ERiverGoal.River ? Joint : Next)));
			}
		}
		else if (_editor is not null && _tool == EMapTool.Stretch && Stretch() is { } stretch)
		{
			pixels.AddRange(stretch.River.Places.Skip(stretch.First).Take(stretch.Last - stretch.First + 1).Select(at => (at, Picked)));
		}
		_layer.ShowRiver(pixels);
		_layer.ShowWalks(_view == EInspectorView.Rivers || _editor is not null && _tool == EMapTool.Ways ? Walks() : Array.Empty<(Vector2[], Color, Vector2?)>());
		if (_view != EInspectorView.Rivers)
		{
			_layer.ShowCrossings(Array.Empty<(Vector2[], Color, Rect2, bool)>());
		}
		else if (_borderLinesStale)
		{
			_borderLinesStale = false;
			_layer.ShowCrossings(BorderLines());
		}
	}

	private Vector2 OnMap(int x, int y) => new(x + 0.5f, Facts.Map.Height - 0.5f - y);

	/// <summary>The lines the crossings of the province chosen are judged by: from its units to each neighbour's, with the river pixel they meet.</summary>
	private List<(Vector2[], Color, Vector2?)> Walks()
	{
		var walks = new List<(Vector2[], Color, Vector2?)>();
		if (!Facts.IsLand(_province))
		{
			return walks;
		}
		bool one = _editor is not null && _tool == EMapTool.Ways && _other != _province && Facts.IsLand(_other);
		foreach ((int from, int to) in one ? new[] { (_province, _other), (_other, _province) } : Facts.Neighbours(_province).Where(Facts.IsLand).Select(to => (_province, to)))
		{
			CMapPosition start = Facts.Unit(from), end = Facts.Unit(to);
			if (Math.Abs(start.X - end.X) > Facts.Map.Width / 2)
			{
				continue;
			}
			// Level first, at a slant, and then straight on.
			int slant = Math.Min(Math.Abs(end.X - start.X), Math.Abs(end.Y - start.Y));
			(int X, int Y) bend = (start.X + Math.Sign(end.X - start.X) * slant, start.Y + Math.Sign(end.Y - start.Y) * slant);
			CProvinceWay way = Facts.Way(from, to);
			walks.Add((new[] { OnMap(start.X, start.Y), OnMap(bend.X, bend.Y), OnMap(end.X, end.Y) }, way.IsRiver ? new Color(0.1f, 0.65f, 1f) : new Color(1f, 1f, 1f),
				way.Met is { } met ? OnMap(met.X, met.Y) : null));
		}
		return walks;
	}

	/// <summary>Every border worth a colour, as lines; those of provinces that changed made anew.</summary>
	private List<(Vector2[], Color, Rect2, bool)> BorderLines()
	{
		Dictionary<(int, int), CRiverBorder> wanted = Facts.Rivers.Borders.Where(border => !_borderLines.ContainsKey((border.Low, border.High)) && border.Kind != ERiverBorder.None)
			.ToDictionary(border => (border.Low, border.High));
		foreach (IGrouping<int, (int, int)> of in wanted.Keys.GroupBy(key => key.Item1))
		{
			Dictionary<int, List<Vector2>> lines = of.ToDictionary(key => key.Item2, _ => new List<Vector2>());
			foreach (int at in Facts.Pixels(of.Key))
			{
				int x = at % Facts.Map.Width, y = at / Facts.Map.Width;
				float west = x, north = Facts.Map.Height - 1 - y;
				void Side(int other, float x0, float y0, float x1, float y1)
				{
					if (lines.TryGetValue(other, out List<Vector2>? line))
					{
						line.Add(new Vector2(x0, y0));
						line.Add(new Vector2(x1, y1));
					}
				}
				Side(Facts.ProvinceAt(x - 1, y), west, north, west, north + 1);
				Side(Facts.ProvinceAt(x + 1, y), west + 1, north, west + 1, north + 1);
				Side(Facts.ProvinceAt(x, y + 1), west, north, west + 1, north);
				Side(Facts.ProvinceAt(x, y - 1), west, north + 1, west + 1, north + 1);
			}
			foreach ((int high, List<Vector2> line) in lines.Where(one => one.Value.Count > 0))
			{
				var (r, g, b, _) = _views!.BorderColour(wanted[(of.Key, high)])!.Value;
				var box = new Rect2(line[0], Vector2.Zero);
				foreach (Vector2 point in line)
				{
					box = box.Expand(point);
				}
				_borderLines[(of.Key, high)] = (line.ToArray(), new Color(r, g, b), box, wanted[(of.Key, high)].Kind == ERiverBorder.River);
			}
		}
		return _borderLines.Values.ToList();
	}

	/// <summary>A change's rivers and borders drawn anew.</summary>
	private void ShowRivers(CMapTouched touched)
	{
		if (touched.Picture == EMapPicture.Rivers && Facts.RiverBitmap is { } rivers)
		{
			int width = Facts.Map.Width;
			_mapView.Surface3D?.SetRivers(rivers.NorthRaster(), (x, y) => x >= 0 && y >= 0 && x < width && y < Facts.Map.Height && Facts.IsWaterAt(y * width + x));
		}
		foreach ((int, int) key in _borderLines.Keys.Where(key => touched.Provinces.Contains(key.Item1) || touched.Provinces.Contains(key.Item2)).ToList())
		{
			_borderLines.Remove(key);
		}
		_borderLinesStale = true;
		if (touched.Crossings.Count > 0)
		{
			(_crossed, _crossedAt) = (Say(touched.Crossings), Engine.GetProcessFrames());
			Note("");
		}
	}

	/// <summary>What a change did to the crossings, said with whatever else is said of it in the same frame.</summary>
	private string _crossed = "";
	private ulong _crossedAt;

	private string Say(IReadOnlyList<CCrossingChange> changes)
	{
		string Of(Func<CCrossingChange, bool> which, string what)
		{
			List<CCrossingChange> some = changes.Where(which).ToList();
			return some.Count == 0 ? "" : $"{what}: {string.Join(", ", some.Take(3).Select(one => $"{one.Low} {Called(one.Low)} - {one.High} {Called(one.High)}"))}{(some.Count > 3 ? $" and {some.Count - 3} more" : "")}";
		}
		static bool Both(ERiverBorder border) => border is ERiverBorder.River or ERiverBorder.Elsewhere;
		static bool Any(ERiverBorder border) => Both(border) || border == ERiverBorder.OneWay;
		// With kinds of river, what became a crossing is said by its kind, and so is a crossing of another kind than before.
		static bool OfKind(CCrossingChange one) => Both(one.Now) && one.NowOf is not null && (!Both(one.Was) || one.WasOf != one.NowOf);
		return string.Join(". ", changes.Where(OfKind).Select(one => one.NowOf!).Distinct().Select(kind => Of(one => OfKind(one) && one.NowOf == kind, $"Now a crossing of the kind {kind}")).Concat(new[]
		{
			Of(one => Both(one.Now) && !Both(one.Was) && one.NowOf is null, "Now a river crossing"), Of(one => one.Now == ERiverBorder.OneWay, "Now a crossing one way only"), Of(one => !Any(one.Now) && Any(one.Was), "No crossing any more"),
		}).Where(said => said.Length > 0));
	}

	// ------------------------------------------------------------------------------------------------------ the window

	private const string UnitsOnRiver = "Its units stand on a river pixel, so every way out of it is a river crossing, wherever it leads.";

	/// <summary>Said wherever the crossings of the province chosen matter: that its units stand on a river.</summary>
	private void WarnOfUnits(bool how)
	{
		if (Facts.OnMap(_province) && Facts.Rivers.UnitsOnRiver(_province))
		{
			Wrapped(Amiss, UnitsOnRiver + (how ? " The tool \"Move points\" takes them off it." : " Drag the mark \"units\" off it to change that."));
		}
	}

	private void DrawRiver(float em)
	{
		ImGui.Checkbox("Follow the borders of provinces", ref _alongBorders);
		DrawWidths(em, "at its source", "at its end");
		ImGui.Separator();
		if (_draft is not { } draft)
		{
			Wrapped(Dim, "Click the place of its source, then point after point. It ends by itself where it meets the water or another river; beginning on a river that ends on land goes on with it, and ending on a source lengthens that river upstream.");
		}
		else
		{
			ImGui.TextUnformatted($"The new river: {CountOf(draft.Places.Count, "pixel")}");
			if (Button("Finish it here", draft.MayFinish, "Ends it on land (Enter)"))
			{
				FinishRiver();
			}
			ImGui.SameLine();
			if (ImGui.Button("Take the last point back"))
			{
				PointBack();
			}
			ImGui.SameLine();
			if (ImGui.Button("Cancel"))
			{
				(_draft, _leg) = (null, null);
			}
			if (_leg?.Problem is { } problem)
			{
				Wrapped(Amiss, problem);
			}
		}
		Wrapped(Dim, "Left button: set a point. Right button: take the last one back. Middle button: move the map. Enter: finish. Escape: cancel.");
		Wrapped(Dim, "What becomes a river crossing is told as it is drawn. The view \"Rivers and river crossings\" shows them all.");
	}

	private void DrawWidths(float em, string from, string to)
	{
		void Width(string where, ref int width)
		{
			ImGui.SetNextItemWidth(11 * em);
			// Its number as rivers.bmp and openhoi_rivers.txt have it, with the kind it is where the mod declares kinds.
			string kind = Facts.Map.RiverKinds?.OfWidth(width) is { } of ? $" ({of.Name.Replace("%", "%%")})" : "";
			ImGui.SliderInt($"Width {where}", ref width, CRiverFacts.First, CRiverFacts.Widest, "%d" + CImGuiText.Shown(kind), ImGuiSliderFlags.AlwaysClamp);
		}
		Width(from, ref _widthFrom);
		Width(to, ref _widthTo);
		if (Facts.Map.RiverKinds is { All.Count: > 0 } kinds)
		{
			Wrapped(Dim, CImGuiText.Shown("Widths: " + string.Join(", ", kinds.All.Select(kind => (kind.Name,
				Of: Enumerable.Range(CRiverFacts.First, CRiverFacts.Widest - CRiverFacts.First + 1).Where(width => kinds.OfWidth(width) == kind).ToList()))
				.Where(one => one.Of.Count > 0).Select(one => $"{one.Name} {string.Join(" ", one.Of)}"))));
		}
	}

	private void DrawStretch(float em)
	{
		if (Stretch() is not { } stretch)
		{
			Wrapped(Dim, "Click a river to choose it whole. A second click on it chooses the stretch between the two. Right button: choose none.");
			return;
		}
		bool whole = stretch.First == 0 && stretch.Last == stretch.River.Places.Count - 1;
		ImGui.TextUnformatted(whole ? $"The whole river: {CountOf(stretch.River.Places.Count, "pixel")}" : $"A stretch of {CountOf(stretch.Last - stretch.First + 1, "pixel")} of {Number(stretch.River.Places.Count)}");
		CImGuiText.TextColored(Dim, stretch.River.End switch
		{
			ERiverEnd.Water => "It ends in the water.",
			ERiverEnd.Junction => "It ends in another river.",
			ERiverEnd.Ring => "It goes round in a ring.",
			// The junction is the other's, which came to it first.
			_ when Facts.Rivers.Beside(stretch.River.Places[^1]).Any(place => Facts.Rivers.At(place) == CRiverFacts.Junction) => "It ends in another river.",
			_ => "It ends on land.",
		});
		Wrapped(Dim, whole ? "Click it a second time to choose only the stretch between the two clicks." : "Click again to choose anew.");
		ImGui.Separator();
		DrawWidths(em, "upstream", "downstream");
		if (ImGui.Button("Give it this width"))
		{
			CMapTouched? touched = _editor!.Widen(stretch.River, stretch.First, stretch.Last, _widthFrom, _widthTo);
			Show(touched, whole: true);
			Note(touched is null ? "It has that width already." : "Width changed");
		}
		Wrapped(Dim, Facts.Map.RiverKinds is { All.Count: > 0 } ? "The widest place the line between two provinces' units meets says what kind of river it is to cross."
			: "The width is looks alone: any river is the same to who crosses it.");
		ImGui.Separator();
		if (ImGui.Button(whole ? "Erase the river" : "Erase the stretch"))
		{
			(_pickedA, _pickedB) = (null, null);
			Show(_editor!.Erase(stretch.River, stretch.First, stretch.Last), whole: true);
			Note("Erased");
		}
	}

	/// <summary>What a way is, in a few words.</summary>
	private string Said(int from, int to)
	{
		CProvinceWay way = Facts.Way(from, to);
		return way.Kind switch
		{
			EProvinceEdgeKind.River => way.River?.Name ?? "river",
			EProvinceEdgeKind.Crossing => way.Through > 0 ? $"strait through {way.Through} {Called(way.Through)}" : "strait",
			EProvinceEdgeKind.Impassable => "impassable",
			_ => way.Row ?? (Facts.IsSea(from) != Facts.IsSea(to) ? "coast" : "open"),
		};
	}

	private void DrawWays(float em)
	{
		if (!Facts.OnMap(_province))
		{
			Wrapped(Dim, "Choose a province first: click it on the map.");
			return;
		}
		DrawChosen();
		WarnOfUnits(how: true);
		Wrapped(Dim, "Left button: choose the one province. Right button, or the list: choose the other, which may lie across a strait.");
		if (ImGui.BeginChild("ways", new System.Numerics.Vector2(0, 11 * em), ImGuiChildFlags.Borders))
		{
			foreach (int to in Facts.Neighbours(_province))
			{
				CRiverBorder? border = Facts.Rivers.Border(_province, to);
				if (ImGui.Selectable(CImGuiText.Shown($"{to} {Called(to)}") + $"##{to}", to == _other))
				{
					_other = to;
				}
				ImGui.SameLine(17 * em);
				CImGuiText.TextColored(border?.Kind is ERiverBorder.OneWay or ERiverBorder.Elsewhere or ERiverBorder.Uncounted ? Amiss : Dim, CImGuiText.Shown(border?.Kind switch
				{
					ERiverBorder.OneWay => Facts.Way(_province, to).IsRiver ? "river, but not back" : "open, but back over a river",
					ERiverBorder.Elsewhere => "river, though none is on the border",
					ERiverBorder.Uncounted => "open, though a river is on the border",
					_ => Said(_province, to) + (Facts.WayRow(_province, to) is not null ? ", by hand" : ""),
				}));
			}
		}
		ImGui.EndChild();
		if (!Facts.OnMap(_other) || _other == _province)
		{
			return;
		}
		CImGuiText.TextColored(Heading, CImGuiText.Shown($"{_province} {Called(_province)} - {_other} {Called(_other)}"));
		CExplicitAdjacency? row = Facts.WayRow(_province, _other);
		Wrapped(Dim, Why(_province, _other));
		if (Facts.IsLand(_province) && Facts.IsLand(_other))
		{
			Wrapped(Dim, Why(_other, _province));
		}
		string? type = row?.Kind;
		int through = row?.Through ?? 0;
		List<int> seas = _editor!.Throughs(_province, _other);
		int sea = type is "sea" or "canal" && through > 0 ? through : seas.FirstOrDefault();
		(string? Type, int Through)? set = null;
		void Choice(string name, string? which, int over, string tip)
		{
			string? why = _editor!.MaySetWay(_province, _other, which, over);
			ImGui.BeginDisabled(why is not null);
			if (ImGui.RadioButton(name, type == which) && type != which)
			{
				set = (which, over);
			}
			ImGui.EndDisabled();
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
			{
				CImGuiText.SetTooltip(why ?? tip);
			}
		}
		Choice("By the map", null, 0, "No row in adjacencies.csv: side by side they are open to each other, over a river where the line between their units meets one.");
		ImGui.SameLine();
		Choice("River", "river", 0, Facts.Map.RiverKinds is not { All.Count: > 0 } kinds ? "A river crossing both ways, whatever rivers.bmp says."
			: kinds.Find(CRiverKinds.River) is not null ? "A river of the kind \"river\" both ways, whatever rivers.bmp says." : "A river crossing both ways, of the kind rivers.bmp says, or the narrowest where it has none there.");
		ImGui.SameLine();
		Choice("Strait", "sea", sea, "A crossing through a sea province. The two need not touch.");
		ImGui.SameLine();
		Choice("Canal", "canal", sea, "Read as an ordinary way: it joins two that do not touch, and is a river only where the map makes it one.");
		ImGui.SameLine();
		Choice("Impassable", "impassable", 0, "No way over it, for anyone.");
		// On a line of their own: there are as many as the mod declares.
		foreach ((string more, int nth) in _editor!.MoreWayTypes.Select((more, nth) => (more, nth)))
		{
			if (nth % 4 > 0)
			{
				ImGui.SameLine();
			}
			Choice(more == CRiverKinds.Land ? "Open land" : CImGuiText.Shown(more), more, 0, more == CRiverKinds.Land
				? "No river both ways, whatever rivers.bmp says. OpenHOI3 alone reads it: the original goes by the map."
				: "A river of this kind both ways, whatever rivers.bmp says. OpenHOI3 alone reads it: the original goes by the map.");
		}
		if (type is "sea" or "canal")
		{
			ImGui.SetNextItemWidth(20 * em);
			if (ImGui.BeginCombo("Through", through > 0 ? CImGuiText.Shown($"{through} {Called(through)}") : "none"))
			{
				foreach (int id in seas.Where(id => id != through).Prepend(through).Where(id => id > 0))
				{
					if (ImGui.Selectable(CImGuiText.Shown($"{id} {Called(id)}"), id == through) && id != through)
					{
						set = (type, id);
					}
				}
				ImGui.EndCombo();
			}
		}
		if (row is null && Facts.Map.RiverKinds is null && Facts.Rivers.Border(_province, _other) is { Kind: not (ERiverBorder.None or ERiverBorder.Uncounted) })
		{
			Wrapped(Dim, "No row can make a border by which the map has a river an open one: the original goes by the map after the file. Erase the river where the line meets it, or move the units' points so that it does not.");
		}
		if (set is { } chosen)
		{
			Show(_editor.SetWay(_province, _other, chosen.Type, chosen.Through), whole: true);
			Note($"{_province} - {_other}: {(chosen.Type is null ? "by the map" : CMapEditor.WayName(chosen.Type))}");
		}
	}

	/// <summary>Why a way is what it is, in a sentence.</summary>
	private string Why(int from, int to)
	{
		CProvinceWay way = Facts.Way(from, to);
		string said = $"From {Called(from)}: {Said(from, to)}";
		return !Facts.Neighbours(from).Contains(to) ? "There is no way between the two."
			: way.Met is { } met ? $"{said}. The line between their units meets a river at {met.X}, {met.Y}."
			: way.Row is not null ? $"{said}, by a row of adjacencies.csv."
			: Facts.IsSea(from) || Facts.IsSea(to) ? $"{said}." : $"{said}. The line between their units meets no river.";
	}
}
