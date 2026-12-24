using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Frontend;

namespace OpenHOI3.Gui;

/// <summary>
/// Ours, for an enhanced mod (<c>docs/mechanics/frontendlook.md</c>, section 10): a window drawn with a Godot scene of the
/// mod's own instead of what its <c>.gui</c> file declares in it. The window keeps its declared place and size, and the
/// scene fills it; what the window does is still the engine's, bound by name to the scene's nodes - a button named as the
/// original's is pressed as the original's is - and the scene's scripts run as they are, free to do anything else.
/// A script on the scene's root is told of the window as it is made, by a method <c>openhoi_ready(window)</c> where it has
/// one, and may press the window's named buttons through <see cref="Press"/>.
/// </summary>
public partial class CGuiWindow
{
	/// <summary>The scene the window is drawn with; null for a window of its <c>.gui</c> declaration.</summary>
	public Node? Scene { get; private set; }

	private readonly Dictionary<string, Node> _sceneNodes = new(StringComparer.OrdinalIgnoreCase);
	private readonly Dictionary<string, Action> _scenePressed = new(StringComparer.OrdinalIgnoreCase);
	private CGuiContext? _sceneContext;

	/// <summary>
	/// The size a window's scene gives its window with the meta <c>openhoi_size</c> on its root (a <c>Vector2</c>) in place of
	/// the file's; null where it gives none. A list's line made so is as tall as its scene says, the list counting its
	/// rows by it (frontendlook.md, section 10).
	/// </summary>
	public Vector2? SceneSize { get; private set; }

	/// <summary>Whether the window is drawn with a mod's scene.</summary>
	public bool IsScene => Scene is not null;

	/// <summary>The scene made from its file and put in the window; false where it will not load, the window then built as declared.</summary>
	private bool MakeScene(CWindowScene declared, CGuiContext context)
	{
		_sceneContext = context;
		PackedScene? packed;
		try
		{
			packed = ResourceLoader.Load<PackedScene>(declared.Path, "PackedScene", ResourceLoader.CacheMode.Reuse);
		}
		catch (Exception e)
		{
			CDiagnostics.Problem($"interface: {declared.Window}'s scene '{declared.Scene}' could not be loaded: {e.Message}; the window is built as its .gui declares");
			return false;
		}
		if (packed?.Instantiate() is not { } root)
		{
			CDiagnostics.Problem($"interface: {declared.Window}'s scene '{declared.Scene}' could not be loaded; the window is built as its .gui declares");
			return false;
		}
		if (root is Control control)
		{
			control.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}
		Scene = root;
		if (root.HasMeta(SizeMeta) && root.GetMeta(SizeMeta).VariantType == Variant.Type.Vector2 && !((OpenHOI3.Content.Gui.CGuiWindowType)GuiType).FullScreen)
		{
			SceneSize = root.GetMeta(SizeMeta).AsVector2();
			Size = SceneSize.Value;
		}
		AddChild(root);
		Index(root);
		if (root.HasMethod("openhoi_ready"))
		{
			root.Call("openhoi_ready", this);
		}
		// The scene's own script runs while the interface is held - it reads nothing of the game, only what the engine has
		// written into its elements - and the elements it hosts are held with the rest of the interface.
		// Known to the hold while in the tree, each time it comes back to it - a list's row is taken out and put back as its
		// list lays out again - and let go as it leaves, set back as it was where it left held.
		TreeEntered += () =>
		{
			SceneWindows.Add(this);
			HoldScene(_interfaceHeld);
		};
		TreeExiting += () =>
		{
			SceneWindows.Remove(this);
			HoldScene(false);
		};
		// Shown while the interface is held - a screen opened at the top speed - it runs on from then.
		if (root is CanvasItem shown)
		{
			shown.VisibilityChanged += () =>
			{
				if (_interfaceHeld && !_sceneHeld && shown.IsVisibleInTree())
			{
					HoldScene(true);
				}
			};
		}
		if (root is Control && root.HasMethod(GoingMethod))
		{
			VisibilityChanged += SceneShownOrHidden;
			// Gone from the tree while its scene goes in the holder beside it: the scene taken back - once out of the tree, where
			// it may be given children - so that it goes or stays with its window, and the holder let go.
			TreeExited += BringSceneBack;
		}
		return true;
	}

	/// <summary>
	/// A scene's method asked as its window is hidden, answering how many seconds it would take to go; the scene is then held
	/// on the screen that long, in the window's place, taking no input, to go as it likes - with what it shows still its
	/// own, no picture of it - and put back in its window after (frontendlook.md, section 10).
	/// </summary>
	private const string GoingMethod = "openhoi_going";

	/// <summary>
	/// The windows drawn with scenes that are in the tree, which <see cref="HoldScenes"/> holds and lets go: a set, so that
	/// one coming and going is not a walk of every other's, and a window never put in the tree or freed is not kept.
	/// </summary>
	private static readonly HashSet<CGuiWindow> SceneWindows = new();

	private static bool _interfaceHeld;

	/// <summary>
	/// The interface held while hours run beside the frame, or let go (CSession): every scene's own script goes on running,
	/// so that what it draws moves on at every speed, while the engine's elements it hosts are held with the rest of the
	/// interface - a scene reads nothing of the game, only what the engine has written into its elements
	/// (frontendlook.md, section 10).
	/// </summary>
	public static void HoldScenes(bool held)
	{
		_interfaceHeld = held;
		foreach (CGuiWindow window in SceneWindows)
		{
			window.HoldScene(held);
		}
		if (held)
		{
			return;
		}
		// What scenes asked of the engine while the hours ran, done now that the game may be read, in its order.
		while (HeldCalls.Count > 0)
		{
			HeldCalls.Dequeue()();
		}
	}

	/// <summary>
	/// A scene's call that would open a screen or press a window's button - which reads the game - asked while the hours run
	/// beside the frame: kept, and done as the interface is let go (frontendlook.md, section 10). A scene's own script runs
	/// on through the hold, so a timer or a tween of its may ask at any moment.
	/// </summary>
	private static readonly Queue<Action> HeldCalls = new();

	/// <summary>What scenes asked during the hold forgotten: the game they asked of is going.</summary>
	public static void ForgetHeldCalls() => HeldCalls.Clear();

	/// <summary>The call done now, or kept for the hold's end while the interface is held; answers what it answers now.</summary>
	internal bool WhenFree(Func<bool> call)
	{
		if (!_interfaceHeld)
		{
			return call();
		}
		HeldCalls.Enqueue(() =>
		{
			if (IsInstanceValid(this))
			{
				call();
			}
		});
		return true;
	}

	/// <summary>Whether this window's scene was set to run on while the interface is held, to be set back as it is let go.</summary>
	private bool _sceneHeld;

	private void HoldScene(bool held)
	{
		if (Scene is not { } root || !IsInstanceValid(root))
		{
			return;
		}
		// Only a scene on the screen runs on: one not shown is held with the rest of the interface, as it draws nothing. Every
		// scene set again at each hold - a list's hundreds of lines, each node's mode passed down to all it holds - held the
		// frame the hours began in by some 80 ms with the production screen up.
		if (held && !IsVisibleInTree())
		{
			return;
		}
		if (!held && !_sceneHeld)
		{
			return;
		}
		_sceneHeld = held;
		root.ProcessMode = held ? ProcessModeEnum.Always : ProcessModeEnum.Inherit;
		foreach (Node node in _sceneNodes.Values)
		{
			if (IsInstanceValid(node) && node.HasMeta(HostMeta))
			{
				node.ProcessMode = held ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
			}
		}
	}

	/// <summary>What holds the scene on the screen while it goes; null while it is in its window.</summary>
	private Control? _goingHolder;

	/// <summary>The mouse filters of the scene's controls, kept while it goes.</summary>
	private readonly Dictionary<Control, MouseFilterEnum> _goingFilters = new();

	private void SceneShownOrHidden()
	{
		if (Visible)
		{
			BringSceneBack();
			return;
		}
		SceneGoing = 0f;
		// Put away quietly - a screen covered by a window of its own, as the production screen by its builders - it goes at
		// once: a scene taken out of its window to go carries every node it holds out and back, which for the production
		// screen's queue of hundreds of lines held the frame some 30 ms each way.
		if (MotionHeld)
		{
			return;
		}
		if (_goingHolder is not null || Scene is not Control scene || GetParent() is not Control parent
			|| !parent.IsVisibleInTree() || !IsInsideTree())
		{
			return;
		}
		float seconds = scene.Call(GoingMethod).AsSingle();
		SceneGoing = Math.Max(seconds, 0f);
		if (seconds <= 0f)
		{
			return;
		}
		var holder = new Control
		{
			Name = Name + "Going", MouseFilter = MouseFilterEnum.Ignore,
			Position = Position, Size = Size, Scale = Scale, PivotOffset = PivotOffset,
		};
		parent.AddChild(holder);
		parent.MoveChild(holder, GetIndex() + 1);
		scene.Reparent(holder, false);
		Quiet(scene);
		_goingHolder = holder;
		GetTree().CreateTimer(seconds).Timeout += () =>
		{
			if (IsInstanceValid(this) && _goingHolder == holder)
			{
				BringSceneBack();
			}
		};
	}

	/// <summary>
	/// Every control of the scene let the mouse through while it goes, as it was kept - those shown: a hidden one takes no
	/// mouse, nor anything under it, and the technology screen keeps thousands so.
	/// </summary>
	private void Quiet(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			if (child is CanvasItem { Visible: false })
			{
				continue;
			}
			if (child is Control control)
			{
				_goingFilters[control] = control.MouseFilter;
				control.MouseFilter = MouseFilterEnum.Ignore;
			}
			Quiet(child);
		}
	}

	/// <summary>Every control of the scene takes the mouse again as it did before it went.</summary>
	private void Unquiet()
	{
		foreach ((Control control, MouseFilterEnum filter) in _goingFilters)
		{
			if (IsInstanceValid(control))
			{
				control.MouseFilter = filter;
			}
		}
		_goingFilters.Clear();
	}

	/// <summary>Whether the window's scene is going with the window still shown (<see cref="GoInPlace"/>).</summary>
	public bool GoingInPlace { get; private set; }

	/// <summary>
	/// For what keeps a window up while its scene goes - a country screen's node: the scene asked to go with its window
	/// still shown, the mouse let through it, nothing of it moved; <see cref="EndGoingInPlace"/> hides the window once it has
	/// gone. A scene taken out of its window to go carries every node it holds out and back, which for the technology
	/// screen's trees, every folder's kept, held the frame half a second. How long it takes; nought where it does not go.
	/// </summary>
	public float GoInPlace()
	{
		if (GoingInPlace)
		{
			return SceneGoing;
		}
		// A declared window goes by its own surface (uilanguage.md, section 14), in place always.
		if (OwnSurface is not null)
		{
			SceneGoing = GoDeclared();
			GoingInPlace = SceneGoing > 0f;
			if (GoingInPlace)
			{
				TellSurface();                              // the window it stands in, which may show by it
			}
			return SceneGoing;
		}
		if (Scene is not Control scene || !scene.HasMethod(GoingMethod) || !IsVisibleInTree())
		{
			return 0f;
		}
		float seconds = scene.Call(GoingMethod).AsSingle();
		SceneGoing = Math.Max(seconds, 0f);
		if (seconds <= 0f)
		{
			return 0f;
		}
		GoingInPlace = true;
		Quiet(scene);
		return SceneGoing;
	}

	/// <summary>
	/// The window hidden, after its scene's going where a mod's scene draws it and goes by itself - shown still and the
	/// mouse let through it while it goes (frontendlook.md, section 10); else at once. Shown again meanwhile, it stays.
	/// </summary>
	public void HideGoing()
	{
		if (!Visible || GoingInPlace)
		{
			return;
		}
		float going = GoInPlace();
		if (going <= 0f || !IsInsideTree())
		{
			Visible = false;
			return;
		}
		// Counted, so that a going called off and begun again is ended by its own timer, not the first's.
		int mine = ++_goings;
		GetTree().CreateTimer(going + 0.02f).Timeout += () =>
		{
			if (IsInstanceValid(this) && GoingInPlace && _goings == mine)
			{
				EndGoingInPlace();
			}
		};
	}

	/// <summary>How many goings <see cref="HideGoing"/> has begun: a timer ends only the last.</summary>
	private int _goings;

	/// <summary>Shown, a going under way called off first so that it is not hidden when that ends.</summary>
	public void ShowAgain()
	{
		if (GoingInPlace)
		{
			GoingInPlace = false;
			OwnSurface?.StayAgain();
			Unquiet();
			Visible = false;
		}
		Visible = true;
	}

	/// <summary>Whether it is up and not on its way out.</summary>
	public bool IsUp => Visible && !GoingInPlace;

	/// <summary>The scene's going in its window over: the window hidden, quietly - or shown again, by whoever shows it next.</summary>
	public void EndGoingInPlace()
	{
		if (!GoingInPlace)
		{
			return;
		}
		GoingInPlace = false;
		Unquiet();
		ShowQuietly(false);
		OwnSurface?.StayAgain();
	}

	/// <summary>
	/// Where a scene draws its window on the screen, told by the scene where the engine cannot know: what a declared
	/// window that stands beside it measures from, <c>window:name</c> (uilanguage.md, section 11.2).
	/// </summary>
	public void TellDrawnAt(string name, Rect2 rect)
	{
		_sceneContext?.TellDrawnAt(name, rect);
	}

	/// <summary>For a mod's scene: where a window is drawn on the screen, by its name or the one it is known as; an empty rectangle where none is.</summary>
	public Rect2 DrawnAtOf(string name)
	{
		return _sceneContext is { } context && context.DrawnAt.TryGetValue(name, out Rect2 rect) ? rect : new Rect2();
	}

	private void BringSceneBack()
	{
		if (_goingHolder is not { } holder)
		{
			return;
		}
		_goingHolder = null;
		Unquiet();
		if (Scene is Control scene && IsInstanceValid(scene))
		{
			scene.Reparent(this, false);
			MoveChild(scene, 0);
			scene.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		}
		if (IsInstanceValid(holder))
		{
			holder.QueueFree();
		}
	}

	/// <summary>Every named node of the scene by its name, the first of a name kept.</summary>
	private void Index(Node node)
	{
		foreach (Node child in node.GetChildren())
		{
			_sceneNodes.TryAdd(child.Name, child);
			// Words given as a localisation key are the mod's localisation's, as a .gui file's are.
			if (child is Button { Text.Length: > 0 } button && Localised(button.Text) is { } buttonText)
			{
				button.Text = buttonText;
			}
			else if (child is Label { Text.Length: > 0 } label && Localised(label.Text) is { } labelText)
			{
				label.Text = labelText;
			}
			Index(child);
		}
	}

	private string? Localised(string key) => _sceneContext?.Localisation.Find(key);

	/// <summary>For a scene's script: the localisation's words for a key, or the key itself where it has none.</summary>
	public string Localise(string key) => Localised(key) ?? key;

	/// <summary>
	/// For a scene's script: a file of the game by its path relative to a layer, as a mod names its files - the frontmost
	/// layer's that has it, the mod's own first - on disk, for a font, a picture or a sound to load.
	/// </summary>
	public string ModFile(string gameRelative) => _sceneContext?.Directories?.Resolve(gameRelative) ?? gameRelative;

	/// <summary>
	/// For a scene's script: how bright the front end's lightning is this frame, nought to one - nought where the front end
	/// has no scene of lightning - so a scene can catch it as the menu's buttons do.
	/// </summary>
	public float Flash() => FrontEnd.CMenuScene.CurrentFlash;

	/// <summary>
	/// Where a picture of so many pixels lies on the screen as the main menu's scene draws its layers now - covering the
	/// screen, pushed and lifted with them - in the viewport's coordinates with its canvas, as a node's
	/// <c>get_global_transform_with_canvas()</c> gives them; an empty rectangle where no scene is shown. So that a scene can
	/// lay what it draws over a layer's picture.
	/// </summary>
	public Rect2 MenuSceneCover(Vector2 picture) => FrontEnd.CMenuScene.Cover(picture) ?? new Rect2();

	/// <summary>
	/// Words written into the element of that name, in a window of either kind: a declared text box's or button's, or a
	/// scene's label's or button's. Nothing where the window has none of the name.
	/// </summary>
	public void SetText(string name, string text)
	{
		if (_textBoxes.GetValueOrDefault(name) is { } box)
		{
			box.Text = text;
		}
		else if (_buttons.GetValueOrDefault(name) is { } button)
		{
			button.SetText(text);
		}
		else if (FindSceneNode(name) is Label label)
		{
			label.Text = text;
		}
		else if (FindSceneNode(name) is Button sceneButton)
		{
			sceneButton.Text = text;
		}
	}

	/// <summary>The words of the element of that name, in a window of either kind, or null.</summary>
	public string? GetText(string name)
	{
		if (_textBoxes.GetValueOrDefault(name) is { } box)
		{
			return box.Text;
		}
		if (_buttons.GetValueOrDefault(name) is { } button)
		{
			return button.CaptionText;
		}
		return FindSceneNode(name) switch
		{
			Label label => label.Text,
			Button sceneButton => sceneButton.Text,
			_ => null,
		};
	}

	/// <summary>
	/// A country's flag given to the element of that name: a declared shield's key or icon draws it as its sprite does, a
	/// scene's picture shows the flag's file as it is.
	/// </summary>
	public void SetFlag(string name, Sim.Countries.CCountry country)
	{
		_buttons.GetValueOrDefault(name)?.SetCountry(country);
		_icons.GetValueOrDefault(name)?.SetCountry(country);
		if (FindSceneNode(name) is TextureRect picture && _sceneContext?.Shields.Flag(country) is { } flag)
		{
			picture.Texture = flag;
		}
	}

	/// <summary>A scene's node of that name shown or hidden; nothing in a window of its declaration.</summary>
	public void SetShown(string name, bool shown)
	{
		if (FindSceneNode(name) is CanvasItem item)
		{
			item.Visible = shown;
		}
	}

	/// <summary>
	/// For a scene's script: where the map's camera stands and how near - its centre's x and y in the map's pixels and its
	/// zoom - so a scene can move with the map; zero where no map is shown. The camera only, never the game.
	/// </summary>
	public Vector3 MapCamera()
	{
		if (Map.CMapView.Shown is not { } view || !GodotObject.IsInstanceValid(view))
		{
			return Vector3.Zero;
		}
		(Vector2 centre, float zoom) = view.View;
		return new Vector3(centre.X, centre.Y, zoom);
	}

	/// <summary>
	/// For a scene's script drawing a native page's window: an action handed to the page's Lua, <c>Act(action, value,
	/// player)</c>, done where the game may be read - what it orders is the player's order (nativepages.md, section 7).
	/// </summary>
	public void PageAct(string action, Variant value)
	{
		string text = value.VariantType switch
		{
			Variant.Type.Nil => "",
			Variant.Type.Bool => value.AsBool() ? "1" : "0",
			Variant.Type.Float => value.AsDouble().ToString(System.Globalization.CultureInfo.InvariantCulture),
			_ => value.ToString(),
		};
		PageActed?.Invoke(action, text);
	}

	/// <summary>Raised by <see cref="PageAct"/>: the native pages hear it for the page whose window this is.</summary>
	public event Action<string, string>? PageActed;

	/// <summary>
	/// A key of a declared window asks it to shut (<c>close = yes</c>, uilanguage.md, section 13.5): as its screen shuts it, where
	/// the screen says how (<see cref="CloseAsked"/>), else it goes by itself.
	/// </summary>
	public void AskToClose()
	{
		if (CloseAsked is { } asked)
		{
			asked();
		}
		else
		{
			HideGoing();
		}
	}

	/// <summary>How the window's screen shuts it, where its files give it no key for that.</summary>
	public event Action? CloseAsked;

	/// <summary>
	/// For a scene's script: a country screen opened by its name - <c>production</c>, <c>technology</c>, <c>diplomacy</c>,
	/// <c>politics</c>, <c>intelligence</c>, <c>theatres</c> - as its tab opens it; nothing where it is open already.
	/// Answers whether there is such a screen.
	/// </summary>
	public bool OpenScreen(string name) => _sceneContext?.OpenScreen is { } open && WhenFree(() => open(name));

	/// <summary>
	/// For a scene's script: a country screen - a mod's own too (nativepages.md, section 8) - opened, or shut where it is
	/// open, by its name, as its tab does: the other screens shut as it opens.
	/// </summary>
	public bool ToggleScreen(string name) => _sceneContext?.ToggleScreen is { } toggle && WhenFree(() => toggle(name));

	/// <summary>For a scene's script: whether a country screen - a mod's own too - is open, by its name: a tab lit for it.</summary>
	public bool ScreenOpen(string name) => _sceneContext?.ScreenOpen?.Invoke(name) == true;

	/// <summary>
	/// For a scene's script: the tag of the country the open country screen is about - the diplomacy's or the
	/// intelligence's chosen country - else empty: what a page docked in that screen shows of it (nativepages.md, section 7).
	/// </summary>
	public string ChosenCountry() => _sceneContext?.ChosenCountry?.Invoke() ?? "";

	/// <summary>For a scene's script: whether a native page's window is up, by the page's name - a tab lit for it.</summary>
	public bool PageOpen(string name) => _sceneContext?.PageOpen?.Invoke(name) == true;

	/// <summary>For a scene's script: a native page's window opened, or shut where it is up, by the page's name.</summary>
	public bool TogglePage(string name) => _sceneContext?.TogglePage is { } toggle && WhenFree(() => toggle(name));

	/// <summary>
	/// The scene handed what its native page gathered, as the page's JSON reads (nativepages.md, section 7): its root's
	/// <c>openhoi_page(data)</c>, where it has one.
	/// </summary>
	public void HandPage(string json)
	{
		if (Scene is not { } root || !root.HasMethod(PageMethod))
		{
			return;
		}
		Variant data = Json.ParseString(json);
		root.Call(PageMethod, data);
	}

	private static readonly StringName PageMethod = "openhoi_page";

	/// <summary>
	/// For a scene's script: how much the player lets the interface sway and lean with the camera, 0 to 1 - a scene that
	/// moves with the map multiplies its motion by it (<see cref="CInterfaceMotion"/>).
	/// </summary>
	public float InterfaceSway() => CInterfaceMotion.Sway;

	/// <summary>
	/// For a scene's script: what the window says in the game's tooltip while the mouse is over it - the scene sets it for
	/// whatever of its own drawing is under the mouse, an empty text for none. Colour escapes and new lines as in any
	/// tooltip (nativepages.md, section 7).
	/// </summary>
	public void SetTip(string text)
	{
		_sceneTip = text ?? "";
		Tooltip ??= () => new Interface.Tooltips.CTooltip { Text = _sceneTip };
	}

	private string _sceneTip = "";

	/// <summary>
	/// For a scene's script: a picture of the game's or the mod's by its path under the game (<c>gfx/...</c>), read as every
	/// texture of the game is, any of its formats, and kept; null where there is none (nativepages.md, section 7).
	/// </summary>
	public Texture2D? GamePicture(string gameRelative) => _sceneContext?.Textures.LoadFromGamePath(gameRelative);

	/// <summary>For a scene's script: a sound of the game's sound file played by its name, as a key's click is.</summary>
	public void PlaySound(string name) => _sceneContext?.Sounds?.Play(name);

	/// <summary>
	/// For a scene's script: the player's sound effects volume, as decibels, for a sound it plays itself from a file of the
	/// mod's (<see cref="ModFile"/>) - silence where effects are off.
	/// </summary>
	public float EffectsVolumeDb() => _sceneContext?.Sounds?.VolumeDb() ?? 0f;

	/// <summary>
	/// The scene's node that hosts the declared element of that name, and whether it is hosted bare: a node of the name with
	/// the meta <c>openhoi_element</c> - true to have the element drawn as declared, "bare" to have it built but not drawn,
	/// its face the scene's own, what it does, says and holds still the engine's. Null where the scene does not host it.
	/// </summary>
	private (Node Node, bool Bare)? Host(string name)
	{
		if (FindSceneNode(name) is not { } node || !node.HasMeta(HostMeta))
		{
			return null;
		}
		Variant meta = node.GetMeta(HostMeta);
		if (meta.VariantType == Variant.Type.String)
		{
			return string.Equals(meta.AsString(), "bare", StringComparison.OrdinalIgnoreCase) ? (node, true) : (node, false);
		}
		return meta.VariantType == Variant.Type.Bool && !meta.AsBool() ? null : (node, false);
	}

	private const string HostMeta = "openhoi_element";

	/// <summary>A host's meta asking the edit box it shows to draw no picture of its own (frontendlook.md, section 10).</summary>
	private const string PictureMeta = "openhoi_picture";

	/// <summary>A host's meta giving what it holds a size of its own (a <c>Vector2</c>).</summary>
	private const string SizeMeta = "openhoi_size";

	/// <summary>A host's meta naming the side a box of overlapping elements it holds is laid from: left, right or centre.</summary>
	private const string FormatMeta = "openhoi_format";

	/// <summary>A host's meta asking a list box it holds for its bar built bare ("bare").</summary>
	private const string BarMeta = "openhoi_bar";

	private readonly Dictionary<Control, CSceneState> _states = new();

	/// <summary>How many answers there may be before the gone elements' are looked for again.</summary>
	private int _statesSweptAt = 64;

	/// <summary>The answers about elements freed let go, and the next look put at twice as many as are left.</summary>
	private void SweepStates()
	{
		List<Control>? gone = null;
		foreach (Control element in _states.Keys)
		{
			if (!IsInstanceValid(element) || element.IsQueuedForDeletion())
			{
				(gone ??= new List<Control>()).Add(element);
			}
		}
		foreach (Control element in gone ?? (IEnumerable<Control>)Array.Empty<Control>())
		{
			_states[element].Answer.Dispose();
			_states.Remove(element);
		}
		_statesSweptAt = Math.Max(64, _states.Count * 2);
	}
	private static readonly Godot.Collections.Dictionary NotFound = new() { ["found"] = false };

	/// <summary>
	/// For a scene's script: what the declared element of that name shows and how it stands, for a scene drawing the face of
	/// one it hosts bare - <c>found</c>, <c>shown</c>, and as the element has them <c>text</c>, <c>frame</c>,
	/// <c>disabled</c>, <c>chosen</c>, <c>checked</c>, <c>hovered</c>, <c>held</c>; a slider's <c>value</c>, where it
	/// stands as a share of its range, nought to one. Only <c>found</c>, false, where the
	/// window has no element of the name.
	/// </summary>
	public Godot.Collections.Dictionary State(string name) =>
		StateOf(_buttons.GetValueOrDefault(name) as Control ?? _textBoxes.GetValueOrDefault(name)
			?? _icons.GetValueOrDefault(name) as Control ?? _windows.GetValueOrDefault(name));

	/// <summary>
	/// For a scene's script: <see cref="State"/> of an element of the engine's the script holds itself rather than names -
	/// one the engine lays beside the window, such as the lobby's shields under its node <c>Shields</c>.
	/// </summary>
	public Godot.Collections.Dictionary StateOf(Node? node)
	{
		Control? element = node as CGuiObject;
		if (element is null)
		{
			return NotFound;
		}
		// One answer kept for each element, and only what changed written into it: a scene asks every frame, and a new
		// dictionary for each question - or each key and text written again - had the collector stop the frames every few
		// seconds (Godot tracks every string it is handed as a value of its own).
		if (!_states.TryGetValue(element, out CSceneState? state))
		{
			// The elements a scene asked about that are gone let go now and then - a lobby's shields made again for each
			// bookmark, a list's rows - each answer holding pictures, for as long as the window lives.
			if (_states.Count >= _statesSweptAt)
			{
				SweepStates();
			}
			state = new CSceneState();
			state.Answer[KeyFound] = true;
			_states[element] = state;
		}
		Godot.Collections.Dictionary answer = state.Answer;
		state.Bool(KeyShown, ref state.Shown, element.IsVisibleInTree());
		switch (element)
		{
			case CGuiButton button:
				state.Text(KeyText, button.CaptionText);
				if (!state.Filled || state.Frame != button.Frame)
				{
					state.Frame = button.Frame;
					answer[KeyFrame] = button.Frame;
				}
				state.Bool(KeyDisabled, ref state.Disabled, button.Disabled);
				state.Bool(KeyChosen, ref state.Chosen, button.Chosen);
				state.Bool(KeyChecked, ref state.Checked, button.Checked);
				state.Bool(KeyHovered, ref state.Hovered, button.Hovered);
				state.Bool(KeyHeld, ref state.Held, button.Held);
				ShowCountry(state, answer, button.Country);
				// Again where a screen gives it another picture: the battle plans' option keys take each tool's.
				if (button.Picture is { } picture && (!state.Filled || !ReferenceEquals(state.Picture, picture)))
				{
					state.Picture = picture;
					answer[KeyPicture] = picture;
					answer[KeyFrames] = button.FrameCount;
				}
				break;
			case CGuiTextBox box:
				state.Text(KeyText, box.Text);
				break;
			case CGuiIcon icon:
				// An icon: its frame, and the country whose flag it shows, with the flag's picture.
				if (!state.Filled || state.Frame != icon.Frame)
				{
					state.Frame = icon.Frame;
					answer[KeyFrame] = icon.Frame;
				}
				// Greyed by its screen: the Strategic Effects window's rows a country does not have.
				state.Bool(KeyDisabled, ref state.Disabled, icon.Look == EButtonLook.Disabled);
				ShowCountry(state, answer, icon.Country);
				// A bar's share, nought to one.
				if (icon.Progress is { } progress)
				{
					float filled = progress / 100f;
					if (!state.Filled || Math.Abs(state.Share - filled) > 1e-5f)
					{
						state.Share = filled;
						answer[KeyValue] = filled;
					}
				}
				// The picture it shows - a screen's own, an event's photograph - for a scene drawing its face itself.
				if (!state.Filled || !ReferenceEquals(state.Picture, icon.ShownPicture))
				{
					state.Picture = icon.ShownPicture;
					answer[KeyPicture] = icon.ShownPicture!;
				}
				// The colour the screen tints it with - a bar's fill, else the icon's own tint - and a pie chart's slices,
				// each [whole percent, colour], from three o'clock against the clock.
				Color tint = icon.BarColour ?? new Color(icon.Modulate, 1f);
				if (!state.Filled || state.Tint != tint)
				{
					state.Tint = tint;
					answer[KeyColour] = tint;
				}
				if (!state.Filled || !ReferenceEquals(state.Slices, icon.Slices))
				{
					state.Slices = icon.Slices;
					var slices = new Godot.Collections.Array();
					foreach ((int percent, Color colour) in icon.Slices)
					{
						slices.Add(new Godot.Collections.Array { percent, colour });
					}
					answer[KeySlices] = slices;
				}
				// A line chart's lines, each [heights nought to one, colour], where a screen gave them for the scene.
				if (icon.Lines is { } lines && !ReferenceEquals(state.Lines, lines))
				{
					state.Lines = lines;
					var made = new Godot.Collections.Array();
					foreach ((System.Collections.Generic.IReadOnlyList<int> heights, Color colour) in lines)
					{
						var points = new float[heights.Count];
						for (int point = 0; point < heights.Count; point++)
						{
							points[point] = heights[point] / 100f;
						}
						made.Add(new Godot.Collections.Array { points, colour });
					}
					answer[KeyLines] = made;
				}
				break;
			case CGuiListBox list:
				// A list: how far it is scrolled, nought to one, the share of it in view, and whether it scrolls at all.
				float scrolled = list.ScrollShare;
				if (!state.Filled || Math.Abs(state.Share - scrolled) > 1e-5f)
				{
					state.Share = scrolled;
					answer[KeyValue] = scrolled;
				}
				float view = list.ViewShare;
				if (!state.Filled || Math.Abs(state.View - view) > 1e-5f)
				{
					state.View = view;
					answer[KeyView] = view;
				}
				state.Bool(KeyScrolls, ref state.Scrolls, list.Scrolls);
				break;
			case CGuiScrollbar bar:
				// A slider: where it stands, as a share of its range, whether it is held or under the pointer, and locked.
				float share = bar.Share;
				if (!state.Filled || Math.Abs(state.Share - share) > 1e-5f)
				{
					state.Share = share;
					answer[KeyValue] = share;
				}
				state.Bool(KeyHeld, ref state.Held, bar.Held);
				state.Bool(KeyHovered, ref state.Hovered, bar.IsVisibleInTree()
					&& bar.GetGlobalRect().HasPoint(bar.GetGlobalMousePosition()));
				state.Bool(KeyDisabled, ref state.Disabled, bar.Locked);
				break;
		}
		state.Filled = true;
		return answer;
	}

	/// <summary>The country an element shows, and its flag's picture, written into its answer when it changes.</summary>
	private void ShowCountry(CSceneState state, Godot.Collections.Dictionary answer, Sim.Countries.CCountry? shown)
	{
		if (state.Filled && ReferenceEquals(state.Country, shown))
		{
			return;
		}
		state.Country = shown;
		if (shown is { } country && _sceneContext?.Shields.Flag(country) is { } flag)
		{
			answer[KeyCountry] = country.Tag.ToString();
			answer[KeyFlag] = flag;
		}
		else
		{
			answer.Remove(KeyCountry);
			answer.Remove(KeyFlag);
		}
	}

	/// <summary>A scene's answer about one element (<see cref="StateOf"/>), and what it last held, to write only what changed.</summary>
	private sealed class CSceneState
	{
		public readonly Godot.Collections.Dictionary Answer = new();
		public bool Filled;
		public bool Shown;
		public bool Disabled;
		public bool Chosen;
		public bool Checked;
		public bool Hovered;
		public bool Held;
		public int Frame;
		public float Share;
		public float View;
		public bool Scrolls;
		public string? Words;
		public Sim.Countries.CCountry? Country;
		public Color Tint;
		public object? Slices;
		public object? Lines;
		public object? Picture;

		public void Bool(Variant key, ref bool held, bool now)
		{
			if (!Filled || held != now)
			{
				held = now;
				Answer[key] = now;
			}
		}

		public void Text(Variant key, string now)
		{
			if (!Filled || !string.Equals(Words, now, StringComparison.Ordinal))
			{
				Words = now;
				Answer[key] = now;
			}
		}
	}

	// The answer's keys, each made once.
	private static readonly Variant KeyFound = "found";
	private static readonly Variant KeyShown = "shown";
	private static readonly Variant KeyText = "text";
	private static readonly Variant KeyFrame = "frame";
	private static readonly Variant KeyDisabled = "disabled";
	private static readonly Variant KeyChosen = "chosen";
	private static readonly Variant KeyChecked = "checked";
	private static readonly Variant KeyHovered = "hovered";
	private static readonly Variant KeyValue = "value";
	private static readonly Variant KeyView = "view";
	private static readonly Variant KeyScrolls = "scrolls";
	private static readonly Variant KeyHeld = "held";
	private static readonly Variant KeyCountry = "country";
	private static readonly Variant KeyFlag = "flag";
	private static readonly Variant KeyPicture = "picture";
	private static readonly Variant KeyFrames = "frames";
	private static readonly Variant KeyColour = "colour";
	private static readonly Variant KeySlices = "slices";
	private static readonly Variant KeyLines = "lines";

	/// <summary>A node of the window's scene by its name, or null - in a window of its declaration, always null.</summary>
	public Node? FindSceneNode(string name) => _sceneNodes.GetValueOrDefault(name);

	/// <summary>
	/// A control of the window's scene by its node's name, anywhere in it - a place the scene keeps for something the
	/// engine puts in it, a docked page's window (nativepages.md, section 7); null where there is none.
	/// </summary>
	public Control? FindSceneControl(string name) => Scene?.FindChild(name, true, false) as Control;

	/// <summary>
	/// An element a screen makes beside the window's declared ones, put in the window at the place the files name: in a
	/// window drawn with a scene that hosts that place - a node of the place's name with the meta <c>openhoi_element</c> -
	/// into that node, bare where it is hosted bare, so the scene lays it out and may draw its face; else in the window
	/// itself, as ever (frontendlook.md, section 10).
	/// </summary>
	/// <para>In a window a mod declares in the interface language, a child of the declared <c>place</c> of that name
	/// (uilanguage.md, section 11.4); <paramref name="offset"/> is then how far from that place's point it stands, in the
	/// files' pixels, where the screen measures from one. A screen still puts it where the files say, for any other window.</para>
	/// <para>A window put there is told where, by the fact <c>stands_at</c>: one date is larger than two side by side.</para>
	public void AddBeside(Control element, string place, Vector2? offset = null)
	{
		(element as CGuiWindow)?.Publish("stands_at", place);
		if ((OwnSurface ?? LaidBy)?.PutAtPlace(element, this, place, offset) == true)
		{
			return;
		}
		if (Scene is not null && Host(place) is { } host)
		{
			host.Node.AddChild(element);
			if (host.Bare)
			{
				element.Modulate = new Color(1f, 1f, 1f, 0f);
				CGuiObject.MarkBare(element);
			}
			return;
		}
		AddChild(element);
	}

	/// <summary>Whether the window's scene goes by itself as the window is hidden (<c>openhoi_going</c>).</summary>
	/// <para>Or a declared window's surface, where it declares a <c>leave</c> (uilanguage.md, section 14).</para>
	public bool SceneGoes => OwnSurface is { } surface ? surface.HasLeave : Scene is Control scene && scene.HasMethod(GoingMethod);

	/// <summary>How long the scene said it takes to go, the last time the window was hidden; nought where it did not go.</summary>
	public float SceneGoing { get; private set; }

	/// <summary>
	/// What pressing the button of that name does, in a window of either kind: the declared button's press, or a scene's
	/// button's - any Godot button - and what <see cref="Press"/> of that name does. False where the window has neither.
	/// </summary>
	public bool OnPressed(string name, Action pressed)
	{
		if (TryFindButton(name) is { } button)
		{
			button.Pressed += pressed;
			return true;
		}
		if (Scene is null)
		{
			return false;
		}
		_scenePressed[name] = _scenePressed.TryGetValue(name, out Action? before) ? before + pressed : pressed;
		if (FindSceneNode(name) is BaseButton sceneButton)
		{
			sceneButton.Pressed += pressed;
		}
		return true;
	}

	/// <summary>
	/// For a scene's script: what the engine does for the button of that name, as if it were pressed - a scene may draw it
	/// any way it likes, or not as a button at all. Nothing where the engine binds nothing to the name.
	/// </summary>
	public void Press(string name)
	{
		if (_scenePressed.TryGetValue(name, out Action? pressed))
		{
			WhenFree(() =>
			{
				pressed();
				return true;
			});
		}
	}
}
