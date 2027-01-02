using System;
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
public partial class CGuiOverlappingBox : CGuiObject, Ui.IUiScrolled
{
	private readonly List<Control> _elements = new();
	private CGuiOverlappingBoxType _type = null!;

	public void Initialise(CGuiOverlappingBoxType type)
	{
		_type = type;
		Place(type, new Vector2(type.Size.X, type.Size.Y));
		MouseFilter = MouseFilterEnum.Ignore;
		SetProcess(false);
	}

	public int Count => _elements.Count;

	/// <summary>The side the elements are laid from: the file's, unless a mod's declaration names another (uilanguage.md, section 10.3).</summary>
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

	/// <summary>The side its file names again, where a declaration had named another.</summary>
	internal void FormatAsFile()
	{
		if (_format is not null)
		{
			_format = null;
			Arrange();
		}
	}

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

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3, <c>scroll = glide</c>): the elements never laid over one
	/// another - each a whole one and <see cref="Gap"/> past the last, cut at the box and moved along it by the wheel and
	/// a rail, eased. Never set for the original's windows.
	/// </summary>
	public bool Glides
	{
		get => _glides;
		set
		{
			if (_glides != value)
			{
				_glides = value;
				ClipContents = value;
				Arrange();
			}
		}
	}

	private bool _glides;

	/// <summary>
	/// Ours, for a declared window (uilanguage.md, section 10.3, <c>width = fit</c>): as wide as its elements whole, and closed up evenly
	/// where its row has less room for it.
	/// </summary>
	public bool Fits
	{
		get => _fits;
		set
		{
			if (_fits != value)
			{
				_fits = value;
				Arrange();
			}
		}
	}

	private bool _fits;

	/// <summary>How wide its elements are beside one another, each whole.</summary>
	public float WholeWidth => _elements.Count == 0 ? 0f : Interface.COverlappingLayout.Whole(_elements[0].Size.X, Spacing, _elements.Count);

	private int Spacing => (int)(_type.Spacing.Raw / CFixedPoint.Scale);

	/// <summary>The room between two elements of a box that glides.</summary>
	public float Gap
	{
		get => _gap;
		set
		{
			if (!Mathf.IsEqualApprox(_gap, value))
			{
				_gap = value;
				Arrange();
			}
		}
	}

	private float _gap;

	/// <summary>How far along a box that glides is drawn, and where the wheel or its rail sent it.</summary>
	private float _offset;

	private float _aim;

	/// <summary>How far a notch of the wheel sends it.</summary>
	private const float Notch = 72f;

	private float Along => _down ? Size.Y : Size.X;

	private float First => _elements.Count == 0 ? 0f : _down ? _elements[0].Size.Y : _elements[0].Size.X;

	private float Length => _elements.Count == 0 ? 0f : _elements.Count * (First + _gap) - _gap;

	private float Most => Math.Max(0f, Length - Along);

	public bool Scrolls => _glides && Most > 0.5f;

	public float ScrollShare => Most > 0f ? Math.Clamp(_offset / Most, 0f, 1f) : 0f;

	public float ViewShare => Length > 0f ? Math.Min(1f, Along / Length) : 1f;

	public event Action? Glided;

	public void GlideTo(float share, bool eased)
	{
		_aim = Math.Clamp(share, 0f, 1f) * Most;
		if (eased)
		{
			SetProcess(true);
			return;
		}
		_offset = _aim;
		Arrange();
	}

	public void GlideNotches(int notches)
	{
		_aim = Math.Clamp(_aim + notches * Notch, 0f, Most);
		SetProcess(true);
	}

	public override void _Process(double delta)
	{
		_offset = Mathf.Lerp(_offset, _aim, 1f - Mathf.Exp(-14f * (float)CInterfaceMotion.Step(delta)));
		if (Math.Abs(_offset - _aim) < 0.5f || !CInterfaceMotion.Animations)
		{
			_offset = _aim;
			SetProcess(false);
		}
		Arrange();
	}

	/// <summary>The wheel over any of a box that glides is its own, whatever element takes the mouse there.</summary>
	public override void _Input(InputEvent @event)
	{
		if (Scrolls && @event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel
			&& IsVisibleInTree() && new Rect2(Vector2.Zero, Size).HasPoint(GetGlobalTransformWithCanvas().AffineInverse() * wheel.Position)
			&& !CGuiModalBlocker.IsUnderPointer(GetViewport()))
		{
			GetViewport().SetInputAsHandled();
			GlideNotches(wheel.ButtonIndex == MouseButton.WheelUp ? -1 : 1);
		}
	}

	/// <summary>Laid out again when its width changes - a declared window giving it another.</summary>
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
		if (_glides && _down)
		{
			Widen(element);
		}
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
		_offset = _aim = 0f;
		Glided?.Invoke();
	}

	private void Arrange()
	{
		if (_elements.Count == 0)
		{
			return;
		}
		if (_glides)
		{
			LayAlong();
			return;
		}
		TellSurface();                                      // one as wide as what it holds is laid out again where that changed
		if (_fits && !_down)
		{
			List<int> closed = Interface.COverlappingLayout.ClosedUp(Size.X, _elements[0].Size.X, Spacing, _elements.Count);
			for (int index = 0; index < _elements.Count; index++)
			{
				_elements[index].Position = new Vector2(closed[index], 0f);
			}
			return;
		}
		// The original's figures are whole: the box's width, the first element's and the spacing.
		// The box's own width, which is the file's unless a declared window has given it another.
		List<int> places = Interface.COverlappingLayout.Places(Mathf.RoundToInt(_down ? Size.Y : Size.X),
			(int)(_down ? _elements[0].Size.Y : _elements[0].Size.X),
			Spacing, _elements.Count, Format);
		for (int index = 0; index < _elements.Count; index++)
		{
			_elements[index].Position = _down ? new Vector2(0f, places[index]) : new Vector2(places[index], 0f);
		}
	}

	/// <summary>The width its declared elements were last given, running down.</summary>
	private float _across = -1f;

	/// <summary>A declared element of a box that runs down and glides is as wide as the box, as a list's row is, where it says no width of its own.</summary>
	private void Widen(Control element)
	{
		if (element is CGuiWindow { OwnSurface: { SaysWidth: false } surface })
		{
			surface.Give(Size.X);
		}
	}

	/// <summary>A box that glides: each element whole beside the last, all moved by how far it is scrolled; where they fit, from the side its format names.</summary>
	private void LayAlong()
	{
		_aim = Math.Clamp(_aim, 0f, Most);
		_offset = Math.Clamp(_offset, 0f, Most);
		float spare = Math.Max(0f, Along - Length);
		float start = Format switch { EGuiTextFormat.Right => spare, EGuiTextFormat.Centre => Mathf.Round(spare / 2f), _ => 0f };
		if (_down && !Mathf.IsEqualApprox(_across, Size.X))
		{
			_across = Size.X;
			foreach (Control element in _elements)
			{
				Widen(element);
			}
		}
		for (int index = 0; index < _elements.Count; index++)
		{
			float at = Mathf.Round(start + index * (First + _gap) - _offset);
			_elements[index].Position = _down ? new Vector2(0f, at) : new Vector2(at, 0f);
			_elements[index].Visible = at + First > 0f && at < Along;
		}
		Glided?.Invoke();
	}
}
