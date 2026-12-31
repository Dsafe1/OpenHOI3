using System.Collections.Generic;
using System.Threading.Tasks;
using OpenHOI3.Content;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Ui;
using OpenHOI3.Content.Ui.Registry;
using OpenHOI3.Gui;

namespace OpenHOI3.Ui;

/// <summary>
/// The interface language for the loading screen, which is up before anything of the install is read
/// (<c>docs/mechanics/uilanguage.md</c>, section 11.9). The mod's <c>.ui</c> files are read by themselves on a thread of their
/// own as the program starts, beside the load and holding nothing of it up; what is drawn from them then has the theme's
/// own typefaces and pictures by their files, and no window, sprite, font or word of the install's. Kept for the run:
/// every later loading screen has it at once.
/// </summary>
public static class CUiEarly
{
	private static CDirectorySettings? _of;
	private static Task<CUiSet>? _reading;
	private static CGuiContext? _context;
	private static List<string>? _found;

	/// <summary>Whose game is being loaded, by tag, so that the loading screen has the look it will be played in (section 8.2); empty for the front end's.</summary>
	public static string Nation { get; set; } = "";

	/// <summary>The run's mouse cursors, which are the theme's from the first loading screen on.</summary>
	public static CGameCursors? Cursors { get; set; }

	/// <summary>The reading begun, where it has not been for these layers.</summary>
	public static void Begin(CDirectorySettings directories)
	{
		if (_reading is null || !ReferenceEquals(_of, directories))
		{
			_of = directories;
			_context = null;
			// What is wrong with the files is said once, as the game's own interface takes them (Take).
			var found = new List<string>();
			_found = found;
			_reading = Task.Run(() =>
			{
				CUiSet set = CUiLoader.LoadEarly(directories, found);
				CUiCanvasScale.Take(set);
				return set;
			});
		}
	}

	/// <summary>
	/// The files as read, checked now against the <c>.gui</c> declarations too, for the game's own interface: two readings of BlackICE's were a fifth of a
	/// second and everything they declare held twice for the run. Once - another interface made in this run reads its files itself, and null then, or for
	/// other layers.
	/// </summary>
	public static CUiSet? Take(CDirectorySettings directories, CGuiTypes gui)
	{
		if (_reading is not { } reading || _found is not { } found || !ReferenceEquals(_of, directories))
		{
			return null;
		}
		_found = null;
		return CUiLoader.Finish(reading.GetAwaiter().GetResult(), found, gui);
	}

	/// <summary>Whether the files are being read still, so that what the theme says is not known yet.</summary>
	public static bool Reading => _reading is { IsCompleted: false };

	/// <summary>Whether the files are read, so that <see cref="Context"/> says whether a window is declared.</summary>
	public static bool Read => _reading is { IsCompleted: true };

	/// <summary>The context the loading screen's window is made in, on the main thread; null while the files are being read, or where none declares it.</summary>
	public static CGuiContext? Context
	{
		get
		{
			if (_reading is not { IsCompletedSuccessfully: true } || _of is null || _reading.Result.FindWindow(CUiOwnWindows.Loading) is null)
			{
				return null;
			}
			if (_context is null)
			{
				_context = CGuiContext.Early(_of);
				_context.UiLanguage = CUiClient.Early(_of, _context, _reading.Result);
				_context.Cursors = Cursors;
			}
			else
			{
				_context.UiLanguage?.TakeChoice();
			}
			_context.UiLanguage?.TakeNation(Nation);
			return _context;
		}
	}
}
