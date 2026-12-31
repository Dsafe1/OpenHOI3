using System;
using System.Diagnostics;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;

namespace OpenHOI3.Gui;

/// <summary>
/// A <c>scrollbarType</c>: a track, a slider that runs along it and a button at each
/// end, all four of them buttons the declaration names. It scrolls a list box, and it
/// is what the production and technology screens' sliders are.
///
/// A button at each end, the track between them and the slider on the track, the slider's room
/// from the foot of the one button's box to the head of the other's, as the original lays them
/// out; the track is drawn on under an end button's transparent edge. A bar that runs across has its
/// <c>leftbutton</c> and its least value on the left; **one that runs up and down has
/// them at the bottom**, which is what puts the arrows of the original's list boxes
/// the right way up. See <c>docs/mechanics/interface.md</c>, section 2.
/// </summary>
public partial class CGuiScrollbar : CGuiObject, Ui.IUiBar
{
	private Texture2D? _track;
	private Texture2D? _less;
	private Texture2D? _more;
	private TextureRect? _slider;
	private ShaderMaterial? _sliderLook;
	private ShaderMaterial? _barLook;
	private CButtonShader? _buttonShader;
	private StyleBoxTexture? _trackBox;
	private float _sliderLength;

	/// <summary>
	/// How many lines of each end button, on its side towards the track, are wholly transparent: the base game's arrows have
	/// one, along the foot of the picture, which at the bar's top end is between the arrow and the track.
	/// </summary>
	private int _lessClear;
	private int _moreClear;
	private bool _horizontal;
	private long _minimum;
	private long _maximum;
	private long _step = 1;
	private long _pressStep = 1;
	private long _value;

	/// <summary>The end button held down: -1 the least value's, 1 the greatest's, 0 none.</summary>
	private int _heldEnd;
	private readonly Stopwatch _heldFor = new();
	private bool _dragging;
	private bool _hovered;
	private Vector2 _pointer;
	private float _grab;
	private bool _locked;

	/// <summary>Raised when the player moves the slider, with where it now is. Not raised by <see cref="Value"/>.</summary>
	public event Action<CFixedPoint>? Moved;

	/// <summary>
	/// Raised when the player lets go of the bar - the slider after a drag, or an end button after a press or a hold -
	/// with where it now is. For what should follow a choice once made and not every step on the way to it.
	/// </summary>
	public event Action<CFixedPoint>? Released;

	/// <summary>Raised when the player right-clicks it: the original locks a slider that way.</summary>
	public event Action? LockPressed;

	/// <summary>The player has hold of the slider.</summary>
	public bool Held => _dragging;

	/// <param name="length">How long to make it, for one a list box sizes; the declaration's own size when nought.</param>
	public void Initialise(CGuiScrollbarType type, CGuiContext context, float length = 0f)
	{
		_horizontal = type.Horizontal;
		_minimum = type.MinValue.Raw;
		_maximum = Math.Max(type.MaxValue.Raw, _minimum);
		_step = Math.Max(type.StepSize.Raw, 1);
		_pressStep = CScrollbarSteps.PressStep(_step);
		_value = Math.Clamp(type.StartValue.Raw, _minimum, _maximum);

		Texture2D? slider = Load(type, type.Slider, context, out _);
		_track = Load(type, type.Track, context, out CSpriteType? trackSprite);
		_less = Load(type, type.LeftButton, context, out _);
		_more = Load(type, type.RightButton, context, out _);
		_sliderLength = SizeAlong(slider);
		// The edge of each end button that faces the track: the less's right or top, the more's left or bottom.
		_lessClear = ClearEdge(_less, atStart: !_horizontal);
		_moreClear = ClearEdge(_more, atStart: _horizontal);

		// A track that is a cornered tile keeps its edges and stretches its middle.
		if (_track is not null && trackSprite is { IsTiled: true } && trackSprite.Border != Vector2.Zero)
		{
			_trackBox = new StyleBoxTexture { Texture = _track };
			_trackBox.SetTextureMargin(Side.Left, trackSprite.Border.X);
			_trackBox.SetTextureMargin(Side.Right, trackSprite.Border.X);
			_trackBox.SetTextureMargin(Side.Top, trackSprite.Border.Y);
			_trackBox.SetTextureMargin(Side.Bottom, trackSprite.Border.Y);
		}

		float thickness = slider is null ? 16f : _horizontal ? slider.GetHeight() : slider.GetWidth();
		Vector2 size = _horizontal
			? new Vector2(length > 0f ? length : type.Size.X, Mathf.Max(type.Size.Y, thickness))
			: new Vector2(Mathf.Max(type.Size.X, thickness), length > 0f ? length : type.Size.Y);
		Place(type, size);
		MouseFilter = MouseFilterEnum.Stop;

		// The slider is a node of its own because it is a button like any other, and
		// is drawn like one: lighter under the mouse, darker while held, grey when locked.
		// What the bar draws itself - the track and the two end buttons - goes grey with it when greyed.
		_buttonShader = context.ButtonShader;
		_barLook = _buttonShader.Material();
		Material = _barLook;
		if (slider is not null)
		{
			_sliderLook = context.ButtonShader.Material();
			_slider = new TextureRect
			{
				Name = "Slider",
				Texture = slider,
				Material = _sliderLook,
				MouseFilter = MouseFilterEnum.Ignore,
				Size = new Vector2(slider.GetWidth(), slider.GetHeight()),
			};
			AddChild(_slider);
		}
		AddCaption(type, type.LeftButton, context, _less, atLeast: true);
		AddCaption(type, type.RightButton, context, _more, atLeast: false);
		MouseEntered += () => SetHovered(true);
		MouseExited += () => SetHovered(false);
		PlaceSlider();
	}

	/// <summary>
	/// The words an end button declares, in its font, on the button: the trade window's "Sell" and
	/// "Buy". A button with none has none.
	/// </summary>
	private void AddCaption(CGuiScrollbarType type, string name, CGuiContext context, Texture2D? texture, bool atLeast)
	{
		if (texture is null || type.FindButton(name) is not { } button || button.Text.Trim().Length == 0)
		{
			return;
		}
		Vector2 size = new(texture.GetWidth(), texture.GetHeight());
		// The least value's button is at the left of a bar across and at the bottom of one up and down.
		Vector2 at = _horizontal
			? new Vector2(atLeast ? 0f : Size.X - size.X, 0f)
			: new Vector2(0f, atLeast ? Size.Y - size.Y : 0f);
		var holder = new Control { Name = name, Position = at, Size = size, MouseFilter = MouseFilterEnum.Ignore };
		var caption = new CGuiCaption();
		caption.Initialise(context.Localisation.Localise(button.Text), context.Fonts.Find(button.Font), button.Format);
		holder.AddChild(caption);
		AddChild(holder);
	}

	private static Texture2D? Load(CGuiScrollbarType type, string name, CGuiContext context, out CSpriteType? sprite)
	{
		sprite = context.Sprites.Find(type.FindButton(name)?.Sprite ?? "");
		Texture2D? texture = sprite is null ? null : context.Textures.Load(sprite);
		return texture is null ? null : Frame(texture, 1, sprite!.FrameCount);
	}

	/// <summary>
	/// How many whole lines of the picture along the bar - columns across, rows up and down - are wholly transparent, counted
	/// from its first line or its last; none where it has no picture or is all transparent.
	/// </summary>
	private int ClearEdge(Texture2D? texture, bool atStart)
	{
		if (texture is null)
		{
			return 0;
		}
		// Asked once a picture: a bar is made with every list box, and a picture is read back whole to be asked.
		var key = (texture is AtlasTexture { Atlas: { } atlas } ? atlas.GetInstanceId() : texture.GetInstanceId(),
			texture is AtlasTexture region ? region.Region : new Rect2(), _horizontal, atStart);
		if (!ClearEdges.TryGetValue(key, out int clear))
		{
			clear = ClearEdgeOf(texture, atStart);
			ClearEdges[key] = clear;
		}
		return clear;
	}

	private static readonly System.Collections.Generic.Dictionary<(ulong, Rect2, bool, bool), int> ClearEdges = new();

	private int ClearEdgeOf(Texture2D texture, bool atStart)
	{
		if (texture.GetImage() is not { } image || image.IsEmpty())
		{
			return 0;
		}
		if (image.IsCompressed())
		{
			image.Decompress();
		}
		int lines = _horizontal ? image.GetWidth() : image.GetHeight();
		int across = _horizontal ? image.GetHeight() : image.GetWidth();
		for (int count = 0; count < lines; count++)
		{
			int line = atStart ? count : lines - 1 - count;
			for (int at = 0; at < across; at++)
			{
				Color pixel = _horizontal ? image.GetPixel(line, at) : image.GetPixel(at, line);
				if (pixel.A > 0f)
				{
					return count;
				}
			}
		}
		return 0;
	}

	/// <summary>Where the slider is. Setting it moves the slider and tells nobody.</summary>
	public CFixedPoint Value
	{
		get => new(_value);
		set
		{
			long clamped = Math.Clamp(value.Raw, _minimum, _maximum);
			if (clamped != _value)
			{
				_value = clamped;
				PlaceSlider();
			}
		}
	}

	public CFixedPoint Maximum => new(_maximum);

	/// <summary>Where the slider stands as a share of its range, nought at its least to one at its most.</summary>
	public float Share => _maximum > _minimum ? (float)(_value - _minimum) / (_maximum - _minimum) : 0f;

	/// <summary>The step its file gives it, which a value is held to.</summary>
	public CFixedPoint StepSize => new(_step);

	/// <summary>
	/// What a press of an end button moves the value by, before Ctrl. A list box sets it to a
	/// line: the original's counts its bar in lines, a line a step, where this one's runs from
	/// nought to one.
	/// </summary>
	public CFixedPoint PressStep
	{
		get => new(_pressStep);
		set => _pressStep = Math.Max(value.Raw, 1);
	}

	/// <summary>Gives the slider a new range, keeping its value where that is still inside it.</summary>
	public void SetRange(CFixedPoint minimum, CFixedPoint maximum)
	{
		if (minimum.Raw == _minimum && maximum.Raw == _maximum)
		{
			return;
		}
		_minimum = minimum.Raw;
		_maximum = Math.Max(maximum.Raw, _minimum);
		_value = Math.Clamp(_value, _minimum, _maximum);
		PlaceSlider();
	}

	/// <summary>A locked slider draws in grey, as any button that is switched off does, and cannot be moved.</summary>
	public bool Locked
	{
		get => _locked;
		set
		{
			if (value != _locked)
			{
				_locked = value;
				_dragging = false;
				ShowLook();
			}
		}
	}

	/// <summary>
	/// Whether the mouse is on the slider itself - the original's <c>ds_SliderButton</c> - and
	/// not elsewhere on the bar. Where the mouse is comes of the bar's own mouse events, so that
	/// a pointer moved by the developer switches counts as one moved by hand.
	/// </summary>
	public bool MouseOnSlider => _hovered && (_drawnEnds is not null ? HasRange && PartAt(_pointer) == EScrollbarPart.Thumb
		: _slider is { Visible: true } && _slider.GetRect().HasPoint(_pointer));

	/// <summary>
	/// A value its screen marks on the bar - lend-lease's limit - or null for none. A declared window's <c>scrollbar</c> draws it
	/// in its <c>mark</c>'s style (<c>docs/mechanics/uilanguage.md</c>, section 10.3); the bar itself does nothing with it.
	/// </summary>
	public CFixedPoint? Mark
	{
		get => _mark;
		set
		{
			if (value?.Raw != _mark?.Raw)
			{
				_mark = value;
				Changed?.Invoke();
			}
		}
	}

	private CFixedPoint? _mark;

	float? Ui.IUiBar.MarkOffset => _mark is { } mark ? RoomOffset(mark) : null;

	bool Ui.IUiBar.IsOff => Locked || IsGreyed;

	/// <summary>How long its parts are where a declared window's styles draw them; null where its pictures do.</summary>
	private (float Less, float More)? _drawnEnds;

	private float LessLength => _drawnEnds?.Less ?? SizeAlong(_less);

	private float MoreLength => _drawnEnds?.More ?? SizeAlong(_more);

	/// <summary>
	/// The bar's parts drawn by styles over it (<c>docs/mechanics/uilanguage.md</c>, section 10.3), each so long along it, its
	/// own pictures and words not: pressed and moved by the parts as they are drawn.
	/// </summary>
	public void DrawnByStyle(float less, float slider, float more)
	{
		_drawnEnds = (less, more);
		_sliderLength = slider;
		foreach (Node child in GetChildren())
		{
			if (child is Control part and not Ui.CUiSliderFace)
			{
				part.Visible = false;
			}
		}
		PlaceSlider();
		QueueRedraw();
	}

	/// <summary>Drawn by its own pictures and words again, where a look gives it no style after one that did (<see cref="DrawnByStyle"/>).</summary>
	public void DrawnByFile()
	{
		_drawnEnds = null;
		_sliderLength = SizeAlong(_slider?.Texture);
		foreach (Node child in GetChildren())
		{
			if (child is Control part and not Ui.CUiSliderFace)
			{
				part.Visible = true;
			}
		}
		PlaceSlider();
		QueueRedraw();
	}

	/// <summary>Something of it changed: its value, what the pointer is on, whether it is held, locked or greyed.</summary>
	public event Action? Changed;

	/// <summary>Whether it runs across, not down.</summary>
	public bool Across => _horizontal;

	/// <summary>How far the slider's near edge is from the least value's end.</summary>
	public float ThumbStart => SliderStart();

	public float ThumbLength => _sliderLength;

	/// <summary>Whether there is anything to move between.</summary>
	public bool HasRange => _maximum > _minimum;

	/// <summary>The part the pointer is on; none where it is not on the bar.</summary>
	public EScrollbarPart Pointed => _hovered ? _pointed : EScrollbarPart.None;

	private EScrollbarPart _pointed;

	/// <summary>The part a button of the mouse is held on; none for none.</summary>
	public EScrollbarPart HeldPart => _dragging ? EScrollbarPart.Thumb : _heldEnd < 0 ? EScrollbarPart.Less : _heldEnd > 0 ? EScrollbarPart.More : EScrollbarPart.None;

	private EScrollbarPart PartAt(Vector2 point)
	{
		float at = Along(point), start = SliderStart();
		return at < LessLength ? EScrollbarPart.Less : at >= Length - MoreLength ? EScrollbarPart.More
			: at >= start && at < start + _sliderLength ? EScrollbarPart.Thumb : EScrollbarPart.Track;
	}

	private void Point(Vector2 at)
	{
		_pointer = at;
		EScrollbarPart part = PartAt(at);
		if (part != _pointed)
		{
			_pointed = part;
			Changed?.Invoke();
		}
	}

	private float Length => _horizontal ? Size.X : Size.Y;

	private float SizeAlong(Texture2D? texture) => texture is null ? 0f : _horizontal ? texture.GetWidth() : texture.GetHeight();

	/// <summary>
	/// How far a point is from the end the least value is at: the left of a bar that
	/// runs across, the bottom of one that runs up and down.
	/// </summary>
	private float Along(Vector2 point) => _horizontal ? point.X : Size.Y - point.Y;

	/// <summary>The room the slider has to move in.</summary>
	private float Room => Length - LessLength - MoreLength - _sliderLength;

	/// <summary>The length along the bar of its least value's end button.</summary>
	public float LessButtonLength => LessLength;

	/// <summary>The length along the bar of its most value's end button.</summary>
	public float MoreButtonLength => MoreLength;

	/// <summary>
	/// How far into the room the slider moves in a value stands, as the original works a marker's place out: the room times
	/// the value's share of the range, in floating point and not rounded; nought where there is no range or no room.
	/// </summary>
	public float RoomOffset(CFixedPoint value)
	{
		long range = _maximum - _minimum;
		float room = Room;
		return range <= 0 || room <= 0f ? 0f : (float)(room * (double)(value.Raw - _minimum) / range);
	}

	/// <summary>How far the slider's near edge is from the least value's end, for the value it has.</summary>
	private float SliderStart()
	{
		long range = _maximum - _minimum;
		float room = Room;
		return LessLength + (range <= 0 || room <= 0f ? 0f : room * (_value - _minimum) / range);
	}

	private void PlaceSlider()
	{
		Changed?.Invoke();
		TellSurface();
		if (_slider is null || _drawnEnds is not null)
		{
			return;
		}
		float start = Mathf.Round(SliderStart());
		_slider.Position = _horizontal ? new Vector2(start, 0f) : new Vector2(0f, Size.Y - start - _sliderLength);
		_slider.Visible = _maximum > _minimum;
	}

	private void SetHovered(bool hovered)
	{
		_hovered = hovered;
		ShowLook();
	}

	internal override void ShowGreying()
	{
		ShowLook();
	}

	public override void _EnterTree()
	{
		ShowLook();
	}

	/// <summary>
	/// The slider lighter under the mouse, darker while held and grey while locked; and the whole bar grey while it is
	/// greyed (<see cref="CGuiObject.Greying"/>), drawn as a disabled button is.
	/// </summary>
	private void ShowLook()
	{
		bool greyed = IsGreyed;
		Changed?.Invoke();
		TellSurface();
		if (_barLook is not null)
		{
			_buttonShader?.Set(_barLook, greyed ? EButtonLook.Disabled : EButtonLook.Up);
		}
		if (_sliderLook is not null)
		{
			_buttonShader?.Set(_sliderLook, _locked || greyed ? EButtonLook.Disabled
				: _dragging ? EButtonLook.Down
				: _hovered ? EButtonLook.Over
				: EButtonLook.Up);
		}
	}

	public override void _Draw()
	{
		if (IsBare || _drawnEnds is not null)
		{
			return;
		}
		// The track runs between the end buttons, as the original lays it, and on under the lines of each that are wholly
		// transparent on its side: else the top arrow's empty foot leaves a line of whatever is behind the bar between it and
		// the track or the slider (docs/mechanics/interface.md, section 2).
		float less = LessLength - _lessClear;
		float more = MoreLength - _moreClear;
		Rect2 track = _horizontal
			? new Rect2(less, 0f, Mathf.Max(Size.X - less - more, 0f), Size.Y)
			: new Rect2(0f, more, Size.X, Mathf.Max(Size.Y - less - more, 0f));
		if (_trackBox is not null)
		{
			DrawStyleBox(_trackBox, track);
		}
		else if (_track is not null)
		{
			DrawTextureRect(_track, track, tile: false);
		}

		if (_less is not null)
		{
			DrawTexture(_less, _horizontal ? Vector2.Zero : new Vector2(0f, Size.Y - LessLength));
		}
		if (_more is not null)
		{
			DrawTexture(_more, _horizontal ? new Vector2(Size.X - MoreLength, 0f) : Vector2.Zero);
		}
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
		{
			AcceptEvent();
			if (!IsGreyed)
			{
				LockPressed?.Invoke();
			}
			return;
		}

		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
		{
			AcceptEvent();
			if (!button.Pressed)
			{
				bool had = _dragging || _heldEnd != 0;
				_dragging = false;
				_heldEnd = 0;
				_heldFor.Reset();
				SetProcess(false);
				ShowLook();
				if (had)
				{
					Released?.Invoke(new CFixedPoint(_value));
				}
				return;
			}
			if (_locked || IsGreyed)
			{
				return;
			}

			float at = Along(button.Position);
			float start = SliderStart();
			if (at < LessLength)
			{
				Press(-1);
			}
			else if (at >= Length - MoreLength)
			{
				Press(1);
			}
			else
			{
				// On the slider it is picked up where it was touched; anywhere else on the
				// track it comes to the mouse first.
				_grab = at >= start && at < start + _sliderLength ? at - start : _sliderLength / 2f;
				_dragging = true;
				ShowLook();
				MoveTo(ValueAt(at - _grab));
			}
			return;
		}

		if (@event is InputEventMouseMotion moved)
		{
			Point(moved.Position);
		}
		if (@event is InputEventMouseMotion motion && _dragging)
		{
			AcceptEvent();
			MoveTo(ValueAt(Along(motion.Position) - _grab));
		}
	}

	/// <summary>An end button pressed: a step now, and more while it is held (<see cref="_Process"/>).</summary>
	private void Press(int direction)
	{
		_heldEnd = direction;
		_heldFor.Reset();
		SetProcess(true);
		Changed?.Invoke();
		Step(direction);
	}

	/// <summary>
	/// Called each frame only while an end button is held, which is all a frame does here (docs/performance.md, section 14):
	/// the engine turns processing on as the bar is ready, for the <c>_Process</c> it has.
	/// </summary>
	public override void _Ready()
	{
		SetProcess(_heldEnd != 0);
	}

	private void Step(int direction)
	{
		MoveTo(_value + direction * CScrollbarSteps.Step(_pressStep, Input.IsKeyPressed(Key.Ctrl),
			Input.IsKeyPressed(Key.Shift)));
	}

	/// <summary>
	/// An end button held: the first frame starts a clock, and each frame after makes as many
	/// presses as the time held holds repeats - so the longer it is held, the faster it goes.
	/// </summary>
	public override void _Process(double delta)
	{
		if (_heldEnd == 0 || _locked || IsGreyed)
		{
			return;
		}
		if (!_heldFor.IsRunning)
		{
			_heldFor.Start();
			return;
		}
		int repeats = CScrollbarSteps.Repeats(_heldFor.Elapsed.TotalSeconds);
		for (int repeat = 0; repeat < repeats; repeat++)
		{
			Step(_heldEnd);
		}
	}

	/// <summary>The value that puts the slider's near edge that far from the least value's end.</summary>
	private long ValueAt(float sliderStart)
	{
		float room = Room;
		if (room <= 0f)
		{
			return _minimum;
		}
		float fraction = Mathf.Clamp((sliderStart - LessLength) / room, 0f, 1f);
		long value = _minimum + (long)Math.Round((double)fraction * (_maximum - _minimum));
		return value / _step * _step;
	}

	private void MoveTo(long value)
	{
		value = Math.Clamp(value, _minimum, _maximum);
		if (value == _value)
		{
			return;
		}
		_value = value;
		PlaceSlider();
		Moved?.Invoke(new CFixedPoint(value));
	}
}
