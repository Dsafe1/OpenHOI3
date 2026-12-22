using System;
using Godot;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// A declared window's <c>slider</c> (<c>docs/mechanics/uilanguage.md</c>, section 10.2): a figure between two, set by a press
/// anywhere on it or a drag, by its step; drawn by its face over it. It says where it stands as it is moved and once more as it
/// is let go; what it is set at from outside is taken only while nobody holds it.
/// </summary>
public partial class CUiBar : Control, IUiBar, IUiTips
{
	private double _least, _most = 100, _step = 1, _value;
	private float _less, _more, _thumb = 12f;
	private bool _hovered, _held;

	public CUiBar(CUiClient client)
	{
		Name = "UiBar";
		MouseFilter = MouseFilterEnum.Stop;
		Face = new CUiSliderFace(client, this);
		AddChild(Face);
	}

	public CUiSliderFace Face { get; }

	public event Action? Changed;

	/// <summary>Moved by hand: what it stands at.</summary>
	public event Action<double>? Moved;

	/// <summary>Let go after it was moved or pressed.</summary>
	public event Action<double>? Released;

	/// <summary>What its tooltip says now; nothing where it has none.</summary>
	public Func<string> Words { get; set; } = () => "";

	public (string Text, Vector2 At)? Tip => Words() is { Length: > 0 } words ? (words, GetGlobalTransform() * Vector2.Zero) : null;

	public double Value => _value;

	public bool Held => _held;

	public bool Across => true;

	public bool HasRange => _most > _least;

	public bool IsOff => false;

	public float? MarkOffset => null;

	public float LessButtonLength => _less;

	public float MoreButtonLength => _more;

	public float ThumbLength => _thumb;

	public float ThumbStart => _less + Room * (float)Share;

	public EScrollbarPart Pointed => _hovered ? EScrollbarPart.Track : EScrollbarPart.None;

	public EScrollbarPart HeldPart => _held ? EScrollbarPart.Thumb : EScrollbarPart.None;

	private double Share => HasRange ? Math.Clamp((_value - _least) / (_most - _least), 0, 1) : 0;

	private float Room => Math.Max(0f, Size.X - _less - _more - _thumb);

	public void DrawnByStyle(float less, float thumb, float more)
	{
		(_less, _more) = (less, more);
		_thumb = thumb > 0 ? thumb : _thumb;
		Changed?.Invoke();
	}

	/// <summary>What it goes between and by, and what it is set at - which is let be while it is held.</summary>
	public void Set(double least, double most, double step, double? value)
	{
		(_least, _most, _step) = (least, most, step);
		if (!_held && value is { } set)
		{
			_value = Math.Clamp(set, least, Math.Max(least, most));
		}
		Changed?.Invoke();
	}

	private void MoveTo(float along)
	{
		double share = Room > 0 ? Math.Clamp((along - _less - _thumb / 2) / Room, 0, 1) : 0;
		double value = _least + share * (_most - _least);
		if (_step > 0)
		{
			value = Math.Clamp(_least + Math.Floor((value - _least) / _step + 0.5) * _step, _least, _most);
		}
		if (value != _value)
		{
			_value = value;
			Changed?.Invoke();
			Moved?.Invoke(value);
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		switch (@event)
		{
			case InputEventMouseButton { ButtonIndex: MouseButton.Left } button when HasRange:
				bool held = _held;
				_held = button.Pressed;
				if (button.Pressed)
				{
					MoveTo(button.Position.X);
				}
				Changed?.Invoke();
				if (held && !button.Pressed)
				{
					Released?.Invoke(_value);
				}
				AcceptEvent();
				break;
			case InputEventMouseMotion motion when _held:
				MoveTo(motion.Position.X);
				AcceptEvent();
				break;
		}
	}

	public override void _Notification(int what)
	{
		if (what == NotificationMouseEnter || what == NotificationMouseExit)
		{
			_hovered = what == NotificationMouseEnter;
			Changed?.Invoke();
		}
	}
}
