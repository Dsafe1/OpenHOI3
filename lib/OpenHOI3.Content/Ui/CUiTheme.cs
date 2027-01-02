using System;
using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A theme (<c>docs/mechanics/uilanguage.md</c>, section 8.2): its tokens, a parent whose every token it has unless it
/// gives its own, the styles, materials, effects and animations that stand before the top level's of their names under it,
/// the pictures and the sounds it has in place of others, its own densities, and its ramps.
/// </summary>
public sealed class CUiTheme : CUiDeclaration
{
	public CUiTheme(string name, CUiProps props, CUiTokens tokens, IReadOnlyList<CUiStyle> styles,
		IReadOnlyList<CUiDensity> densities, IReadOnlyList<CUiRamp> ramps, string file, int line, int layer)
		: base(name, props, file, line, layer)
	{
		Tokens = tokens;
		Styles = styles;
		Densities = densities;
		Ramps = ramps;
	}

	public override string Keyword => "theme";

	public CUiTokens Tokens { get; }

	public IReadOnlyList<CUiStyle> Styles { get; }

	/// <summary>Its grounds: what its tokens are on some of its plates (section 8.6).</summary>
	public IReadOnlyList<CUiGround> Grounds { get; init; } = Array.Empty<CUiGround>();

	public IReadOnlyList<CUiMaterial> Materials { get; init; } = Array.Empty<CUiMaterial>();

	public IReadOnlyList<CUiEffect> Effects { get; init; } = Array.Empty<CUiEffect>();

	public IReadOnlyList<CUiAnimation> Animations { get; init; } = Array.Empty<CUiAnimation>();

	/// <summary>What it draws in place of a sprite or a picture file, by the name the windows give it: <c>picture = { name file }</c>.</summary>
	public IReadOnlyDictionary<string, string> Pictures => _pictures ??= InPlace("picture");

	/// <summary>What it plays in place of a sound of the game's or a file of the mod's: <c>sound = { name file }</c>.</summary>
	public IReadOnlyDictionary<string, string> Sounds => _sounds ??= InPlace("sound");

	private Dictionary<string, string>? _pictures, _sounds;

	private Dictionary<string, string> InPlace(string key)
	{
		var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiValue value in Props.Every(key))
		{
			if (value.Block is { } block && block.Text("name") is { Length: > 0 } name && block.Text("file") is { Length: > 0 } file)
			{
				given.TryAdd(name, file);
			}
		}
		return given;
	}

	public IReadOnlyList<CUiDensity> Densities { get; }

	public IReadOnlyList<CUiRamp> Ramps { get; }

	public string Title => Props.Text("title");

	/// <summary>The theme it inherits from; empty for a root.</summary>
	public string Parent => Props.Text("parent");

	/// <summary>The folder of its mouse cursors, or <see cref="Cursors.CCursorFiles.Original"/> (<c>docs/mechanics/cursors.md</c>, section 5); empty where it names none.</summary>
	public string Cursors => Props.Text("cursors");

	/// <summary>Whether it says it is the one taken where the player has chosen none.</summary>
	public bool IsDefault => Props.Get("default")?.IsTrue == true;

	/// <summary>Whether the options show it; one that is not is had by its name alone, or by another's <c>by_nation</c>.</summary>
	public bool Offered => Props.Get("offered")?.IsTrue != false;

	/// <summary>The theme had in this one's place while a nation is played, by its tag (section 8.2): <c>by_nation = { SOV = poster_brick }</c>.</summary>
	public IReadOnlyDictionary<string, string> ByNation => _byNation ??= Nations();

	private Dictionary<string, string>? _byNation;

	private Dictionary<string, string> Nations()
	{
		var given = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		foreach (CUiProp prop in Props.Get("by_nation")?.Block?.All ?? Array.Empty<CUiProp>())
		{
			if (prop.Value.Text is { Length: > 0 } theme)
			{
				given.TryAdd(prop.Key, theme);
			}
		}
		return given;
	}

	/// <summary>The pictures read while a game loads: what its styles draw only under a condition is not seen as the windows are drawn once behind the loading screen.</summary>
	public IReadOnlyList<string> Prepare => Props.Names("prepare");

	/// <summary>Whether a cycle of parents was cut at this theme: its parent is not followed (section 8.2).</summary>
	public bool ParentCut { get; internal set; }
}
