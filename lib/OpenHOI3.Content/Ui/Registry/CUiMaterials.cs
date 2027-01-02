using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Registry;

/// <summary>
/// The engine's materials, by name (<c>docs/mechanics/uilanguage.md</c>, section 15.2), each a <c>.shade</c> file shipped
/// with the engine. A mod's own is declared with a top-level <c>material</c> and used by its name the same way.
/// </summary>
public static class CUiMaterials
{
	public static IReadOnlyList<CUiEngineMaterial> All { get; } = new[]
	{
		new CUiEngineMaterial("brushed")
		{
			Parameters = new[] { "grain", "streak", "falloff", "lip", "hairline" }, ParametersListed = true,
			Doc = "a dark metal with fine streaks, darker to its foot, with a lip, a thickness and a hairline",
		},
		new CUiEngineMaterial("tone") { Parameters = new[] { "dark", "light", "lit", "low", "high" }, ParametersListed = true, Doc = "a picture brought to one colour's range, its shape kept" },
		new CUiEngineMaterial("print") { Parameters = new[] { "shadow", "paper", "low", "high", "keep" }, ParametersListed = true, Doc = "a photograph as an old print" },
		new CUiEngineMaterial("embolden") { Parameters = new[] { "ink", "spread", "low", "high" }, ParametersListed = true, Doc = "a picture's light pixels spread" },
		new CUiEngineMaterial("wave")
		{
			Parameters = new[] { "flutter", "pace", "dull" }, ParametersListed = true, Doc = "a flag waving",
		},
		new CUiEngineMaterial("glass") { Since = CUiVersion.Later, ReadsScreen = true, Doc = "what is behind, blurred and darkened" },
	};
}
