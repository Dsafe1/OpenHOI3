using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Shaders;
using OpenHOI3.Gfx;

namespace OpenHOI3.Gui;

/// <summary>
/// How a sprite looks under the mouse, held down and switched off: the four techniques - <c>up</c>, <c>over</c>,
/// <c>down</c> and <c>disable</c> - of the effect file the sprite names, translated for the canvas
/// (<c>docs/mechanics/shaders.md</c>), its texture <c>tex0</c> the one the element is drawn with, so a mod's file is the
/// one drawn. A sprite that names none is drawn through <c>gfx/FX/buttonstate.fx</c>, the original's default
/// (<c>reversing/findings/FINDINGS-buttonstatefx.md</c>); the base game's one other is <c>interpolated_buttonstate.fx</c>,
/// the same with a linear sampler, for the portraits' box. In the base game under the mouse a tenth is added to red, green
/// and blue, held down a tenth taken off, and switched off the picture drawn in grey by the weights 0.212671, 0.715160
/// and 0.072169. A frame of the sprite is never swapped for any of them. See <c>docs/mechanics/interface.md</c>, section 5.
/// </summary>
public sealed class CButtonShader
{
	public const string File = "buttonstate.fx";

	/// <summary>The texture of the file the element's own is: what its techniques sample.</summary>
	public const string DrawnTexture = "tex0";

	/// <summary>The meta that marks a material as one many elements are drawn with.</summary>
	private const string SharedMeta = "fx_shared";

	/// <summary>The techniques, in the order of <see cref="EButtonLook"/>.</summary>
	private static readonly string[] Techniques = { "up", "over", "down", "disable" };

	private readonly CEffectShaders _effects;
	private readonly Dictionary<string, ShaderMaterial[]> _materials = new(System.StringComparer.OrdinalIgnoreCase);

	public CButtonShader(CEffectShaders effects)
	{
		_effects = effects;
	}

	/// <summary>
	/// The material an element is drawn with in a look, through the effect its sprite names - <c>buttonstate.fx</c> where it
	/// names none or there is no sprite. **One for each effect and look, whoever is drawn with it**: nothing in it is an
	/// element's own, and an element changes its look by taking another. One to an element left thousands behind each time
	/// the leader window was opened, a block of video memory each (docs/performance.md). Nothing may be set on it.
	/// </summary>
	public ShaderMaterial Material(CSpriteType? sprite = null, EButtonLook look = EButtonLook.Up)
	{
		return Materials(FileOf(sprite))[(int)look];
	}

	/// <summary>Whether a material is one of these, which other elements are drawn with too: it is not an element's to let go of.</summary>
	public static bool IsShared(Material material) => material.HasMeta(SharedMeta);

	/// <summary>The file of <c>gfx/FX</c> a sprite's <c>effectFile</c> names, written with either slash; the default where none.</summary>
	private static string FileOf(CSpriteType? sprite)
	{
		// A shield's and a bar's effect draws them by their own classes, with no 'up' among its techniques.
		string written = sprite is null || sprite.IsMaskedShield || sprite.IsProgressBar ? "" : sprite.EffectFile;
		return written.Split('\\', '/').LastOrDefault(part => part.Length > 0) ?? File;
	}

	private ShaderMaterial[] Materials(string file)
	{
		if (!_materials.TryGetValue(file, out ShaderMaterial[]? materials))
		{
			materials = new ShaderMaterial[Techniques.Length];
			for (int look = 0; look < Techniques.Length; look++)
			{
				materials[look] = new ShaderMaterial
				{
					Shader = _effects.Get(file, Techniques[look], EShaderTarget.Canvas, DrawnTexture).Shader,
				};
				materials[look].SetMeta(SharedMeta, true);
			}
			_materials[file] = materials;
		}
		return materials;
	}
}
