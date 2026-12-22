namespace OpenHOI3.Content.Launch;

/// <summary>What the player has the engine draw through (<c>docs/launcher.md</c>, section 5; <see cref="CGraphicsDrivers"/>).</summary>
public enum EGraphicsDriver
{
	/// <summary>Nothing is said, and the engine takes its own: Direct3D 12 on Windows, Vulkan elsewhere, and the next where a machine has it not.</summary>
	Automatic,
	Direct3D12,
	Vulkan,

	/// <summary>The graphics driver's own OpenGL, by Godot's Compatibility renderer.</summary>
	OpenGl,

	/// <summary>That renderer's OpenGL put into Direct3D 11 by ANGLE.</summary>
	Direct3D11,
}
