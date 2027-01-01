using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gfx;
using OpenHOI3.Interface.Text;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>
/// The <c>field</c>s of a declared window (<c>docs/mechanics/uilanguage.md</c>, section 10.2): each a box of its own under its entry and
/// its <c>name</c>, put where layout has its node, showing what its <c>value</c> says whenever that says something else and nobody
/// types in it.
/// </summary>
public partial class CUiSurface
{
	private readonly List<CUiTreeNode> _fields = new();
	private readonly Dictionary<string, CUiTyped> _typed = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>What each field's <c>value</c> last said: what was typed stands until it says something else.</summary>
	private readonly Dictionary<string, string> _fieldSaid = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>What stood in each field as it was begun to be typed into.</summary>
	private readonly Dictionary<string, string> _fieldStood = new(StringComparer.OrdinalIgnoreCase);

	private void LayFields()
	{
		foreach (CUiTreeNode node in _fields)
		{
			string name = node.Entry + node.Name;
			_typed.TryGetValue(name, out CUiTyped? box);
			if (!_layout.Boxes.TryGetValue(node.Id, out CUiBox? laid))
			{
				if (box is not null)
				{
					box.Visible = false;
				}
				continue;
			}
			CUiTextStyle style = laid.TextStyle;
			(Control into, Vector2 origin) = StandsIn(node, null);
			if (box is null)
			{
				_typed[name] = box = MakeField(name, style);
				into.AddChild(box);
				UnderLaterWindows(box, node);
			}
			else if (box.GetParent() != into)
			{
				box.Reparent(into, false);
			}
			CUiProps props = node.EffectiveProps(_conditions);
			TakeLetters(box, style);
			box.Colour = new Color((float)style.Colour.R, (float)style.Colour.G, (float)style.Colour.B, (float)style.Colour.A);
			box.Position = new Vector2((float)laid.Rect.X, (float)laid.Rect.Y) - origin;
			box.Size = new Vector2((float)laid.Rect.W, (float)laid.Rect.H);
			box.LaidOutWidth = (float)laid.Rect.W;
			box.Insets = ((float)laid.Pad.Left, (float)laid.Pad.Right, style.Align switch { EUiTextAlign.Right => 1f, EUiTextAlign.Centre => 0.5f, _ => 0f });
			box.Visible = true;
			if (box.Editor is { } editor)
			{
				editor.MostCharacters = props.Get("digits") is { } digits ? (int)Look.NumberOf(digits) : 6;
			}
			// One that is off takes no typing, and lets go of the keyboard where it was being typed into.
			bool off = props.Text("hit") == "none";
			box.MouseFilter = off ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
			if (off)
			{
				box.Leave(takes: false);
			}
			string says = props.Get("value") is { } value ? FactText(value, node) : "";
			if (!_fieldSaid.TryGetValue(name, out string? said) || said != says)
			{
				_fieldSaid[name] = says;
				if (!box.HasKeyboard)
				{
					box.Text = says;
				}
			}
		}
		// One whose entry the page's data has no more, with what was being typed into it.
		foreach ((string name, CUiTyped box) in _typed)
		{
			if (box.Visible && FieldNamed(name) is null)
			{
				box.Leave(takes: false);
				box.Visible = false;
			}
		}
	}

	private CUiTyped MakeField(string name, CUiTextStyle style)
	{
		var box = new CUiTyped();
		box.InitialiseField(_client.Context, LettersOf(style));
		box.Words = () => FieldNamed(name) is { } said ? TipOf(said) : "";
		box.MouseEntered += () => StandField(name);
		box.MouseExited += () => StandField(name);
		box.Begun += () =>
		{
			_fieldStood[name] = box.Text;
			StandField(name);
			if (FieldNamed(name) is { } node)
			{
				Publish(node.Props.Get("typing")?.Block, node);
			}
		};
		box.Left += takes =>
		{
			StandField(name);
			LeaveField(name, box, takes);
		};
		return box;
	}

	/// <summary>A field left: what was typed taken over, or what its page has in it back - which may be another than stood there as it was begun.</summary>
	private void LeaveField(string name, CUiTyped box, bool takes)
	{
		if (FieldNamed(name) is not { } node)
		{
			return;
		}
		CUiProps props = node.EffectiveProps(_conditions);
		string stood = _fieldStood.GetValueOrDefault(name, "");
		string? taken = takes ? CTypedFigure.Taken(box.Text, stood, Figure(props.Get("least"), node) ?? 0, Figure(props.Get("most"), node)) : null;
		string says = _fieldSaid.GetValueOrDefault(name, "");
		box.Text = taken ?? (says.Length > 0 ? says : stood);
		Publish(node.Props.Get("typing")?.Block, node, taken: false);
		if (taken is null)
		{
			return;
		}
		_window.Publish(node.Name, taken);
		if (props.Get("press") is { } action)
		{
			Act(action, node);
		}
	}

	/// <summary>A field's states, as the pointer and the keyboard have them: <c>hover</c>, <c>focus</c>.</summary>
	private void StandField(string name)
	{
		if (FieldNamed(name) is not { } node || !_typed.TryGetValue(name, out CUiTyped? box) || _layout is null)
		{
			return;
		}
		var states = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (box.HasKeyboard)
		{
			states.Add("focus");
		}
		if (box.IsInsideTree() && box.GetViewport().GuiGetHoveredControl() == box)
		{
			states.Add("hover");
		}
		if (Aim(node, states) | AimFollowers(node, states))
		{
			_client.Animator(this).Want(this);
		}
	}

	private CUiTreeNode? FieldNamed(string name) => _fields.Find(node => (node.Entry + node.Name).Equals(name, StringComparison.OrdinalIgnoreCase));

	/// <summary>The letters a text style writes in, as an edit box has its own.</summary>
	private CGuiFont LettersOf(CUiTextStyle style)
	{
		Font face = _client.Faces.For(style.Font);
		int size = Math.Max(1, (int)Math.Round(style.Size));
		return new CGuiFont
		{
			Name = "field", Font = face, Size = size, SharedColours = _client.Colours,
			Ascent = CGuiFonts.OwnAscent(face, size), LineHeight = CGuiFonts.OwnHeight(face, size),
		};
	}

	/// <summary>Another look's letters, where they are others.</summary>
	private void TakeLetters(CUiTyped box, CUiTextStyle style)
	{
		if (box.Font is not { } font || font.Size != Math.Max(1, (int)Math.Round(style.Size)) || !ReferenceEquals(font.Font, _client.Faces.For(style.Font)))
		{
			box.ChangeFont(LettersOf(style));
		}
	}
}
