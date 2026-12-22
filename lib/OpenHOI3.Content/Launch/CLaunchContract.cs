using System;
using System.Collections.Generic;
using OpenHOI3.Content.Mods;

namespace OpenHOI3.Content.Launch;

/// <summary>
/// What passes between the launcher and an engine: the command line and nothing else (<c>docs/launcher.md</c>, section 5).
/// Everything goes after <c>--</c>, where an engine's own switches are, so that no value is cut at a '-' as the original's
/// reading of its line cuts it (<c>docs/mechanics/mods.md</c>, section 3) - but for <see cref="CGraphicsDrivers"/>' switches, which are Godot's.
/// </summary>
public static class CLaunchContract
{
	/// <summary>
	/// The version of this command line, which an engine's <c>engine.txt</c> states and the launcher matches exactly. Raised
	/// whenever a switch changes its meaning or a new one is one the engine must not ignore. Every launcher given out refuses
	/// an engine of another number, for playing too; so what an engine has beyond playing is a key of <c>engine.txt</c> of its
	/// own (<see cref="CEngine.MapInspector"/>), which an older launcher leaves aside.
	/// </summary>
	public const int Version = 1;

	/// <summary>The install to play, a folder; checked by the engine as a player's choice is.</summary>
	public const string InstallSwitch = "--install=";

	/// <summary>
	/// The map inspector in place of a game (<c>docs/mapinspector.md</c>, section 6); with <c>=2046</c> after it, on that
	/// province.
	/// </summary>
	public const string MapInspectorSwitch = "--mapinspector";

	/// <summary>Whether an engine's arguments ask for the map inspector.</summary>
	public static bool WantsMapInspector(IEnumerable<string> arguments)
	{
		foreach (string argument in arguments)
		{
			if (IsMapInspector(argument.Trim()))
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>The province the map inspector is to begin at, or null.</summary>
	public static int? InspectedProvince(IEnumerable<string> arguments)
	{
		int? province = null;
		foreach (string argument in arguments)
		{
			string trimmed = argument.Trim();
			if (IsMapInspector(trimmed) && trimmed.Length > MapInspectorSwitch.Length
				&& int.TryParse(trimmed[(MapInspectorSwitch.Length + 1)..], System.Globalization.NumberStyles.None,
					System.Globalization.CultureInfo.InvariantCulture, out int named))
			{
				province = named;
			}
		}
		return province;
	}

	private static bool IsMapInspector(string argument) =>
		argument == MapInspectorSwitch || argument.StartsWith(MapInspectorSwitch + "=", StringComparison.Ordinal);

	/// <summary>
	/// The arguments that start an engine on an install with mods, each one a mod's virtual path
	/// (<c>mod/&lt;file&gt;.mod</c>), which <see cref="CModSwitch.Developer"/> takes as it is. The engine orders them as the
	/// original mounts them.
	/// </summary>
	/// <param name="mapInspector">Whether the map inspector is to come up in place of the game.</param>
	/// <param name="driver">What the engine is to draw through.</param>
	public static List<string> Arguments(string install, IEnumerable<string> modVirtualPaths, bool mapInspector = false,
		EGraphicsDriver driver = EGraphicsDriver.Automatic)
	{
		var arguments = new List<string>(CGraphicsDrivers.Arguments(driver));
		arguments.Add("--");
		arguments.Add(InstallSwitch + install);
		foreach (string mod in modVirtualPaths)
		{
			arguments.Add(CModSwitch.Developer + mod);
		}
		if (mapInspector)
		{
			arguments.Add(MapInspectorSwitch);
		}
		return arguments;
	}

	/// <summary>The install an engine's own arguments name, or null.</summary>
	public static string? Install(IEnumerable<string> arguments)
	{
		string? install = null;
		foreach (string argument in arguments)
		{
			string trimmed = argument.Trim();
			if (trimmed.StartsWith(InstallSwitch, StringComparison.Ordinal))
			{
				install = trimmed[InstallSwitch.Length..].Trim().Trim('"');
			}
		}
		return string.IsNullOrEmpty(install) ? null : install;
	}

	/// <summary>Whether an argument is one of the contract's own, for a program that lists the arguments it leaves aside.</summary>
	public static bool Is(string argument)
	{
		return argument.Trim().StartsWith(InstallSwitch, StringComparison.Ordinal) || IsMapInspector(argument.Trim());
	}
}
