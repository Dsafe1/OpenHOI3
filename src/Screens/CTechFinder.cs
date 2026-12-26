using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours, where a mod declares it: the search over every folder's technologies, the window <c>openhoi_tech_search</c> with the box
/// typed into and <c>openhoi_tech_found</c>, up while something is typed, with a line for each technology found
/// (<c>docs/mechanics/technologyscreen.md</c>, section 8). The lines are made once, as many as are ever shown, and filled again.
/// </summary>
public sealed class CTechFinder
{
	public const string SearchName = "openhoi_tech_search";
	public const string FoundName = "openhoi_tech_found";
	public const string LineName = "openhoi_tech_found_entry";
	private const string TypedText = "search_text";
	private const string LinesList = "lines";
	private const string LineKey = "open";
	private const string ClearKey = "clear";

	/// <summary>What a line says: the technology, its level, its folder in the mod's words, how it stands; the window over them,
	/// whether anything was found.</summary>
	private const string NameFact = "technology", LevelFact = "level", FolderFact = "folder", StandingFact = "standing", AnyFact = "found";

	/// <summary>The most lines shown.</summary>
	private const int Most = 24;

	private readonly CGuiWindow _found;
	private readonly CGuiTextBox _box;
	private readonly CGuiListBox _list;
	private readonly Func<CTechnology, (string Level, string Standing)> _stands;
	private readonly List<CTechnology> _technologies;
	private readonly List<(string Name, string Folder)> _names;
	private readonly List<CGuiWindow> _lines = new();
	private readonly CTechnology?[] _shown = new CTechnology?[Most];
	private int _count;

	/// <summary>Raised when a line is pressed.</summary>
	public event Action<CTechnology>? Chosen;

	private CTechFinder(CGuiContext context, CGuiWindow search, CGuiWindow found, CGuiTextBox box, CGuiListBox list,
		IEnumerable<CTechnology> technologies, Func<string, string> folderName, Func<CTechnology, (string Level, string Standing)> stands)
	{
		_found = found;
		_box = box;
		_list = list;
		_stands = stands;
		_technologies = technologies.ToList();
		_names = _technologies.Select(technology => (context.Localisation.Localise(technology.Name), folderName(technology.Folder))).ToList();
		for (int place = 0; place < Most; place++)
		{
			if (CGuiWindow.CreateEntry(context, LineName) is not { } line)
			{
				break;
			}
			int at = place;
			if (line.FindButton(LineKey) is { } key)
			{
				key.Pressed += () =>
				{
					if (_shown[at] is { } technology)
					{
						Clear();
						Chosen?.Invoke(technology);
					}
				};
			}
			_lines.Add(line);
			_list.Add(line);
		}
		box.Searches = true;
		box.KeepsKeyboardOver = point => _found.Visible && _found.OwnSurface is { } card
			&& card.DrawnRect.HasPoint(card.GetGlobalTransformWithCanvas().AffineInverse() * point);
		box.Typed += Fill;
		box.Entered += () =>
		{
			if (_count > 0 && _shown[0] is { } first)
			{
				Clear();
				Chosen?.Invoke(first);
			}
		};
		if (search.TryFindButton(ClearKey) is { } clear)
		{
			clear.Pressed += Clear;
		}
		if (found.TryFindButton(ClearKey) is { } shut)
		{
			shut.Pressed += Clear;
		}
		Fill();
	}

	/// <summary>Both windows made and put in the screen's, or null where the mod declares no search.</summary>
	public static CTechFinder? Create(CGuiContext context, CGuiWindow into, IEnumerable<CTechnology> technologies,
		Func<string, string> folderName, Func<CTechnology, (string Level, string Standing)> stands)
	{
		if (CGuiWindow.CreateDeclared(context, SearchName) is not { } search || CGuiWindow.CreateDeclared(context, FoundName) is not { } found)
		{
			return null;
		}
		into.AddChild(search);
		into.AddChild(found);
		return search.FindTextBox(TypedText) is { } box && found.FindListBox(LinesList) is { } list
			? new CTechFinder(context, search, found, box, list, technologies, folderName, stands) : null;
	}

	/// <summary>Every line filled and shown behind the loading screen, or put away again, so that the first letter typed makes none.</summary>
	public void DrawUnseen(bool shown)
	{
		_box.Text = shown ? "a" : "";
		Fill();
	}

	/// <summary>Nothing typed, the lines away, the keyboard no longer the box's: the next Escape shuts what was chosen.</summary>
	public void Clear()
	{
		_box.LeaveKeyboard();
		if (_box.Text.Length > 0)
		{
			_box.Text = "";
		}
		Fill();
	}

	/// <summary>The lines for what is typed now.</summary>
	private void Fill()
	{
		string typed = _box.Text;
		List<int> found = CTechnologySearch.Find(_names, typed, Math.Min(Most, _lines.Count));
		_count = found.Count;
		Array.Clear(_shown);
		for (int place = 0; place < found.Count; place++)
		{
			CTechnology technology = _shown[place] = _technologies[found[place]];
			(string level, string standing) = _stands(technology);
			CGuiWindow line = _lines[place];
			line.Publish(NameFact, _names[found[place]].Name);
			line.Publish(FolderFact, _names[found[place]].Folder);
			line.Publish(LevelFact, level);
			line.Publish(StandingFact, standing);
		}
		bool up = typed.Trim().Length > 0;
		if (up)
		{
			_list.Filter(Godot.Callable.From((Godot.Control line) => _lines.IndexOf((CGuiWindow)line) < _count));
			_list.ScrollTo(0);                              // what is found best stands first, wherever the last ones were scrolled to
			_found.Publish(AnyFact, _count > 0 ? "yes" : "no");
		}
		if (_found.Visible != up)
		{
			_found.Visible = up;
		}
	}
}
