namespace OpenHOI3.Content.Ui.Schema;

/// <summary>
/// One row of a registry of the interface language (<c>docs/mechanics/uilanguage.md</c>, section 21.2, step 2): the name
/// a mod writes, the capability a file's <c>requires</c> names it by, the engine version that added it, and - for one
/// that proved wrong and is kept - what supersedes it. A capability is never removed or changed in meaning.
/// </summary>
public record CUiEntry(string Name)
{
	/// <summary>The capability's name, where it is not the entry's own: one of a family (<c>meter_blocks</c>).</summary>
	public string? Capability { get; init; }

	/// <summary>The engine version that added it.</summary>
	public CUiVersion Since { get; init; } = CUiVersion.First;

	/// <summary>What stands in its place, where it is kept only so that older files read; it is reported where used.</summary>
	public string? SupersededBy { get; init; }

	/// <summary>A line for the reference (<c>docs/uireference.md</c>), written from the registry.</summary>
	public string Doc { get; init; } = "";

	/// <summary>The name a file's <c>requires</c> gives it by.</summary>
	public string CapabilityName => Capability ?? Name;
}
