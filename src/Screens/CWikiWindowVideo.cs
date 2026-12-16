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
/// A video of the war from the Wiki's window (<c>docs/mechanics/video.md</c>): its dialog, its items in the Save menu, the
/// frames shot, and the map's mode a film is made in.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- A video ------------------------------------------------------------------------------------------------------

	/// <summary>The install, which a video is never written into: the session's, given when the window is made.</summary>
	public string InstallFolder { get; set; } = "";

	/// <summary>The localisation the window was set up with, which a video's words are read through.</summary>
	private Func<string, string> _videoLocalise = key => key;

	/// <summary>The video export's dialog and its making (<c>docs/mechanics/video.md</c>, section 8), made when first asked for.</summary>
	private CWikiVideoDialog? _video;

	private CWikiVideoDialog Video => _video ??= new CWikiVideoDialog(this, _wiki.Words, _videoLocalise, () => _simulation.State, () => _map, _gameBusy, () => _simulation.Pace)
	{
		Surface = () => MapSurface?.Invoke(),
		Renderer = () => _mapRenderer,
		// The divisions' counters drawn as the Wiki's maps draw them, where a film asks for them.
		Counters = () => MapCounters?.Invoke(),
		Picture = name => _texture(name),
		UserFolder = () => UserFolder,
		InstallFolder = () => InstallFolder,
		Directories = () => VideoDirectories,
		Ask = Export,
		// The reader the window shows the Wiki to, under the game's rule on its intelligence: a film cut a year before today.
		Reader = () => _wiki.Access(_simulation.State, _player, _endGame),
	};

	/// <summary>Whether a video is asked for or being made: the session starts no hour meanwhile, and the clock stays paused.</summary>
	public bool HoldsClock => _video?.HoldsClock == true;

	/// <summary>Whether steps of <c>--wikitry=</c> are still to be played: a picture of the end waits for them however long a page takes.</summary>
	public bool StepsLeft => _try.Count > 0;

	/// <summary>
	/// The Save menu's one video item, on every page: the dialog opened for the page (<see cref="CWikiVideoDialog"/>) - a
	/// campaign's or a war's filled with its area and days, any other with Europe and the whole playthrough - its tooltip
	/// saying which, or why it is greyed.
	/// </summary>
	private void DrawVideoItems(CWikiPage? page)
	{
		CWikiWords w = _wiki.Words;
		bool hasDays = Video.HasDays;
		bool offered = Video.Offered && hasDays && !Video.HoldsClock && !Tab.Stale;
		string why = Video.HoldsClock ? w.Text("WIKI_VIDEO_BUSY", "A video is being made.")
			: _simulation.Pace.Multiplayer ? w.Text("WIKI_VIDEO_SHARED", "A video is not made in a game between several machines: it would stop the game for everyone.")
			: !hasDays ? CWikiVideoDialog.NoDaysText(w)
			: "";
		bool hasMap = page is not null && Interface.Wiki.Video.CWikiVideoPlan.ViewOf(page) is not null;
		string tip = (hasMap ? page!.Address.Kind : (EWikiKind?)null) switch
		{
			EWikiKind.War => w.Text("WIKI_VIDEO_MENU_TIP_WAR", "The map as a film, a frame every few hours of the war, over this war's area and days, made from the record with the game paused. Region and days can be changed before saving."),
			EWikiKind.Campaign => w.Text("WIKI_VIDEO_MENU_TIP_CAMPAIGN", "The map as a film, a frame every few hours of the war, over this campaign's area and days, made from the record with the game paused. Region and days can be changed before saving."),
			not null => w.Text("WIKI_VIDEO_MENU_TIP_PAGE", "The map as a film, a frame every few hours of the war, over Europe and the whole playthrough, made from the record with the game paused; this page's map can be chosen as the region."),
			null => w.Text("WIKI_VIDEO_MENU_TIP", "The map as a film, a frame every few hours of the war, over Europe and the whole playthrough, made from the record with the game paused."),
		};
		ImGui.Separator();
		ImGui.BeginDisabled(!offered);
		if (ImGui.Selectable(w.Text("WIKI_VIDEO_MENU", "Save map video…") + "##video") && offered)
		{
			Video.Open(page);
		}
		ImGui.EndDisabled();
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(why.Length > 0 ? why : tip);
		}
	}

	/// <summary><c>--wikitry=</c>'s <c>shot:PATH</c>: a picture of the screen as it was last drawn, saved there - the making of a video seen half way.</summary>
	private void TryShot(string path)
	{
		using Image? screen = GetViewport()?.GetTexture()?.GetImage();
		Error error = screen is null ? Error.Unavailable : screen.SavePng(path);
		GD.Print(error == Error.Ok ? $"Wiki try: saved {path}" : $"Wiki try: could not save {path}: {error}");
	}

	/// <summary>The session's folders, which a video's credit names the engine's files and the mod by (<c>video.md</c>, section 6).</summary>
	public OpenHOI3.Content.CDirectorySettings? VideoDirectories { get; set; }
}
