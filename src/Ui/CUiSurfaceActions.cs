using System.Linq;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Bindings;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.Ui;

/// <summary>Of a declared window's surface (<see cref="CUiSurface"/>), what a press or an animation does (section 13.5).</summary>
public partial class CUiSurface
{
	/// <summary>
	/// What a press does (section 13.5): an element's name pressed as a click of it; a block's actions in their order -
	/// <c>press</c> and <c>sound</c> are done, the rest are not built yet.
	/// </summary>
	private void Act(CUiValue action, CUiTreeNode? from)
	{
		if (action.Block is not { } block)
		{
			PressElement(action.Text);
			return;
		}
		foreach (CUiProp step in block.All)
		{
			switch (step.Key)
			{
				case "press":
					PressElement(step.Value.Text);
					break;
				case "sound":
					Play(Look.SoundOf(step.Value));
					break;
				case "set":
					Publish(step.Value.Block, from);
					break;
				case "act":
					_window.PageAct(FactText(step.Value, from), block.Get("value") is { } value ? FactText(value, from) : "");
					break;
				case "close":
					_window.WhenFree(_window.AskToClose);
					break;
				case "value":
					break;                                  // what `act` hands the page
				case "widen":
					Widen(step.Value.Text, from?.Window ?? "");
					break;
				case "deck":
					if (step.Value.Text == "close")
					{
						AskToCloseDeck();
					}
					else if (step.Value.Text is "out" or "in")
					{
						TakeOut(step.Value.Text == "out");
					}
					else
					{
						MoveInDeck(step.Value.Text == "front");
					}
					break;
				case "open_screen":
					_window.WhenFree(() => _client.Context.OpenScreen?.Invoke(step.Value.Text));
					break;
				case "toggle_screen":
					_window.WhenFree(() => _client.Context.ToggleScreen?.Invoke(step.Value.Text));
					break;
				case "toggle_page":
					_window.WhenFree(() => _client.Context.TogglePage?.Invoke(step.Value.Text));
					break;
				default:
					_client.NotBuilt("action " + step.Key, "the action " + step.Key + ": it does nothing");
					break;
			}
		}
	}

	/// <summary>Facts published under the window: an action's <c>set</c>, a key's <c>point</c>. A binding is written out as it stands.</summary>
	private void Publish(CUiProps? facts, CUiTreeNode? from, bool taken = true)
	{
		foreach (CUiProp fact in facts?.All ?? CUiProps.Empty.All)
		{
			_window.Publish(fact.Key, taken ? FactText(fact.Value, from) : "");
		}
	}

	private string FactText(CUiValue value, CUiTreeNode? from) => value.Form == EUiValueForm.Bool ? (value.IsTrue ? "yes" : "no")
		: value.Text.Contains('[') ? CUiBindingEval.Text(value.Text, from is null ? _sources : _sources.Within(from.Window), Look)
		: value.Text.Length == 0 && value.Form == EUiValueForm.Number ? value.Number.ToString(System.Globalization.CultureInfo.InvariantCulture) : value.Text;

	private void PressElement(string name)
	{
		if (SeatNamed(name)?.Control is CGuiButton button && IsInstanceValid(button))
		{
			button.PressFrom();
		}
		else if (PlacedAbout(name) is { } about)
		{
			about.PressFrom(unseen: true);
		}
		else
		{
			CDiagnostics.Problem($"interface language: window {_type.Name} presses '{name}', which is not a button it places");
		}
	}

	/// <summary>
	/// A button of a window put in this one, or of one beside it, both put in another: <c>tools/select</c>, looked for in this window,
	/// in the one it stands in, then in the one that one does. Its Cancel for a prompt that has none of its own; and a key that stands on a page for one of a
	/// window that is not up: the filters of the nations, which a theme may have beside their list.
	/// </summary>
	private CGuiButton? PlacedAbout(string name)
	{
		int slash = name.LastIndexOf('/');
		if (slash < 0)
		{
			return null;
		}
		for (Node? at = _window; at is not null; at = at.GetParent())
		{
			if (at is CGuiWindow holder && PutIn(holder, name[..slash]) is { } put)
			{
				return put.TryFindButton(name[(slash + 1)..]) ?? put.FindChild(name[(slash + 1)..], recursive: true, owned: false) as CGuiButton;
			}
		}
		return null;
	}

	/// <summary>A window in another by its type's name: one its files put there, or one its screen did; what a screen made at a place in it is known by its node's name.</summary>
	private static CGuiWindow? PutIn(CGuiWindow holder, string name) =>
		holder.GetChildren().OfType<CGuiWindow>().FirstOrDefault(put => string.Equals(put.GuiType?.Name, name, System.StringComparison.OrdinalIgnoreCase))
		?? holder.FindWindow(name);

	private void Problem(string message) => CDiagnostics.Problem(message);
}
