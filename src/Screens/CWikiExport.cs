using System;
using System.IO;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Sim;
using Vec2 = System.Numerics.Vector2;

namespace OpenHOI3.Screens;

/// <summary>
/// The savings under "Share" in the Wiki window's menu (<c>docs/mechanics/wiki.md</c>, section 5, "Saving a page"): the page shown saved as a
/// web page that holds everything it shows (<see cref="CWikiHtml"/>), or a picture of the window as drawn, each where the
/// system's own save dialog says (<see cref="AskWhere"/>) - offered a name after the page's title, the game's day it was
/// made on and its address, in <c>openhoi_wiki</c> below the player's folder the first time - and straight into that
/// folder where the system has no such dialog. The web page reads the page's model and the pictures alone, never the
/// game, so it may be saved while hours run; the picture is taken from the screen two frames after it is asked for, once
/// the menu has gone. What is saved is made first and written once the dialog answers.
/// </summary>
public sealed class CWikiExport
{
	/// <summary>The folder below the player's folder the Wiki's files go to.</summary>
	public const string Folder = "openhoi_wiki";

	/// <summary>The folder last chosen in a save dialog, for the program's run: the next dialog opens in it.</summary>
	private static string? _lastFolder;

	/// <summary>The dialogs' answers, taken on the frame's thread (<see cref="TakeAnswers"/>) whichever thread the system gave them on.</summary>
	private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _answers = new();

	/// <summary>
	/// Where to save, asked of the system's own save dialog: titled <paramref name="title"/>, opening in the folder chosen
	/// last, else <c>openhoi_wiki</c>, offering <paramref name="stem"/> with the first type's extension and listing
	/// <paramref name="types"/>. Chosen, <paramref name="write"/> is given the path - its extension kept where it is a listed
	/// one, else the type's picked in the list put after it (<see cref="CWikiFileType.Chosen"/>) - on the frame's thread;
	/// cancelled, nothing is written and nothing said. One dialog at a time: asked again while one is open, nothing is asked
	/// and the bar says to answer the open one (<see cref="_asking"/>). Where the system has no such dialog, or it cannot be
	/// shown, the file goes straight into <c>openhoi_wiki</c> under the name offered, as before there was one - unless
	/// <paramref name="dialogOnly"/>, for a saving a mod's page asked for (a URL command it handed the Wiki), which is never
	/// written without the player choosing where: then nothing is written and the bar says why.
	/// </summary>
	public void AskWhere(string title, string stem, System.Collections.Generic.IReadOnlyList<CWikiFileType> types, Action<string> write,
		bool dialogOnly = false)
	{
		if (dialogOnly && !HasDialog)
		{
			ModRefused();
			return;
		}
		ulong now = Time.GetTicksMsec();
		if (HasDialog && _asking is { } since && now - since < AskingLostMs)
		{
			GD.Print("Wiki: not saved, a save dialog is open already");
			_say(_words.Text("WIKI_SAVE_DIALOG_OPEN", "Not saved: a save dialog is open already - answer it first."));
			return;
		}
		string folder;
		try
		{
			folder = FolderPath();
		}
		catch (Exception failed) when (failed is ArgumentException or NotSupportedException or PathTooLongException)
		{
			Failed(failed.Message);
			return;
		}
		string offered = stem + types[0].Extension;
		if (!HasDialog)
		{
			write(Path.Combine(folder, offered));
			return;
		}
		string start = _lastFolder is { } last && Directory.Exists(last) ? last : folder;
		try
		{
			Directory.CreateDirectory(start);
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			GD.PrintErr($"The Wiki's save folder could not be made: {failed.Message}");
		}
		string[] filters = new string[types.Count];
		for (int i = 0; i < types.Count; i++)
		{
			filters[i] = types[i].Filter(_words);
		}
		Callable answered = Callable.From((bool chosen, string[] paths, int picked) =>
			_answers.Enqueue(() => Answered(chosen, paths, picked, types, write)));
		Error shown = DisplayServer.FileDialogShow(title, start, offered, false, DisplayServer.FileDialogMode.SaveFile, filters, answered);
		if (shown == Error.Ok)
		{
			_asking = now;
		}
		else
		{
			if (dialogOnly)
			{
				GD.PrintErr($"The system's save dialog could not be shown ({shown}): a mod's saving not made");
				ModRefused();
				return;
			}
			GD.PrintErr($"The system's save dialog could not be shown ({shown}): saved into {folder}");
			write(Path.Combine(folder, offered));
		}
	}

	/// <summary>
	/// When the save dialog open now was shown (<see cref="Time.GetTicksMsec"/>), null while none is: a second is not asked
	/// for over it - two dialogs, each holding its own bytes, would leave the player to guess which saving each was. Taken
	/// off when its answer is acted on.
	/// </summary>
	private ulong? _asking;

	/// <summary>
	/// How long a dialog shown and never answered holds the next back: ten minutes. A system's dialog that fails after it
	/// was shown may never answer at all (a desktop portal with no file chooser behind it), and the Wiki's savings would
	/// otherwise stay shut for the program's run.
	/// </summary>
	private const ulong AskingLostMs = 600_000;

	/// <summary>Whether the system has a save dialog of its own to ask where a file goes.</summary>
	public static bool HasDialog => DisplayServer.HasFeature(DisplayServer.Feature.NativeDialogFile);

	/// <summary>The words for a saving a mod asked for that is not made, for no save dialog could ask the player where.</summary>
	public static string ModRefusedText(CWikiWords w) => w.Text("WIKI_CMD_MOD_NO_DIALOG",
		"Not saved: a mod asked for this, and what a mod asks for is saved only where the system's save dialog asks you where - and none could be shown.");

	private void ModRefused()
	{
		GD.Print("Wiki: a mod's saving not made, no save dialog");
		_say(ModRefusedText(_words));
	}

	/// <summary>The dialogs answered since the last frame, acted on: on the frame's thread, once a frame, the window shown or not.</summary>
	public void TakeAnswers()
	{
		while (_answers.TryDequeue(out Action? answer))
		{
			answer();
		}
	}

	private void Answered(bool chosen, string[] paths, int picked, System.Collections.Generic.IReadOnlyList<CWikiFileType> types, Action<string> write)
	{
		_asking = null;
		if (!chosen || paths.Length == 0 || paths[0].Length == 0)
		{
			GD.Print("Wiki: not saved, the save dialog was cancelled");
			return;
		}
		string path = paths[0];
		// A dialog that answers with a file's address, not its path.
		if (path.StartsWith("file://", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(path, UriKind.Absolute, out Uri? uri))
		{
			path = uri.LocalPath;
		}
		path = CWikiFileType.Chosen(path, types, picked);
		_lastFolder = Path.GetDirectoryName(path);
		write(path);
	}

	/// <summary>Bytes made written to a path chosen, its folder made; whether they were - the bar says why not.</summary>
	private bool Write(string path, byte[] bytes, string what)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllBytes(path, bytes);
			GD.Print($"Wiki {what} saved: {path}");
			return true;
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			Failed(failed.Message);
			return false;
		}
	}

	/// <summary>Bytes made written where the dialog says, and the bar says where.</summary>
	private void AskAndWrite(string title, string stem, CWikiFileType type, byte[] bytes, string what, bool dialogOnly) =>
		AskWhere(title, stem, new[] { type }, path =>
		{
			if (Write(path, bytes, what))
			{
				_say(_words.Text("WIKI_SAVED", "Saved $PATH$", ("PATH", path)));
			}
		}, dialogOnly);

	private readonly Node _owner;
	private readonly CWikiWords _words;
	private readonly Func<string, Texture2D?> _texture;
	private readonly Func<CMap?> _map;
	private readonly Func<string> _userFolder;
	private readonly Action<string> _say;

	/// <summary>The window's place and size on the screen as last drawn, in the library's units; and a picture waiting, with its file's name.</summary>
	private Vec2 _at, _size;
	private int _pictureIn;
	private string _pictureStem = "";
	private bool _pictureDialogOnly;

	public CWikiExport(Node owner, CWikiWords words, Func<string, Texture2D?> texture, Func<CMap?> map, Func<string> userFolder, Action<string> say)
	{
		_owner = owner;
		_words = words;
		_texture = texture;
		_map = map;
		_userFolder = userFolder;
		_say = say;
	}

	/// <summary>
	/// Once a frame, inside the window's own frame: a picture asked for two frames ago is taken, and what the window stands
	/// at is noted.
	/// </summary>
	public void Frame()
	{
		// The picture of the frame drawn last, whose menu was gone; then where the window stands now.
		if (_pictureIn > 0 && --_pictureIn == 0)
		{
			TakePicture();
		}
		_at = ImGui.GetWindowPos();
		_size = ImGui.GetWindowSize();
	}

	/// <summary>
	/// The savings of the bar's menu, under its "Share": the page as a web page and a picture of the window; then what the
	/// page shares.
	/// </summary>
	public void DrawItems(CWikiPage? page, CDate date)
	{
		ImGui.BeginDisabled(page is null);
		if (ImGui.Selectable(_words.Text("WIKI_SAVE_HTML", "Save page (HTML)") + "##savehtml") && page is not null)
		{
			SavePage(page, date);
		}
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled) && ImGui.BeginTooltip())
		{
			ImGui.TextUnformatted(_words.Text("WIKI_BAR_SAVE_TIP", "Save this page as a web page, or a picture of the window"));
			ImGui.EndTooltip();
		}
		if (ImGui.Selectable(_words.Text("WIKI_SAVE_PNG", "Save picture (PNG)") + "##savepng") && page is not null)
		{
			AskPicture(page, date);
		}
		ImGui.EndDisabled();
		if (ShareItems is { } share)
		{
			ImGui.Separator();
			share(page);
		}
	}

	/// <summary>
	/// The page as a web page, made at once and written where the save dialog says - only there where
	/// <paramref name="dialogOnly"/>, a mod's (<see cref="AskWhere"/>); the bar says where, or why not.
	/// </summary>
	public void SavePage(CWikiPage page, CDate date, bool dialogOnly = false)
	{
		string html;
		try
		{
			var writer = new CWikiHtml(_words, Png, MapFrame) { Talk = TalkOf?.Invoke(page), Colours = Colours?.Invoke() ?? CWikiHtmlColours.Encyclopedia };
			html = writer.Write(page, _words.Date(date));
		}
		catch (Exception failed) when (failed is IOException or ArgumentException or NotSupportedException)
		{
			Failed(failed.Message);
			return;
		}
		AskAndWrite(_words.Text("WIKI_ASK_PAGE", "Save the page"), CWikiHtml.FileStem(page.Title, date, page.Address), CWikiFileType.Html,
			new System.Text.UTF8Encoding(false).GetBytes(html), "page", dialogOnly);
	}

	/// <summary>
	/// A page's table as comma-separated values (<see cref="CWikiTableCsv"/>), in UTF-8 after a byte-order mark
	/// (<see cref="CWikiTableCsv.Bytes"/>), written where the save dialog says, offered under <paramref name="stem"/>; the
	/// bar says where, or why not.
	/// </summary>
	public void SaveTable(string csv, string stem, bool dialogOnly = false) =>
		AskAndWrite(_words.Text("WIKI_ASK_TABLE", "Save the table"), stem, CWikiFileType.Csv, CWikiTableCsv.Bytes(csv), "table", dialogOnly);

	/// <summary>A picture of the window, taken two frames on: the menu shut, the window drawn without it.</summary>
	public void AskPicture(CWikiPage page, CDate date, bool dialogOnly = false)
	{
		_pictureStem = CWikiHtml.FileStem(page.Title, date, page.Address);
		_pictureDialogOnly = dialogOnly;
		_pictureIn = 2;
	}

	private void TakePicture()
	{
		try
		{
			using Image? screen = _owner.GetViewport()?.GetTexture()?.GetImage();
			if (screen is null || screen.IsEmpty())
			{
				Failed(_words.Text("WIKI_SAVE_NO_SCREEN", "there is no picture of the screen"));
				return;
			}
			// The library's units to the screen's pixels: the picture is the window's size in pixels.
			Vec2 display = ImGui.GetIO().DisplaySize;
			float sx = display.X > 0 ? screen.GetWidth() / display.X : 1, sy = display.Y > 0 ? screen.GetHeight() / display.Y : 1;
			var rect = new Rect2I((int)Math.Round(_at.X * sx), (int)Math.Round(_at.Y * sy), (int)Math.Round(_size.X * sx), (int)Math.Round(_size.Y * sy))
				.Intersection(new Rect2I(0, 0, screen.GetWidth(), screen.GetHeight()));
			if (rect.Size.X <= 0 || rect.Size.Y <= 0)
			{
				Failed(_words.Text("WIKI_SAVE_OFF_SCREEN", "the window is not on the screen"));
				return;
			}
			using Image picture = screen.GetRegion(rect);
			picture.Convert(Image.Format.Rgb8);
			// Taken now, as the window stands; written once the dialog answers.
			AskAndWrite(_words.Text("WIKI_ASK_PICTURE", "Save the picture"), _pictureStem, CWikiFileType.Png, picture.SavePngToBuffer(), "picture",
				_pictureDialogOnly);
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException)
		{
			Failed(failed.Message);
		}
	}

	/// <summary>The folder, whole: a player's folder given relative (<c>-userdir=</c>) is said where it is.</summary>
	private string FolderPath() => Path.GetFullPath(Path.Combine(_userFolder(), Folder));

	private void Failed(string why)
	{
		GD.PrintErr($"The Wiki's page was not saved: {why}");
		_say(_words.Text("WIKI_SAVE_FAILED", "Not saved: $REASON$", ("REASON", why)));
	}

	/// <summary>A picture the page names - a flag, a portrait, a sprite - as a PNG, as the window draws it; null where there is none.</summary>
	private byte[]? Png(string path)
	{
		if (_texture(path) is not { } texture)
		{
			return null;
		}
		using Image? image = texture.GetImage();
		if (image is null || image.IsEmpty())
		{
			return null;
		}
		if (image.IsCompressed() && image.Decompress() != Error.Ok)
		{
			return null;
		}
		return image.SavePngToBuffer();
	}

	/// <summary>
	/// A small map's frame painted from the map, as a PNG: in its scene's own mode where it has one - an infobox's map -
	/// else in the mixed, the window's first; null with no map.
	/// </summary>
	private byte[]? MapFrame(CWikiMapStrip strip, CWikiMapFrame frame)
	{
		if (_map() is not { } map)
		{
			return null;
		}
		using Image image = Image.CreateFromData(CWikiHtml.MapWidth, CWikiHtml.MapHeight, false, Image.Format.Rgba8,
			CWikiMapPainter.Paint(map, strip, frame, strip.Mode ?? strip.Scene?.Mode ?? Interface.Wiki.Maps.EWikiMapMode.Mixed, CWikiHtml.MapWidth, CWikiHtml.MapHeight));
		return image.SavePngToBuffer();
	}

	/// <summary>The player's notes on a page, which a page saved writes after the Wiki's own (<c>docs/mechanics/wiki.md</c>, section 8); null for none.</summary>
	public Func<CWikiPage, CWikiSection?>? TalkOf { get; set; }

	/// <summary>The colours a page is saved in: the window's look's (<c>CWikiWindow.SavedColours</c>), the light encyclopedia's with none.</summary>
	public Func<CWikiHtmlColours>? Colours { get; set; }

	/// <summary>What the menu offers after its two savings: a page's card and a war's squares, drawn by the window (<c>CWikiWindow.DrawShareItems</c>).</summary>
	public Action<CWikiPage?>? ShareItems { get; set; }

	/// <summary>
	/// A card painted (<see cref="CWikiCardPainter"/>) put on the clipboard, by way of a file of its own in the system's
	/// temporary folder (<see cref="CopyPicture"/>) - no dialog; where the system does not let the game, saved where the
	/// save dialog says instead, the bar saying why.
	/// </summary>
	public void CopyCard(Image? picture, CWikiPage page, CDate date, bool bare)
	{
		if (CardPng(picture) is not { } png)
		{
			return;
		}
		string temporary = Path.Combine(Path.GetTempPath(), "openhoi3-wiki-card.png");
		bool copied = false;
		try
		{
			File.WriteAllBytes(temporary, png);
			copied = CopyPicture(temporary);
		}
		catch (Exception e) when (e is IOException or UnauthorizedAccessException)
		{
			GD.PrintErr($"Wiki card not written for the clipboard: {e.Message}");
		}
		if (copied)
		{
			GD.Print("Wiki card copied to the clipboard");
			_say(_words.Text("WIKI_CARD_COPIED", "Card copied to the clipboard"));
			return;
		}
		SaveCardPng(png, page, date, bare, dialogOnly: false, uncopied: true);
	}

	/// <summary>
	/// A card painted, saved as a PNG where the save dialog says - offered the page's name with " card" after, " card (no
	/// pictures)" for one <paramref name="bare"/>, so the two do not write over each other; the bar says where. Nothing at
	/// all where the dialog is cancelled.
	/// </summary>
	public void SaveCard(Image? picture, CWikiPage page, CDate date, bool bare, bool dialogOnly = false)
	{
		if (CardPng(picture) is { } png)
		{
			SaveCardPng(png, page, date, bare, dialogOnly, uncopied: false);
		}
	}

	private byte[]? CardPng(Image? picture)
	{
		if (picture is null || picture.IsEmpty())
		{
			Failed(_words.Text("WIKI_CARD_NOT_PAINTED", "the card could not be painted"));
			return null;
		}
		picture.Convert(Image.Format.Rgb8);
		return picture.SavePngToBuffer();
	}

	private void SaveCardPng(byte[] png, CWikiPage page, CDate date, bool bare, bool dialogOnly, bool uncopied)
	{
		string stem = CWikiHtml.FileStem(page.Title, date, page.Address)
			+ (bare ? _words.Text("WIKI_CARD_FILE_BARE", " card (no pictures)") : _words.Text("WIKI_CARD_FILE", " card"));
		AskWhere(_words.Text("WIKI_ASK_CARD", "Save the card"), stem, new[] { CWikiFileType.Png }, path =>
		{
			if (!Write(path, png, "card"))
			{
				return;
			}
			_say(uncopied
				? _words.Text("WIKI_CARD_SAVED_UNCOPIED", "Card saved as $PATH$ (the game cannot put a picture on this system's clipboard)", ("PATH", path))
				: _words.Text("WIKI_CARD_SAVED", "Card saved as $PATH$", ("PATH", path)));
		}, dialogOnly);
	}

	/// <summary>
	/// A chart or a map of a page painted on its own (<c>CWikiWindow.MakeSharedPicture</c>), saved as a PNG where the save
	/// dialog says, offered under <paramref name="stem"/> (<see cref="CWikiPictureName.Stem"/>); the bar says where, or why not.
	/// </summary>
	public void SavePicture(Image? picture, string stem, bool dialogOnly = false)
	{
		if (picture is null || picture.IsEmpty())
		{
			Failed(_words.Text("WIKI_PICTURE_NOT_PAINTED", "the picture could not be painted"));
			return;
		}
		picture.Convert(Image.Format.Rgb8);
		AskAndWrite(_words.Text("WIKI_ASK_PICTURE", "Save the picture"), stem, CWikiFileType.Png, picture.SavePngToBuffer(), "picture", dialogOnly);
	}

	/// <summary>
	/// A PNG put on the system's clipboard, where the game can: Godot reads a picture from the clipboard but has no call to
	/// put one there, so on Linux it is handed to <c>wl-copy</c> under Wayland or <c>xclip</c> under X11, where either is
	/// installed; elsewhere, and without them, nothing - the card is saved alone. Whether it was taken.
	///
	/// Either leaves a copy of itself behind, serving the clipboard until something else takes it, and that copy holds
	/// every descriptor it was born with: one the game was started holding - a lock a launcher or a script took with
	/// <c>flock</c>, a pipe a log is read from - stays open, the lock held and the pipe never ending, while the copy lives
	/// (found on 2026-12-04, a lock of the client's runs held for good). Neither .NET's <c>Process</c> nor Godot's
	/// <c>OS.CreateProcess</c> closes what the game inherited, so each descriptor of the game's past the three standard
	/// ones is marked to close on a program's start first (<see cref="CloseOnExec"/>), and the child's input and output are
	/// pipes of its own, not the game's.
	/// </summary>
	private static bool CopyPicture(string path)
	{
		if (!OperatingSystem.IsLinux())
		{
			return false;
		}
		bool wayland = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
		bool x11 = !string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable("DISPLAY"));
		(string Tool, string[] Arguments, bool Piped)? how = wayland && Found("wl-copy") is { } wl ? (wl, new[] { "--type", "image/png" }, true)
			: x11 && Found("xclip") is { } xclip ? (xclip, new[] { "-selection", "clipboard", "-t", "image/png", "-i", path }, false)
			: null;
		if (how is not { } tool)
		{
			return false;
		}
		try
		{
			if (!CloseOnExec())
			{
				return false;
			}
			var start = new System.Diagnostics.ProcessStartInfo(tool.Tool)
			{
				UseShellExecute = false,
				RedirectStandardInput = true,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
			};
			foreach (string argument in tool.Arguments)
			{
				start.ArgumentList.Add(argument);
			}
			using var process = System.Diagnostics.Process.Start(start);
			if (process is null)
			{
				return false;
			}
			// Its input a pipe of its own, the picture written into it for wl-copy, and shut.
			using (Stream input = process.StandardInput.BaseStream)
			{
				if (tool.Piped)
				{
					input.Write(File.ReadAllBytes(path));
				}
			}
			// Both leave a copy of themselves behind to serve the clipboard, and return.
			return process.WaitForExit(3000) && process.ExitCode == 0;
		}
		catch (Exception failed) when (failed is IOException or System.ComponentModel.Win32Exception or InvalidOperationException)
		{
			GD.PrintErr($"The Wiki's card was not put on the clipboard: {failed.Message}");
			return false;
		}
	}

	[System.Runtime.InteropServices.DllImport("libc.so.6", EntryPoint = "fcntl", SetLastError = true)]
	private static extern int Fcntl(int descriptor, int command, int argument);

	private const int GetDescriptorFlags = 1, SetDescriptorFlags = 2, CloseOnExecFlag = 1;

	/// <summary>
	/// Every descriptor of the game's past the standard three marked to close when a program is started from it, so that a
	/// child keeps none it was not given; whether all were - false where one could not be, and nothing is started.
	/// </summary>
	private static bool CloseOnExec()
	{
		try
		{
			foreach (string entry in Directory.EnumerateFileSystemEntries("/proc/self/fd"))
			{
				if (!int.TryParse(Path.GetFileName(entry), out int descriptor) || descriptor <= 2)
				{
					continue;
				}
				int flags = Fcntl(descriptor, GetDescriptorFlags, 0);
				// One closed since the folder was read - the listing's own among them - has nothing to mark.
				if (flags < 0 || (flags & CloseOnExecFlag) != 0)
				{
					continue;
				}
				if (Fcntl(descriptor, SetDescriptorFlags, flags | CloseOnExecFlag) < 0)
				{
					GD.PrintErr($"The Wiki's card was not put on the clipboard: descriptor {descriptor} could not be marked to close");
					return false;
				}
			}
			return true;
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or DllNotFoundException or EntryPointNotFoundException)
		{
			GD.PrintErr($"The Wiki's card was not put on the clipboard: {failed.Message}");
			return false;
		}
	}

	/// <summary>A program's whole path on the search path, or null.</summary>
	private static string? Found(string program)
	{
		foreach (string folder in (System.Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
		{
			string candidate = Path.Combine(folder, program);
			if (File.Exists(candidate))
			{
				return candidate;
			}
		}
		return null;
	}
}
