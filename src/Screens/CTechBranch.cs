using System;
using System.Collections.Generic;
using System.Linq;
using OpenHOI3.Gui;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Research;

namespace OpenHOI3.Screens;

/// <summary>
/// Ours: a branch of a mod's home of the folders - a window of the home's named <c>openhoi_tech_branch_</c> + its name, the
/// folders whose tiles stand in it, and the key of the tabs that brings it up (<c>docs/mechanics/technologyscreen.md</c>,
/// section 8). It tells its declaration how each of its folders stands.
/// </summary>
public sealed class CTechBranch
{
	/// <summary>What it says of each folder, after the folder's name: how many of its technologies may be researched now, how many
	/// are on the queue, and what share of all its levels the country has.</summary>
	private const string OpenFact = "_open", QueuedFact = "_queued", KnownFact = "_known";

	private readonly Dictionary<string, List<CTechnology>> _folders = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>The folders still to be counted again: one a frame.</summary>
	private readonly Queue<string> _due = new();

	public CTechBranch(string name, CGuiWindow window, CGuiButton? tab)
	{
		Name = name;
		Window = window;
		Tab = tab;
	}

	public string Name { get; }

	public CGuiWindow Window { get; }

	public CGuiButton? Tab { get; }

	public IEnumerable<string> Folders => _folders.Keys;

	public bool Has(string folder) => _folders.ContainsKey(folder);

	public void Add(string folder, IEnumerable<CTechnology> technologies) => _folders[folder] = technologies.ToList();

	/// <summary>Every folder of it to be counted again, one a frame.</summary>
	public void Recount()
	{
		_due.Clear();
		foreach (string folder in _folders.Keys)
		{
			_due.Enqueue(folder);
		}
	}

	/// <summary>The next folder due counted, or <paramref name="all"/> of them: answers whether one was.</summary>
	public bool Count(CGameState state, CCountry country, bool all = false)
	{
		bool any = false;
		while (_due.TryDequeue(out string? folder))
		{
			any = true;
			Count(state, country, folder);
			if (!all)
			{
				break;
			}
		}
		return any;
	}

	private void Count(CGameState state, CCountry country, string folder)
	{
		int open = 0, queued = 0, had = 0, levels = 0;
		foreach (CTechnology technology in _folders[folder])
		{
			levels += technology.HighestLevel;
			had += Math.Min(country.TechnologyLevels.GetValueOrDefault(technology.Name), technology.HighestLevel);
			if (country.ResearchQueue.Contains(technology.Name))
			{
				queued++;
			}
			else if (CResearch.MayResearchNext(state, country, technology))
			{
				open++;
			}
		}
		System.Globalization.CultureInfo plain = System.Globalization.CultureInfo.InvariantCulture;
		Window.Publish(folder + OpenFact, open.ToString(plain));
		Window.Publish(folder + QueuedFact, queued.ToString(plain));
		Window.Publish(folder + KnownFact, (levels == 0 ? 0 : had * 1000 / levels / 1000.0).ToString("0.###", plain));
	}
}
