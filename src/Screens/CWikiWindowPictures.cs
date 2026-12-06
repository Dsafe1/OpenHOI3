using System;
using System.Collections.Generic;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// A chart or a map of a page shared as a picture of its own (<c>wiki.md</c>, section 5, <i>A chart or a map as a
/// picture</i>): a right click on one opens "Share ▸ as PNG", which paints it off the screen as a card is painted
/// (<see cref="CWikiCardPainter"/>) - at twice the normal text size, in the window's look - and saves it beside the Wiki's
/// other saves. A chart is painted alone; a map as it stands - a slider's or a switch's at the step shown - with its caption
/// and its legend under it. An infobox's map offers none: a right click there offers the page's card.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>
	/// A chart or a map a right click offered: the part of the page it is; what it is called where it stands under no
	/// heading ("chart", "map"); the step a slider or a switch shows, put after its title so that two steps are two files;
	/// its width in the window's units at the normal text size; whether it is a map - which waits for its picture to be
	/// drawn - and what paints it at the cursor in the painter's context, given its width there.
	/// </summary>
	private sealed record SharedPicture(object Part, string Untitled, string Step, float Width, bool Map, Action<float> Draw);

	/// <summary>
	/// The picture whose menu is open, the menu to open, and the picture asked for with the file's name it goes under - and
	/// whether a mod's command asked for it, saved then only where the save dialog asks.
	/// </summary>
	private SharedPicture? _pictureOffered;
	private bool _pictureMenuWanted;
	private (SharedPicture Picture, string Stem, bool ByMod)? _pictureWanted;

	/// <summary>
	/// The picture being waited for, the real time it was first tried at (<see cref="Time.GetTicksMsec"/>), and the frame its
	/// map was first seen drawn.
	/// </summary>
	private SharedPicture? _pictureAsked;
	private ulong _pictureSince;
	private ulong? _pictureMapSince;

	/// <summary>A strip's frame of roles alone, painted at the picture's size, held until the picture is taken.</summary>
	private ImageTexture? _pictureTexture;

	/// <summary>The room round a picture, in the window's units.</summary>
	private const float PicturePad = 8;

	/// <summary>
	/// How long a map's picture waits for its map to be drawn - not while hours run - before it is given up: ten seconds of
	/// real time, whatever the frame rate (until 5 December 2026 600 frames, four seconds at 144 a second and twenty at 30).
	/// </summary>
	private const ulong PictureMapWaitMs = 10_000;

	/// <summary>Whether the map just drawn - not an infobox's, nor one on a card being painted - was right-clicked: it is offered as a picture.</summary>
	private bool MapClicked() => !_carding && ImGui.IsItemClicked(ImGuiMouseButton.Right);

	/// <summary>A right click on the chart just drawn, laid out at <paramref name="width"/> on the page, offers it as a picture.</summary>
	private void OfferChart(CWikiChart chart, CWikiChartDrawing drawing, float width)
	{
		// The chart a URL command waits for is taken for it as it is drawn (CWikiWindowCommands).
		bool commanded = !_carding && ReferenceEquals(chart, _commandChart);
		if (_carding || !commanded && !ImGui.IsItemClicked(ImGuiMouseButton.Right))
		{
			return;
		}
		var picture = new SharedPicture(chart, _wiki.Words.Text("WIKI_PICTURE_CHART", "chart"), "", width / Em, false, wide =>
		{
			Vec2 at = ImGui.GetCursorScreenPos();
			CWikiChartPainter.Paint(drawing, at, Em, Muted, Look.LightPage, ChartInks);
			ImGui.Dummy(new Vec2(wide, (float)drawing.Height * Em));
		});
		if (commanded)
		{
			TakeCommanded(picture);
			return;
		}
		_pictureOffered = picture;
		_pictureMenuWanted = true;
	}

	/// <summary>
	/// A right click on the map just drawn - a moment of a scene, or a strip's frame of roles alone - offers it as a picture,
	/// at its width on the page, with its caption and its legend; <paramref name="step"/> names the step a slider or a
	/// switch shows, or a frame's place among several, for the file's name. Called where <see cref="MapClicked"/>, so that
	/// nothing is made on a frame with no click - or where <see cref="MapCommanded"/>, a URL command's map, which is taken for
	/// it and not offered.
	/// </summary>
	private void OfferMap(object part, CWikiMapScene? scene, CWikiMapMoment? moment, (CWikiMapStrip Strip, CWikiMapFrame Frame)? roles, EWikiMapMode mode,
		object holder, string caption, List<((byte R, byte G, byte B) Colour, string Label)> legend, float width, string step = "")
	{
		var picture = new SharedPicture(part, _wiki.Words.Text("WIKI_PICTURE_MAP", "map"), step, width / Em, true, wide =>
		{
			var size = new Vec2(wide, MathF.Round(wide / (float)CWikiMapPainter.Aspect));
			Vec2 at = ImGui.GetCursorScreenPos();
			if (scene is not null && moment is not null)
			{
				// A picture of its own at this size, not the page's redrawn.
				DrawMapFrame(scene, moment, mode, size, _gameBusy(), ("share", scene));
			}
			else if (roles is { } painted && _map is { } map)
			{
				int w = (int)MathF.Round(size.X), h = (int)MathF.Round(size.Y);
				_pictureTexture ??= ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.Rgba8,
					CWikiMapPainter.Paint(map, painted.Strip, painted.Frame, w, h)));
				Widgets.Image(_pictureTexture, size);
			}
			else
			{
				ImGui.Dummy(size);
			}
			ImGui.GetWindowDrawList().AddRect(at, at + size, ImGui.GetColorU32(Look.EdgeInk(0.25f)));
			if (caption.Length > 0)
			{
				ImGui.Dummy(new Vec2(0, 1 * Em));
				DrawRuns(PlainText(holder, caption), wide);
			}
			ImGui.Dummy(new Vec2(0, 2 * Em));
			DrawMapLegend(legend, wide);
		});
		if (_commandTaking)
		{
			TakeCommanded(picture);
			return;
		}
		_pictureOffered = picture;
		_pictureMenuWanted = true;
	}

	/// <summary>
	/// The menu a right click on a chart or a map opens, at the window's level so that it outlives the page's child: "Share",
	/// and under it "as PNG".
	/// </summary>
	private void DrawPictureMenu()
	{
		if (_pictureMenuWanted)
		{
			_pictureMenuWanted = false;
			ImGui.OpenPopup("ohp_picture_menu");
		}
		(int, int) chrome = PushChromeFor("ohp_picture_menu");
		try
		{
			if (BeginChromePopup("ohp_picture_menu"))
			{
				(int, int) items = PushMenuItems();
				try
				{
					DrawPictureShare();
				}
				finally
				{
					Pop(items);
				}
				ImGui.EndPopup();
			}
		}
		finally
		{
			Pop(chrome);
		}
	}

	/// <summary>"Share ▸ as PNG" for the chart or the map offered.</summary>
	private void DrawPictureShare()
	{
		CWikiWords w = _wiki.Words;
		if (!BeginBarMenu(w.Text("WIKI_MENU_SHARE", "Share") + "##pictureshare"))
		{
			return;
		}
		CWikiPage? page = Tab.Stale ? null : Tab.Page;
		bool ready = page is not null && _pictureOffered is not null && _pictureWanted is null;
		ImGui.BeginDisabled(!ready);
		if (ImGui.Selectable(w.Text("WIKI_SHARE_AS_PNG", "as PNG") + "##picturepng") && ready)
		{
			SharedPicture offered = _pictureOffered!;
			_pictureWanted = (offered, PictureStem(page!, offered), false);
		}
		ImGui.EndDisabled();
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(_pictureOffered?.Map == true
				? w.Text("WIKI_SHARE_MAP_PNG_TIP", "Save this map as a picture, as it is shown, with its caption and legend")
				: w.Text("WIKI_SHARE_CHART_PNG_TIP", "Save this chart as a picture"));
		}
		ImGui.EndMenu();
	}

	/// <summary>
	/// The name a chart's or a map's picture is offered under: the page's, then the heading it stands under, else "chart" or
	/// "map", and the step shown where there are several (<see cref="CWikiPictureName.Stem"/>).
	/// </summary>
	private string PictureStem(CWikiPage page, SharedPicture picture)
	{
		string heading = CWikiPictureName.HeadingOf(page, picture.Part);
		string title = (heading.Length == 0 ? picture.Untitled : heading) + (picture.Step.Length > 0 ? " " + picture.Step : "");
		return CWikiPictureName.Stem(page, MadeOn(Tab), title);
	}

	/// <summary>
	/// The chart or the map asked for, painted once the window's frame is done, in a context of the painter's own, in the
	/// window's look: the page's model alone, and a map's picture drawn by the renderer - which draws none while hours run, so
	/// a map waits for them to stop, and is given up after <see cref="PictureMapWaitMs"/>.
	/// </summary>
	private void MakeSharedPicture()
	{
		if (_pictureWanted is not { } wanted || _cardPainter?.Busy == true)
		{
			return;
		}
		(SharedPicture picture, string stem, bool byMod) = wanted;
		ulong now = Engine.GetProcessFrames();
		if (!ReferenceEquals(_pictureAsked, picture))
		{
			_pictureAsked = picture;
			_pictureSince = Time.GetTicksMsec();
			_pictureMapSince = null;
			_pictureTexture = null;
		}
		Vec4 ground = Look.Page ?? _pageBackdrop;
		float scale = CWikiCardPainter.Scale;
		bool? painting = CardPainter.Paint((picture.Width + 2 * PicturePad) * scale, 4000 * scale, new Color(ground.X, ground.Y, ground.Z),
			() =>
			{
				_carding = true;
				_cardEm = scale;
				_cardMapMissing = false;
				(int, int) look = PushPage();
				PushFont(EWikiFont.Body);
				try
				{
					float pad = PicturePad * Em;
					ImGui.SetCursorPos(new Vec2(pad, pad));
					ImGui.BeginGroup();
					picture.Draw(picture.Width * Em);
					ImGui.EndGroup();
					float end = ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + pad;
					if (!picture.Map)
					{
						return end;
					}
					// Its map's picture drawn, and rendered since - two frames after it was first found - else painted again later.
					if (!_cardMapMissing)
					{
						_pictureMapSince ??= now;
					}
					return !_cardMapMissing && now - _pictureMapSince >= 2 ? end : null;
				}
				finally
				{
					ImGui.PopFont();
					Pop(look);
					_cardEm = null;
					_carding = false;
				}
			},
			image =>
			{
				Export.SavePicture(image, stem, byMod);
				_pictureTexture = null;
			});
		if (painting is null)
		{
			if (Time.GetTicksMsec() - _pictureSince > PictureMapWaitMs)
			{
				_pictureWanted = null;
				_pictureAsked = null;
				_pictureTexture = null;
				Toast(_wiki.Words.Text("WIKI_PICTURE_MAP_WAITS", "The map could not be drawn while the game runs: pause it and try again"));
			}
			return;
		}
		_pictureWanted = null;
		_pictureAsked = null;
		if (painting == false)
		{
			_pictureTexture = null;
			Toast(_wiki.Words.Text("WIKI_PICTURE_FAILED", "The picture could not be made"));
		}
	}
}
