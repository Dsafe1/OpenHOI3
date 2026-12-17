using System.Collections.Generic;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// The lightning over the main menu's scene, <c>lightning</c> of <c>scene</c>: seconds between strikes and flashes in one,
/// each drawn between two figures; how long a flash takes, the dark between two, how long the last dies away; the thunder's
/// sounds and its delay. See <c>docs/mechanics/frontendlook.md</c>, section 4.3.
/// </summary>
public sealed record CLightningLook
{
	public float EveryMin { get; init; } = 5f;
	public float EveryMax { get; init; } = 14f;
	public int FlashesMin { get; init; } = 1;
	public int FlashesMax { get; init; } = 3;
	public float Flash { get; init; } = 0.09f;
	public float Gap { get; init; } = 0.07f;
	public float Afterglow { get; init; } = 0.6f;
	public IReadOnlyList<string> Sounds { get; init; } = new List<string>();
	public float SoundDelayMin { get; init; } = 0.2f;
	public float SoundDelayMax { get; init; } = 1.4f;
}
