using System.Collections.Generic;
using OpenHOI3.Content.Ui.Values;

namespace OpenHOI3.Content.Ui;

/// <summary>
/// A <c>when</c> (<c>docs/mechanics/uilanguage.md</c>, section 13.2): its conditions, all of which must hold, and the keys
/// of its owner it sets while they do. On a patch it has conditions alone.
/// </summary>
public sealed class CUiWhen
{
	public CUiWhen(CUiProps conditions, CUiProps sets, int line)
	{
		Conditions = conditions;
		Sets = sets;
		Line = line;
	}

	public CUiProps Conditions { get; }

	public CUiProps Sets { get; }

	public int Line { get; }

	/// <summary>A when's block parted into its conditions, by the registry's, and the rest.</summary>
	public static CUiWhen Of(CUiValue value, CUiRegistry registry)
	{
		var conditions = new List<CUiProp>();
		var sets = new List<CUiProp>();
		foreach (CUiProp prop in value.Block?.All ?? CUiProps.Empty.All)
		{
			(registry.ConditionsSchema.Find(prop.Key) is not null ? conditions : sets).Add(prop);
		}
		return new CUiWhen(new CUiProps(conditions), new CUiProps(sets), value.Line);
	}
}
