using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary><c>row</c>: its children one after another, across (<c>docs/mechanics/uilanguage.md</c>, section 10.1).</summary>
public static class CUiRowKind
{
	public static readonly CUiKind Kind = new("row", EUiKindFamily.Container, CUiSharedKeys.Of("row", true,
		CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ContainerKeys, Own))
	{
		Doc = "its children one after another, across",
	};

	/// <summary>The keys a <c>row</c> and a <c>column</c> share.</summary>
	internal static CUiKey[] Own => new[]
	{
		CUiKeys.Word("justify", "start", "centre", "end", "between") with { Default = "start" },
		CUiKeys.Bool("reverse"),
	};
}
