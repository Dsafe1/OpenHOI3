using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// A page's maps and charts in the Wiki's window (<c>docs/mechanics/wiki.md</c>, sections 5a and 5b): the strips of small
/// maps, the infobox's map and its slider, the map's modes and legends, and the charts.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>
	/// A strip of small maps at the page's width (<c>wiki.md</c>, sections 5 and 5a): over it the map's modes, the one shown
	/// marked; its frames one under another, 3:2, each with its caption under it, muted; then the legend of the mode, a
	/// swatch and a label for each shade. A frame of a scene is drawn by the renderer at its size on the screen - through
	/// the map's own surface where there is one - framed on the scene's view, the scene's overlays over it; a frame of roles
	/// alone is painted once, from the map alone, and kept with its page.
	/// </summary>
	private void DrawMapStrip(CWikiMapStrip strip, float width)
	{
		if (_map is null || strip.Frames.Count == 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		// Below the floating infobox, as an encyclopedia's large picture clears it, so that it has the page's width.
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom + 6 * Em);
			width = _fullWidth;
		}
		// A column of the frames, each four fifths of the width and centred, its caption under it: large enough to read.
		float frameWidth = width * 0.8f;
		float frameHeight = frameWidth / (float)CWikiMapPainter.Aspect;
		float indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(strip));
		// A map a page of notes asks for in a mode is drawn in it, with no choice of modes over it (section 8.1).
		EWikiMapMode shownMode = strip.Mode ?? ModeOf(strip.Scene);
		if (strip.Scene is not null && strip.Mode is null)
		{
			ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
			DrawMapModes(shownMode);
		}
		Vec2 origin = ImGui.GetCursorScreenPos();
		float y = origin.Y;
		uint edge = ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f));
		bool busy = _gameBusy();
		for (int index = 0; index < strip.Frames.Count; index++)
		{
			CWikiMapFrame frame = strip.Frames[index];
			var at = new Vec2(origin.X + indent, y);
			var size = new Vec2(frameWidth, frameHeight);
			ImGui.SetCursorScreenPos(at);
			if (strip.Scene is { } scene && frame.Moment is { } moment && _mapRenderer is not null)
			{
				DrawMapFrame(scene, moment, shownMode, size, busy);
			}
			else
			{
				ImageTexture picture = _mapPictures.GetValue(frame, f => ImageTexture.CreateFromImage(Image.CreateFromData(MapPictureWidth, MapPictureHeight,
					false, Image.Format.Rgba8, CWikiMapPainter.Paint(_map, strip, f, MapPictureWidth, MapPictureHeight))));
				Widgets.Image(picture, size);
			}
			draw.AddRect(at, at + size, edge);
			// Its caption under it, centred.
			float captionWide = Math.Min(frameWidth, ImGui.CalcTextSize(frame.Caption).X);
			ImGui.SetCursorScreenPos(at + new Vec2((frameWidth - captionWide) / 2, frameHeight + 4));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + frameWidth);
			Coloured(Muted, frame.Caption);
			ImGui.PopTextWrapPos();
			y = ImGui.GetCursorScreenPos().Y + 10 * Em;
		}
		ImGui.PopID();
		ImGui.SetCursorScreenPos(new Vec2(origin.X + indent, y - 6 * Em));
		DrawMapLegend(strip.Scene is { } shown
			? shown.LegendIn(shownMode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList()
			: strip.Legend.Select(entry => (CWikiMapPainter.Colour(entry.Role), entry.Label)).ToList(), frameWidth);
	}

	/// <summary>
	/// A map's legend at the cursor, wrapping at a width: a swatch a shade the mode shows, edged so that the lightest shows on
	/// the window's dark, and its words, muted.
	/// </summary>
	private void DrawMapLegend(List<((byte R, byte G, byte B) Colour, string Label)> legend, float frameWidth)
	{
		if (legend.Count == 0)
		{
			return;
		}
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		uint edge = ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f));
		float line = ImGui.GetTextLineHeight();
		float swatch = line * 0.75f, drop = (line - swatch) / 2;
		uint muted = ImGui.GetColorU32(Muted);
		Vec2 start = ImGui.GetCursorScreenPos();
		float x = 0, legendY = 0;
		foreach (((byte r, byte g, byte b), string label) in legend)
		{
			float wide = swatch + 6 + ImGui.CalcTextSize(label).X;
			if (x > 0 && x + wide > frameWidth)
			{
				x = 0;
				legendY += line + 2;
			}
			Vec2 here = start + new Vec2(x, legendY);
			draw.AddRectFilled(here + new Vec2(0, drop), here + new Vec2(swatch, drop + swatch), ImGui.GetColorU32(new Vec4(r / 255f, g / 255f, b / 255f, 1f)));
			draw.AddRect(here + new Vec2(0, drop), here + new Vec2(swatch, drop + swatch), edge);
			draw.AddText(here + new Vec2(swatch + 6, 0), muted, label);
			x += wide + 18 * Em;
		}
		ImGui.Dummy(new Vec2(frameWidth, legendY + line));
	}

	/// <summary>
	/// The map's modes over a strip, the one shown marked (<c>wiki.md</c>, section 5a): a click on another shows every map
	/// of the window in it, for as long as the window lasts.
	/// </summary>
	private void DrawMapModes() => DrawMapModes(_mapMode);

	/// <summary>The map's modes as <see cref="DrawMapModes()"/>, <paramref name="shown"/> the one marked: the mode the map under them is drawn in.</summary>
	private void DrawMapModes(EWikiMapMode shown)
	{
		(EWikiMapMode Mode, string Label, string Tip)[] modes =
		{
			(EWikiMapMode.Roles, _wiki.Words.Text("WIKI_MAP_MODE_ROLES", "Roles"),
				_wiki.Words.Text("WIKI_MAP_MODE_ROLES_TIP", "The land of each side in grey, others' light, the page's own in red.")),
			(EWikiMapMode.Political, _wiki.Words.Text("WIKI_MAP_MODE_POLITICAL", "Political"),
				_wiki.Words.Text("WIKI_MAP_MODE_POLITICAL_TIP", "Each province in the colour of the country that held it.")),
			(EWikiMapMode.Mixed, _wiki.Words.Text("WIKI_MAP_MODE_MIXED", "Mixed"),
				_wiki.Words.Text("WIKI_MAP_MODE_MIXED_TIP", "The political colours, paler, with the page's own in red over them.")),
			(EWikiMapMode.Factions, _wiki.Words.Text("WIKI_MAP_MODE_FACTIONS", "Factions"),
				_wiki.Words.Text("WIKI_MAP_MODE_FACTIONS_TIP", "Each side in one clear colour, as the war's video draws it: its leading country's alliance's, the Axis grey, the Allies blue, the Comintern red.")),
		};
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(6, 1) * Em);
		foreach ((EWikiMapMode mode, string label, string tip) in modes)
		{
			bool on = mode == shown;
			if (on)
			{
				ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
			}
			if (ImGui.Button($"{label}##mapmode{(int)mode}"))
			{
				_mapMode = mode;
				_mapModeChosen = true;
			}
			if (on)
			{
				ImGui.PopStyleColor();
			}
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal))
			{
				Tooltip(tip);
			}
			ImGui.SameLine(0, 4 * Em);
		}
		ImGui.NewLine();
		ImGui.PopStyleVar();
		ImGui.Dummy(new Vec2(0, 2 * Em));
	}

	/// <summary>
	/// A chart at the page's width, laid out once a width (<see cref="CWikiChartLayout"/>) and painted
	/// (<see cref="CWikiChartPainter"/>); the shape under the mouse tells its figures, and one with a page opens it.
	/// </summary>
	private void DrawChart(CWikiChart chart, float width)
	{
		if (!CWikiChartLayout.Drawable(chart))
		{
			return;
		}
		float scale = Em;
		if (!_chartLayouts.TryGetValue(chart, out var laid) || laid.Item1 != width)
		{
			laid = Tuple.Create(width, CWikiChartLayout.Lay(chart, width / scale, _wiki.Words));
			_chartLayouts.AddOrUpdate(chart, laid);
		}
		CWikiChartDrawing drawing = laid.Item2;
		Vec2 origin = ImGui.GetCursorScreenPos();
		var chartSize = new Vec2(width, (float)drawing.Height * scale);
		// Painted only in sight: a chart scrolled out of the window adds nothing to the frame's draw list.
		if (ImGui.IsRectVisible(origin, origin + chartSize))
		{
			CWikiChartPainter.Paint(drawing, origin, scale, Muted);
		}
		ImGui.Dummy(chartSize);
		if (!ImGui.IsItemHovered())
		{
			return;
		}
		Vec2 mouse = ImGui.GetMousePos() - origin;
		if (drawing.At(mouse.X / scale, mouse.Y / scale) is not { } shape)
		{
			return;
		}
		if (shape.Tip is { } tip)
		{
			Tooltip(tip);
		}
		if (shape.Link is { } link)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Middle) || (ImGui.GetIO().KeyCtrl && ImGui.IsMouseClicked(ImGuiMouseButton.Left)))
			{
				_goNew = (link, shape.Tip?.Split('\n')[0] ?? link.ToString(), ImGui.GetIO().KeyShift);
			}
			else if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				_go = link;
			}
		}
	}

	/// <summary>Each chart laid out at the width it was last drawn at.</summary>
	private readonly ConditionalWeakTable<CWikiChart, Tuple<float, CWikiChartDrawing>> _chartLayouts = new();

	/// <summary>
	/// The map's surface, where the install has one and the game's map view holds it, which the maps of scenes are drawn
	/// through (<c>wiki.md</c>, section 5a); null, or none given, draws them flat.
	/// </summary>
	public Func<OpenHOI3.Map.CMapSurface?>? MapSurface { get; set; }

	/// <summary>
	/// The counter the game's map draws its units with and the interface its pictures are in, which a map's counters are
	/// drawn as (<c>wiki.md</c>, section 5a); null, or none given, draws them plainly.
	/// </summary>
	public Func<(OpenHOI3.Map.CCounterKind Kind, OpenHOI3.Gui.CGuiContext Gui)?>? MapCounters { get; set; }

	/// <summary>
	/// A map at the top of the infobox (<see cref="CWikiPage.InfoboxMap"/>; <c>wiki.md</c>, section 5a): the scene's first
	/// moment at the box's width, 3:2, in the scene's own mode, edged; its caption under it, muted and wrapped. Drawn by the
	/// renderer as a strip's frames are - only in sight and only while no hours run, an empty block until it has been.
	/// </summary>
	private void DrawInfoboxMap(CWikiMapScene scene, float width)
	{
		if (_mapRenderer is null || scene.Moments.Count == 0)
		{
			return;
		}
		CWikiMapMoment moment = scene.Moments[0];
		EWikiMapMode mode = scene.Mode ?? ModeOf(scene);
		var size = new Vec2(width, MathF.Round(width / (float)CWikiMapPainter.Aspect));
		Vec2 at = ImGui.GetCursorScreenPos();
		// A card's map is a picture of its own, at the card's size, not the window's redrawn under it; and the infobox's is
		// its own too, not keyed by its moment - a war's is the last of its fronts strip's, drawn at another size.
		DrawMapFrame(scene, moment, mode, size, _gameBusy(), _carding ? ("card", scene) : ("infobox", scene));
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f)));
		if (moment.Caption.Length > 0)
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			Coloured(Muted, moment.Caption);
			ImGui.PopTextWrapPos();
		}
		DrawMapLegend(scene.LegendIn(mode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), width);
		ImGui.Spacing();
	}

	/// <summary>
	/// A moment of a scene drawn by the renderer at the cursor, so large - only while in sight, an empty block until it has
	/// been - its overlays in the picture. A marker with a page is told by a tooltip under the mouse and opened by a click
	/// (<see cref="CWikiMapMarker.Link"/>). <paramref name="key"/> keeps one picture for several moments: a slider's.
	/// </summary>
	private void DrawMapFrame(CWikiMapScene scene, CWikiMapMoment moment, EWikiMapMode mode, Vec2 size, bool busy, object? key = null)
	{
		if (_mapRenderer is not { } renderer)
		{
			ImGui.Dummy(size);
			return;
		}
		Vec2 at = ImGui.GetCursorScreenPos();
		renderer.Em = Em;
		IWikiMapPicture? picture = ImGui.IsRectVisible(at, at + size)
			? renderer.Draw(scene, moment, mode, new Vector2I((int)MathF.Round(size.X), (int)MathF.Round(size.Y)), busy, key)
			: null;
		if (picture is null)
		{
			// A card waits for its map's picture: painted again on a later frame, once the renderer has drawn it.
			_cardMapMissing |= _carding;			ImGui.GetWindowDrawList().AddRectFilled(at, at + size, ImGui.GetColorU32(new Vec4(0.12f, 0.13f, 0.16f, 1f)));
			ImGui.Dummy(size);
			return;
		}
		Widgets.Image(picture.Texture, size);
		if (ImGui.IsItemHovered())
		{
			Vec2 mouse = ImGui.GetMousePos() - at;
			if (renderer.LinkAt(picture, new Vector2(mouse.X, mouse.Y)) is { } link)
			{
				// Its page's card, as a link's in the text.
				ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
				_hoverNow = (link, link.ToString());
				if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
				{
					Navigate(link, remember: true);
				}
			}
		}
	}

	/// <summary>Where each slider stands: its moment, whether it plays, and the time of its next step.</summary>
	private readonly ConditionalWeakTable<CWikiMapScene, StrongBox<(int Index, bool Playing, double Due)>> _sliders = new();

	/// <summary>How long a slider that plays shows each moment, in seconds.</summary>
	private const double SliderStep = 0.6;

	/// <summary>
	/// A map stepped through by a slider (<see cref="CWikiBlock.MapSlider"/>; <c>wiki.md</c>, section 5a): over it the map's
	/// modes and the moment's caption; one frame of four fifths of the width, centred, through one picture that shows the
	/// moment chosen, drawn anew at each step; under it the buttons - first, back, play or pause, on, last - and a slider
	/// over the moments' places, not hours, their steps being uneven in time; then the legend. Playing steps on every
	/// <see cref="SliderStep"/> seconds while no hours run, and stops at the last.
	/// </summary>
	private void DrawMapSlider(CWikiMapScene scene, float width)
	{
		int count = scene.Moments.Count;
		if (_map is null || count == 0)
		{
			return;
		}
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom + 6 * Em);
			width = _fullWidth;
		}
		StrongBox<(int Index, bool Playing, double Due)> state = _sliders.GetValue(scene, _ => new((0, false, 0)));
		(int index, bool playing, double due) = state.Value;
		index = Math.Clamp(index, 0, count - 1);
		bool busy = _gameBusy();
		double now = Time.GetTicksMsec() / 1000.0;
		if (playing && !busy && now >= due)
		{
			if (index < count - 1)
			{
				index++;
				due = now + SliderStep;
			}
			else
			{
				playing = false;
			}
		}
		float frameWidth = width * 0.8f, indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(scene));
		ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
		DrawMapModes(ModeOf(scene));
		CWikiMapMoment moment = scene.Moments[index];
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + frameWidth);
		PushFont(EWikiFont.Bold);
		ImGui.TextUnformatted(moment.Caption.Length > 0 ? moment.Caption : " ");
		ImGui.PopFont();
		ImGui.PopTextWrapPos();
		var size = new Vec2(frameWidth, MathF.Round(frameWidth / (float)CWikiMapPainter.Aspect));
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		Vec2 at = ImGui.GetCursorScreenPos();
		DrawMapFrame(scene, moment, ModeOf(scene), size, busy, key: scene);
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(new Vec4(1f, 1f, 1f, 0.25f)));

		// The buttons and the slider, one row the frame's width.
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(6, 2) * Em);
		void Step(string label, string tip, int to)
		{
			ImGui.BeginDisabled(to == index || to < 0 || to >= count);
			if (ImGui.Button(label))
			{
				index = Math.Clamp(to, 0, count - 1);
				playing = false;
			}
			ImGui.EndDisabled();
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal | ImGuiHoveredFlags.AllowWhenDisabled))
			{
				Tooltip(tip);
			}
			ImGui.SameLine(0, 4 * Em);
		}
		float rowStart = ImGui.GetCursorPosX();
		Step("|<##first", _wiki.Words.Text("WIKI_MAP_SLIDER_FIRST", "The first step"), 0);
		Step("<##back", _wiki.Words.Text("WIKI_MAP_SLIDER_BACK", "A step back"), index - 1);
		string play = playing ? _wiki.Words.Text("WIKI_MAP_SLIDER_PAUSE", "Pause") : _wiki.Words.Text("WIKI_MAP_SLIDER_PLAY", "Play");
		if (ImGui.Button(play + "##play"))
		{
			playing = !playing;
			if (playing && index == count - 1)
			{
				index = 0;
			}
			due = now + SliderStep;
		}
		ImGui.SameLine(0, 4 * Em);
		Step(">##on", _wiki.Words.Text("WIKI_MAP_SLIDER_ON", "A step on"), index + 1);
		Step(">|##last", _wiki.Words.Text("WIKI_MAP_SLIDER_LAST", "The last step"), count - 1);
		ImGui.SetNextItemWidth(Math.Max(60 * Em, frameWidth - (ImGui.GetCursorPosX() - rowStart)));
		int chosen = index + 1;
		if (ImGui.SliderInt("##step", ref chosen, 1, count, $"%d / {count}"))
		{
			index = Math.Clamp(chosen - 1, 0, count - 1);
			playing = false;
		}
		ImGui.PopStyleVar();
		ImGui.PopID();
		state.Value = (index, playing, due);

		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		DrawMapLegend(scene.LegendIn(ModeOf(scene)).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth);
		ImGui.Spacing();
	}
}
