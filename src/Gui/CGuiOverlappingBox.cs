using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Sim;

namespace OpenHOI3.Gui;

/// <summary>
/// An <c>OverlappingElementsBoxType</c>: elements in a row, stepped by the first's width and the box's spacing and
/// closed up so that they overlap where that would not fit, as the original lays it out
/// (<see cref="Interface.COverlappingLayout"/>; <c>docs/mechanics/interface.md</c>, section 2). Until that was read
/// this was the plain reading of the declaration, which let BlackICE's seven practicals run out of their frame.
/// </summary>
public partial class CGuiOverlappingBox : CGuiObject
{
	private readonly List<Control> _elements = new();
	private CGuiOverlappingBoxType _type = null!;

	public void Initialise(CGuiOverlappingBoxType type)
	{
		_type = type;
		Place(type, new Vector2(type.Size.X, type.Size.Y));
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public int Count => _elements.Count;

	/// <summary>The side the elements are laid from: the file's, unless a mod's scene names another (frontendlook.md, section 10).</summary>
	public Content.Gui.EGuiTextFormat Format
	{
		get => _format ?? _type.Format;
		set
		{
			_format = value;
			Arrange();
		}
	}

	private Content.Gui.EGuiTextFormat? _format;

	/// <summary>Laid one under another by the same rule, left the top and right the foot: a mod's declaration may say so (uilanguage.md, section 10.3).</summary>
	public bool Down
	{
		get => _down;
		set
		{
			if (_down != value)
			{
				_down = value;
				Arrange();
			}
		}
	}

	private bool _down;

	/// <summary>Laid out again when its width changes - a mod's scene giving it another (frontendlook.md, section 10).</summary>
	public override void _Notification(int what)
	{
		if (what == NotificationResized)
		{
			Arrange();
		}
	}

	public void Add(Control element)
	{
		AddChild(element);
		_elements.Add(element);
		// The first one's width is what all are laid by, and a mod's declared entry has its own only once it is laid out.
		if (_elements.Count == 1 && element is CGuiWindow { IsDeclared: true })
		{
			element.Resized += Arrange;
		}
		Arrange();
	}

	public void Clear()
	{
		foreach (Control element in _elements)
		{
			RemoveChild(element);
			element.QueueFree();
		}
		_elements.Clear();
	}

	private void Arrange()
	{
		if (_elements.Count == 0)
		{
			return;
		}
		// The original's figures are whole: the box's width, the first element's and the spacing.
		// The box's own width, which is the file's unless a mod's scene has given it another (frontendlook.md, section 10).
		List<int> places = Interface.COverlappingLayout.Places(Mathf.RoundToInt(_down ? Size.Y : Size.X),
			(int)(_down ? _elements[0].Size.Y : _elements[0].Size.X),
			(int)(_type.Spacing.Raw / CFixedPoint.Scale), _elements.Count, Format);
		for (int index = 0; index < _elements.Count; index++)
		{
			_elements[index].Position = _down ? new Vector2(0f, places[index]) : new Vector2(places[index], 0f);
		}
	}
}
