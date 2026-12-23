using System;
using System.Collections.Generic;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// What every layer's <c>.ui</c> files declare, merged (<c>docs/mechanics/uilanguage.md</c>, section 6): each definition
/// from the frontmost layer that has one of its kind and name, names compared without regard to case; every layer's
/// patches, the rearmost's first; every layer's masks. <see cref="None"/> in a faithful game, or where no layer has the
/// folder: then nothing of this is drawn and every window is the original's.
/// </summary>
public sealed class CUiSet
{
	public static readonly CUiSet None = new(CUiRegistry.Standard, Array.Empty<CUiFile>());

	internal CUiSet(CUiRegistry registry, IReadOnlyList<CUiFile> files)
	{
		Registry = registry;
		Files = files;
	}

	public CUiRegistry Registry { get; }

	/// <summary>Every file read, frontmost layer first.</summary>
	public IReadOnlyList<CUiFile> Files { get; }

	public Dictionary<string, CUiTheme> Themes { get; } = Table<CUiTheme>();
	public Dictionary<string, CUiDensity> Densities { get; } = Table<CUiDensity>();
	public Dictionary<string, CUiStyle> Styles { get; } = Table<CUiStyle>();
	public Dictionary<string, CUiColumns> Columns { get; } = Table<CUiColumns>();
	public Dictionary<string, CUiTemplate> Templates { get; } = Table<CUiTemplate>();
	public Dictionary<string, CUiWindow> Windows { get; } = Table<CUiWindow>();
	public Dictionary<string, CUiMaterial> Materials { get; } = Table<CUiMaterial>();
	public Dictionary<string, CUiEffect> Effects { get; } = Table<CUiEffect>();
	public Dictionary<string, CUiAnimation> Animations { get; } = Table<CUiAnimation>();
	public Dictionary<string, CUiMarker> Markers { get; } = Table<CUiMarker>();

	/// <summary>Every layer's patches, the rearmost layer's first, one layer's in the order read (section 12.2).</summary>
	public List<CUiPatch> Patches { get; } = new();

	/// <summary>Every sprite any layer lists as a mask.</summary>
	public HashSet<string> Masks { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// The windows a declared window places that are none of its type's own children but windows of the files at the top
	/// level, which its screen puts in it - <c>parent/child</c> (section 11.2): each keeps its own surface, and the window
	/// that holds it only says where it stands. Gathered by <see cref="CUiElementCheck"/>.
	/// </summary>
	public HashSet<string> PutIn { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>What the mod says of the canvas; null where no layer says anything.</summary>
	public CUiCanvas? Canvas { get; internal set; }

	/// <summary>The theme taken where the player has chosen none (section 8.2); null where no layer declares one.</summary>
	public CUiTheme? DefaultTheme { get; internal set; }

	public bool IsEmpty => Files.Count == 0;

	/// <summary>
	/// The declaration of a window of the <c>.gui</c> files, for a parent where one is given for it alone
	/// (<c>parent/window</c>, section 11.2), else the bare name's; null where it is not declared, or where it failed and
	/// is to be built from its <c>.gui</c> declaration.
	/// </summary>
	public CUiWindow? FindWindow(string window, string? within = null)
	{
		CUiWindow? found = null;
		if (!string.IsNullOrEmpty(within))
		{
			Windows.TryGetValue(within + "/" + window, out found);
		}
		if (found is null)
		{
			Windows.TryGetValue(window, out found);
		}
		return found is { Failed: false } ? found : null;
	}

	/// <summary>The marker of a name, as a window is built from it; null where none is declared, or it failed.</summary>
	public CUiWindow? FindMarker(string name) => Markers.TryGetValue(name, out CUiMarker? found) && !found.Failed ? found.Window : null;

	/// <summary>
	/// A style by its name under a theme's chain, nearest the chosen theme first, before the top level's (section 8.2);
	/// the top level's where no theme is given.
	/// </summary>
	public CUiStyle? FindStyle(string name, string? theme = null)
	{
		var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		for (CUiTheme? at = theme is null ? null : Themes.GetValueOrDefault(theme); at is not null && seen.Add(at.Name);
			at = at.ParentCut ? null : Themes.GetValueOrDefault(at.Parent))
		{
			foreach (CUiStyle style in at.Styles)
			{
				if (style.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
				{
					return style;
				}
			}
		}
		return Styles.GetValueOrDefault(name);
	}

	private static Dictionary<string, T> Table<T>() => new(StringComparer.OrdinalIgnoreCase);
}
