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
/// web page that holds everything it shows (<see cref="CWikiHtml"/>), or a picture of the window as drawn, both into
/// <c>openhoi_wiki</c> below the player's folder, named after the page's title, the game's day it was made on and its
/// address. The web page reads the page's model and the pictures alone, never the game, so it may be saved while hours
/// run; the picture is taken from the screen two frames after it is asked for, once the menu has gone.
/// </summary>
public sealed class CWikiExport
{
	/// <summary>The folder below the player's folder the Wiki's files go to.</summary>
	public const string Folder = "openhoi_wiki";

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
			ImGui.TextUnformatted(_words.Text("WIKI_BAR_SAVE_TIP", "Save this page as a web page, or a picture of the window, into the player's folder"));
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

	/// <summary>The page as a web page, written at once; the bar says where, or why not.</summary>
	public void SavePage(CWikiPage page, CDate date)
	{
		try
		{
			var writer = new CWikiHtml(_words, Png, MapFrame) { Talk = TalkOf?.Invoke(page) };
			string html = writer.Write(page, _words.Date(date));
			string path = Path.Combine(FolderPath(), CWikiHtml.FileStem(page.Title, date, page.Address) + ".html");
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, html, new System.Text.UTF8Encoding(false));
			GD.Print($"Wiki page saved: {path}");
			_say(_words.Text("WIKI_SAVED", "Saved $PATH$", ("PATH", path)));
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			Failed(failed.Message);
		}
	}

	/// <summary>
	/// A page's table as comma-separated values (<see cref="CWikiTableCsv"/>), written at once in UTF-8 beside the pages
	/// saved, its file named <paramref name="stem"/>; the bar says where, or why not.
	/// </summary>
	public void SaveTable(string csv, string stem)
	{
		try
		{
			string path = Path.Combine(FolderPath(), stem + ".csv");
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			File.WriteAllText(path, csv, new System.Text.UTF8Encoding(false));
			GD.Print($"Wiki table saved: {path}");
			_say(_words.Text("WIKI_SAVED", "Saved $PATH$", ("PATH", path)));
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
		{
			Failed(failed.Message);
		}
	}

	/// <summary>A picture of the window, taken two frames on: the menu shut, the window drawn without it.</summary>
	public void AskPicture(CWikiPage page, CDate date)
	{
		_pictureStem = CWikiHtml.FileStem(page.Title, date, page.Address);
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
			string path = Path.Combine(FolderPath(), _pictureStem + ".png");
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			Error error = picture.SavePng(path);
			if (error != Error.Ok)
			{
				Failed(error.ToString());
				return;
			}
			GD.Print($"Wiki picture saved: {path}");
			_say(_words.Text("WIKI_SAVED", "Saved $PATH$", ("PATH", path)));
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
	/// else in the roles'; null with no map.
	/// </summary>
	private byte[]? MapFrame(CWikiMapStrip strip, CWikiMapFrame frame)
	{
		if (_map() is not { } map)
		{
			return null;
		}
		using Image image = Image.CreateFromData(CWikiHtml.MapWidth, CWikiHtml.MapHeight, false, Image.Format.Rgba8,
			CWikiMapPainter.Paint(map, strip, frame, strip.Mode ?? strip.Scene?.Mode ?? Interface.Wiki.Maps.EWikiMapMode.Roles, CWikiHtml.MapWidth, CWikiHtml.MapHeight));
		return image.SavePngToBuffer();
	}

	/// <summary>The player's notes on a page, which a page saved writes after the Wiki's own (<c>docs/mechanics/wiki.md</c>, section 8); null for none.</summary>
	public Func<CWikiPage, CWikiSection?>? TalkOf { get; set; }

	/// <summary>What the menu offers after its two savings: a page's card and a war's squares, drawn by the window (<c>CWikiWindow.DrawShareItems</c>).</summary>
	public Action<CWikiPage?>? ShareItems { get; set; }

	/// <summary>
	/// A card painted (<see cref="CWikiCardPainter"/>), saved as a PNG beside the pages saved - named as the page is, with
	/// " card" after, " card (no pictures)" for one <paramref name="bare"/>, so the two do not write over each other - and
	/// put on the clipboard where the system lets the game (<see cref="CopyPicture"/>); the bar says which, and where it
	/// was saved.
	/// </summary>
	public void SaveCard(Image? picture, CWikiPage page, CDate date, bool bare)
	{
		if (picture is null || picture.IsEmpty())
		{
			Failed(_words.Text("WIKI_CARD_NOT_PAINTED", "the card could not be painted"));
			return;
		}
		try
		{
			picture.Convert(Image.Format.Rgb8);
			string path = Path.Combine(FolderPath(), CWikiHtml.FileStem(page.Title, date, page.Address)
				+ (bare ? _words.Text("WIKI_CARD_FILE_BARE", " card (no pictures)") : _words.Text("WIKI_CARD_FILE", " card")) + ".png");
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			Error error = picture.SavePng(path);
			if (error != Error.Ok)
			{
				Failed(error.ToString());
				return;
			}
			bool copied = CopyPicture(path);
			GD.Print($"Wiki card saved: {path}{(copied ? ", and copied to the clipboard" : "")}");
			_say(copied
				? _words.Text("WIKI_CARD_COPIED", "Card copied to the clipboard, and saved as $PATH$", ("PATH", path))
				: _words.Text("WIKI_CARD_SAVED", "Card saved as $PATH$ (the game cannot put a picture on this system's clipboard)", ("PATH", path)));
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException)
		{
			Failed(failed.Message);
		}
	}

	/// <summary>
	/// A chart or a map of a page painted on its own (<c>CWikiWindow.MakeSharedPicture</c>), saved as a PNG beside the pages
	/// saved under <paramref name="stem"/> (<see cref="CWikiPictureName.Stem"/>); the bar says where, or why not.
	/// </summary>
	public void SavePicture(Image? picture, string stem)
	{
		if (picture is null || picture.IsEmpty())
		{
			Failed(_words.Text("WIKI_PICTURE_NOT_PAINTED", "the picture could not be painted"));
			return;
		}
		try
		{
			picture.Convert(Image.Format.Rgb8);
			string path = Path.Combine(FolderPath(), stem + ".png");
			Directory.CreateDirectory(Path.GetDirectoryName(path)!);
			Error error = picture.SavePng(path);
			if (error != Error.Ok)
			{
				Failed(error.ToString());
				return;
			}
			GD.Print($"Wiki picture saved: {path}");
			_say(_words.Text("WIKI_SAVED", "Saved $PATH$", ("PATH", path)));
		}
		catch (Exception failed) when (failed is IOException or UnauthorizedAccessException or ArgumentException)
		{
			Failed(failed.Message);
		}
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
