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
		UserFolder = () => UserFolder,
		InstallFolder = () => InstallFolder,
		Directories = () => VideoDirectories,
	};

	/// <summary>Whether a video is asked for or being made: the session starts no hour meanwhile, and the clock stays paused.</summary>
	public bool HoldsClock => _video?.HoldsClock == true;

	/// <summary>Whether steps of <c>--wikitry=</c> are still to be played: a picture of the end waits for them however long a page takes.</summary>
	public bool StepsLeft => _try.Count > 0;

	/// <summary>
	/// The Save menu's video items: a campaign's or a war's page exported as its own film, and a film of a region over any
	/// days from any page - the dialog filled for the one and for the other (<see cref="CWikiVideoDialog"/>).
	/// </summary>
	private void DrawVideoItems(CWikiPage? page)
	{
		CWikiWords w = _wiki.Words;
		bool offered = Video.Offered && !Video.HoldsClock && !Tab.Stale;
		string why = Video.HoldsClock ? w.Text("WIKI_VIDEO_BUSY", "A video is being made.")
			: _simulation.Pace.Multiplayer ? w.Text("WIKI_VIDEO_SHARED", "A video is not made in a game between several machines: it would stop the game for everyone.")
			: "";
		ImGui.Separator();
		string? subject = page?.Address.Kind switch
		{
			EWikiKind.Campaign => w.Text("WIKI_VIDEO_EXPORT_CAMPAIGN", "Export this campaign as a video"),
			EWikiKind.War => w.Text("WIKI_VIDEO_EXPORT_WAR", "Export this war as a video"),
			_ => null,
		};
		ImGui.BeginDisabled(!offered);
		if (subject is not null && page is not null && Interface.Wiki.Video.CWikiVideoPlan.ViewOf(page) is not null
			&& ImGui.Selectable(subject + "##videosubject") && offered)
		{
			Video.Open(page);
		}
		if (ImGui.Selectable(w.Text("WIKI_VIDEO_EXPORT_REGION", "Export a video of a region…") + "##videoregion") && offered)
		{
			Video.Open(page, general: true);
		}
		ImGui.EndDisabled();
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(why.Length > 0 ? why : w.Text("WIKI_VIDEO_EXPORT_TIP", "A film of the war over a region and a span of days, a frame a day, made from the record with the game paused"));
		}
	}

	/// <summary><c>--wikitry=</c>'s <c>shot:PATH</c>: a picture of the screen as it was last drawn, saved there - the making of a video seen half way.</summary>
	private void TryShot(string path)
	{
		using Image? screen = GetViewport()?.GetTexture()?.GetImage();
		Error error = screen is null ? Error.Unavailable : screen.SavePng(path);
		GD.Print(error == Error.Ok ? $"Wiki try: saved {path}" : $"Wiki try: could not save {path}: {error}");
	}
	/// <summary>Whether the reader has chosen a map mode - a button over a map, or <c>--wikitry=mapmode:</c> - which every map then takes.</summary>
	private bool _mapModeChosen;

	/// <summary>
	/// The mode a map offering a choice is drawn in (<c>wiki.md</c>, section 5a): the reader's, once one is chosen; else the
	/// scene's own preference - a campaign's and a war's the factions' - else the window's.
	/// </summary>
	private EWikiMapMode ModeOf(CWikiMapScene? scene) => _mapModeChosen ? _mapMode : scene?.Prefers ?? _mapMode;

	/// <summary>The session's folders, which a video's credit names the engine's files and the mod by (<c>video.md</c>, section 6).</summary>
	public OpenHOI3.Content.CDirectorySettings? VideoDirectories { get; set; }
}
