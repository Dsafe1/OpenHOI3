using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>
/// <c>scrollbar</c>: a <c>scrollbarType</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.3) - a slider across or down. With
/// a <c>style</c> each of its parts is drawn by one, and is as long as the declaration says and not as its pictures are.
/// </summary>
public static class CUiScrollbarKind
{
	/// <summary>A part of it: how it is drawn, and how long it is along the bar.</summary>
	public static readonly CUiSchema Part = new("a scrollbar's part", new[]
	{
		CUiKeys.Name("style"), CUiKeys.Length("width") with { Doc = "how long it is, along the bar" },
	});

	public static readonly CUiKind Kind = CUiElements.Make("scrollbar", "CGuiScrollbar", new[] { "scrollbartype" },
		"a scrollbar of the .gui files", new[]
		{
			CUiKeys.Block("thumb", _ => Part) with { Doc = "what is moved" },
			CUiKeys.Block("less", _ => Part) with { Doc = "the key at its least end" },
			CUiKeys.Block("more", _ => Part) with { Doc = "the key at its most end" },
			CUiKeys.Block("mark", _ => Part) with { Doc = "a value its screen marks on it, where it marks one: lend-lease's limit" },
			CUiKeys.Name("fill") with { Doc = "the style of the track from its least end to the middle of the thumb" },
			CUiKeys.Length("thick") with { Doc = "how thick the track is, in the bar's middle; as the bar where not given" },
			CUiKeys.Length("inset") with { Doc = "how far short of the end keys the track stops" },
		});
}
