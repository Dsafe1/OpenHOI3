using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Windows;
using OpenHOI3.Gfx;

namespace OpenHOI3.Gui;

/// <summary>
/// The interface on screen as a page inspects it (<c>docs/mechanics/modwindows.md</c>, section 6.9): which of the
/// elements the interface files made are under the mouse, and an element's text drawn in another font. Everything it
/// reads and changes is the screen's - Godot's nodes, on the main thread - and nothing of the game's, so a page asks it
/// as it draws, also while hours run beside the frame.
///
/// **Under the mouse** is every element shown whose box holds the mouse, from the furthest back to the frontmost as
/// drawn - not only the one that takes the mouse, which is marked: a text box lets the mouse through to the button
/// under it, and is still what the words on screen are. While the mouse is over a window of the drawing library the
/// last answer is kept, so that it does not follow the mouse across the interface on its way to the page.
///
/// **A change of font** is the element's own and nothing else's: no order, not saved, and the element made again - its
/// window closed and opened - is in its file's font. Text boxes of either kind and the words of a button are changed;
/// a scrollbar's end buttons, the counters and the map's texts are not elements of this kind.
/// </summary>
public sealed class CInterfaceInspector : IInterfaceInspector
{
	private readonly Node _root;
	private readonly CGuiFonts _fonts;

	/// <summary>The number given to each element asked about, by its node's own; kept while the session lives.</summary>
	private readonly Dictionary<ulong, int> _ids = new();
	private readonly Dictionary<int, ulong> _nodes = new();
	private int _next = 1;

	/// <summary>The elements given another font than their file's, by number.</summary>
	private readonly HashSet<int> _changed = new();

	private CInterfaceUnderMouse _last = new(false, Array.Empty<CInterfaceElement>());
	private ulong _lastFrame = ulong.MaxValue;

	private bool _picking;
	private bool _swallowRelease;
	private int? _picked;

	/// <param name="root">What holds every element of the session's interface.</param>
	/// <param name="fonts">The fonts the interface files declare, which a font is found among by name.</param>
	public CInterfaceInspector(Node root, CGuiFonts fonts)
	{
		_root = root;
		_fonts = fonts;
	}

	/// <summary>Whether the mouse is over something that is no part of the interface files: a window of the drawing library.</summary>
	public Func<bool> MouseElsewhere { get; set; } = () => false;

	public CInterfaceUnderMouse UnderMouse()
	{
		// Asked several times a frame by a page that draws a list and a label: walked once.
		ulong frame = Engine.GetProcessFrames();
		if (frame == _lastFrame)
		{
			return _last;
		}
		_lastFrame = frame;
		if (MouseElsewhere())
		{
			_last = _last with { Held = true, Elements = _last.Elements.Select(Refreshed).OfType<CInterfaceElement>().ToList() };
			return _last;
		}
		CGuiObject? taking = TakingMouse();
		_last = new CInterfaceUnderMouse(false, Under().Select(element => Describe(element, taking)).ToList());
		return _last;
	}

	/// <summary>
	/// An element held, as it stands now - its font and its words, which a page may have just changed - but taking the
	/// mouse as it did when the mouse was last over it; null where it is gone.
	/// </summary>
	private CInterfaceElement? Refreshed(CInterfaceElement element) =>
		Element(element.Id) is { } now ? now with { TakesMouse = element.TakesMouse } : null;

	public CInterfaceElement? Element(int id) => Node(id) is { } element ? Describe(element, TakingMouse()) : null;

	public IReadOnlyList<CInterfaceFont> Fonts() => _fonts.Declared();

	public int SetFont(int id, string font, bool everyOfName)
	{
		if (_fonts.Find(font) is not { } found)
		{
			return -1;
		}
		if (Node(id) is not { } element)
		{
			return 0;
		}
		var targets = new List<CGuiObject> { element };
		if (everyOfName)
		{
			string name = element.GuiType.Name;
			targets.AddRange(All().Where(other => other != element
				&& string.Equals(other.GuiType.Name, name, StringComparison.OrdinalIgnoreCase)));
		}
		int changed = 0;
		foreach (CGuiObject target in targets)
		{
			if (Change(target, found))
			{
				changed++;
			}
		}
		return changed;
	}

	public int Restore()
	{
		int restored = 0;
		foreach (int id in _changed.ToList())
		{
			if (Node(id) is { } element && _fonts.Find(DeclaredFont(element)) is { } declared && Change(element, declared))
			{
				restored++;
			}
		}
		_changed.Clear();
		return restored;
	}

	public int Changed => _changed.Count(id => Node(id) is not null);

	public void StartPick()
	{
		_picking = true;
		_picked = null;
	}

	public void CancelPick() => _picking = false;

	public bool Picking => _picking;

	public int? TakePicked()
	{
		int? picked = _picked;
		_picked = null;
		return picked;
	}

	/// <summary>
	/// An event seen before anything of the game's, while a picking is under way: a press of the left button picks the
	/// element under the mouse and goes no further, nor does its release; the right button or Escape gives the picking
	/// up. Answers whether the event was taken. Not asked while the mouse is over a page, which keeps its own clicks.
	/// </summary>
	public bool TakePick(InputEvent @event)
	{
		if (_swallowRelease && @event is InputEventMouseButton { Pressed: false, ButtonIndex: MouseButton.Left })
		{
			_swallowRelease = false;
			return true;
		}
		if (!_picking)
		{
			return false;
		}
		switch (@event)
		{
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }:
				_picking = false;
				_swallowRelease = true;
				_lastFrame = ulong.MaxValue;
				CGuiObject? taking = TakingMouse();
				List<CInterfaceElement> under = Under().Select(element => Describe(element, taking)).ToList();
				_picked = Best(under)?.Id;
				return true;
			case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Right }:
			case InputEventKey { Pressed: true, Keycode: Key.Escape }:
				_picking = false;
				return true;
			default:
				return false;
		}
	}

	/// <summary>
	/// The one element a pick takes of what is under the mouse: the frontmost that draws text in a font, which is what
	/// the page is for; else the one that takes the mouse; else the frontmost.
	/// </summary>
	public static CInterfaceElement? Best(IReadOnlyList<CInterfaceElement> under)
	{
		return under.LastOrDefault(element => element.HasFont)
			?? under.FirstOrDefault(element => element.TakesMouse)
			?? under.LastOrDefault();
	}

	/// <summary>Every element shown whose box holds the mouse, the furthest back first.</summary>
	private List<CGuiObject> Under()
	{
		var found = new List<CGuiObject>();
		Walk(_root, found, underMouseOnly: true);
		return Ordered(found);
	}

	/// <summary>Every element shown, in the order they are drawn.</summary>
	private List<CGuiObject> All()
	{
		var found = new List<CGuiObject>();
		Walk(_root, found, underMouseOnly: false);
		return found;
	}

	/// <summary>Where the last event of the mouse was, in the viewport's terms; none until one came.</summary>
	private Vector2? _mouse;

	/// <summary>
	/// An event seen before anything of the game's: an event of the mouse's says where it is. The mouse is taken from
	/// the events and not from the system, which in a run a script drives are not the same - a scripted click moves no
	/// pointer - and in play are.
	/// </summary>
	public void NoteMouse(InputEvent @event)
	{
		if (@event is InputEventMouse mouse)
		{
			_mouse = mouse.Position;
		}
	}

	/// <summary>Whether the element's box holds the mouse, in the terms of the canvas it is drawn on.</summary>
	private bool HoldsMouse(CGuiObject element)
	{
		Vector2 at = _mouse is { } seen ? element.GetCanvasTransform().AffineInverse() * seen : element.GetGlobalMousePosition();
		return element.GetGlobalRect().HasPoint(at);
	}

	private void Walk(Node node, List<CGuiObject> into, bool underMouseOnly)
	{
		if (node is CanvasItem { Visible: false })
		{
			return;
		}
		// An element made by no declaration - placed by nothing - is not one of the files'.
		if (node is CGuiObject { GuiType: not null } element && (!underMouseOnly || HoldsMouse(element)))
		{
			into.Add(element);
		}
		foreach (Node child in node.GetChildren())
		{
			Walk(child, into, underMouseOnly);
		}
	}

	/// <summary>
	/// The elements in the order they are drawn: by their canvas layer, and within one by the tree's order - a parent
	/// before what it holds, and a later sibling over an earlier.
	/// </summary>
	private static List<CGuiObject> Ordered(List<CGuiObject> elements)
	{
		return elements
			.Select((element, index) => (element, index, layer: element.GetCanvasLayerNode()?.Layer ?? 0))
			.OrderBy(entry => entry.layer)
			.ThenBy(entry => entry.index)
			.Select(entry => entry.element)
			.ToList();
	}

	/// <summary>The element that takes the mouse here: what Godot's interface sends a click to, or what holds that.</summary>
	private CGuiObject? TakingMouse()
	{
		for (Node? node = _root.GetViewport()?.GuiGetHoveredControl(); node is not null; node = node.GetParent())
		{
			if (node is CGuiObject { GuiType: not null } element)
			{
				return element;
			}
		}
		return null;
	}

	private int Id(CGuiObject element)
	{
		ulong instance = element.GetInstanceId();
		if (!_ids.TryGetValue(instance, out int id))
		{
			id = _next++;
			_ids[instance] = id;
			_nodes[id] = instance;
		}
		return id;
	}

	private CGuiObject? Node(int id)
	{
		if (!_nodes.TryGetValue(id, out ulong instance))
		{
			return null;
		}
		return GodotObject.InstanceFromId(instance) is CGuiObject element && GodotObject.IsInstanceValid(element)
			&& element.IsInsideTree() ? element : null;
	}

	private static string DeclaredFont(CGuiObject element) => element.GuiType switch
	{
		CGuiTextBoxType text => text.Font,
		CGuiButtonType button => button.Font,
		_ => "",
	};

	private CInterfaceElement Describe(CGuiObject element, CGuiObject? taking)
	{
		bool hasFont = false;
		string font = "";
		string text = "";
		switch (element)
		{
			case CGuiTextBox box:
				hasFont = box.Font is not null;
				font = box.Font?.Name ?? "";
				text = box.Text;
				break;
			case CGuiButton button:
				hasFont = button.DrawsCaption && button.Font is not null;
				font = hasFont ? button.Font!.Name : "";
				text = button.CaptionText;
				break;
		}
		CGuiType type = element.GuiType;
		return new CInterfaceElement(Id(element), type.Name, type.Keyword, type.File, type.Line,
			element == taking, element.IsVisibleInTree(), hasFont, font, DeclaredFont(element), text);
	}

	/// <summary>One element given a font, where it draws text in one; noted as changed or not by its file's.</summary>
	private bool Change(CGuiObject element, CGuiFont font)
	{
		switch (element)
		{
			case CGuiTextBox { Font: not null } box:
				box.ChangeFont(font);
				break;
			case CGuiButton { DrawsCaption: true } button:
				button.ChangeFont(font);
				break;
			default:
				return false;
		}
		int id = Id(element);
		if (string.Equals(font.Name, DeclaredFont(element), StringComparison.OrdinalIgnoreCase))
		{
			_changed.Remove(id);
		}
		else
		{
			_changed.Add(id);
		}
		return true;
	}
}
