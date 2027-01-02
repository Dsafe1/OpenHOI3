using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), what the elements hold: a node's element, its words, its states and its fields for a binding (sections 9.3 and 13.3).</summary>
public partial class CUiSurface
{
	private readonly Dictionary<int, CUiSeat?> _seatByNode = new();

	private CUiSeat? SeatOf(CUiTreeNode node)
	{
		if (!_seatByNode.TryGetValue(node.Id, out CUiSeat? seat))
		{
			seat = SeatFor(node);
			_seatByNode[node.Id] = seat;
		}
		return seat;
	}

	private CUiSeat? SeatFor(CUiTreeNode node)
	{
		foreach (CUiSeat seat in _seats)
		{
			if (seat.Name.Equals(node.Name, StringComparison.OrdinalIgnoreCase)
				&& seat.Window.Equals(node.Window.Length == 0 ? _type.Name : node.Window, StringComparison.OrdinalIgnoreCase))
			{
				return seat;
			}
		}
		return null;
	}

	/// <summary>
	/// The element of a name, as a window asks for it: its own before the surface's window's, and that before one of another
	/// window put in it - the intelligence screen's two panels both hold a <c>value_active_spies</c>.
	/// </summary>
	private CUiSeat? SeatNamed(string name, string window = "")
	{
		CUiSeat? found = null;
		foreach (CUiSeat seat in _seats)
		{
			if (!seat.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			if (seat.Window.Equals(window.Length > 0 ? window : _type.Name, StringComparison.OrdinalIgnoreCase))
			{
				return seat;
			}
			if (found is null || (!found.Window.Equals(_type.Name, StringComparison.OrdinalIgnoreCase) && seat.Window.Equals(_type.Name, StringComparison.OrdinalIgnoreCase)))
			{
				found = seat;
			}
		}
		return found;
	}

	private CUiTreeNode? NodeOf(CUiSeat seat)
	{
		if (!ReferenceEquals(seat.InTree, _tree))
		{
			seat.InTree = _tree;
			seat.Node = NodeFor(seat);
		}
		return seat.Node;
	}

	private CUiTreeNode? NodeFor(CUiSeat seat)
	{
		foreach (CUiTreeNode node in _tree.Nodes)
		{
			if (node.IsElement && node.Name.Equals(seat.Name, StringComparison.OrdinalIgnoreCase)
				&& (node.Window.Length == 0 ? _type.Name : node.Window).Equals(seat.Window, StringComparison.OrdinalIgnoreCase))
			{
				return node;
			}
		}
		return null;
	}

	/// <summary>What a node writes: an element's words as its screen wrote them; a part's, and an element's given a <c>text</c>, in the mod's words, bound.</summary>
	private string? WordsFor(CUiTreeNode node) => WrittenIn(node) is { } words ? _client.Drawn(words) : null;

	private string? WrittenIn(CUiTreeNode node)
	{
		if (node.IsElement && !(node.Kind.Name is "button" or "checkbox" or "text" && node.EffectiveProps(_conditions).Has("text")))
		{
			return SeatOf(node) is { } seat && IsInstanceValid(seat.Control) ? WordsOf(seat.Control) : null;
		}
		CUiValue? text = node.EffectiveProps(_conditions).Get("text");
		if (text is null)
		{
			return null;
		}
		string words = text.Form == EUiValueForm.Binding || text.Text.Contains('[')
			? CUiBindingEval.Text(text.Text, _sources.Within(node.Window), Look)
			: text.Text;
		return node.EffectiveProps(_conditions).Get("verbatim")?.IsTrue == true ? words : _client.Context.Localisation.Localise(words);
	}

	/// <summary>What a node's <c>change</c> runs through: its words, or a meter's share as a figure.</summary>
	private string? TextOf(int node) => _tree.Nodes[node] is not { } tree ? null : tree.Kind.Name != "meter" ? WordsFor(tree)
		: tree.EffectiveProps(_conditions).Get("value") is { Form: EUiValueForm.Binding } bound
			? CUiBindingEval.Text(bound.Text, _sources.Within(tree.Window), Look) : null;

	private static string? WordsOf(Control control) => control switch
	{
		CGuiTextBox text => text.Text,
		CGuiButton button => button.CaptionText,
		_ => null,
	};

	/// <summary>Where an element's <c>.gui</c> declaration puts it: a <c>free</c> child that says no place of its own.</summary>
	private CUiRect? DeclaredRect(CUiTreeNode node)
	{
		if (SeatOf(node) is not { } seat || seat.Control is not CGuiObject element || element.GuiType is not { } type)
		{
			return null;
		}
		Vector2 size = element is CGuiWindow { OwnSurface: { } put } ? put.LaidSize
			: element is CGuiTextBox { Text.Length: > 0 } written ? new Vector2(seat.DeclaredSize.X, written.DrawnHeight)
			: element is CGuiIcon { NaturalSize: { X: > 0f } natural } ? natural
			: element is CGuiOverlappingBox fitting && FitsAcross(node.EffectiveProps(_conditions)) ? new Vector2(fitting.WholeWidth, seat.DeclaredSize.Y)
			: element is CGuiListBox { WantedHeight: { } wanted } ? new Vector2(seat.DeclaredSize.X, wanted) : seat.DeclaredSize;
		return new CUiRect(type.Position.X, type.Position.Y, size.X, size.Y);
	}

	/// <summary>The states an element is in, as its screen and the pointer have it (section 9.3).</summary>
	public static HashSet<string> StatesOf(Control control)
	{
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Add("urgent", control is CGuiObject { Urgent: true });
		switch (control)
		{
			case CGuiButton button:
				Add("hover", button.Hovered);
				Add("held", button.Held);
				Add("disabled", button.Disabled || button.IsGreyed);
				Add("chosen", button.Chosen);
				Add("checked", button.IsCheckbox && button.Checked);
				break;
			case CGuiTextBox text:
				Add("disabled", text.IsGreyed);
				Add("empty", text.Text.Length == 0);
				Add("focus", text.HasKeyboard);
				break;
			case CGuiScrollbar bar:
				Add("hover", bar.Pointed != EScrollbarPart.None || bar.Held);
				Add("held", bar.HeldPart != EScrollbarPart.None);
				Add("disabled", bar.Locked || bar.IsGreyed);
				break;
			case CGuiListBox list:
				Add("disabled", list.IsGreyed);
				Add("empty", list.Count == 0);
				Add("scrolls", list.ScrollsBesideRail);
				break;
			case CGuiIcon icon:
				Add("disabled", icon.IsGreyed || icon.Look == EButtonLook.Disabled);
				break;
			case CGuiObject element:
				Add("disabled", element.IsGreyed);
				break;
		}
		return states;

		void Add(string state, bool on)
		{
			if (on)
			{
				states.Add(state);
			}
		}
	}

	/// <summary>A named element's states, for a condition; none where the window has no such element.</summary>
	public IReadOnlySet<string> StatesOf(string element, string window = "") =>
		SeatNamed(element, window) is { } seat && IsInstanceValid(seat.Control) ? StatesNow(seat, NodeOf(seat)) : NoStates;

	public int FrameOf(string element, string window = "") => FrameOf(SeatNamed(element, window)?.Control);

	private static int FrameOf(Control? control) => control switch
	{
		CGuiButton button => button.Frame,
		CGuiIcon icon => icon.Frame,
		_ => 0,
	};

	/// <summary>Whether the window has an element and its screen shows it, whether or not the variant on screen places it.</summary>
	public bool Shows(string element, string window = "") => SeatNamed(element, window) is { } seat && Shows(seat);

	/// <summary>A window on its way out is still drawn and no longer shown: what asks changes as it begins to go.</summary>
	private static bool Shows(CUiSeat seat) => IsInstanceValid(seat.Control)
		&& (seat.HiddenByVariant || (seat.Control is CGuiWindow window ? window.IsUp : seat.Control.Visible));

	/// <summary>The flag of the country an element shows (<c>flag_of</c>); null where it shows none.</summary>
	private Texture2D? FlagOf((string Element, string Window) asked) => SeatNamed(asked.Element, asked.Window)?.Control switch
	{
		CGuiButton { Country: { } country } => _client.Context.Shields.Flag(country),
		CGuiIcon { Country: { } country } => _client.Context.Shields.Flag(country),
		_ => null,
	};

	public int RowsOf(string element, string window = "") => SeatNamed(element, window)?.Control is CGuiListBox list ? list.Count : 0;

	/// <summary>What the engine wrote into a named element, for a binding (section 13.3); null where the path leads nowhere.</summary>
	public string? ElementValue(string name, string field, string window = "") =>
		SeatNamed(name, window) is { } seat && IsInstanceValid(seat.Control) ? ValueOf(seat, field) : null;

	/// <summary>The ground a node stands on, the window's where the node's own tree says none.</summary>
	private string GroundOf(CUiTreeNode node) => node.Ground.Length > 0 ? node.Ground : _ground;

	/// <summary>The colour of the first escape in a text, as the theme draws its letter (<c>colour.code_X</c>); nothing where it has none.</summary>
	private string CodeColour(string? words)
	{
		int at = words?.IndexOf(CColouredText.Escape) ?? -1;
		return at >= 0 && at + 1 < words!.Length && Look.Has("colour", "code_" + words[at + 1]) ? Look.Colour("code_" + words[at + 1]).ToString() : "";
	}

	private string? ValueOf(CUiSeat seat, string field)
	{
		Control control = seat.Control;
		return field switch
		{
			"text" => WordsOf(control),
			"plain" => WordsOf(control) is { } words ? CColouredText.Strip(words) : null,
			"frame" => FrameOf(control).ToString(System.Globalization.CultureInfo.InvariantCulture),
			"rows" => (control is CGuiListBox rows ? rows.Count : 0).ToString(System.Globalization.CultureInfo.InvariantCulture),
			"value" => control switch
			{
				CGuiIcon { Progress: { } progress } => (progress / 100.0).ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiIcon { FrameCount: > 1 } icon => (icon.Frame / (double)icon.FrameCount).ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiListBox list => list.ScrollShare.ToString(System.Globalization.CultureInfo.InvariantCulture),
				CGuiScrollbar bar => bar.Share.ToString(System.Globalization.CultureInfo.InvariantCulture),
				_ => null,
			},
			// Its tint, or a bar's own colour; a text's, the first its words are given; nothing while its screen hides it.
			"colour" => control is CGuiTextBox written ? Shows(seat) ? CodeColour(written.Text) : ""
				: control is CGuiIcon tinted ? !Shows(seat) ? "" : (tinted.BarColour ?? tinted.Tinted) is { } colour ? "#" + colour.ToHtml(false) : "" : null,
			"country" => control switch
			{
				CGuiButton { Country: { } country } => country.Tag.ToString(),
				CGuiIcon { Country: { } country } => country.Tag.ToString(),
				_ => null,
			},
			_ => null,
		};
	}
}
