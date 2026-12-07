using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiGodot;
using ImGuiNET;
using OpenHOI3.Content.Windows;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Interface.Wiki.Charts;
using OpenHOI3.Interface.Wiki.Maps;
using OpenHOI3.Interface.Text;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The preview of a link in the Wiki's window: the page it leads to, its kind and its lead's first lines, while the link is
/// hovered.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- The preview of a link ----------------------------------------------------------------------------------------

	/// <summary>The words for a kind of page, for a link's preview while its page cannot be made.</summary>
	private string KindWord(EWikiKind kind)
	{
		string name = kind.ToString();
		return _wiki.Words.Text("WIKI_PREVIEW_KIND_" + name.ToUpperInvariant(), name);
	}

	/// <summary>A link held under the mouse half a second: its page's card, as an encyclopedia shows one.</summary>
	private void DrawHoverPreview()
	{
		if (_forcedPreview is { } forced)
		{
			Vec2 corner = ImGui.GetWindowPos() + new Vec2(ImGui.GetWindowWidth() * 0.35f, 160);
			ImGui.SetNextWindowPos(corner);
			DrawPreview(forced, forced.ToString());
			return;
		}
		if (_hoverNow is not { } now)
		{
			_hoverLast = null;
			return;
		}
		if (_hoverLast is not { } last || !last.Address.Equals(now.Address))
		{
			_hoverLast = now;
			_hoverSince = Time.GetTicksMsec();
			return;
		}
		if (Time.GetTicksMsec() - _hoverSince >= PreviewAfterMs && !ImGui.IsMouseDown(ImGuiMouseButton.Left))
		{
			DrawPreview(now.Address, now.Text, now.ByMod);
		}
	}

	/// <summary>
	/// A page's card: its kind, its flag or picture, its title, the first two lines of its lead and a few rows of its
	/// infobox. The page is the one kept, else made now - once, while the game runs no hours; meanwhile the link's
	/// words and the kind of page it goes to. A command's link says what it does, as a mod's where a mod's text gave it
	/// (<paramref name="byMod"/>).
	/// </summary>
	private void DrawPreview(CWikiAddress address, string text, bool byMod = false)
	{
		if (address.Kind == EWikiKind.Export)
		{
			CommandPreview(address, byMod);
			return;
		}
		bool known = KeptForPreview(address, out CWikiPage? page) || Failure(address) is not null;
		if (!known && !CWiki.MadeBeside(address) && !_gameBusy())
		{
			// A mod's own page, made at once as a tab's is.
			try
			{
				page = Build(address);
			}
			catch (Exception failed)
			{
				Failed(address, _today, failed);
			}
			known = true;
		}
		else if (!known)
		{
			// Made beside the frame, after the tab's page where that is wanted too (Wanted).
			_previewWanted = address;
		}
		float width = 340 * Em;
		ImGui.BeginTooltip();
		if (page is null)
		{
			Coloured(Muted, KindWord(address.Kind));
			PushFont(EWikiFont.Minor);
			ImGui.TextUnformatted(text);
			ImGui.PopFont();
			if (!known)
			{
				// Hours hold it, or it is being made, or is to be: said so.
				Disabled(_gameBusy() && _making is null
					? _wiki.Words.Text("WIKI_PREVIEW_WAITS", "The preview waits while the game runs.")
					: _wiki.Words.Text("WIKI_LOADING", "Loading…"));
			}
			NewTabFoot();
			ImGui.EndTooltip();
			return;
		}
		Coloured(Muted, page.Kind);
		if ((page.Flag ?? page.InfoboxFlag) is { } tag && _texture($"gfx/flags/{tag}.tga") is { } flag)
		{
			Widgets.Image(flag, new Vec2(69, 48) * Em);
		}
		else if (((page.Picture is { } picture ? _texture(picture) : null) ?? (page.PictureOr is { } other ? _texture(other) : null)) is { } texture)
		{
			Vector2 size = texture.GetSize();
			Vec2 uv0 = page.PictureSymbol ? new Vec2(CCounterIcons.Left, CCounterIcons.Top) : Vec2.Zero;
			Vec2 uv1 = page.PictureSymbol ? new Vec2(CCounterIcons.Right, CCounterIcons.Bottom) : Vec2.One;
			float aspect = size.X * (uv1.X - uv0.X) / Math.Max(1f, size.Y * (uv1.Y - uv0.Y));
			float high = (page.PictureSymbol ? 56 : 90) * Em;
			Widgets.Image(texture, new Vec2(high * aspect, high), uv0, uv1);
		}
		PushFont(EWikiFont.Minor);
		ImGui.TextUnformatted(page.Title);
		ImGui.PopFont();
		foreach (string line in Lines(CWikiFind.RunsText(page.Lead), width, 2))
		{
			ImGui.TextUnformatted(line);
		}
		var rows = page.Infobox.Where(r => !r.Band && r.Left is null && r.Value is { Count: > 0 } && r.Label.Length > 0).Take(4).ToList();
		if (rows.Count > 0)
		{
			ImGui.Dummy(new Vec2(0, 2));
		}
		// The labels' column as wide as the widest of them, up to half the card.
		PushFont(EWikiFont.Bold);
		float labels = Math.Min(width * 0.5f, rows.Select(r => ImGui.CalcTextSize(r.Label).X).DefaultIfEmpty(0).Max() + 12);
		ImGui.PopFont();
		foreach (CWikiInfoRow row in rows)
		{
			float start = ImGui.GetCursorPosX();
			PushFont(EWikiFont.Bold);
			ImGui.TextUnformatted(row.Label);
			ImGui.PopFont();
			ImGui.SameLine(Math.Max(start + labels, ImGui.GetItemRectMax().X - ImGui.GetWindowPos().X + 8));
			ImGui.TextUnformatted(Lines(CWikiFind.RunsText(row.Value!).Replace('\n', ' '), width - labels, 1).FirstOrDefault() ?? "");
		}
		ImGui.Dummy(new Vec2(width, 0));
		NewTabFoot();
		ImGui.EndTooltip();
	}

	/// <summary>
	/// The card's last line, muted: how to open the link in a tab of its own - a Ctrl and a click or the middle button, as
	/// every link that shows a card takes them (<c>wiki.md</c>, section 5, <i>Tabs</i>).
	/// </summary>
	private void NewTabFoot()
	{
		ImGui.Dummy(new Vec2(0, 2));
		Coloured(Muted, _wiki.Words.Text("WIKI_PREVIEW_NEW_TAB", "Ctrl+Click or middle-click to open in a new tab."));
	}

	/// <summary>
	/// A text broken into lines of a width at its spaces - and Chinese between its characters
	/// (<see cref="OpenHOI3.Interface.Text.CWideText.Pieces"/>) - at most so many, the last ending "…" where more was left.
	/// </summary>
	private static List<string> Lines(string text, float width, int most)
	{
		var lines = new List<string>();
		// Each word with the one space after it, as the words were joined by one.
		string[] words = OpenHOI3.Interface.Text.CWideText.Pieces(string.Join(' ', text.Split(' ', StringSplitOptions.RemoveEmptyEntries)));
		string line = "";
		int i = 0;
		for (; i < words.Length && lines.Count < most; i++)
		{
			string longer = line + words[i];
			if (line.Length > 0 && ImGui.CalcTextSize(longer.TrimEnd()).X > width)
			{
				lines.Add(line.TrimEnd());
				line = lines.Count < most ? words[i] : "";
				continue;
			}
			line = longer;
		}
		line = line.TrimEnd();
		if (line.Length > 0 && lines.Count < most)
		{
			lines.Add(line);
		}
		bool more = i < words.Length || (lines.Count == most && line.Length > 0 && lines[^1] != line);
		if (more && lines.Count > 0)
		{
			string last = lines[^1];
			while (last.Length > 1 && ImGui.CalcTextSize(last + "…").X > width)
			{
				last = last[..^1];
			}
			lines[^1] = last.TrimEnd(' ', ',', ';', ':') + "…";
		}
		return lines;
	}
}
