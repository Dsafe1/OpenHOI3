using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Content.Settings;
using OpenHOI3.Gui;
using OpenHOI3.Loading;
using OpenHOI3.Map;
using OpenHOI3.Sim;

namespace OpenHOI3.MapInspector;

/// <summary>
/// What the map inspector is made from, read under the loading screen (<c>docs/mapinspector.md</c>, section 6): the map with
/// its cache, the map check's report, and the world at the start date, for its owners and its seasons - no Lua, and nothing
/// that runs. A reload keeps the localisation and the interface, which no map file is in, and reads the rest again.
/// </summary>
public sealed class CMapInspectorContent
{
	public CUserSettings Settings { get; private init; } = CUserSettings.Default;

	public CLocalisation Localisation { get; private init; } = null!;

	public CGuiContext Gui { get; private init; } = null!;

	public CMapCheckReport Report { get; private init; } = null!;

	/// <summary>The map the check read, which the view draws too.</summary>
	public CMap Map => Report.Facts.Map;

	public CMapCache Cache { get; private init; } = null!;

	public IReadOnlyList<CQuadTile> Tiles { get; private init; } = null!;

	public CGameState World { get; private init; } = null!;

	/// <param name="before">What a reload keeps the localisation and the interface of; null the first time.</param>
	public static async Task<CMapInspectorContent> Load(CLoadingScreen screen, CDirectorySettings directories, CMapSurfaceKeeper surfaces,
		CLocalisation.Language language, CMapInspectorContent? before = null)
	{
		var clock = Stopwatch.StartNew();
		CUserSettings settings = Screens.CGameOptionsWindow.ReadSettings(CUserSettingsReader.DefaultPath(directories));
		CLocalisation localisation = before?.Localisation ?? await screen.Work("", () => CLocalisation.Load(directories, language));
		screen.Localisation = localisation;
		CGuiContext gui = before?.Gui!;
		await screen.OnMain(CLoadingSteps.MapSprites, () => gui ??= CGuiContext.Load(directories, localisation), steps: 1);
		gui.KeyboardFocus = null;
		(CMapCheckReport report, CMapCache cache) = await screen.Work(CLoadingSteps.MapLogic, () =>
		{
			CMapCheckReport made = CMapCheckReport.Make(directories);
			return (made, CMapView.OpenCache(directories, made.Facts.Map));
		});
		CMap map = report.Facts.Map;
		// The files' other faults are the validation log's already, from the games played with them: not said again here.
		CGameState world = await screen.Work(CLoadingSteps.History, () =>
			CGameStateLoader.BuildWorld(directories, map, localisation, CCountries.Load(directories, localisation), _ => { }, null), steps: 1);
		IReadOnlyList<CQuadTile> tiles = await screen.Work(CLoadingSteps.Graphics, () =>
		{
			surfaces.PrepareCorners(cache, map);
			return CQuadCache.Load(cache, problem => GD.PushWarning($"map: {problem}"));
		});
		GD.Print($"Map inspector: read in {clock.ElapsedMilliseconds} ms; {report.New.Count} to look at, {report.Old.Count} more the base game's too, "
			+ $"{report.Silenced.Count} silenced.");
		return new CMapInspectorContent
		{
			Settings = settings, Localisation = localisation, Gui = gui, Report = report, Cache = cache, Tiles = tiles, World = world,
		};
	}
}
