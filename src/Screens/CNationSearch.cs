using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Text;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, where a mod declares it: a search put into a country screen beside its list of nations, which keeps the rows whose nation's
/// name holds what is typed, capitals and accents aside (<see cref="CSearchMatch"/>) - and, where the window has one, the key that
/// opens the list's filters. No row is made or ordered anew by it. See <c>docs/mechanics/diplomacyscreen.md</c>, section 3.5.
/// </summary>
public sealed class CNationSearch
{
	private const string TextName = "search_text";
	private const string FiltersName = "filters";

	private readonly CGuiTextBox? _text;

	private CNationSearch(CGuiWindow window)
	{
		_text = window.FindTextBox(TextName);
		if (_text is not null)
		{
			_text.Searches = true;
			_text.Typed += () => Changed?.Invoke();
		}
		Filters = window.TryFindButton(FiltersName);
	}

	/// <summary>The key that opens the list's filters, where the mod's window has one.</summary>
	public CGuiButton? Filters { get; }

	/// <summary>Something was typed or taken out.</summary>
	public event Action? Changed;

	/// <summary>The search put into the screen's window; null where no mod declares it.</summary>
	public static CNationSearch? Create(CGuiContext context, CGuiWindow screen, string name)
	{
		if (CGuiWindow.CreateDeclared(context, name) is not { } window)
		{
			return null;
		}
		screen.AddChild(window);
		return new CNationSearch(window);
	}

	/// <summary>What was typed taken out, quietly; whether there was anything.</summary>
	public bool Clear()
	{
		if (_text is null || _text.Text.Length == 0)
		{
			return false;
		}
		_text.Text = "";
		return true;
	}

	/// <summary>The list left with the rows whose nation's name is found; whole where nothing is typed.</summary>
	/// <param name="names">Each row of the list and its nation's name.</param>
	public void Narrow(CGuiListBox? list, IReadOnlyDictionary<Control, string> names)
	{
		if (list is null)
		{
			return;
		}
		string wanted = _text?.Text.Trim() ?? "";
		if (wanted.Length == 0)
		{
			list.ClearFilter();
			return;
		}
		list.Filter(Callable.From((Control row) => names.TryGetValue(row, out string? name) && CSearchMatch.Holds(name, wanted)));
	}
}
