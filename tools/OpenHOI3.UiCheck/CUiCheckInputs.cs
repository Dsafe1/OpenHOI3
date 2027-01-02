using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Rules;
using OpenHOI3.Content.Ui;

namespace OpenHOI3.UiCheck;

/// <summary>
/// What a run reads, as the client reads it (<c>docs/uicheck.md</c>, section 2): the <c>.gui</c> declarations, the
/// <c>.ui</c> set checked against them, the <c>.gfx</c> files' sprites and fonts, the localisation in each language
/// measured, the typefaces and the pictures.
/// </summary>
internal sealed class CUiCheckInputs
{
	private CUiCheckInputs(CDirectorySettings? directories, CUiSet set, CGuiTypes? gui, CUiCheckTypefaces typefaces,
		CHeaderPictures pictures)
	{
		Directories = directories;
		Set = set;
		Gui = gui;
		Typefaces = typefaces;
		Pictures = pictures;
	}

	public CDirectorySettings? Directories { get; }

	public CUiSet Set { get; }

	public CGuiTypes? Gui { get; }

	public CUiCheckTypefaces Typefaces { get; }

	public CHeaderPictures Pictures { get; }

	/// <summary>The words of each language measured, by its name in small letters; a language with none measures keys as written.</summary>
	public Dictionary<string, CLocalisation?> Words { get; } = new(StringComparer.OrdinalIgnoreCase);

	/// <summary>
	/// Everything read over an install and its mods. <paramref name="languages"/> null measures every language the mod's
	/// own tables (<c>localisation/openhoi/</c>) give words in, English where they give none.
	/// </summary>
	public static CUiCheckInputs Load(CDirectorySettings directories, string fonts, IReadOnlyList<CLocalisation.Language>? languages,
		CUiCheckReport report)
	{
		int guiFaults = 0;
		CGuiTypes gui = CGuiTypes.Load(directories, _ => guiFaults++);
		if (guiFaults > 0)
		{
			report.Remarks.Add($"the .gui files reported {guiFaults} faults of their own, as the client's validation log has them; not the check's");
		}
		CUiSet set = CUiLoader.Load(directories, gui, report.LoadProblems.Add);
		if (!CRulesReader.IsEnhanced(directories))
		{
			report.Nothing = $"not an enhanced game ({CRulesReader.FileName} is in no layer): no .ui file is read, every window is the original's";
		}
		else if (set.IsEmpty)
		{
			report.Nothing = $"no layer has a .ui file under {CUiLoader.Folder}: every window is the original's";
		}
		CUiCheckGfx gfx = CUiCheckGfx.Load(directories, report.Remarks.Add);
		var inputs = new CUiCheckInputs(directories, set, gui, new CUiCheckTypefaces(directories, gfx, fonts, report.Remarks.Add),
			new CHeaderPictures(directories, gfx, set.Masks));
		foreach (CLocalisation.Language language in set.IsEmpty ? Array.Empty<CLocalisation.Language>() : languages ?? Shipped(directories))
		{
			inputs.Words[language.ToString().ToLowerInvariant()] = CLocalisation.Load(directories, language, _ => { });
		}
		return inputs;
	}

	/// <summary>A set read from texts, with no install: what the tests check, its words keys as written, its pictures none.</summary>
	public static CUiCheckInputs FromSet(CUiSet set, CGuiTypes? gui, string fonts, CUiCheckReport report)
	{
		var inputs = new CUiCheckInputs(null, set, gui, new CUiCheckTypefaces(null, null, fonts, report.Remarks.Add),
			new CHeaderPictures(null, null, set.Masks));
		inputs.Words["english"] = null;
		return inputs;
	}

	/// <summary>The languages a field of the mod's own tables gives words in; English where none does.</summary>
	private static List<CLocalisation.Language> Shipped(CDirectorySettings directories)
	{
		var found = new SortedSet<CLocalisation.Language>();
		foreach (string file in directories.ListFiles(CLocalisation.EnhancedDirectory, "*.csv"))
		{
			foreach (string line in File.ReadLines(file, System.Text.Encoding.Latin1))
			{
				string[] fields = line.Split(';');
				foreach (CLocalisation.Language language in Enum.GetValues<CLocalisation.Language>())
				{
					if ((int)language < fields.Length && fields[(int)language].Trim().Length > 0 && !line.StartsWith('#'))
					{
						found.Add(language);
					}
				}
			}
		}
		return found.Count > 0 ? found.ToList() : new List<CLocalisation.Language> { CLocalisation.Language.English };
	}
}
