using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Gui;

/// <summary>
/// A live window: its type's children built in the order the file declares them, which
/// is the order they are drawn in, and found afterwards by the names the file gave
/// them. Those names are the contract between an interface file and the code of a
/// screen: <c>docs/mechanics/interface.md</c>, section 4.
/// </summary>
public partial class CGuiWindow : CGuiObject
{
	private readonly Dictionary<string, CGuiButton> _buttons = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiIcon> _icons = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiTextBox> _textBoxes = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiWindow> _windows = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiListBox> _listBoxes = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiScrollbar> _scrollbars = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, CGuiOverlappingBox> _boxes = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>How many of its children are of kinds nothing draws yet.</summary>
	public int Unbuilt { get; private set; }

	/// <summary>
	/// How long the window's way out a mod declares takes, in seconds: nought where it declares none
	/// (<c>docs/mechanics/frontendlook.md</c>, section 8). Whoever hides what holds the window waits that long, or the way
	/// out is hidden with it.
	/// </summary>
	public float MotionOut { get; private set; }

	/// <summary>Whether a mod gave the window a motion at all.</summary>
	public bool HasMotion { get; private set; }

	/// <summary>
	/// Set while the window is shown or hidden without its motion - a screen put away behind a window of its own, or a
	/// window readied hidden before it is first shown.
	/// </summary>
	public bool MotionHeld { get; set; }

	private CWindowMotion? _motion;
	private CWindowView? _view;

	/// <summary>A mod's view over part of the window (<c>frontendlook.md</c>, section 8.1), if it declares one.</summary>
	public CWindowView? View => _view;

	/// <summary>A mod's view over part of the window back at its corner, for a screen that shows other things in it.</summary>
	public void ResetView()
	{
		_view?.Reset();
		if ((OwnSurface ?? LaidBy) is { } surface && GuiType is { } type)
		{
			surface.ResetScrolls(type.Name);
		}
	}

	/// <summary>
	/// What the window shows is about to change while it stays up: a mod's <c>change</c> for it plays, the window as it
	/// was going over the window as it is next (<c>docs/mechanics/frontendlook.md</c>, section 8). Nothing without one.
	/// </summary>
	public void PlayChange()
	{
		_motion?.Change();
	}

	/// <summary>
	/// A window made fresh for a moment - a card, a list - goes: with a mod's motion, hidden and drawn going, freed once its
	/// way out is over; without, freed at once (frontendlook.md, section 8).
	/// </summary>
	public void Leave()
	{
		// A declared window with a way out of its own (uilanguage.md, section 14): held on the screen while it goes, freed after.
		if (GoDeclared() is > 0f and float going)
		{
			FreeAfter(this, going + 0.05f);
			return;
		}
		// A window drawn with a scene that goes by itself (frontendlook.md, section 10): hidden, its scene goes, and the
		// window is freed once it has.
		if (!HasMotion && SceneGoes && IsInsideTree() && Visible)
		{
			Visible = false;
			FreeAfter(this, SceneGoing + 0.05f);
			return;
		}
		if (!HasMotion || !IsInsideTree() || !Visible)
		{
			QueueFree();
			return;
		}
		Visible = false;
		FreeAfter(this, MotionOut + 0.05f);
	}

	/// <summary>
	/// A node freed after so many seconds, unless it has gone already - its parent freed first, a screen let go: the timer
	/// outlives what it was set for, and a call on a freed node fails.
	/// </summary>
	public static void FreeAfter(Node node, double seconds)
	{
		node.GetTree().CreateTimer(seconds).Timeout += () =>
		{
			if (IsInstanceValid(node) && !node.IsQueuedForDeletion())
			{
				node.QueueFree();
			}
		};
	}

	/// <summary>The window shown or hidden at once, its motion not played.</summary>
	public void ShowQuietly(bool shown)
	{
		MotionHeld = true;
		Visible = shown;
		MotionHeld = false;
	}

	private bool _dragging;

	/// <summary>Where the mouse was when the drag last moved the window: it is the step from there that moves it again.</summary>
	private Vector2 _dragLast;

	/// <summary>The child the window names as its background, where it has one that could be made.</summary>
	private Control? _background;

	/// <summary>Makes the top-level window of that name, or answers null when no file declares one.</summary>
	/// <summary>
	/// A window of a mod's own declaring (<c>openhoi_...</c>), made when the mod declares it and nothing otherwise - with
	/// no problem reported, the window being optional.
	/// </summary>
	public static CGuiWindow? CreateDeclared(CGuiContext context, string name)
		=> context.Types.FindWindow(name) is null ? null : Create(context, name);

	/// <param name="within">
	/// The window it is made for, where it is made apart and put in that one by its screen - a list's row - so that a mod
	/// may give it a scene of its own there (<c>within/name</c> in scenes.txt; frontendlook.md, section 10).
	/// </param>
	public static CGuiWindow? Create(CGuiContext context, string name, string? within = null)
	{
		CGuiWindowType? type = context.Types.FindWindow(name);
		if (type is null)
		{
			CDiagnostics.Problem($"interface: no file declares a window named '{name}'");
			return null;
		}
		var window = new CGuiWindow();
		window.Initialise(type, context, within);
		return window;
	}

	/// <summary>
	/// Makes a window of the engine's own that no <c>.gui</c> file declares, as large as the screen, from the mod's declaration
	/// (<c>uilanguage.md</c>, section 11.9); null where the mod declares none, or its declaration failed.
	/// </summary>
	public static CGuiWindow? CreateOwn(CGuiContext context, string name)
	{
		if (context.UiLanguage?.FindWindow(name, null) is null)
		{
			return null;
		}
		var window = new CGuiWindow();
		window.Initialise(new CGuiWindowType { Name = name, FullScreen = true }, context);
		return window;
	}

	/// <summary>
	/// Makes a window that is one of many of its type - a line of a list, an entry of
	/// the technology tree - with its upper left corner where its owner will put it.
	/// </summary>
	public static CGuiWindow? CreateEntry(CGuiContext context, string name, string? within = null)
	{
		CGuiWindow? window = Create(context, name, within);
		if (window is not null)
		{
			window.MoveTo(Vector2.Zero);
		}
		return window;
	}

	/// <summary>Puts the window's upper left corner at a point of its parent, whatever its type said.</summary>
	public void MoveTo(Vector2 position)
	{
		var type = (CGuiWindowType)GuiType;
		Vector2 size = SceneSize ?? DeclaredSize ?? new Vector2(type.Size.X, type.Size.Y);
		AnchorLeft = 0f;
		AnchorRight = 0f;
		AnchorTop = 0f;
		AnchorBottom = 0f;
		OffsetLeft = position.X;
		OffsetTop = position.Y;
		OffsetRight = position.X + size.X;
		OffsetBottom = position.Y + size.Y;
		OwnSurface?.PutHost(position);
	}

	/// <param name="within">The name of the window this one is declared in, where it is one: a scene declared for
	/// <c>parent/name</c> is taken before one for the name alone.</param>
	/// <summary>Processed while shown, not while hidden, by its own flag or with the screen it is in (see <see cref="Initialise"/>).</summary>
	private void FollowShown()
	{
		bool shown = Visible && (!IsInsideTree() || IsVisibleInTree());
		ProcessModeEnum mode = shown ? ProcessModeEnum.Inherit : ProcessModeEnum.Disabled;
		if (ProcessMode != mode)
		{
			ProcessMode = mode;
		}
	}

	public void Initialise(CGuiWindowType type, CGuiContext context, string? within = null)
	{
		if (type.FullScreen)
		{
			// The window is the screen, whatever size the file gave it.
			Place(type, Vector2.Zero);
			SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}
		else
		{
			Place(type, new Vector2(type.Size.X, type.Size.Y));
		}

		// A window is a place for things and takes no clicks itself; what is in it does.
		MouseFilter = MouseFilterEnum.Ignore;

		// A window hidden is not processed, nor anything in it (ours): it draws nothing and answers nothing. So holding the
		// interface while hours run (CSession.HoldInterface), which passes the mode down to every node under the HUD, stops
		// at the hidden ones - the screens made ahead and their kept rows, some 50,000 nodes, made each hold and each letting
		// go take some 70 ms, at every hour the game ran. Where a mod draws windows of its own, by scenes or by its interface
		// language, whose screens are made ahead: a faithful game's windows are processed as they always were.
		if (context.WindowScenes.Count > 0 || context.UiLanguage is not null)
		{
			VisibilityChanged += FollowShown;
			Ready += FollowShown;
		}

		// Its up sound as it is shown and its down sound as it is hidden, its parent's showing and hiding it with it, as the
		// original's Show and Hide reach every child; no check that one is playing (sound.md, section 5).
		if (type.UpSound.Length > 0 || type.DownSound.Length > 0)
		{
			VisibilityChanged += () =>
			{
				string sound = IsVisibleInTree() ? type.UpSound : type.DownSound;
				if (sound.Length > 0)
				{
					context.Sounds?.Play(sound);
				}
			};
		}

		// A mod's declaration in its interface language in place of what the file declares in the window, where the mod
		// gives one in an enhanced game (uilanguage.md, section 11): before a scene, which it is taken over. Its elements are
		// those the declaration places, made from their .gui declarations, laid out and drawn by its surface; its
		// window_motion and window_view are not applied (section 14).
		if (Ui.CUiBuilder.Build(this, type, context, within))
		{
			if (context.WindowMotions.FindHush(type.Name) is { } declaredHush)
			{
				Audio.CMusicHush.Attach(this, declaredHush);
			}
			return;
		}

		// A mod's scene in place of what the file declares in the window, where the mod gives one (frontendlook.md, section 10).
		// A scene builds only what it hosts of the declared elements, each in the node of its name, laid out there as the file
		// lays it out in the window; a bare one is not drawn, the scene drawing its face.
		bool drawnByScene = context.WindowScenes.Find(within, type.Name) is { } declared && MakeScene(declared, context);
		foreach (CGuiType child in type.Children)
		{
			Node parent = this;
			bool bare = false;
			if (drawnByScene)
			{
				if (Host(child.Name) is not { } host)
				{
					continue;
				}
				(parent, bare) = host;
			}
			bool isBackground = !drawnByScene && type.Background.Length > 0
				&& child.Name.Equals(type.Background, StringComparison.OrdinalIgnoreCase);
			if (isBackground && child is CGuiButtonType backgroundType && Background(backgroundType, context) is { } background)
			{
				AddChild(background);
				MoveChild(background, 0);
				_background = background;
				continue;
			}

			MakeChild(child, parent, context, type.Name, null);
			if (bare && parent.GetChildCount() > 0 && parent.GetChild(parent.GetChildCount() - 1) is CanvasItem built)
			{
				built.Modulate = new Color(1f, 1f, 1f, 0f);
				CGuiObject.MarkBare(built);
			}
			// A host may give what it holds a size of its own - a list box's rows counted again into it - and have a list
			// box's bar built bare, the scene drawing its face (frontendlook.md, section 10).
			if (drawnByScene && parent != this && parent.GetChildCount() > 0 && parent.GetChild(parent.GetChildCount() - 1) is Control sized)
			{
				if (parent.HasMeta(SizeMeta) && parent.GetMeta(SizeMeta).VariantType == Variant.Type.Vector2)
				{
					Vector2 wanted = parent.GetMeta(SizeMeta).AsVector2();
					if (sized is CGuiListBox list)
					{
						list.Resize(wanted);
					}
					else if (sized is CGuiTextBox box)
					{
						// A text box breaks and cuts its lines at the width it is given.
						box.LaidOutWidth = wanted.X;
						box.Size = wanted;
					}
					else
					{
						sized.Size = wanted;
					}
				}
				// And lay a box of overlapping elements out from another side than its file's.
				if (sized is CGuiOverlappingBox overlapping && parent.HasMeta(FormatMeta))
				{
					overlapping.Format = parent.GetMeta(FormatMeta).AsString().ToLowerInvariant() switch
					{
						"left" => Content.Gui.EGuiTextFormat.Left,
						"right" => Content.Gui.EGuiTextFormat.Right,
						"centre" or "center" => Content.Gui.EGuiTextFormat.Centre,
						_ => overlapping.Format,
					};
				}
				// "glide" is a bare bar too, the rows easing to where the wheel or the bar's ends send them.
				if (sized is CGuiListBox barred && parent.HasMeta(BarMeta)
					&& parent.GetMeta(BarMeta).AsString().ToLowerInvariant() is "bare" or "glide")
				{
					barred.BareBar = true;
					barred.Glides = parent.GetMeta(BarMeta).AsString().ToLowerInvariant() == "glide";
				}
			}
			// A host may ask an edit box it shows to leave its own picture out, the scene drawing what lies behind it.
			if (drawnByScene && parent != this && parent.HasMeta(PictureMeta) && !parent.GetMeta(PictureMeta).AsBool()
				&& parent.GetChildCount() > 0 && parent.GetChild(parent.GetChildCount() - 1) is CGuiTextBox plain)
			{
				plain.DrawsPicture = false;
			}
		}

		// How a mod would have it come in and go out, drawn alone (frontendlook.md, section 8).
		if (context.WindowMotions.Find(type.Name) is { } motion)
		{
			_motion = CWindowMotion.Attach(this, motion);
			HasMotion = motion.In is not null || motion.Out is not null;
			MotionOut = motion.Out?.Time ?? 0f;
		}
		// The music hushed while the window is shown, where a mod asks (frontendlook.md, section 8.4).
		if (context.WindowMotions.FindHush(type.Name) is { } hush)
		{
			Audio.CMusicHush.Attach(this, hush);
		}
		// A mod's view over part of the window, its elements drawn larger and scrolled (frontendlook.md, section 8.1).
		if (context.WindowMotions.FindView(type.Name) is { } viewLook)
		{
			_view = CWindowView.Attach(this, viewLook);
		}
	}

	/// <summary>
	/// An element of the window made from its <c>.gui</c> declaration, put in a node, and kept in the index the screens find
	/// it by. A window in it is made the same way, the name of this one its <c>within</c>; <paramref name="laidBy"/> is the
	/// surface of a declared window that lays out and draws what the inner window holds (uilanguage.md, section 11.2).
	/// Null for a kind nothing builds, counted in <see cref="Unbuilt"/>.
	/// </summary>
	internal Control? MakeChild(CGuiType child, Node parent, CGuiContext context, string within, Ui.CUiSurface? laidBy)
	{
		switch (child)
		{
			case CGuiWindowType windowType:
				var window = new CGuiWindow { LaidBy = laidBy };
				window.Initialise(windowType, context, within);
				parent.AddChild(window);
				_windows.TryAdd(child.Name, window);
				return window;

			case CGuiButtonType buttonType:
				var button = new CGuiButton();
				button.Initialise(buttonType, context);
				parent.AddChild(button);
				_buttons.TryAdd(child.Name, button);
				return button;

			case CGuiIconType iconType:
				var icon = new CGuiIcon();
				icon.Initialise(iconType, context);
				parent.AddChild(icon);
				_icons.TryAdd(child.Name, icon);
				return icon;

			case CGuiTextBoxType textBoxType:
				var textBox = new CGuiTextBox();
				textBox.Initialise(textBoxType, context);
				parent.AddChild(textBox);
				// The original keeps text boxes in an index where a second of one
				// name takes the place of the first.
				_textBoxes[child.Name] = textBox;
				return textBox;

			case CGuiListBoxType listBoxType:
				var listBox = new CGuiListBox();
				listBox.Initialise(listBoxType, context);
				parent.AddChild(listBox);
				_listBoxes.TryAdd(child.Name, listBox);
				return listBox;

			case CGuiScrollbarType scrollbarType:
				var scrollbar = new CGuiScrollbar();
				scrollbar.Initialise(scrollbarType, context);
				parent.AddChild(scrollbar);
				_scrollbars.TryAdd(child.Name, scrollbar);
				return scrollbar;

			case CGuiOverlappingBoxType boxType:
				var box = new CGuiOverlappingBox();
				box.Initialise(boxType);
				parent.AddChild(box);
				_boxes.TryAdd(child.Name, box);
				return box;

			default:
				Unbuilt++;
				return null;
		}
	}

	/// <summary>
	/// Whether what is in the window is built from a mod's declaration in its interface language
	/// (<c>docs/mechanics/uilanguage.md</c>, section 11): its elements those the declaration places, laid out and drawn by
	/// its surface - its own, or the surface of the declared window it is placed in (<see cref="LaidBy"/>).
	/// </summary>
	public bool IsDeclared { get; internal set; }

	/// <summary>
	/// What the window draws, in its own coordinates, where it leans with the in-game interface's plane
	/// (<see cref="CHudPlane"/>): a declared window that says so (<c>tilt = with_hud</c>), or one its files or a scene draw;
	/// null for a declared one that does not.
	/// </summary>
	public Rect2? OnPlane => OwnSurface is { } surface ? surface.LeansWithHud ? surface.DrawnRect : null : new Rect2(Vector2.Zero, Size);

	/// <summary>
	/// The size a declared window's layout gives it, in place of its file's - never the file's where the two differ
	/// (uilanguage.md, section 11.3): what a list counts a declared row by. Null for any other window.
	/// </summary>
	public Vector2? DeclaredSize { get; internal set; }

	/// <summary>The surface of the declared window this one is placed in and laid out by; null where it is laid out alone.</summary>
	internal Ui.CUiSurface? LaidBy { get; set; }

	private Dictionary<string, string>? _facts;

	/// <summary>
	/// A fact of the interface's own published under this window, for what declares it and the windows in it
	/// (<c>docs/mechanics/uilanguage.md</c>, section 13.4): which way a list is sorted, whether a part is open - never the
	/// game's. It dies with the window. Nothing for a window no mod declares, which has nobody to ask.
	/// </summary>
	public void Publish(string name, string value)
	{
		_facts ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (_facts.TryGetValue(name, out string? known) && known == value)
		{
			return;
		}
		_facts[name] = value;
		OwnSurface?.FactChanged(name);
	}

	/// <summary>
	/// Brought up beside something of the interface - the row or the key it was asked at: what a declared window's place measures
	/// from as <c>beside</c> (<c>docs/mechanics/uilanguage.md</c>, section 7). Nothing for any other window, which its screen puts there.
	/// </summary>
	public void StandBy(Control what) => OwnSurface?.StandBy(what);

	/// <summary>
	/// What was put at a place of the window (<see cref="AddBeside"/>) in this order there. Nothing where its screen places each.
	/// </summary>
	public void ArrangeBeside(IReadOnlyList<Control> elements) => (OwnSurface ?? LaidBy)?.Arrange(elements);

	/// <summary>Whether the window's declaration places a window of the files' top level by that name, which its screen may put in it.</summary>
	public bool PutsIn(string window) => OwnSurface?.PutsIn(window) == true;

	/// <summary>Whether the window's declaration has a place of that name, for what a screen makes there.</summary>
	public bool HasPlace(string name) => (OwnSurface ?? LaidBy)?.IsPlace(name) == true;

	/// <summary>How high a named place of a declared window may grow with the window kept on the screen; null for any other.</summary>
	public float? RoomFor(string place) => OwnSurface?.RoomFor(place);

	private Dictionary<string, Interface.Ui.Tables.CUiTableData>? _tables;

	/// <summary>Whether the window's declaration has a <c>table</c> of that name (<c>docs/mechanics/uilanguage.md</c>, section 10.2), for its screen to fill.</summary>
	public bool HasTable(string name) => OwnSurface?.HasTable(name) == true;

	/// <summary>What the window's declared table of that name shows from here on.</summary>
	public void ShowTable(string name, Interface.Ui.Tables.CUiTableData data)
	{
		(_tables ??= new Dictionary<string, Interface.Ui.Tables.CUiTableData>(StringComparer.OrdinalIgnoreCase))[name] = data;
		OwnSurface?.TableGiven(name);
	}

	/// <summary>What its screen gave a table; null before it has.</summary>
	internal Interface.Ui.Tables.CUiTableData? TableOf(string name) => _tables?.GetValueOrDefault(name);

	/// <summary>A fact published under this window, or under the nearest window it stands in that has it; null where none has.</summary>
	public string? FactOf(string name)
	{
		for (Node? at = this; at is not null; at = at.GetParent())
		{
			if (at is CGuiWindow { _facts: { } facts } && facts.TryGetValue(name, out string? value))
			{
				return value;
			}
		}
		return null;
	}

	/// <summary>The surface that lays this window out and draws it from its own declaration; null for any other window.</summary>
	internal Ui.CUiSurface? OwnSurface { get; set; }

	/// <summary>
	/// Whether it is on its declared way out (uilanguage.md, section 14): still on the screen, drawn going and taking no
	/// mouse, to be freed once it has gone - no longer up, for whoever asks.
	/// </summary>
	public bool IsLeaving => OwnSurface is { Leaving: true };

	/// <summary>
	/// A declared window made for a moment begun on its way out, its <c>leave</c> playing where it stands: answers how many
	/// seconds that takes, for whoever holds it to free it after; nought where it declares none or is not on the screen,
	/// to be freed at once.
	/// </summary>
	public float GoDeclared()
	{
		if (OwnSurface is not { } surface || !IsInstanceValid(surface) || !IsVisibleInTree())
		{
			return 0f;
		}
		return surface.Go();
	}

	/// <summary>
	/// A window made for a moment put up by whoever opens it: in its opener, as ever - but a declared window whose veil
	/// covers the screen (<c>docs/mechanics/uilanguage.md</c>, section 16) over the whole interface, in the session's place
	/// for such windows (<see cref="CGuiContext.OverAll"/>), the top bar and all under its veil. **It is its opener's all
	/// the same**: hidden and shown with it, and freed as it goes.
	/// </summary>
	public static void PutUp(Node opener, CGuiWindow window)
	{
		if (window.OwnSurface is not { CoversScreen: true } surface || surface.Client.Context.OverAll is not { } over
			|| !IsInstanceValid(over) || !over.IsInsideTree())
		{
			opener.AddChild(window);
			return;
		}
		void Gone()
		{
			if (IsInstanceValid(window) && !window.IsQueuedForDeletion())
			{
				window.QueueFree();
			}
		}
		void Follow()
		{
			if (IsInstanceValid(window) && !window.IsLeaving && opener is CanvasItem item)
			{
				window.Visible = item.IsVisibleInTree();
			}
		}
		opener.TreeExiting += Gone;
		if (opener is CanvasItem shown)
		{
			shown.VisibilityChanged += Follow;
		}
		window.TreeExited += () =>
		{
			if (IsInstanceValid(opener))
			{
				opener.TreeExiting -= Gone;
				if (opener is CanvasItem item)
				{
					item.VisibilityChanged -= Follow;
				}
			}
		};
		over.AddChild(window);
	}

	/// <summary>
	/// What holds a window made for a moment - the window itself, or a node of a screen's around it - freed: once the
	/// window's declared way out has played, else at once.
	/// </summary>
	public static void FreeGoing(Node holder, CGuiWindow? window)
	{
		if (!IsInstanceValid(holder) || holder.IsQueuedForDeletion())
		{
			return;
		}
		float going = window is not null && IsInstanceValid(window) ? window.GoDeclared() : 0f;
		if (going > 0f && holder.IsInsideTree())
		{
			FreeAfter(holder, going + 0.05f);
			return;
		}
		holder.QueueFree();
	}

	/// <summary>
	/// The child a window names as its background. It is put at the window's corner
	/// whatever position it declares. A cornered tile fills the window, repeating - and
	/// one that declares a border keeps its corners and repeats its edges and its middle
	/// between them, as a scrollbar's track does; the dialogs are the first such windows
	/// built. A plain picture is not a tile and is not stretched: it keeps its own size -
	/// the windows that have one are of another size than their art, every one of them.
	/// It takes the clicks that fall on it and does nothing with them. Measured on
	/// the orders windows: see <c>docs/mechanics/interface.md</c>, section 3.
	/// </summary>
	private static Control? Background(CGuiButtonType type, CGuiContext context)
	{
		CSpriteType? sprite = context.Sprites.Find(type.Sprite);
		Texture2D? texture = sprite is null ? null : context.Textures.Load(sprite);
		if (sprite is null || texture is null)
		{
			return null;
		}
		if (sprite.IsTiled && sprite.Border != Vector2.Zero)
		{
			var patch = new NinePatchRect
			{
				Name = type.Name.Length == 0 ? "Background" : type.Name,
				Texture = texture,
				PatchMarginLeft = (int)sprite.Border.X,
				PatchMarginRight = (int)sprite.Border.X,
				PatchMarginTop = (int)sprite.Border.Y,
				PatchMarginBottom = (int)sprite.Border.Y,
				AxisStretchHorizontal = NinePatchRect.AxisStretchMode.Tile,
				AxisStretchVertical = NinePatchRect.AxisStretchMode.Tile,
				MouseFilter = MouseFilterEnum.Stop,
			};
			patch.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
			return patch;
		}
		var rect = new TextureRect
		{
			Name = type.Name.Length == 0 ? "Background" : type.Name,
			Texture = texture,
			ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
			StretchMode = sprite.IsTiled ? TextureRect.StretchModeEnum.Tile : TextureRect.StretchModeEnum.Scale,
			MouseFilter = MouseFilterEnum.Stop,
		};
		if (sprite.IsTiled)
		{
			rect.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}
		else
		{
			rect.Position = Vector2.Zero;
			rect.Size = texture.GetSize();
		}
		return rect;
	}

	public override void _Ready()
	{
		SetProcessInput(IsMoveable);
	}

	/// <summary>
	/// Whether the window may be dragged: its file says <c>moveable</c>, and it is not the screen.
	/// A declared window is dragged by its <c>grip</c> alone, which is not built: it is not dragged (uilanguage.md, section 16).
	/// </summary>
	private bool IsMoveable => GuiType is CGuiWindowType { Moveable: true, FullScreen: false } && !IsDeclared;

	/// <summary>
	/// A moveable window is dragged by the left button held anywhere on it but a button, a
	/// scrollbar or a list - an icon or a text over a button is the button. The innermost
	/// moveable window under the mouse is the one dragged. Where it goes is the original's own
	/// handler's (<see cref="Interface.Input.CWindowDrag"/>); see <c>docs/mechanics/interface.md</c>, section 7.
	/// </summary>
	public override void _Input(InputEvent @event)
	{
		// The event's own point, and not the system pointer's, so that the developer switches drag too.
		if (@event is InputEventMouseMotion motion && _dragging)
		{
			DragBy(motion.Position - _dragLast);
			_dragLast = motion.Position;
			return;
		}
		if (@event is not InputEventMouseButton { ButtonIndex: MouseButton.Left } button)
		{
			return;
		}
		if (!button.Pressed)
		{
			if (_dragging)
			{
				_dragging = false;
				GetViewport().SetInputAsHandled();
			}
			return;
		}
		if (!IsVisibleInTree() || !Grips(button.Position))
		{
			return;
		}
		_dragging = true;
		_dragLast = button.Position;
		GetViewport().SetInputAsHandled();
	}

	/// <summary>
	/// The window goes by a step of the mouse and is then held on the screen - by its background's size where it has
	/// one, which a file may declare a window much larger than. Held at an edge, the point held slips along the window,
	/// as the original's does.
	/// </summary>
	private void DragBy(Vector2 step)
	{
		Rect2 screen = GetViewport().GetVisibleRect();
		Vector2 size = (_background ?? this).GetGlobalRect().Size;
		Vector2 corner = GlobalPosition - screen.Position;
		(float x, float y) = Interface.Input.CWindowDrag.Step(corner.X, corner.Y, step.X, step.Y, size.X, size.Y,
			screen.Size.X, screen.Size.Y);
		GlobalPosition = screen.Position + new Vector2(x, y);
	}

	/// <summary>
	/// Puts a window in the tree where a drag left one like it - a screen that makes its window anew each time it comes
	/// up and has it come up where the player last put it. It goes there as a drag would take it, and so is held on the
	/// screen as it now is.
	/// </summary>
	public void DragTo(Vector2 globalPosition)
	{
		DragBy(globalPosition - GlobalPosition);
	}

	private bool Grips(Vector2 point)
	{
		if (!GetGlobalRect().HasPoint(point)
			|| GetViewport().GuiGetHoveredControl() is not { } hovered
			|| !(hovered == this || IsAncestorOf(hovered)))
		{
			return false;
		}
		for (Node? node = hovered; node is not null && node != this; node = node.GetParent())
		{
			if (node is CGuiWindow { IsMoveable: true })
			{
				return false;
			}
			// Ours: a control a mod's scene makes - a key, a slider, a box typed into - takes its own click, as the
			// window's buttons do, wherever it stands in the window (frontendlook.md, section 10).
			if (node is BaseButton or Godot.Range or LineEdit or TextEdit)
			{
				return false;
			}
		}
		foreach (Control taker in Takers(this))
		{
			if (taker.IsVisibleInTree() && taker.GetGlobalRect().HasPoint(point))
			{
				return false;
			}
		}
		return true;
	}

	/// <summary>What in a window does something with a click: its buttons, scrollbars, lists and the boxes typed into.</summary>
	private static IEnumerable<Control> Takers(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is CGuiButton or CGuiScrollbar or CGuiListBox or CGuiTextBox { Editor: not null })
			{
				yield return (Control)child;
				// A list's scrollbar is its child and stands beside it, outside its rectangle.
				if (child is CGuiListBox)
				{
					foreach (Node part in child.GetChildren())
					{
						if (part is CGuiScrollbar bar)
						{
							yield return bar;
						}
					}
				}
				continue;
			}
			foreach (Control below in Takers(child))
			{
				yield return below;
			}
		}
	}

	public CGuiButton? FindButton(string name)
	{
		return Found(_buttons, name, "button");
	}

	public CGuiIcon? FindIcon(string name)
	{
		return Found(_icons, name, "icon");
	}

	public CGuiTextBox? FindTextBox(string name)
	{
		return Found(_textBoxes, name, "text box");
	}

	public CGuiWindow? FindWindow(string name)
	{
		return Found(_windows, name, "window");
	}

	public CGuiListBox? FindListBox(string name)
	{
		return Found(_listBoxes, name, "list box");
	}

	public CGuiScrollbar? FindScrollbar(string name)
	{
		return Found(_scrollbars, name, "scrollbar");
	}

	/// <summary>A scrollbar the window may or may not have, with no word in the log when it has not.</summary>
	public CGuiScrollbar? TryFindScrollbar(string name)
	{
		return _scrollbars.GetValueOrDefault(name);
	}

	public CGuiOverlappingBox? FindBox(string name)
	{
		return Found(_boxes, name, "box of overlapping elements");
	}

	/// <summary>
	/// An element of any kind the window may or may not have - an icon, a text box or a
	/// button, first found first - with no word in the log when it has not: for a list of
	/// names the original's code answers for, some of which a mod may drop.
	/// </summary>
	public CGuiObject? TryFindElement(string name)
	{
		return _icons.GetValueOrDefault(name) as CGuiObject
			?? _textBoxes.GetValueOrDefault(name) as CGuiObject
			?? _buttons.GetValueOrDefault(name);
	}

	/// <summary>
	/// A button the window may or may not have, with no word in the log when it has
	/// not: for names a screen makes up from the game's data, such as a building's key.
	/// </summary>
	public CGuiButton? TryFindButton(string name)
	{
		return _buttons.GetValueOrDefault(name);
	}

	/// <summary>
	/// An element of any kind the window holds itself, by its name - a nested window's not looked in - or null: for code
	/// that walks a window's own children, which a window drawn with a scene holds in the scene's nodes instead
	/// (frontendlook.md, section 10).
	/// </summary>
	public Control? TryFindOwn(string name)
	{
		return _listBoxes.GetValueOrDefault(name) as Control ?? _buttons.GetValueOrDefault(name) as Control
			?? _windows.GetValueOrDefault(name) as Control ?? _icons.GetValueOrDefault(name) as Control
			?? _textBoxes.GetValueOrDefault(name) as Control ?? _scrollbars.GetValueOrDefault(name) as Control
			?? _boxes.GetValueOrDefault(name);
	}

	/// <summary>A list box the window may or may not have; see <see cref="TryFindButton"/>.</summary>
	public CGuiListBox? TryFindListBox(string name)
	{
		return _listBoxes.GetValueOrDefault(name);
	}

	/// <summary>An icon the window may or may not have; see <see cref="TryFindButton"/>.</summary>
	public CGuiIcon? TryFindIcon(string name)
	{
		return _icons.GetValueOrDefault(name);
	}

	/// <summary>
	/// Gives every element of the window, at any depth, a tooltip asked of the element's name -
	/// for an entry whose screen answers for all of it by which of its elements is under the
	/// mouse, as the original's do. An element that lets the mouse through is left so, and
	/// what is under it answers: made to take the mouse, a text box over a button would take
	/// that button's clicks too.
	/// </summary>
	public void SetTooltips(Func<string, CTooltip> tooltip)
	{
		foreach (CGuiObject element in Descendants(this))
		{
			if (element.MouseFilter == MouseFilterEnum.Ignore)
			{
				continue;
			}
			string name = element.Name;
			element.Tooltip = () => tooltip(name);
		}
	}

	/// <summary>
	/// As <see cref="SetTooltips(Func{string, CTooltip})"/>, and the elements named that let the
	/// mouse through answer too: first wherever the mouse is over them, leaving what lies under
	/// them its clicks (<see cref="CGuiObject.PassiveTooltip"/>) - a text box over a button.
	/// </summary>
	public void SetTooltips(Func<string, CTooltip> tooltip, params string[] passive)
	{
		SetTooltips(tooltip);
		foreach (string name in passive)
		{
			if (TryFindElement(name) is { } element)
			{
				element.PassiveTooltip = () => tooltip(name);
			}
		}
	}

	private static IEnumerable<CGuiObject> Descendants(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is CGuiObject element)
			{
				yield return element;
			}
			foreach (CGuiObject below in Descendants(child))
			{
				yield return below;
			}
		}
	}

	/// <summary>
	/// A screen that asks for an element its window does not have gets nothing, and the
	/// log says which: a mod that renames an element loses it, as it would in the original.
	/// </summary>
	private T? Found<T>(Dictionary<string, T> index, string name, string kind) where T : class
	{
		if (index.TryGetValue(name, out T? found))
		{
			return found;
		}
		// A window drawn with a mod's scene has none of its declared elements, and asking is no problem; nor has a window
		// declared in the interface language those its declaration leaves out (uilanguage.md, section 11.1).
		if (IsScene || IsDeclared)
		{
			return null;
		}
		CDiagnostics.Problem(GuiType.File, GuiType.Line, $"interface: the window '{GuiType.Name}' has no {kind} named '{name}'");
		return null;
	}
}
