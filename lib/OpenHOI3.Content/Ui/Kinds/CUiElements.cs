using System.Collections.Generic;
using OpenHOI3.Content.Ui.Schema;

namespace OpenHOI3.Content.Ui.Kinds;

/// <summary>How the kinds of element are made: every element's keys, a child's own, and the kind's.</summary>
internal static class CUiElements
{
	public static CUiKind Make(string name, string screenClass, string[] guiKeywords, string doc, params IEnumerable<CUiKey>[] own)
	{
		var sets = new List<IEnumerable<CUiKey>> { CUiSharedKeys.NodeKeys, CUiSharedKeys.ChildKeys, CUiSharedKeys.ElementKeys };
		sets.AddRange(own);
		return new CUiKind(name, EUiKindFamily.Element, CUiSharedKeys.Of(name, false, sets.ToArray()))
		{
			GuiKeywords = guiKeywords, ScreenClass = screenClass, Doc = doc,
		};
	}

	/// <summary>A button's and a checkbox's <c>fit</c>: its picture's, drawn <c>own</c>, or its words'.</summary>
	public static CUiKey[] ButtonFit => new[]
	{
		CUiKeys.Word("fit", "stretch", "contain", "cover", "none", "scale_down", "as_declared", "shrink", "ellipsis", "wrap", "clip", "overflow"),
	};
}
