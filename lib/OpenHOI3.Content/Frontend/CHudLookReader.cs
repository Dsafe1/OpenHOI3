using System;
using System.IO;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/hud.txt</c> (<c>docs/mechanics/topbar.md</c>, section 15): in an enhanced game
/// alone, the frontmost layer's file. A key the engine does not know is reported and passed over.
/// </summary>
public static class CHudLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/hud.txt";

	/// <summary>What the frontmost layer declares; <see cref="CHudLook.None"/> in a faithful game and where none has the file.</summary>
	public static CHudLook Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CHudLook.None;
		}
		CHudLook? found = null;
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				// The layers come frontmost first: the first file found is the one taken.
				found = Read(ClausewitzParser.ParseFile(path), path, warn);
				break;
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return found ?? CHudLook.None;
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CHudLook Parse(string text, Action<string>? warn = null)
	{
		return Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem);
	}

	private static CHudLook Read(ClausewitzNode root, string file, Action<string> warn)
	{
		var block = new CFrontEndLookReader.CBlock(root, file, warn);
		var look = new CHudLook
		{
			ShortManpower = block.Bool("short_manpower", false),
			MapTooltipOffset = block.Pair("map_tooltip_offset", System.Numerics.Vector2.Zero, -2000f, 2000f),
		};
		if (block.Block("plane") is { } plane)
		{
			look = look with
			{
				Plane = new CHudPlaneLook
				{
					Pitch = plane.Float("pitch", 0f, -0.5f, 0.5f),
					PitchSway = plane.Float("pitch_sway", 0f, -0.5f, 0.5f),
					YawSway = plane.Float("yaw_sway", 0f, -0.5f, 0.5f),
					Push = plane.Float("push", 0f, 0f, 0.5f),
					Sway = plane.Float("sway", 0f, 0f, 100f),
				},
			};
			plane.Done();
		}
		block.Done();
		return look;
	}
}
