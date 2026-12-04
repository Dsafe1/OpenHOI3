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
/// The Wiki window's "Save" menu (<c>docs/mechanics/wiki.md</c>, section 5, "Saving a page"): the page shown saved as a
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
	/// The menu's button and its items, in the window's bar, inside the window's own frame: what the window stands at is
	/// noted here, and a picture asked for two frames ago is taken.
	/// </summary>
	public void Draw(CWikiPage? page, CDate date)
	{
		// The picture of the frame drawn last, whose menu was gone; then where the window stands now.
		if (_pictureIn > 0 && --_pictureIn == 0)
		{
			TakePicture();
		}
		_at = ImGui.GetWindowPos();
		_size = ImGui.GetWindowSize();
		if (ImGui.Button(_words.Text("WIKI_BAR_SAVE", "Save") + "##save"))
		{
			ImGui.OpenPopup("ohp_save");
		}
		if (ImGui.IsItemHovered() && ImGui.BeginTooltip())
		{
			ImGui.TextUnformatted(_words.Text("WIKI_BAR_SAVE_TIP", "Save this page as a web page, or a picture of the window, into the player's folder"));
			ImGui.EndTooltip();
		}
		if (ImGui.BeginPopup("ohp_save"))
		{
			ImGui.BeginDisabled(page is null);
			if (ImGui.Selectable(_words.Text("WIKI_SAVE_HTML", "Save page (HTML)") + "##savehtml") && page is not null)
			{
				SavePage(page, date);
			}
			if (ImGui.Selectable(_words.Text("WIKI_SAVE_PNG", "Save picture (PNG)") + "##savepng") && page is not null)
			{
				AskPicture(page, date);
			}
			ImGui.EndDisabled();
			ImGui.EndPopup();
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
			CWikiMapPainter.Paint(map, strip, frame, strip.Scene?.Mode ?? Interface.Wiki.Maps.EWikiMapMode.Roles, CWikiHtml.MapWidth, CWikiHtml.MapHeight));
		return image.SavePngToBuffer();
	}

	/// <summary>The player's notes on a page, which a page saved writes after the Wiki's own (<c>docs/mechanics/wiki.md</c>, section 8); null for none.</summary>
	public Func<CWikiPage, CWikiSection?>? TalkOf { get; set; }
}
