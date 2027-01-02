using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Interface.Ui.Tokens;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Interface.Ui.Layout;

/// <summary>
/// What a child of a <c>free</c> may measure from, its named siblings among it (<c>docs/mechanics/uilanguage.md</c>, sections 7
/// and 10.1): <c>sibling:first</c> is the rectangle of the child of that name in the <c>free</c>, as far as layout has got -
/// asked as the children are laid out one after another, so one that stands before it is there. Of one that is not shown, the
/// <c>free</c>'s corner.
/// </summary>
internal sealed class CUiSiblings : IUiAnchors
{
	private readonly CUiTreeNode _free;
	private readonly CUiBox _box;
	private readonly IReadOnlyDictionary<int, CUiBox> _boxes;
	private readonly IUiAnchors? _others;

	public CUiSiblings(CUiTreeNode free, CUiBox box, IReadOnlyDictionary<int, CUiBox> boxes, IUiAnchors? others)
	{
		(_free, _box, _boxes, _others) = (free, box, boxes, others);
	}

	public string? Fact(string name) => _others?.Fact(name);

	public bool TryGet(string rectangle, out CUiRect rect)
	{
		if (!rectangle.StartsWith(CUiLook.SiblingPrefix, StringComparison.OrdinalIgnoreCase))
		{
			rect = CUiRect.Empty;
			return _others?.TryGet(rectangle, out rect) == true;
		}
		string name = rectangle[CUiLook.SiblingPrefix.Length..];
		CUiTreeNode? named = _free.Laid().FirstOrDefault(child => child.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
		rect = named is not null && _boxes.TryGetValue(named.Id, out CUiBox? box) && _box.Children.Contains(box) ? box.InFree : CUiRect.Empty;
		return named is not null;
	}
}
