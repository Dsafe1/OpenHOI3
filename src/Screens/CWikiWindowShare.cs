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
/// "Random article", and a page shared from the Wiki's window: the share items, and its card made, copied and drawn.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>
	/// The window's own generator for "Random article", seeded by the runtime: never the game's, whose draws a replay and
	/// every machine of a game must share (<c>wiki.md</c>, section 5).
	/// </summary>
	private readonly Random _random = new();

	/// <summary>Whether "Random article" was chosen while the game was held: its page is drawn once it is not.</summary>
	private bool _randomOwed;

	/// <summary>"Random article" in the bar's menu, after "New article": chosen, a random article is opened (<see cref="OpenRandom"/>).</summary>
	private void DrawRandomItem()
	{
		if (ImGui.Selectable(_wiki.Words.Text("WIKI_BAR_RANDOM", "Random article") + "##random"))
		{
			_randomOwed = true;
		}
	}

	/// <summary>"About the Wiki", the last item of the bar's menu: the Wiki's page about itself (<c>wiki://special</c>), opened as a link is.</summary>
	private void DrawAboutItem()
	{
		if (ImGui.Selectable(CWikiSpecialPage.Title(_wiki.Words) + "##about"))
		{
			_go = CWikiSpecialPage.Address;
		}
	}

	/// <summary>"Random article", chosen in the bar's menu: a random article opened, now or on the first frame the game is free.</summary>
	private void OpenRandom()
	{
		if (_randomOwed && !_gameBusy())
		{
			_randomOwed = false;
			if (_wiki.RandomArticle(_simulation.State, _random, _player) is { } address)
			{
				Navigate(address, remember: true);
			}
		}
	}

	// Cards and squares (wiki.md, section 5, "Cards and squares"): a page's infobox, its lead's first sentence and a footer
	// painted off the screen by the window's own drawing, saved and, where the system lets the game, put on the clipboard;
	// a war's squares copied as text.

	/// <summary>A card's width in the window's units at the normal text size; it is painted <see cref="CWikiCardPainter.Scale"/> times that.</summary>
	private const float CardWidth = 400;

	/// <summary>The text size's measure while a card is drawn, in place of the window's; null while the window is.</summary>
	private static float? _cardEm;

	/// <summary>Whether a card is being drawn: find's marks and the infobox's right click are the window's alone.</summary>
	private bool _carding;

	/// <summary>Whether cards are painted with no pictures - no flag, portrait or event picture: kept for the program's run, as the text's size is.</summary>
	private static bool _cardsBare;

	/// <summary>
	/// A card asked for in the frame, with the day its page was made on, painted once the frame is done - whether a mod's
	/// command asked for it, saved then only where the save dialog asks, and whether it is copied (the menu's Copy) rather
	/// than saved; and the infobox's menu to open.
	/// </summary>
	private (CWikiPage Page, CDate Day, bool Bare, bool ByMod, bool Copy)? _cardWanted;
	private bool _cardMenuWanted;

	private CWikiCardPainter? _cardPainter;

	private CWikiCardPainter CardPainter
	{
		get
		{
			if (_cardPainter is null)
			{
				_cardPainter = new CWikiCardPainter();
				AddChild(_cardPainter);
			}
			return _cardPainter;
		}
	}

	/// <summary>
	/// What a page shares: its card, the choice of cards without pictures, and a war's squares - in the bar's Save menu and in
	/// the menu a right click on the infobox opens.
	/// </summary>
	private void DrawShareItems(CWikiPage? page)
	{
		CWikiWords w = _wiki.Words;
		bool card = page is not null && CWikiCard.Has(page) && !Tab.Stale;
		ImGui.BeginDisabled(!card || _cardPainter?.Busy == true);
		if (ImGui.Selectable(w.Text("WIKI_CARD_COPY", "Copy as card") + "##card") && card)
		{
			_cardWanted = (page!, MadeOn(Tab), _cardsBare, false, true);
		}
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(card
				? w.Text("WIKI_CARD_COPY_TIP", "A picture of the infobox, the lead's first sentence and the page's address and day, put on the clipboard - or saved where you choose, where the system does not let the game")
				: w.Text("WIKI_CARD_NONE", "This page has no infobox to make a card of"));
		}
		if (ImGui.Selectable(w.Text("WIKI_CARD_SAVE", "Save the card...") + "##cardsave") && card)
		{
			_cardWanted = (page!, MadeOn(Tab), _cardsBare, false, false);
		}
		if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
		{
			Tooltip(card
				? w.Text("WIKI_CARD_SAVE_TIP", "The same card, saved as a picture where you choose")
				: w.Text("WIKI_CARD_NONE", "This page has no infobox to make a card of"));
		}
		ImGui.EndDisabled();
		if (ImGui.MenuItem(w.Text("WIKI_CARD_BARE", "Cards without pictures") + "##cardbare", "", _cardsBare))
		{
			_cardsBare = !_cardsBare;
		}
		if (ImGui.IsItemHovered())
		{
			Tooltip(w.Text("WIKI_CARD_BARE_TIP", "No flag, portrait or event picture on a card: a country is named where its flag would be"));
		}
		if (page?.Squares is { } squares)
		{
			if (ImGui.Selectable(w.Text("WIKI_SQUARES_COPY", "Copy the war in squares") + "##squares"))
			{
				DisplayServer.ClipboardSet(squares);
				Toast(w.Text("WIKI_SQUARES_COPIED", "Copied the war in squares"));
			}
			if (ImGui.IsItemHovered())
			{
				Tooltip(squares);
			}
		}
		DrawVideoItems(page);
	}

	/// <summary>The mods laid over the install, each a page of the Wiki's (<c>wiki://mod/</c>): given when the window is made, after its setup.</summary>
	public void SetLaidMods(IReadOnlyList<OpenHOI3.Content.Mods.CMod> mods) => _wiki.LaidMods = mods;

	/// <summary>What the page about the Wiki (<c>wiki://special</c>) says of the software it runs on: given when the window is made.</summary>
	public void SetEngineFacts(CWikiEngineFacts facts) => _wiki.EngineFacts = facts;

	/// <summary>
	/// The menu a right click on the infobox opens, at the window's level so that it outlives the infobox's child; drawn
	/// as the bar's menu is, in the window's look.
	/// </summary>
	private void DrawCardMenu()
	{
		if (_cardMenuWanted)
		{
			_cardMenuWanted = false;
			ImGui.OpenPopup("ohp_card_menu");
		}
		(int, int) chrome = PushChromeFor("ohp_card_menu");
		try
		{
			if (BeginChromePopup("ohp_card_menu"))
			{
				(int, int) items = PushMenuItems();
				try
				{
					DrawShareItems(Tab.Stale ? null : Tab.Page);
				}
				finally
				{
					Pop(items);
				}
				ImGui.EndPopup();
			}
		}
		finally
		{
			Pop(chrome);
		}
	}

	/// <summary>
	/// The card asked for, painted once the window's frame is done, in a context of the card's own: the window's drawing of
	/// the page's model and pictures alone, so it reads nothing of the game and may be made while hours run.
	/// </summary>
	private void MakeCard()
	{
		if (_cardWanted is not { } wanted || _cardPainter?.Busy == true)
		{
			return;
		}
		(CWikiPage page, CDate day, bool bare, bool byMod, bool copy) = wanted;
		ulong now = Engine.GetProcessFrames();
		if (!_cardAsked.Equals(wanted))
		{
			// A new card: its map, where its infobox has one, not yet seen drawn. A card with no pictures has none - the map is
			// drawn from the install's.
			_cardAsked = wanted;
			_cardSince = Time.GetTicksMsec();
			_cardMapSince = null;
			_cardMapLeft = bare;
		}
		string footer = CWikiCard.Footer(_wiki.Words, page.Address, day);
		// In the window's look, as a chart's or a map's picture is (wiki.md, section 5, Themes): its page's ground - the
		// style's window background in Classic - and its page's colours pushed in the card's context.
		Vec4 ground = Look.Page ?? ImGui.GetStyle().Colors[(int)ImGuiCol.WindowBg];
		bool? painting = CardPainter.Paint(CardWidth * CWikiCardPainter.Scale, 4000 * CWikiCardPainter.Scale, new Color(ground.X, ground.Y, ground.Z),
			() =>
			{
				Func<string, Texture2D?> pictures = _texture;
				_carding = true;
				_cardEm = CWikiCardPainter.Scale;
				_cardMapMissing = false;
				if (bare)
				{
					_texture = _ => null;
				}
				(int, int) look = PushPage();
				try
				{
					float end = DrawCard(page, footer);
					// Its map's picture drawn, and rendered since - two frames after it was first found - else painted again
					// later. Only the context's last frame counts: on its first the infobox's child is still hidden, its map not
					// asked for. The picture, once drawn, is kept under the card's key.
					bool mapped = page.InfoboxMap is not null && !_cardMapLeft;
					if (mapped && !_cardMapMissing)
					{
						_cardMapSince ??= now;
					}
					return !mapped || (!_cardMapMissing && now - _cardMapSince >= 2) ? end : null;
				}
				finally
				{
					Pop(look);
					_texture = pictures;
					_cardEm = null;
					_carding = false;
				}
			},
			picture =>
			{
				if (copy)
				{
					Export.CopyCard(picture, page, day, bare);
				}
				else
				{
					Export.SaveCard(picture, page, day, bare, byMod);
				}
			});
		if (painting is null)
		{
			// Its map not drawn after three seconds - no map to draw it from, or hours running all the while: left out.
			if (Time.GetTicksMsec() - _cardSince > CardMapWaitMs)
			{
				_cardMapLeft = true;
			}
			return;
		}
		_cardWanted = null;
		_cardAsked = null;
		if (painting == false)
		{
			Toast(_wiki.Words.Text("WIKI_CARD_FAILED", "The card could not be made"));
		}
	}

	/// <summary>
	/// The card being waited for, the real time it was first tried at, and its map: the frame its picture was first seen drawn,
	/// whether a paint found it missing, and whether it is left out - a card with no pictures, or one waited for too long.
	/// </summary>
	private (CWikiPage Page, CDate Day, bool Bare, bool ByMod, bool Copy)? _cardAsked;
	private ulong _cardSince;
	private ulong? _cardMapSince;
	private bool _cardMapMissing, _cardMapLeft;

	/// <summary>
	/// How long a card waits for its map's picture before it is painted without it: three seconds of real time, whatever the
	/// frame rate (until 5 December 2026 180 frames).
	/// </summary>
	private const ulong CardMapWaitMs = 3_000;

	/// <summary>
	/// The colours a page is saved in as a web page (<see cref="CWikiHtmlColours"/>): the window's look's, those its page is
	/// drawn in - in Classic the style's window background, words and table header, as the window has them - its charts'
	/// grid, shades and calendar steps as the window paints them on a light or a dark page, and round the page the bar's
	/// strip (Classic: the page's own).
	/// </summary>
	private CWikiHtmlColours SavedColours()
	{
		CWikiPalette p = Look;
		ImGuiStylePtr style = ImGui.GetStyle();
		Vec4 page = (p.Page ?? style.Colors[(int)ImGuiCol.WindowBg]) with { W = 1f };
		Vec4 text = p.Text ?? style.Colors[(int)ImGuiCol.Text];
		bool light = p.LightPage;
		float ink = light ? 0f : 1f;
		static string Css(Vec4 colour) => CWikiHtmlColours.Css(colour);
		(string, string, string, string) Box(CWikiPalette.CBoxLook? box) => box is { } b
			? (Css(b.Ground), Css(b.Border), Css(b.Band), Css(b.Ink))
			: (Css(p.BoxGround), Css(p.RuleInk(0.35f)), Css(p.Band), Css(p.Heading));
		return new CWikiHtmlColours
		{
			Name = p.Name,
			Light = light,
			Surround = Css(p.Browser ? p.Bar : page),
			Page = Css(page),
			Text = Css(text),
			Muted = Css(p.Muted),
			Quiet = Css(p.Muted),
			Link = Css(p.Link),
			Broken = Css(p.Broken),
			Mark = Css(p.Mark),
			Heading = Css(p.Heading),
			Border = Css(p.RuleInk(0.35f)),
			Faint = Css(p.RuleInk(0.15f)),
			FlagEdge = p.FlagEdge is { } edge ? Css(edge) : "transparent",
			BoxGround = Css(p.BoxGround),
			Band = Css(p.Band),
			TitleBand = p.HeaderBands ? Css(p.Band) : "transparent",
			TableHeader = Css(p.TableHeader ?? style.Colors[(int)ImGuiCol.TableHeaderBg]),
			Total = Css(p.Total),
			Stripe = p.Stripe is { } stripe ? Css(stripe) : "transparent",
			Front = Box(p.FrontBox),
			Featured = Box(p.FeaturedBox),
			Talk = Css(p.BoxGround),
			Grid = Css(new Vec4(ink, ink, ink, 0.12f)),
			Base = Css(text with { W = 0.75f }),
			Shade = Css(new Vec4(ink, ink, ink, 1f)),
			ShadeStrength = 0.07,
			Sides = CWikiHtmlColours.WindowSides,
			Levels = light ? CWikiHtmlColours.WindowLevelsOnLight : CWikiHtmlColours.WindowLevelsOnDark,
			Tints = new[] { 1, 2, 3, 4 }.Select(tint => Css(CWikiChartPainter.Tint(tint, light))).ToArray(),
		};
	}

	/// <summary>The card's face, in the card's context: the page's kind, its infobox, its lead's first sentence, a rule and the footer. Where it ends.</summary>
	private float DrawCard(CWikiPage page, string footer)
	{
		float pad = 14 * Em, inner = CardWidth * Em - 2 * pad;
		PushFont(EWikiFont.Body);
		ImGui.SetCursorPos(new Vec2(pad, pad));
		ImGui.BeginGroup();
		if (page.Kind.Length > 0)
		{
			Coloured(Muted, page.Kind);
		}
		DrawInfobox(page, inner);
		ImGui.Dummy(new Vec2(0, 4 * Em));
		_linked.Clear();
		DrawRuns(CWikiCard.LeadSentence(page.Lead), inner, prose: true);
		_linked.Clear();
		ImGui.Dummy(new Vec2(0, 4 * Em));
		Rule(inner, 0.2f);
		Coloured(Muted, footer);
		ImGui.EndGroup();
		float end = ImGui.GetCursorPosY() - ImGui.GetStyle().ItemSpacing.Y + pad;
		ImGui.PopFont();
		return end;
	}
}
