using System;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Sim.Countries;

namespace OpenHOI3.Gui;

/// <summary>
/// A <c>guiButtonType</c> or a <c>checkboxType</c>: a sprite that can be clicked, with
/// its caption over it. Like an icon it takes its size from its texture.
///
/// The original shades the hovered, pressed and disabled states with
/// <c>gfx/FX/buttonstate.fx</c> and does not swap frames for them; so does this, with
/// <see cref="CButtonShader"/>. A button's frames are for whoever owns it to choose
/// between - the speed indicator's six, the pause bar's two.
/// </summary>
public partial class CGuiButton : CGuiObject
{
	private CSpriteType? _sprite;
	private ShaderMaterial? _material;
	private Texture2D? _texture;

	/// <summary>The sprite's picture, every frame of it, for a declared window drawing the button's face itself; null for a shield.</summary>
	public Texture2D? Picture => _swatch ?? _texture;

	private Texture2D? _swatch;

	/// <summary>
	/// A picture its screen gives it in place of its sprite's, where a declared window draws the button's face: a plan's colour, which
	/// a mod may have more of than the sprite has frames. One frame. The original's button draws its sprite still.
	/// </summary>
	public Texture2D? Swatch
	{
		get => _swatch;
		set
		{
			if (_swatch != value)
			{
				_swatch = value;
				TellSurface();
			}
		}
	}

	private CAlphaMask? _mask;
	private TextureRect? _rect;
	private CGuiCaption? _caption;
	private CGuiFont? _font;

	/// <summary>A mod's look for the buttons of its sprite, where it has one (<c>docs/mechanics/frontendlook.md</c>, section 6).</summary>
	private CButtonLookParts? _lookParts;
	private Interface.Input.CShortcut _shortcut = Interface.Input.CShortcut.None;
	private int _frame = 1;
	private bool _hovered;
	private bool _held;
	private bool _disabled;
	private bool _checked;
	private CGuiContext? _context;

	/// <summary>The text box the type's <c>tooltip</c> names, and the two texts it shows: <see cref="ShowTooltipBox"/>.</summary>
	private CGuiTextBox? _tooltipBox;
	private string _tooltipText = "";
	private string _delayedTooltipText = "";

	/// <summary>How long the button has been over, in seconds; below nought while it is not.</summary>
	private double _overSeconds = -1;

	/// <summary>Raised when the button is clicked, or its shortcut key is pressed.</summary>
	public event Action? Pressed;

	/// <summary>Raised when the left button goes down on it, as a drag begins.</summary>
	public event Action? HeldDown;

	/// <summary>Raised when the button is clicked twice in quick succession, after <see cref="Pressed"/> for the first.</summary>
	public event Action? DoublePressed;

	/// <summary>
	/// Raised when the right button goes down and comes up on it. The button takes the
	/// right button only while something listens for this, so that elsewhere a right
	/// click goes on to what lies under it as before.
	/// </summary>
	public event Action? RightPressed;

	/// <summary>Whether <see cref="RightPressed"/> is raised while the button is greyed too, the left click alone being off.</summary>
	public bool RightWhileGreyed { get; set; }

	private bool _rightHeld;

	/// <summary>
	/// Takes away the key its file gives it, as the original's offer dialogs do with Accept's Enter.
	/// </summary>
	public void ClearShortcut()
	{
		_shortcut = Interface.Input.CShortcut.None;
		ShortcutText = "";
	}

	/// <summary>
	/// Asked before a key presses the button, by a screen whose windows lie over one another and hear the same keys: false, and the
	/// key goes on as if the button had none. Null for every other button.
	/// </summary>
	public Func<InputEventKey, bool>? HearsKey { get; set; }

	/// <summary>The shortcut as its tooltip writes it: the file's, or what a screen gave it.</summary>
	public string ShortcutText { get; private set; } = "";

	/// <summary>
	/// Gives the button a shortcut its screen works out - a province view's building row takes a letter of its name
	/// (<c>docs/mechanics/provinceview.md</c>, section 4).
	/// </summary>
	public void SetShortcut(string text)
	{
		_shortcut = Interface.Input.CShortcut.Parse(text);
		ShortcutText = text;
	}

	/// <summary>Declared with <c>checkboxType</c>: a click ticks it or clears it.</summary>
	public bool IsCheckbox { get; private set; }

	/// <summary>
	/// Whether a checkbox is ticked. The sheet's first frame is the empty box and its
	/// second the ticked one.
	/// </summary>
	public bool Checked
	{
		get => _checked;
		set
		{
			_checked = value;
			SetFrame(value ? 2 : 1);
		}
	}

	private bool _chosen;

	/// <summary>
	/// Whether a screen marks the button the chosen one of its kind - the open tab of the game options. Nothing of the
	/// original's shows it; a mod's look may (<c>docs/mechanics/frontendlook.md</c>, section 6).
	/// </summary>
	public bool Chosen
	{
		get => _chosen;
		set
		{
			if (_chosen == value)
			{
				return;
			}
			_chosen = value;
			_lookParts?.SetChosen(value, _caption);
			TellSurface();
		}
	}

	/// <summary>Whether the mouse is being held down on it now.</summary>
	public bool IsDown => _held && !Off;

	/// <summary>
	/// Gives the button another sprite out of the <c>.gfx</c> files. One that no file
	/// declares, or whose texture is missing, leaves it as it was and answers false.
	/// </summary>
	public bool SetSprite(string name)
	{
		if (_context?.Sprites.Find(name) is not { } sprite || _context.Textures.Load(sprite) is not { } texture)
		{
			return false;
		}
		_sprite = sprite;
		_texture = texture;
		_mask = _context.Textures.AlphaMask(sprite);
		// Drawn through the effect the new sprite names.
		if (_rect is not null)
		{
			_material = _context.ButtonShader.Material(sprite);
			_rect.Material = _material;
			Tint();
		}
		// A button is the size of its picture, as it is when made: the province view's building rows swap a large
		// default for small icons (provinceview.md, section 4).
		Place(GuiType, FrameSize(texture, sprite.FrameCount));
		ShowFrame();
		RemakeCaption();
		ShowBlank();
		ApplyLook();
		return true;
	}

	/// <summary>
	/// The mod's look for the buttons of this sprite put on it, any it had taken off: nothing in a faithful game, where no
	/// look is read, nor on a button that draws nothing.
	/// </summary>
	private void ApplyLook()
	{
		_lookParts?.Remove();
		_lookParts = null;
		if (_context is not null && _rect is not null && _sprite is not null && _texture is not null && !IsBlank
			&& _context.ButtonLooks.Find(_sprite.Name) is { } look)
		{
			_lookParts = CButtonLookParts.Make(look, this, _rect, _texture, _sprite.FrameCount, ShownFrame, _context.Textures, _font);
			_lookParts.Rest(_caption);
			_lookParts.SetChosen(_chosen, _caption);
		}
		if (IsInsideTree())
		{
			FollowVisibility();
		}
	}

	/// <summary>
	/// A button on a text sprite with no font draws nothing and is never under the mouse, as the original's: its picture is
	/// never rendered (<see cref="Interface.Text.CButtonCaption.DrawsPicture"/>). The rule is the button's type's font;
	/// what the original does where code gives such a button a font afterwards was not read, and nothing here does.
	/// </summary>
	private bool IsBlank => _sprite is { IsTextSprite: true }
		&& !Interface.Text.CButtonCaption.DrawsPicture(true, ((CGuiButtonType)GuiType).Font);

	private void ShowBlank()
	{
		bool blank = IsBlank;
		if (_rect is not null)
		{
			_rect.Visible = !blank;
		}
		if (!blank)
		{
			MouseFilter = MouseFilterEnum.Stop;
			return;
		}
		_caption?.QueueFree();
		_caption = null;
		MouseFilter = MouseFilterEnum.Ignore;
	}

	public void Initialise(CGuiButtonType type, CGuiContext context)
	{
		_context = context;
		IsCheckbox = type.IsCheckbox;
		_sprite = context.Sprites.Find(type.Sprite);
		if (_sprite is null && type.Sprite.Length > 0)
		{
			CDiagnostics.Problem(type.File, type.Line, $"interface: '{type.Name}' names the sprite '{type.Sprite}', which no .gfx file declares");
		}
		// A masked shield has no picture until it is given a country.
		_texture = _sprite is null || _sprite.IsMaskedShield ? null : context.Textures.Load(_sprite);
		_mask = _texture is null ? null : context.Textures.AlphaMask(_sprite!);

		Vector2 size = _texture is not null ? FrameSize(_texture, _sprite!.FrameCount) : new Vector2(type.Size.X, type.Size.Y);
		Place(type, size);
		MouseFilter = MouseFilterEnum.Stop;
		_shortcut = Interface.Input.CShortcut.Parse(type.Shortcut);
		ShortcutText = type.Shortcut;
		if (_shortcut.IsNone && type.Shortcut.Length > 0)
		{
			// The original passes over a shortcut that names no key and leaves the button without one; here it is said.
			CDiagnostics.Problem(type.File, type.Line,
				$"interface: '{type.Name}' has the shortcut '{type.Shortcut}', which names no key, so it has none");
		}
		// Its sounds, chosen once as it is made, as the original resolves them (docs/mechanics/sound.md, section 3).
		_clickSound = Interface.Sound.CClickSound.Choose(type.ClickSound, _sprite?.ClickSound ?? "");
		_untickSound = Interface.Sound.CClickSound.Choose(type.UpSound, _sprite?.ClickSound ?? "");

		if (!Faced)
		{
			MakeRect(context);
		}
		ShowFrame();

		_font = context.Fonts.Find(type.Font);
		SetText(context.Localisation.Localise(type.Text));
		ShowBlank();

		MouseEntered += () => SetHovered(true);
		MouseExited += () => SetHovered(false);
		MakeTooltipBox(type, context);
		ApplyLook();
		// A button's own over, down and up sounds, played by the look it shows each frame (sound.md, section 5); a
		// checkbox's upsound is its untick sound instead, and it plays neither of the other two.
		if (!IsCheckbox && (type.OverSound.Length > 0 || type.DownSound.Length > 0 || type.UpSound.Length > 0))
		{
			_overSound = type.OverSound;
			_downSound = type.DownSound;
			_upSound = type.UpSound;
		}
		if (IsInsideTree())
		{
			FollowVisibility();
		}
	}

	private void MakeRect(CGuiContext context)
	{
		_rect = new TextureRect
		{
			Name = "Sprite",
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Ignore,
		};
		_rect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		_material = context.ButtonShader.Material(_sprite);
		_rect.Material = _material;
		AddChild(_rect);
	}

	internal override void MakePicture()
	{
		if (!Faced || _context is not { } context)
		{
			return;
		}
		base.MakePicture();
		MakeRect(context);
		MoveChild(_rect, 0);
		ShowFrame();
		SetText(_captionText);
		ShowBlank();
		ApplyLook();
		if (Country is { } country)
		{
			SetCountry(country);
		}
		Tint();
	}

	/// <summary>
	/// Whether the button has anything to do each frame: its state sounds, its own tooltip box or a mod's look. One with none is never
	/// called; one with any only while it is shown - the engine's call each frame of every button of every window, shut
	/// or not, was the most of a paused frame on a long game's screens (docs/performance.md, section 14).
	/// </summary>
	private bool WantsFrames => _tooltipBox is not null || _lookParts is { Moves: true }
		|| _overSound.Length > 0 || _downSound.Length > 0 || _upSound.Length > 0;

	/// <summary>The engine turns processing on as the button is ready, for the <c>_Process</c> it has: it is set by what the button wants.</summary>
	public override void _Ready()
	{
		FollowVisibility();
	}

	public override void _Notification(int what)
	{
		if (what == NotificationVisibilityChanged || what == NotificationEnterTree)
		{
			FollowVisibility();
		}
	}

	/// <summary>
	/// Called each frame while shown and wanting it. Hidden, what each frame of a hidden button did is done once - the sounds'
	/// look forgotten, the tooltip box hidden and its count begun again - and the button is called no more until it shows.
	/// </summary>
	private void FollowVisibility()
	{
		bool shown = IsVisibleInTree();
		if (!shown)
		{
			if (_overSound.Length > 0 || _downSound.Length > 0 || _upSound.Length > 0)
			{
				_soundedLook = null;
			}
			if (_tooltipBox is not null)
			{
				_tooltipBox.Visible = false;
				_overSeconds = -1;
			}
			_lookParts?.Rest(_caption);
		}
		SetProcess(shown && WantsFrames);
	}

	private string _overSound = "";
	private string _downSound = "";
	private string _upSound = "";

	/// <summary>The look the state sounds last went by; null while the button is hidden or switched off.</summary>
	private EButtonLook? _soundedLook;

	/// <summary>
	/// The original's button sets its look again every frame it is shown and on, and plays as it does: the down sound
	/// every frame it is held, the up sound every frame it is up - each with no check that it is already playing, and
	/// so again and again - and the over sound only as the look turns to over (sound.md, section 5).
	/// </summary>
	private void PlayStateSounds()
	{
		if (_overSound.Length == 0 && _downSound.Length == 0 && _upSound.Length == 0)
		{
			return;
		}
		if (Off || !IsVisibleInTree())
		{
			_soundedLook = null;
			return;
		}
		EButtonLook look = _held ? EButtonLook.Down : _hovered ? EButtonLook.Over : EButtonLook.Up;
		string sound = Interface.Sound.CButtonStateSound.Choose(_held, _hovered, _soundedLook == EButtonLook.Over,
			_overSound, _downSound, _upSound);
		_soundedLook = look;
		if (sound.Length > 0)
		{
			_context?.Sounds?.Play(sound);
		}
	}

	/// <summary>
	/// The button's own tooltip box, where its <c>tooltip</c> names a top-level <c>textBoxType</c>: made with the button,
	/// hidden, its two texts localised once (<c>docs/mechanics/tooltips.md</c>, section 9). It is drawn above the
	/// interface, apart from the window the button is in, as the original's belongs to the interface and not the window.
	/// </summary>
	private void MakeTooltipBox(CGuiButtonType type, CGuiContext context)
	{
		if (!type.HasTooltipBox)
		{
			return;
		}
		if (context.Types.Find(type.Tooltip) is not CGuiTextBoxType boxType)
		{
			// The original makes it from a defaultTextBox no file of its declares, saying the box did not exist.
			CDiagnostics.Problem(type.File, type.Line, $"interface: '{type.Name}' names the tooltip box '{type.Tooltip}', " +
				"which is no top-level textBoxType; it shows none");
			return;
		}
		_tooltipText = type.TooltipText.Length > 0 ? context.Localisation.Localise(type.TooltipText) : "";
		_delayedTooltipText = type.DelayedTooltipText.Length > 0 ? context.Localisation.Localise(type.DelayedTooltipText) : "";
		_tooltipBox = new CGuiTextBox { Name = "TooltipBox" };
		_tooltipBox.Initialise(boxType, context);
		_tooltipBox.TopLevel = true;
		_tooltipBox.Visible = false;
		AddChild(_tooltipBox);
	}

	private static readonly int ProcessSection = Debug.CFrameSections.Register("buttons processed");

	public override void _Process(double delta)
	{
		var started = Debug.CFrameSections.Start();
		PlayStateSounds();
		ShowTooltipBox(delta);
		_lookParts?.Advance(delta, _hovered && !Off && !_chosen, _caption);
		Debug.CFrameSections.Stop(ProcessSection, started);
	}

	/// <summary>
	/// The box over the button: from half a second its tooltip text, from two its delayed text, at the button's corner
	/// and 30 across and 10 down; hidden and the count begun again once the button is up, held down or switched off.
	/// </summary>
	private void ShowTooltipBox(double delta)
	{
		if (_tooltipBox is null)
		{
			return;
		}
		if (!_hovered || _held || Off || !IsVisibleInTree())
		{
			_tooltipBox.Visible = false;
			_overSeconds = -1;
			return;
		}
		_overSeconds = _overSeconds < 0 ? 0 : _overSeconds + delta;
		switch (Interface.Tooltips.CButtonTooltipTiming.StepAt(_overSeconds))
		{
			case Interface.Tooltips.EButtonTooltipStep.ShowText:
				_tooltipBox.Text = _tooltipText;
				PlaceTooltipBox();
				_tooltipBox.Visible = true;
				break;
			case Interface.Tooltips.EButtonTooltipStep.DelayedText:
				_tooltipBox.Text = _delayedTooltipText;
				PlaceTooltipBox();
				break;
		}
	}

	private void PlaceTooltipBox()
	{
		Transform2D at = GetGlobalTransform();
		_tooltipBox!.Scale = at.Scale;
		_tooltipBox.GlobalPosition = at * new Vector2(30, 10);
	}

	/// <summary>
	/// The words on the button, in the font its type names. Blank words take the caption away, and a button drawn with a
	/// plain picture has none: the original draws a button's words only on a text sprite - its research queue's stop
	/// button shows no "--", a screenshot of the original.
	/// </summary>
	public void SetText(string text)
	{
		bool changed = text != _captionText;
		_captionText = text;
		if (changed)
		{
			TellSurface();
		}
		// A built-in picture is plain and takes its words all the same: it has no text sprite to be (builtin.md, section 2).
		if (_sprite is { IsPlain: true, IsBuiltIn: false } || IsBlank)
		{
			text = "";
		}
		if (Faced)
		{
			return;                                         // the declaration's style writes them
		}
		if (text.Trim().Length == 0)
		{
			_caption?.QueueFree();
			_caption = null;
			return;
		}
		if (_caption is null)
		{
			// Laid out as the original's button lays it out: on a sprite, in the sprite's picture as a textBoxType's text,
			// and with no sprite, as an instantTextBoxType's in the box its size gives (interface.md, section 6).
			var type = (CGuiButtonType)GuiType;
			_caption = new CGuiCaption();
			if (_sprite is not null && _texture is not null)
			{
				(int width, int height, bool cut) = Interface.Text.CButtonCaption.SpriteBox(_texture.GetWidth(),
					_texture.GetHeight(), _sprite.FrameCount, type.BorderSize.X, type.BorderSize.Y);
				(EGuiTextFormat align, float inset) = (EGuiTextFormat.Centre, 0f);
				if (_context.ButtonLooks.Find(_sprite.Name) is { } look)
				{
					align = look.TextAlign switch
					{
						OpenHOI3.Content.Frontend.EButtonTextAlign.Left => EGuiTextFormat.Left,
						OpenHOI3.Content.Frontend.EButtonTextAlign.Right => EGuiTextFormat.Right,
						_ => EGuiTextFormat.Centre,
					};
					inset = look.TextInset;
				}
				_caption.InitialiseSprite(text, _font, width, height, type.BorderSize.X, type.BorderSize.Y, cut, align, inset);
			}
			else
			{
				_caption.InitialiseText(text, _font, type.Format, type.Orientation,
					Interface.Text.CButtonCaption.TextWidth(type.Size.X));
			}
			AddChild(_caption);
		}
		else
		{
			_caption.Text = text;
		}
	}

	/// <summary>The words last asked for, which a new sprite lays out again or, a plain one, hides.</summary>
	private string _captionText = "";

	/// <summary>The font its words are drawn in: its file's, or another a page gave it; null where there is none.</summary>
	public CGuiFont? Font => _font;

	/// <summary>The words that would be shown, whether or not this button draws them - a plain picture draws none.</summary>
	public string CaptionText => _captionText;

	/// <summary>
	/// Whether the button draws words of its own now: a caption laid out. A button on a plain picture, or with blank words,
	/// draws none, whatever its file names as its font.
	/// </summary>
	public bool DrawsCaption => _caption is not null;

	/// <summary>
	/// The words drawn in another font from now on, and laid out again in it: for a page that inspects the interface
	/// (<c>docs/mechanics/modwindows.md</c>, section 6.9). The screen's alone; the button made again is in its file's font.
	/// </summary>
	public void ChangeFont(CGuiFont font)
	{
		_font = font;
		RemakeCaption();
	}

	/// <summary>The caption laid out again, for a picture of another size or kind.</summary>
	private void RemakeCaption()
	{
		if (_caption is { } caption)
		{
			RemoveChild(caption);
			caption.QueueFree();
			_caption = null;
		}
		SetText(_captionText);
	}

	/// <summary>
	/// Shows a country's flag, where the sprite is one that draws flags - the diplomacy screen's rows,
	/// markers and faction members are such buttons. It takes the shield's size, as an icon does, and
	/// stands where its type puts it.
	/// </summary>
	public void SetCountry(CCountry country)
	{
		if (_context is null || _sprite is not { IsMaskedShield: true } || _context.Shields.Size(_sprite) is not { } size
			|| Faced && _context.Shields.Flag(country) is null)
		{
			return;
		}
		if (Faced)
		{
			Country = country;                              // its flag is the declaration's to draw: no shield is made
			_texture = null;
			_mask = null;
			Place(GuiType, size);
			TellSurface();
			return;
		}
		if (_context.Shields.View(country, _sprite) is not { } shield)
		{
			return;
		}
		_shield?.QueueFree();
		_shield = shield;
		Country = country;
		_texture = null;
		_mask = null;
		Place(GuiType, size);
		// Drawn under the caption, where the picture is.
		AddChild(shield);
		if (_rect is not null)
		{
			MoveChild(shield, _rect.GetIndex() + 1);
		}
		Tint();
		TurnShield();
		TellSurface();
	}

	/// <summary>
	/// Draws the button over every sibling from now on, as the original's button slot that detaches its picture and
	/// attaches it last does - the province view calls it on each flag as it sets it
	/// (<c>reversing/findings/FINDINGS-guistatic.md</c>, section 6.4) [exe].
	/// </summary>
	public void BringToFront()
	{
		if (GetParent() is { } parent && GetIndex() != parent.GetChildCount() - 1)
		{
			parent.MoveChild(this, -1);
		}
	}

	/// <summary>The country's flag where the sprite draws flags and one has been given, or null.</summary>
	private CShieldView? _shield;

	/// <summary>The country whose shield the button shows, or null.</summary>
	public CCountry? Country { get; private set; }

	/// <summary>
	/// A shield turned by its type's rotation, as a turned flag icon is: about its own middle, a pixel and a half to the
	/// right of it (<see cref="CGuiIcon"/>; <c>docs/mechanics/interface.md</c>, section 5) - the lobby's shields, a quarter
	/// back, stand upright and apart.
	/// </summary>
	internal void TurnShield()
	{
		if (GuiType is not CGuiButtonType { Rotation: not 0f } type)
		{
			return;
		}
		if (Surface is not null && IsBare)
		{
			// Its face is a declared window's style, upright in its box: the rotation is the shield's, which is not drawn.
			Rotation = 0f;
			PivotOffset = Vector2.Zero;
			return;
		}
		var size = new Vector2(OffsetRight - OffsetLeft, OffsetBottom - OffsetTop);
		PivotOffset = size / 2f + new Vector2(ShieldPivotShift, 0f);
		Rotation = -type.Rotation;
	}

	/// <summary>Whether its type turns the flag it shows by a quarter, so that it is seen as high as it is wide.</summary>
	internal bool TurnsAside => Country is not null && GuiType is CGuiButtonType { Rotation: var turn } && Mathf.Abs(Mathf.Abs(turn) - Mathf.Pi / 2f) < 0.01f;

	/// <summary>A flag turned by a quarter, put so that it is seen in a box a declared window gives it: its own box lies across that one, about its middle.</summary>
	internal void StandTurned(Rect2 seen)
	{
		Vector2 middle = seen.GetCenter();
		var size = new Vector2(seen.Size.Y, seen.Size.X);
		OffsetLeft = middle.X - size.X / 2f;
		OffsetTop = middle.Y - size.Y / 2f;
		OffsetRight = OffsetLeft + size.X;
		OffsetBottom = OffsetTop + size.Y;
		PivotOffset = size / 2f;
		Rotation = GuiType is CGuiButtonType type ? -type.Rotation : 0f;
	}

	/// <summary>How far right of its middle a turned shield turns, measured on the battle window's flags.</summary>
	private const float ShieldPivotShift = 1.5f;

	/// <summary>A button that is not enabled draws in grey and cannot be pressed.</summary>
	public bool Disabled
	{
		get => _disabled;
		set
		{
			if (_disabled == value)
			{
				return;                                     // a screen says it each frame of each of its rows
			}
			_disabled = value;
			Tint();
			ShowFrame();
		}
	}

	/// <summary>Not pressable: disabled by its screen, or greyed by itself or what holds it (<see cref="CGuiObject.Greying"/>).</summary>
	private bool Off => _disabled || IsGreyed;

	/// <summary>Drawn again for a change of greying above it, or for coming into a greyed part of the tree.</summary>
	internal override void ShowGreying()
	{
		Tint();
		ShowFrame();
	}

	public override void _EnterTree()
	{
		ShowGreying();
	}

	/// <summary>Shows a frame of the sprite sheet, counted from one.</summary>
	/// <summary>How many frames the button's sprite holds.</summary>
	public int FrameCount => _swatch is not null ? 1 : Math.Max(1, _sprite?.FrameCount ?? 1);

	/// <summary>The frame chosen, counted from one.</summary>
	public int Frame => _frame;

	/// <summary>Whether the pointer is over the button.</summary>
	public bool Hovered => _hovered;

	/// <summary>Whether the button is held down.</summary>
	public bool Held => _held;

	public void SetFrame(int frame)
	{
		if (frame == _frame)
		{
			return;
		}
		_frame = frame;
		ShowFrame();
	}

	private void ShowFrame()
	{
		if (_rect is not null && _texture is not null)
		{
			_rect.Texture = Frame(_texture, ShownFrame, _sprite?.FrameCount ?? 1);
			_lookParts?.ShowFrame(_rect.Texture, _sprite?.FrameCount ?? 1, ShownFrame);
		}
		TellSurface();
	}

	/// <summary>
	/// The frame drawn: the one chosen, but for a checkbox switched off its fourth, ticked or not, where its sheet has
	/// four - the grey box of a row that cannot be given (<c>docs/mechanics/interface.md</c>, section 7).
	/// </summary>
	private int ShownFrame => IsCheckbox && Off && !_keepsTickWhileOff && (_sprite?.FrameCount ?? 1) >= DisabledCheckboxFrame
		? DisabledCheckboxFrame
		: _frame;

	private const int DisabledCheckboxFrame = 4;

	/// <summary>
	/// Ours: a checkbox that goes on showing its tick, or its empty box, while switched off, drawn in the grey of a
	/// button that cannot be pressed - where the original's shows its fourth frame, which says nothing of the two.
	/// For a box that tells what the engine does and cannot be changed: the game options' counters box
	/// (docs/mechanics/gameoptions.md, section 3).
	/// </summary>
	public bool KeepsTickWhileOff
	{
		get => _keepsTickWhileOff;
		set
		{
			_keepsTickWhileOff = value;
			ShowFrame();
		}
	}

	private bool _keepsTickWhileOff;

	/// <summary>
	/// Whether the mouse is over the button. The button knows when nothing lies on it;
	/// an icon that does says so for it. Leaving lets go of a press.
	/// </summary>
	public void SetHovered(bool hovered)
	{
		_hovered = hovered;
		if (!hovered)
		{
			_held = false;
			_rightHeld = false;
		}
		Tint();
	}

	private void Tint()
	{
		EButtonLook look = Off ? EButtonLook.Disabled
			: _held ? EButtonLook.Down
			: _hovered ? EButtonLook.Over
			: EButtonLook.Up;
		// A shield's look is its flag's technique of maskedflag.fx; any other button's buttonstate.fx's.
		_shield?.SetLook(look);
		if (_material is not null)
		{
			_context!.ButtonShader.Set(_material, look);
		}
		// Every change of how it stands comes here: hovered, held, disabled, greyed (uilanguage.md, section 13.1).
		TellSurface();
	}

	/// <summary>
	/// Whether a point of the button takes the mouse: anywhere on it, but where its sprite has <c>transparencecheck</c>
	/// only where the frame it shows is drawn - the speed indicator lets the speed-up button beside it have the part of
	/// its square it leaves empty (<c>docs/mechanics/interface.md</c>, section 5). The frame is counted from one, a
	/// nought taken as the first and one past the last as the last, as the original's test takes it.
	/// </summary>
	public override bool _HasPoint(Vector2 point)
	{
		// A button of a declared window takes the pointer where its shape is (uilanguage.md, section 16).
		if (HitShape is { } shape)
		{
			return !IsBlank && shape(point);
		}
		if (point.X < 0f || point.Y < 0f || point.X >= Size.X || point.Y >= Size.Y || IsBlank)
		{
			return false;
		}
		// A bare button's face is its declared window's drawing, which fills its rectangle: the picture it does not show is
		// not its shape.
		if (_mask is null || _sprite is null || Size.X <= 0f || Size.Y <= 0f || IsBare)
		{
			return true;
		}
		int frames = Math.Max(1, _sprite.FrameCount);
		int frame = Math.Clamp(ShownFrame, 1, frames);
		int frameWidth = _mask.Width / frames;
		int x = (frame - 1) * _mask.Width / frames + (int)(point.X * frameWidth / Size.X);
		int y = (int)(point.Y * _mask.Height / Size.Y);
		return _mask.IsSolid(x, y);
	}

	public override void _GuiInput(InputEvent @event)
	{
		if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Left } mouse)
		{
			AcceptEvent();
			Click(mouse);
		}
		else if (@event is InputEventMouseButton { ButtonIndex: MouseButton.Right } right && RightPressed is not null)
		{
			AcceptEvent();
			if (Off && !RightWhileGreyed)
			{
				return;
			}
			if (right.Pressed)
			{
				_rightHeld = true;
			}
			else if (_rightHeld)
			{
				_rightHeld = false;
				RightPressed.Invoke();
			}
		}
	}

	/// <summary>
	/// The left mouse button going down or coming up on the button: its own, or one an
	/// icon lying over the button hands on to it.
	/// </summary>
	public void Click(InputEventMouseButton mouse)
	{
		if (Off)
		{
			return;
		}

		if (mouse.Pressed)
		{
			_held = true;
			Tint();
			HeldDown?.Invoke();
			if (mouse.DoubleClick)
			{
				DoublePressed?.Invoke();
			}
			return;
		}

		// A press counts when the button is let go over what it went down on.
		bool wasHeld = _held;
		_held = false;
		Tint();
		if (wasHeld)
		{
			if (IsCheckbox)
			{
				Checked = !Checked;
			}
			LastPressCtrl = mouse.CtrlPressed;
			LastPressAlt = mouse.AltPressed;
			LastPressShift = mouse.ShiftPressed;
			Pressed?.Invoke();
			// After its action, unless it is still sounding: a button's click, a checkbox's tick or untick
			// (docs/mechanics/sound.md, section 5). *Ours*: a checkbox here is ticked as the button comes up, and so sounds
			// then, where the original's ticks and sounds as it goes down. A button's shortcut sounds nothing, as the original's.
			_context?.Sounds?.PlayUnlessPlaying(IsCheckbox && !Checked ? _untickSound : _clickSound);
		}
	}

	/// <summary>Whether Ctrl was held on the input event that last raised <see cref="Pressed"/>.</summary>
	public bool LastPressCtrl { get; private set; }

	/// <summary>The same of Alt.</summary>
	public bool LastPressAlt { get; private set; }

	/// <summary>The same of Shift.</summary>
	public bool LastPressShift { get; private set; }

	/// <summary>
	/// Ours: a press that went down on the button let go of without counting - the mouse dragging what the button lies on
	/// (a mod's view, <c>frontendlook.md</c>, section 8.1) - so that coming up over it presses nothing.
	/// </summary>
	public void CancelHold()
	{
		if (_held)
		{
			_held = false;
			Tint();
		}
	}

	/// <summary>The sound a click on it makes: its own key, else its sprite's, else <c>click</c>.</summary>
	public string ClickSound => _clickSound;

	/// <summary>The sound a click makes, and a checkbox's tick: its own key, else its sprite's, else <c>click</c>.</summary>
	private string _clickSound = Interface.Sound.CClickSound.Default;

	/// <summary>A checkbox's untick: its <c>upsound</c>, else its sprite's <c>clicksound</c>, else <c>click</c> [exe].</summary>
	private string _untickSound = Interface.Sound.CClickSound.Default;

	/// <summary>
	/// Pressed by something else of the interface's, as a click of it would: a declared window's veil pressing its Cancel
	/// (<c>docs/mechanics/uilanguage.md</c>, sections 13.5 and 16). Nothing where it is off. Answers whether it was pressed.
	/// </summary>
	/// <param name="unseen">Whether it is pressed though its window is not up: by a key of the mod's that stands for it elsewhere.</param>
	public bool PressFrom(bool unseen = false)
	{
		if (Off || (!unseen && !IsVisibleInTree()))
		{
			return false;
		}
		if (IsCheckbox)
		{
			Checked = !Checked;
		}
		LastPressCtrl = false;
		Pressed?.Invoke();
		_context?.Sounds?.PlayUnlessPlaying(IsCheckbox && !Checked ? _untickSound : _clickSound);
		return true;
	}

	public override void _UnhandledKeyInput(InputEvent @event) => TakeKey(@event as InputEventKey);

	/// <summary>Whether Escape is its shortcut and would press it now.</summary>
	internal bool ShutsByEscape => _shortcut.Key == Interface.Input.EShortcutKey.Escape && !Off && IsVisibleInTree();

	/// <summary>The button pressed by a key, where it is its shortcut and the button answers to it. Answers whether it was.</summary>
	internal bool TakeKey(InputEventKey? key)
	{
		if (_shortcut.IsNone || Off || !IsVisibleInTree()
			|| key is not { Pressed: true } || !IsShortcut(key, _shortcut)
			|| (key.Echo && (IsCheckbox || !_shortcut.Repeats)) || IsGoing() || HearsKey?.Invoke(key) == false)
		{
			return false;
		}
		GetViewport().SetInputAsHandled();
		// Ticked or cleared before it is told, as by a click: who listens reads the tick. A held key does it once.
		if (IsCheckbox)
		{
			Checked = !Checked;
		}
		LastPressCtrl = key.CtrlPressed;
		LastPressAlt = key.AltPressed;
		LastPressShift = key.ShiftPressed;
		Pressed?.Invoke();
		return true;
	}

	/// <summary>
	/// Whether a window it stands in is on its way out, held up only to be seen going: hidden for the game, it answers to no
	/// key, as it takes no mouse (uilanguage.md, section 14).
	/// </summary>
	private bool IsGoing()
	{
		for (Node? node = GetParent(); node is not null; node = node.GetParent())
		{
			if (node is CGuiWindow { GoingInPlace: true })
			{
				return true;
			}
		}
		return false;
	}

	/// <summary>
	/// Whether a key event is a shortcut's (<see cref="Interface.Input.CShortcut"/>): a named key by the key that went down;
	/// a character by the character it typed, its case counting; Enter by either Enter key, the number pad's too.
	/// </summary>
	internal static bool IsShortcut(InputEventKey key, Interface.Input.CShortcut shortcut)
	{
		if (shortcut.Character == Interface.Input.CShortcut.Enter)
		{
			return key.Keycode is Key.Enter or Key.KpEnter;
		}
		if (shortcut.IsCharacter)
		{
			return shortcut.IsTyped(key.Unicode);
		}
		return key.Keycode == KeyOf(shortcut.Key);
	}

	/// <summary>The engine's key for a named shortcut.</summary>
	private static Key KeyOf(Interface.Input.EShortcutKey key) => key switch
	{
		Interface.Input.EShortcutKey.Right => Key.Right,
		Interface.Input.EShortcutKey.Left => Key.Left,
		Interface.Input.EShortcutKey.Up => Key.Up,
		Interface.Input.EShortcutKey.Down => Key.Down,
		Interface.Input.EShortcutKey.Escape => Key.Escape,
		Interface.Input.EShortcutKey.PageUp => Key.Pageup,
		Interface.Input.EShortcutKey.PageDown => Key.Pagedown,
		Interface.Input.EShortcutKey.F1 => Key.F1,
		Interface.Input.EShortcutKey.F2 => Key.F2,
		Interface.Input.EShortcutKey.F3 => Key.F3,
		Interface.Input.EShortcutKey.F4 => Key.F4,
		Interface.Input.EShortcutKey.F5 => Key.F5,
		Interface.Input.EShortcutKey.F6 => Key.F6,
		Interface.Input.EShortcutKey.F7 => Key.F7,
		Interface.Input.EShortcutKey.F8 => Key.F8,
		Interface.Input.EShortcutKey.Delete => Key.Delete,
		_ => Key.None,
	};
}
