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
		CUiKeys.Colour("colour"),
		CUiKeys.Number("amount", least: 0),
		CUiKeys.Number("speed", least: 0),
		CUiKeys.Integer("seed"),
	};

	public static CUiEffectKind Atmosphere(string name, string doc, params CUiKey[] own) =>
		new(name, new CUiSchema(name, Common.Concat(own)), IsGroup: false) { Doc = doc };

	public static CUiEffectKind Group(string name, string doc, bool hasBuffer, params CUiKey[] own) =>
		new(name, new CUiSchema(name, own), IsGroup: true) { HasBuffer = hasBuffer, Doc = doc };
}
