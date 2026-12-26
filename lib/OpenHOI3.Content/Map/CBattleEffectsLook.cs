using System.Numerics;

namespace OpenHOI3.Content.Map;

/// <summary>
/// Ours: how a mod's map look has the battles shown on the map, <c>openhoi_battle_effects</c> of
/// <c>interface/openhoi/maplook.txt</c> (<c>docs/mechanics/mapbattles.md</c>): fire exchanged between the counters, shells
/// falling, smoke, ships, aircraft. Without it nothing is drawn, as in the original. A theme's block is laid over the plain
/// one figure by figure. Colours are red, green and blue from 0 to 1.
/// </summary>
/// <param name="Most">How many fights are drawn at once at the most, the largest of those in view; nought draws none.</param>
/// <param name="LightDay">How strong the fire's light is by day.</param>
/// <param name="LightNight">And by night, where the map has one.</param>
/// <param name="Smoke">How thick the smoke is, 1 as the shader has it.</param>
/// <param name="Paused">How much of a fire's light is left while the game is paused.</param>
public sealed record CBattleEffectsLook(int Most = CBattleEffectsLook.Greatest, float LightDay = 0.55f, float LightNight = 1f,
	float Smoke = 1f, float Paused = 0.7f)
{
	/// <summary>The most fights there is room for in the shader.</summary>
	public const int Greatest = 24;

	/// <summary>A flash, a shell's and a gun's, and a burning vehicle.</summary>
	public Vector3 Fire { get; init; } = new(1f, 0.56f, 0.20f);

	/// <summary>What the flashes and the fires throw on the ground about them.</summary>
	public Vector3 Glow { get; init; } = new(1f, 0.42f, 0.13f);

	/// <summary>The tracers of the player's side.</summary>
	public Vector3 OwnTracer { get; init; } = new(1f, 0.80f, 0.42f);

	/// <summary>The tracers of the other side.</summary>
	public Vector3 EnemyTracer { get; init; } = new(1f, 0.36f, 0.20f);

	public Vector3 SmokeColour { get; init; } = new(0.30f, 0.29f, 0.28f);

	/// <summary>Water thrown up and churned, and the light on the rim of a ship and of an aeroplane over the sea.</summary>
	public Vector3 Water { get; init; } = new(0.92f, 0.97f, 1f);

	/// <summary>The earth a shell throws up.</summary>
	public Vector3 Dust { get; init; } = new(0.55f, 0.47f, 0.36f);
}
