using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Content.Launch;

/// <summary>
/// The graphics drivers the launcher offers (<c>docs/launcher.md</c>, section 5): what each is called on screen and in
/// <c>launcher.txt</c>, which a system has, and Godot's own switches that ask for it - which stand before the <c>--</c>,
/// the only place Godot takes them. They are no part of <see cref="CLaunchContract.Version"/>: every engine built takes
/// them, those given out before the launcher sent any too.
/// </summary>
public static class CGraphicsDrivers
{
	private static readonly string[] Compatibility = { "--rendering-method", "gl_compatibility" };

	/// <summary>The drivers to choose from, in the order shown: Direct3D is Windows' alone.</summary>
	public static IReadOnlyList<EGraphicsDriver> Offered(bool windows)
	{
		return windows
			? new[] { EGraphicsDriver.Automatic, EGraphicsDriver.Direct3D12, EGraphicsDriver.Vulkan, EGraphicsDriver.Direct3D11, EGraphicsDriver.OpenGl }
			: new[] { EGraphicsDriver.Automatic, EGraphicsDriver.Vulkan, EGraphicsDriver.OpenGl };
	}

	/// <summary>What a driver is called in the launcher.</summary>
	public static string Name(EGraphicsDriver driver) => driver switch
	{
		EGraphicsDriver.Direct3D12 => "Direct3D 12",
		EGraphicsDriver.Vulkan => "Vulkan",
		EGraphicsDriver.Direct3D11 => "Direct3D 11 (compatibility)",
		EGraphicsDriver.OpenGl => "OpenGL (compatibility)",
		_ => "Automatic",
	};

	/// <summary>The word <c>launcher.txt</c> keeps a driver by, Godot's own; null for <see cref="EGraphicsDriver.Automatic"/>, which is not written.</summary>
	public static string? Key(EGraphicsDriver driver) => driver switch
	{
		EGraphicsDriver.Direct3D12 => "d3d12",
		EGraphicsDriver.Vulkan => "vulkan",
		EGraphicsDriver.Direct3D11 => "opengl3_angle",
		EGraphicsDriver.OpenGl => "opengl3",
		_ => null,
	};

	/// <summary>The driver of a word of <c>launcher.txt</c>; automatic for none and for one not known.</summary>
	public static EGraphicsDriver Of(string? key)
	{
		return key is null ? EGraphicsDriver.Automatic
			: Enum.GetValues<EGraphicsDriver>().FirstOrDefault(driver => string.Equals(Key(driver), key, StringComparison.OrdinalIgnoreCase));
	}

	/// <summary>Godot's switches that ask for a driver, none for <see cref="EGraphicsDriver.Automatic"/>.</summary>
	public static IReadOnlyList<string> Arguments(EGraphicsDriver driver)
	{
		if (Key(driver) is not { } key)
		{
			return Array.Empty<string>();
		}
		string[] asked = { "--rendering-driver", key };
		return driver is EGraphicsDriver.OpenGl or EGraphicsDriver.Direct3D11 ? Compatibility.Concat(asked).ToList() : asked;
	}
}
