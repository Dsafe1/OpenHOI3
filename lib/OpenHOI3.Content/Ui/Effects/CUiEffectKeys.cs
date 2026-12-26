using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Effects;

/// <summary>
/// The keys every effect of the atmosphere takes where they mean something - <c>colour</c>, <c>amount</c>, <c>speed</c>,
/// <c>seed</c> (<c>docs/mechanics/uilanguage.md</c>, section 15.1) - and how an effect's schema is made of them and its own.
/// </summary>
public static class CUiEffectKeys
{
	public static IReadOnlyList<CUiKey> Common { get; } = new[]
	{
		CUiKeys.Colour("colour") with { Doc = "its light tinted: white leaves it as it is" },
		CUiKeys.Number("amount", least: 0) with { Default = "1", Doc = "how strong its light is" },
		CUiKeys.Number("speed", least: 0) with { Default = "1" },
		CUiKeys.Integer("seed") with { Doc = "the same dice each time; others each time where not given" },
	};

	public static CUiEffectKind Atmosphere(string name, string doc, params CUiKey[] own) =>
		new(name, new CUiSchema(name, Common.Concat(own)), IsGroup: false) { Doc = doc };

	public static CUiEffectKind Group(string name, string doc, bool hasBuffer, params CUiKey[] own) =>
		new(name, new CUiSchema(name, own), IsGroup: true) { HasBuffer = hasBuffer, Doc = doc };
}
