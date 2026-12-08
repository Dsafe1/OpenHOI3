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
	/// alone is painted once, from the map alone, and kept with its page. A strip of a scene laid out otherwise
	/// (<see cref="CWikiMapStrip.Layout"/>) is one picture stepped by the slider or switched by its moments' names, or a row
	/// of small ones.
	/// </summary>
	private void DrawMapStrip(CWikiMapStrip strip, float width)
	{
		if (_map is null || strip.Frames.Count == 0)
		{
			return;
		}
		if (strip.Scene is { } laid && _mapRenderer is not null && strip.Frames.All(frame => frame.Moment is not null))
		{
			switch (strip.Layout)
			{
				case EWikiMapLayout.Slider:
					DrawMapSlider(laid, width, strip.Mode);
					return;
				case EWikiMapLayout.Switch:
					DrawMapSwitch(laid, width, strip.Mode);
					return;
				case EWikiMapLayout.Row:
					DrawMapRow(strip, laid, width);
					return;
			}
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
		EWikiMapMode shownMode = strip.Mode ?? _mapMode;
		if (strip.Scene is not null && strip.Mode is null)
		{
			ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
			DrawMapModes(shownMode);
		}
		Vec2 origin = ImGui.GetCursorScreenPos();
		float y = origin.Y;
		uint edge = ImGui.GetColorU32(Look.EdgeInk(0.25f));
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
				if (MapClicked() || MapCommanded(strip, index))
				{
					OfferMap(strip, scene, moment, null, shownMode, frame, frame.Caption, Legend(), frameWidth, Step(index));
				}
			}
			else
			{
				ImageTexture picture = _mapPictures.GetValue(frame, f => ImageTexture.CreateFromImage(Image.CreateFromData(MapPictureWidth, MapPictureHeight,
					false, Image.Format.Rgba8, CWikiMapPainter.Paint(_map, strip, f, MapPictureWidth, MapPictureHeight))));
				Widgets.Image(picture, size);
				if (MapClicked() || MapCommanded(strip, index))
				{
					OfferMap(strip, null, null, (strip, frame), shownMode, frame, frame.Caption, Legend(), frameWidth, Step(index));
				}
			}
			draw.AddRect(at, at + size, edge);
			// Its caption under it, centred, marked where find found it.
			float captionWide = Math.Min(frameWidth, ImGui.CalcTextSize(frame.Caption).X);
			ImGui.SetCursorScreenPos(at + new Vec2((frameWidth - captionWide) / 2, frameHeight + 4));
			DrawRuns(PlainText(frame, frame.Caption), (frameWidth + captionWide) / 2, holder: frame, @in: EWikiFindIn.Caption);
			y = ImGui.GetCursorScreenPos().Y + 10 * Em;
		}
		ImGui.PopID();
		ImGui.SetCursorScreenPos(new Vec2(origin.X + indent, y - 6 * Em));
		DrawMapLegend(Legend(), frameWidth);

		List<((byte R, byte G, byte B) Colour, string Label)> Legend() => strip.Scene is { } shown
			? shown.LegendIn(shownMode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList()
			: strip.Legend.Select(entry => (CWikiMapPainter.Colour(entry.Role), entry.Label)).ToList();

		// A frame among several is told apart in its picture's name by its place: one of one needs none.
		string Step(int index) => strip.Frames.Count > 1 ? (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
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
		uint edge = ImGui.GetColorU32(Look.EdgeInk(0.25f));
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
			// The three of CWikiMapColouring.Offered, the mixed first and the window's until one is chosen.
			(EWikiMapMode.Mixed, _wiki.Words.Text("WIKI_MAP_MODE_MIXED", "Mixed"),
				_wiki.Words.Text("WIKI_MAP_MODE_MIXED_TIP", "The political colours, paler, with the page's own in red over them.")),
			(EWikiMapMode.Political, _wiki.Words.Text("WIKI_MAP_MODE_POLITICAL", "Political"),
				_wiki.Words.Text("WIKI_MAP_MODE_POLITICAL_TIP", "Each province in the colour of the country that held it.")),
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
	/// (<see cref="CWikiChartPainter"/>); the shape under the mouse tells its figures, and one with a page opens it. A tree
	/// (<see cref="CWikiTreeLayout"/>) is laid out at its own width, once for what is open, and drawn in a strip that
	/// scrolls across where it is wider than the page; a click on its plus or minus opens or shuts what hangs there.
	/// </summary>
	private void DrawChart(CWikiChart chart, float width)
	{
		if (!CWikiChartLayout.Drawable(chart))
		{
			return;
		}
		float scale = Em;
		bool tree = chart.Style == EWikiChartStyle.Tree;
		string chosen = tree ? TreeChosen() : "";
		if (!_chartLayouts.TryGetValue(chart, out var laid) || (tree ? laid.Item3 != chosen : laid.Item1 != width))
		{
			Dictionary<int, bool>? choices = tree ? TreeChoices(chosen) : null;
			laid = Tuple.Create(width, tree ? CWikiTreeLayout.Lay(chart, _wiki.Words, key => choices!.TryGetValue(key, out bool open) ? open : null)
				: CWikiChartLayout.Lay(chart, width / scale, _wiki.Words), chosen);
			_chartLayouts.AddOrUpdate(chart, laid);
		}
		CWikiChartDrawing drawing = laid.Item2;
		var chartSize = new Vec2(tree ? (float)drawing.Width * scale : width, (float)drawing.Height * scale);
		// A tree wider than the page scrolls across in a strip of its own; the wheel still scrolls the page.
		bool strip = tree && chartSize.X > width;
		if (strip && !ImGui.BeginChild("ohp_tree", new Vec2(width, chartSize.Y + ImGui.GetStyle().ScrollbarSize), ImGuiChildFlags.None, ImGuiWindowFlags.HorizontalScrollbar))
		{
			ImGui.EndChild();
			// Its strip out of sight, a URL command's export still paints it, as it does any other chart wherever it stands.
			OfferChart(chart, drawing, chartSize.X);
			return;
		}
		// First seen in its tab, the strip is scrolled to its top box, as such a chart is read from its middle down.
		if (strip && drawing.Focus >= 0 && _drawing is { } page && _treesCentred.Add(Tab.Id + " " + page.Address))
		{
			ImGui.SetScrollX(Math.Max(0, (float)drawing.Focus * scale - width / 2));
		}
		Vec2 origin = ImGui.GetCursorScreenPos();
		// Painted only in sight: a chart scrolled out of the window adds nothing to the frame's draw list.
		if (ImGui.IsRectVisible(origin, origin + chartSize))
		{
			CWikiChartPainter.Paint(drawing, origin, scale, Muted, Look.LightPage, ChartInks);
		}
		ImGui.Dummy(chartSize);
		OfferChart(chart, drawing, tree ? chartSize.X : width);
		CWikiShape? shape = ImGui.IsItemHovered() && drawing.At((ImGui.GetMousePos() - origin).X / scale, (ImGui.GetMousePos() - origin).Y / scale) is { } at ? at : null;
		if (strip)
		{
			ImGui.EndChild();
		}
		if (shape is null)
		{
			return;
		}
		if (shape.Tip is { } tip)
		{
			Tooltip(tip);
		}
		if (shape.Toggle is { } toggle)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
			{
				ChooseTree(toggle, shape.Opens);
			}
		}
		else if (shape.Link is { } link)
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

	/// <summary>The pages whose tree has been scrolled to its top box, by tab: once each, not again as it is opened or the page made again.</summary>
	private readonly HashSet<string> _treesCentred = new();

	/// <summary>The look's colours a chart may ask for: its headings', its links' and its boxes' ground.</summary>
	private CWikiChartPainter.PageInks ChartInks => new(HeadingInk, Look.Link, Look.BoxGround);

	/// <summary>What a tree's opened and shut boxes are kept under in the tab, as its folds are: a page holds one tree.</summary>
	private const string TreePart = "tree/";

	/// <summary>
	/// A tree's box opened or shut by a click: kept as the reader left it - "+" and its key opened, "-" shut - never as a
	/// flip against the default, which the army as it stands decides and which may move as the page is made again.
	/// </summary>
	private void ChooseTree(int key, bool open)
	{
		if (_drawing is not { } page)
		{
			return;
		}
		string part = page.Address + "#" + TreePart, k = key.ToString(System.Globalization.CultureInfo.InvariantCulture);
		Tab.Expanded.Remove(part + "+" + k);
		Tab.Expanded.Remove(part + "-" + k);
		Tab.Expanded.Add(part + (open ? "+" : "-") + k);
		_treeChosen = default;
	}

	/// <summary>The tree's boxes a reader opened or shut on the page drawn, kept as one text with the tab and page it was read for.</summary>
	private (CWikiTab? Tab, CWikiAddress Page, string Text) _treeChosen;

	/// <summary>
	/// The tree's boxes a reader opened or shut on the page drawn, as one text, worked out again only once a box is clicked
	/// or another tab or page is drawn: laid out again when it changes, and nothing made in a frame that changes nothing.
	/// </summary>
	private string TreeChosen()
	{
		if (_drawing is not { } page)
		{
			return "";
		}
		if (ReferenceEquals(_treeChosen.Tab, Tab) && _treeChosen.Page == page.Address && _treeChosen.Text is { } kept)
		{
			return kept;
		}
		string prefix = page.Address + "#" + TreePart;
		var keys = new List<string>();
		foreach (string key in Tab.Expanded)
		{
			if (key.StartsWith(prefix, StringComparison.Ordinal))
			{
				keys.Add(key[prefix.Length..]);
			}
		}
		keys.Sort(StringComparer.Ordinal);
		string text = string.Join(",", keys);
		_treeChosen = (Tab, page.Address, text);
		return text;
	}

	private static Dictionary<int, bool> TreeChoices(string chosen)
	{
		var choices = new Dictionary<int, bool>();
		foreach (string k in chosen.Split(',', StringSplitOptions.RemoveEmptyEntries))
		{
			if (k.Length > 1 && k[0] is '+' or '-' && int.TryParse(k[1..], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int n))
			{
				choices[n] = k[0] == '+';
			}
		}
		return choices;
	}

	/// <summary>Each chart laid out at the width it was last drawn at - a tree for the boxes then chosen, whatever the width.</summary>
	private readonly ConditionalWeakTable<CWikiChart, Tuple<float, CWikiChartDrawing, string>> _chartLayouts = new();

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
		EWikiMapMode mode = scene.Mode ?? _mapMode;
		var size = new Vec2(width, MathF.Round(width / (float)CWikiMapPainter.Aspect));
		Vec2 at = ImGui.GetCursorScreenPos();
		// A card's map is a picture of its own, at the card's size, not the window's redrawn under it; and the infobox's is
		// its own too, not keyed by its moment - a war's is the last of its fronts strip's, drawn at another size.
		DrawMapFrame(scene, moment, mode, size, _gameBusy(), _carding ? ("card", scene) : ("infobox", scene));
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(Look.EdgeInk(0.25f)));
		if (moment.Caption.Length > 0)
		{
			// Held by its scene where find found it: its moment may be a strip's too.
			List<CWikiRun> caption = moment.CaptionHint is { } hint
				? _plainTexts.GetValue(scene, _ => new List<CWikiRun> { new(moment.Caption, Muted: true) { Hint = hint } })
				: PlainText(scene, moment.Caption);
			DrawRuns(caption, width, holder: scene, @in: EWikiFindIn.Caption);
		}
		DrawMapLegend(scene.LegendIn(mode, moment).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), width);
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
		// Kept with the tab's page while it is shown (CWikiMapRenderer.Keep); a preview's or a card's map is let go a while
		// after it was last shown.
		object? owner = _drawing is { } page && ReferenceEquals(page, Tab.Page) ? page : null;
		IWikiMapPicture? picture = ImGui.IsRectVisible(at, at + size)
			? renderer.Draw(scene, moment, mode, new Vector2I((int)MathF.Round(size.X), (int)MathF.Round(size.Y)), busy, key, owner)
			: null;
		if (picture is null)
		{
			// A card waits for its map's picture: painted again on a later frame, once the renderer has drawn it.
			_cardMapMissing |= _carding;
			ImGui.GetWindowDrawList().AddRectFilled(at, at + size, ImGui.GetColorU32(Look.MapWait));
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
				_hoverNow = (link, link.ToString(), false);
				// A Ctrl and a click or the middle button opens it in a tab, as the card says of every link.
				if (ImGui.IsMouseClicked(ImGuiMouseButton.Middle) || (ImGui.GetIO().KeyCtrl && ImGui.IsMouseClicked(ImGuiMouseButton.Left)))
				{
					_goNew = (link, link.ToString(), ImGui.GetIO().KeyShift);
				}
				else if (ImGui.IsMouseClicked(ImGuiMouseButton.Left))
				{
					Navigate(link, remember: true);
				}
			}
		}
	}

	/// <summary>Each slider's moment's caption as one bold run, made once, to be drawn and marked as runs are.</summary>
	private readonly ConditionalWeakTable<CWikiMapMoment, List<CWikiRun>> _boldCaptions = new();

	/// <summary>
	/// The item just drawn - a slider's bar, a switch's button - marked behind as a whole where find found something in a
	/// text of a part it shows that cannot be marked word by word, a step's name; noted for the scroll where it is the one
	/// gone to.
	/// </summary>
	private void MarkItem(object holder, EWikiFindIn @in)
	{
		if (Marks(holder, @in) is not { } marks)
		{
			return;
		}
		bool current = marks.Any(m => m.Current);
		Vec2 min = ImGui.GetItemRectMin(), max = ImGui.GetItemRectMax();
		ImGui.GetWindowDrawList().AddRectFilled(min, max, current ? CurrentInk : FoundInk, 2f);
		if (current)
		{
			_matchY = min.Y - _pageScreenTop;
		}
	}

	/// <summary>Where each slider stands: its moment, whether it plays, and the time of its next step.</summary>
	private readonly ConditionalWeakTable<CWikiMapScene, StrongBox<(int Index, bool Playing, double Due)>> _sliders = new();

	/// <summary>How long a slider that plays shows each moment, in seconds: a unit's many steps, and a few named ones - a war's fronts.</summary>
	private const double SliderStep = 0.6, NamedSliderStep = 1.5;

	/// <summary>
	/// A map stepped through by a slider (<see cref="CWikiBlock.MapSlider"/>, or a strip laid out as one: <c>wiki.md</c>,
	/// section 5a): over it the map's modes - none where the strip names its mode - and the moment's caption; one frame of
	/// four fifths of the width, centred, through one picture that shows the moment chosen, drawn anew at each step; under it
	/// the buttons - first, back, play or pause, on, last - and a slider over the moments' places, not hours, their steps
	/// being uneven in time, the moment's name on it where each has one ("Germany's side at its largest · 2 / 4"); then the
	/// legend. Playing steps on every <see cref="SliderStep"/> seconds - <see cref="NamedSliderStep"/> for named moments -
	/// while no hours run, and stops at the last.
	/// </summary>
	private void DrawMapSlider(CWikiMapScene scene, float width, EWikiMapMode? fixedMode = null)
	{
		int count = scene.Moments.Count;
		if (_map is null || count == 0)
		{
			return;
		}
		bool named = scene.Moments.All(each => each.Name.Length > 0);
		EWikiMapMode mode = fixedMode ?? _mapMode;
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
				due = now + (named ? NamedSliderStep : SliderStep);
			}
			else
			{
				playing = false;
			}
		}
		float frameWidth = width * 0.8f, indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(scene));
		if (fixedMode is null)
		{
			ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
			DrawMapModes(mode);
		}
		CWikiMapMoment moment = scene.Moments[index];
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		if (moment.Caption.Length > 0)
		{
			// In bold, marked where find found it.
			DrawRuns(_boldCaptions.GetValue(moment, m => new List<CWikiRun> { new(m.Caption, Bold: true) }), frameWidth, holder: moment, @in: EWikiFindIn.Caption);
		}
		else
		{
			ImGui.TextUnformatted(" ");
		}
		var size = new Vec2(frameWidth, MathF.Round(frameWidth / (float)CWikiMapPainter.Aspect));
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		Vec2 at = ImGui.GetCursorScreenPos();
		DrawMapFrame(scene, moment, mode, size, busy, key: scene);
		if (MapClicked() || MapCommanded(scene, index))
		{
			OfferMap(scene, scene, moment, null, mode, moment, moment.Caption,
				scene.LegendIn(mode, moment).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth,
				named ? moment.Name : (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
		}
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(Look.EdgeInk(0.25f)));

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
			due = now + (named ? NamedSliderStep : SliderStep);
		}
		ImGui.SameLine(0, 4 * Em);
		Step(">##on", _wiki.Words.Text("WIKI_MAP_SLIDER_ON", "A step on"), index + 1);
		Step(">|##last", _wiki.Words.Text("WIKI_MAP_SLIDER_LAST", "The last step"), count - 1);
		ImGui.SetNextItemWidth(Math.Max(60 * Em, frameWidth - (ImGui.GetCursorPosX() - rowStart)));
		int chosen = index + 1;
		// The moment's name on the bar where each has one, a mod's '%' written as itself.
		string shown = named ? moment.Name.Replace("%", "%%", StringComparison.Ordinal) + $"  ·  %d / {count}" : $"%d / {count}";
		bool changed = ImGui.SliderInt("##step", ref chosen, 1, count, shown);
		MarkItem(moment, EWikiFindIn.StepName);
		if (changed)
		{
			index = Math.Clamp(chosen - 1, 0, count - 1);
			playing = false;
		}
		ImGui.PopStyleVar();
		ImGui.PopID();
		state.Value = (index, playing, due);

		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		DrawMapLegend(scene.LegendIn(mode, moment).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth);
		ImGui.Spacing();
	}

	/// <summary>
	/// A map switched between its moments by name (a strip laid out as <see cref="EWikiMapLayout.Switch"/>; <c>wiki.md</c>,
	/// section 5a) - a country's land at its largest and today: over it the map's modes, where the strip names none, and a
	/// button a moment, its name on it, the one shown marked; one frame of four fifths of the width, centred, through one
	/// picture that shows the moment chosen; its caption under it, muted; then the legend. Which is shown is kept with the
	/// scene, the first at first.
	/// </summary>
	private void DrawMapSwitch(CWikiMapScene scene, float width, EWikiMapMode? fixedMode)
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
		EWikiMapMode mode = fixedMode ?? _mapMode;
		StrongBox<(int Index, bool Playing, double Due)> state = _sliders.GetValue(scene, _ => new((0, false, 0)));
		int index = Math.Clamp(state.Value.Index, 0, count - 1);
		float frameWidth = width * 0.8f, indent = (width - frameWidth) / 2;
		ImGui.PushID(RuntimeHelpers.GetHashCode(scene));
		if (fixedMode is null)
		{
			ImGui.SetCursorScreenPos(ImGui.GetCursorScreenPos() + new Vec2(indent, 0));
			DrawMapModes(mode);
		}
		// A button a moment, marked as the modes' are.
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(8, 2) * Em);
		for (int i = 0; i < count; i++)
		{
			CWikiMapMoment each = scene.Moments[i];
			bool on = i == index;
			if (on)
			{
				ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
			}
			if (ImGui.Button($"{(each.Name.Length > 0 ? each.Name : (i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture))}##moment{i}"))
			{
				index = i;
			}
			if (on)
			{
				ImGui.PopStyleColor();
			}
			MarkItem(each, EWikiFindIn.StepName);
			if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal) && each.Caption.Length > 0)
			{
				Tooltip(each.Caption);
			}
			ImGui.SameLine(0, 4 * Em);
		}
		ImGui.NewLine();
		ImGui.PopStyleVar();
		ImGui.Dummy(new Vec2(0, 2 * Em));
		CWikiMapMoment moment = scene.Moments[index];
		var size = new Vec2(frameWidth, MathF.Round(frameWidth / (float)CWikiMapPainter.Aspect));
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
		Vec2 at = ImGui.GetCursorScreenPos();
		DrawMapFrame(scene, moment, mode, size, _gameBusy(), key: scene);
		if (MapClicked() || MapCommanded(scene, index))
		{
			OfferMap(scene, scene, moment, null, mode, moment, moment.Caption,
				scene.LegendIn(mode, moment).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth,
				moment.Name.Length > 0 ? moment.Name : (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture));
		}
		ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(Look.EdgeInk(0.25f)));
		// Its caption under it, centred, as a strip's, marked where find found it.
		float captionWide = Math.Min(frameWidth, ImGui.CalcTextSize(moment.Caption).X);
		ImGui.SetCursorScreenPos(at + new Vec2((frameWidth - captionWide) / 2, size.Y + 4));
		DrawRuns(PlainText(moment, moment.Caption), (frameWidth + captionWide) / 2, holder: moment, @in: EWikiFindIn.Caption);
		ImGui.PopID();
		state.Value = (index, false, 0);
		ImGui.SetCursorScreenPos(new Vec2(at.X, ImGui.GetCursorScreenPos().Y + 4 * Em));
		DrawMapLegend(scene.LegendIn(mode, moment).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth);
		ImGui.Spacing();
	}

	/// <summary>
	/// A strip's frames side by side in a row, as an encyclopedia's gallery (<see cref="EWikiMapLayout.Row"/>; <c>wiki.md</c>,
	/// section 5a) - an encirclement's: over them the map's modes, where the strip names none; each frame its share of the
	/// page's width less the gaps, 3:2, edged, drawn by the renderer as a strip's are, its caption under it, muted and
	/// wrapped at its width; then the legend under the row.
	/// </summary>
	private void DrawMapRow(CWikiMapStrip strip, CWikiMapScene scene, float width)
	{
		if (ImGui.GetCursorPosY() < _floatBottom)
		{
			ImGui.SetCursorPosY(_floatBottom + 6 * Em);
			width = _fullWidth;
		}
		int count = strip.Frames.Count;
		EWikiMapMode mode = strip.Mode ?? _mapMode;
		ImGui.PushID(RuntimeHelpers.GetHashCode(strip));
		if (strip.Mode is null)
		{
			DrawMapModes(mode);
		}
		float gap = 10 * Em;
		float frameWidth = (width - gap * (count - 1)) / count;
		var size = new Vec2(frameWidth, MathF.Round(frameWidth / (float)CWikiMapPainter.Aspect));
		Vec2 origin = ImGui.GetCursorScreenPos();
		float bottom = origin.Y + size.Y;
		uint edge = ImGui.GetColorU32(Look.EdgeInk(0.25f));
		bool busy = _gameBusy();
		for (int index = 0; index < count; index++)
		{
			CWikiMapFrame frame = strip.Frames[index];
			var at = new Vec2(origin.X + index * (frameWidth + gap), origin.Y);
			ImGui.SetCursorScreenPos(at);
			DrawMapFrame(scene, frame.Moment!, mode, size, busy);
			if (MapClicked() || MapCommanded(strip, index))
			{
				OfferMap(strip, scene, frame.Moment!, null, mode, frame, frame.Caption,
					scene.LegendIn(mode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), frameWidth,
					count > 1 ? (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture) : "");
			}
			ImGui.GetWindowDrawList().AddRect(at, at + size, edge);
			ImGui.SetCursorScreenPos(at + new Vec2(0, size.Y + 4));
			DrawRuns(PlainText(frame, frame.Caption), frameWidth, holder: frame, @in: EWikiFindIn.Caption);
			bottom = Math.Max(bottom, ImGui.GetCursorScreenPos().Y);
		}
		ImGui.PopID();
		ImGui.SetCursorScreenPos(new Vec2(origin.X, bottom + 4 * Em));
		DrawMapLegend(scene.LegendIn(mode).Select(entry => (CWikiMapPainter.Colour(entry.Shade), entry.Label)).ToList(), width);
		ImGui.Spacing();
	}
}
