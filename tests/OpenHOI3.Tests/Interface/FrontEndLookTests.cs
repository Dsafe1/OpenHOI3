using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Frontend;
using OpenHOI3.Interface.Frontend;
using OpenHOI3.Interface.Loading;
using OpenHOI3.Interface.Music;

namespace OpenHOI3.Tests.Interface;

/// <summary>A mod's front end look: <c>docs/mechanics/frontendlook.md</c>.</summary>
public class FrontEndLookTests
{
	private const string Whole = """
		loading_slideshow = {
			folder = "gfx\loadingscreens\openhoi"
			hold = 2
			fade = 0.7
			order = name
		}
		title_music = {
			file = "music/openhoi/title.mp3"
			drop = 43
			fade_out = 0.6
			intro_loop = 4.5
			hit = 44.56
		}
		game_start = {
			sound = "sound/openhoi/game_start.wav"
			music = "music/openhoi/first.mp3"
			dim = 0.25
			fade_in = 4
		}
		main_menu = {
			quick_start = no
			hide = { tutorial_button credits_button }
			scene = {
				darken = 0.35
				grain = 0.06
				push = 1.05
				push_time = 30
				rise = 0.1
				layer = { texture = "gfx/openhoi/sky.png" }
				layer = {
					texture = "gfx/openhoi/smoke.png"
					alpha = 0.8
					lit = 1.5
					drift = { 0.004 -0.001 }
					flow = { -0.001 -0.006 }
					flow_cycle = 8
					flow_turbulence = 0.5
					lit_tint = { 0.75 0.85 1 }
					warp = 0.015
					mask = "gfx/openhoi/sky_mask.png"
					clip = "gfx/openhoi/embers_clip.png"
					flicker = 0.3
					blend = screen
				}
				lightning = {
					every = { 14 5 }
					flashes = { 1 3 }
					sounds = { "sound/openhoi/thunder1.wav" "sound/openhoi/thunder2.wav" }
				}
			}
			entrance = {
				elements = { single_player_button exit_button }
				from = { -40 60 }
				stagger = 0.2
			}
		}
		""";

	[Fact]
	public void TheFileIsReadWhole()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse(Whole, problems.Add);
		Assert.Empty(problems);
		Assert.Equal(new CLoadingSlideshowLook("gfx/loadingscreens/openhoi", 2f, 0.7f, Shuffled: false), look.Slideshow);
		Assert.Equal(new CTitleMusicLook("music/openhoi/title.mp3", 43f, 0.6f, 4.5f, 44.56f), look.TitleMusic);
		Assert.Equal(new CGameStartLook("sound/openhoi/game_start.wav", "music/openhoi/first.mp3", 0.25f, 4f), look.GameStart);
		CMainMenuLook menu = look.MainMenu!;
		Assert.False(menu.QuickStart);
		Assert.Equal(new[] { "tutorial_button", "credits_button" }, menu.Hide);
		CMenuSceneLook scene = menu.Scene!;
		Assert.Equal(0.35f, scene.Darken);
		Assert.Equal(2, scene.Layers.Count);
		// What a layer leaves out is the engine's: whole, still, lit by nothing, laid over by its alpha.
		Assert.Equal(new CMenuLayerLook { Texture = "gfx/openhoi/sky.png" }, scene.Layers[0]);
		CMenuLayerLook smoke = scene.Layers[1];
		Assert.Equal(0.8f, smoke.Alpha);
		// No lit_alpha: a flash changes its colour alone.
		Assert.Equal(0.8f, smoke.LitAlpha);
		Assert.Equal(new Vector2(0.004f, -0.001f), smoke.Drift);
		Assert.Equal(new Vector2(-0.001f, -0.006f), smoke.Flow);
		Assert.Equal(8f, smoke.FlowCycle);
		Assert.Equal(0.5f, smoke.FlowTurbulence);
		Assert.Equal(new Vector3(0.75f, 0.85f, 1f), smoke.LitTint);
		Assert.Equal(EMenuLayerBlend.Screen, smoke.Blend);
		Assert.Equal("gfx/openhoi/embers_clip.png", smoke.Clip);
		Assert.Equal(0.3f, smoke.Flicker);
		Assert.Equal(3f, smoke.FlickerSpeed);
		Assert.Equal(1.05f, scene.Push);
		Assert.Equal(30f, scene.PushTime);
		Assert.Equal(0.1f, scene.Rise);
		// A range written backwards is the same range.
		Assert.Equal(5f, scene.Lightning!.EveryMin);
		Assert.Equal(14f, scene.Lightning.EveryMax);
		Assert.Equal(2, scene.Lightning.Sounds.Count);
		Assert.Equal(new Vector2(-40f, 60f), menu.Entrance!.From);
		Assert.Equal(0.2f, menu.Entrance.Stagger);
		Assert.Equal(0.5f, menu.Entrance.Delay);
	}

	[Fact]
	public void WhatTheEngineDoesNotKnowIsReportedAndPassedOver()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = { hold = 0.1 fade = 9 speed = 3 }
			title_music = { drop = 10 }
			game_start = { dim = 0.5 }
			main_menu = { scene = { layer = { alpha = 0.5 } darken = 2 } quick_start = maybe }
			colour = red
			""", problems.Add);
		// The hold held to its least, the fade to the hold; the unknown key reported.
		Assert.Equal(0.25f, look.Slideshow!.Hold);
		Assert.Equal(0.25f, look.Slideshow.Fade);
		Assert.True(look.Slideshow.Shuffled);
		// Music with no file and a layer with no texture are left out.
		Assert.Null(look.TitleMusic);
		Assert.Null(look.GameStart);
		Assert.Empty(look.MainMenu!.Scene!.Layers);
		Assert.Equal(1f, look.MainMenu.Scene.Darken);
		Assert.True(look.MainMenu.QuickStart);
		Assert.Contains(problems, p => p.Contains("'speed'"));
		Assert.Contains(problems, p => p.Contains("names no file"));
		Assert.Contains(problems, p => p.Contains("names no texture"));
		Assert.Contains(problems, p => p.Contains("darken of 2 is held to 1"));
		Assert.Contains(problems, p => p.Contains("quick_start is yes or no"));
		Assert.Contains(problems, p => p.Contains("'colour' is not a block"));
		Assert.Contains(problems, p => p.Contains("game_start names neither a sound, music nor an opening event"));
		Assert.Equal(9, problems.Count);
	}

	[Fact]
	public void ALayerMayBeAsHighAsTheScreenOnAnyWidth()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			main_menu = { scene = { layer = { texture = "sky.png" } layer = { texture = "name.png" fit = height } } }
			""", problems.Add);
		Assert.Empty(problems);
		Assert.Equal(new[] { false, true }, look.MainMenu!.Scene!.Layers.Select(layer => layer.ByHeight));
		// The same size and height in the middle of 16 to 9 and of a wide screen, where one that covers it is cut at the top.
		Assert.Equal((new Vector2(0, 0), new Vector2(1920, 1080)), CLoadingLayout.ByHeight(1920, 1080, 2560, 1440));
		Assert.Equal((new Vector2(320, 0), new Vector2(1920, 1080)), CLoadingLayout.ByHeight(2560, 1080, 2560, 1440));
		Assert.Equal((new Vector2(0, -180), new Vector2(2560, 1440)), CLoadingLayout.Cover(2560, 1080, 2560, 1440));
	}

	[Fact]
	public void TheSlideshowHoldsThenCrossfadesAndGoesRound()
	{
		var show = new CSlideshow(3, hold: 2f, fade: 0.5f, shuffled: false, _ => 0);
		Assert.Equal((0, -1, 1f), show.Current);
		Assert.Equal(1, show.Next);
		show.Advance(1.4, mayChange: true);
		Assert.Equal((0, -1, 1f), show.Current);
		// At a hold less the fade, the second comes in over the first: halfway into its fade, half the share.
		show.Advance(0.1, true);
		Assert.True(show.Fading);
		show.Advance(0.25, true);
		(int shown, int under, float share) = show.Current;
		Assert.Equal((1, 0), (shown, under));
		Assert.Equal(0.5f, share, 3);
		show.Advance(0.25, true);
		Assert.False(show.Fading);
		Assert.Equal((1, -1, 1f), show.Current);
		// Round past the last to the first.
		for (int i = 0; i < 4; i++)
		{
			show.Advance(1.0, true);
		}
		Assert.Equal(0, show.Current.Shown);
		Assert.Equal((-1, -1, 0f), new CSlideshow(0, 2f, 0.5f, false, _ => 0).Current);
	}

	[Fact]
	public void TheSlideshowHoldsWhereNoChangeIsAllowedAndFinishesAFadeUnderWay()
	{
		var show = new CSlideshow(3, hold: 2f, fade: 0.5f, shuffled: false, _ => 0);
		// The main thread's work: the picture holds however long it takes.
		show.Advance(10, mayChange: false);
		Assert.Equal((0, -1, 1f), show.Current);
		// Allowed again, the next comes in at once.
		show.Advance(0.01, true);
		Assert.True(show.Fading);
		// A fade under way goes on to its end whatever is allowed, and the next then holds.
		show.Advance(0.6, false);
		Assert.False(show.Fading);
		show.Advance(5, false);
		Assert.Equal((1, -1, 1f), show.Current);
	}

	[Fact]
	public void AShuffledSlideshowHoldsEachPictureOnceAndDoesNotBeginWithTheLast()
	{
		var random = new Random(7);
		for (int run = 0; run < 50; run++)
		{
			var show = new CSlideshow(6, 2f, 0.7f, shuffled: true, random.Next, notFirst: 3);
			Assert.Equal(Enumerable.Range(0, 6), show.Order.OrderBy(i => i));
			Assert.NotEqual(3, show.Order[0]);
		}
	}

	/// <summary>How many pictures of an order, taken round, are followed by one of their own group.</summary>
	private static int Pairs(CSlideshow show, int[] groups)
	{
		int[] order = show.Order;
		return Enumerable.Range(0, order.Length)
			.Count(i => groups[order[i]] >= 0 && groups[order[i]] == groups[order[(i + 1) % order.Length]]);
	}

	[Theory]
	[InlineData(0, 1, 2, 3, 4, 5, 6, 7, 2, 1, 8, 0, 3, 9, 4, 6, 0, 3, 2, 1, 4, 5)]		// ten sides, as BlackICE's 22
	[InlineData(0, 0, 1, 1)]		// half and half: one order alone, turned
	[InlineData(0, 0, 0, -1, -1, -1)]		// those in no group stand between them
	[InlineData(0, 0, 0, 1, 1, 2)]
	[InlineData(-1, -1, -1)]
	public void AShuffledSlideshowKeepsTheGroupsApartAllTheWayRound(params int[] groups)
	{
		var random = new Random(11);
		for (int run = 0; run < 300; run++)
		{
			int last = run % groups.Length;
			var show = new CSlideshow(groups.Length, 2f, 0.7f, shuffled: true, random.Next, notFirst: last, groups);
			Assert.Equal(Enumerable.Range(0, groups.Length), show.Order.OrderBy(i => i));
			Assert.Equal(0, Pairs(show, groups));
			Assert.NotEqual(last, show.Order[0]);
		}
	}

	[Fact]
	public void AGroupOfMoreThanHalfKeepsAsFewPairsAsItMust()
	{
		int[] groups = { 0, 0, 0, 0, 0, 1, 1 };
		var random = new Random(3);
		for (int run = 0; run < 100; run++)
		{
			var show = new CSlideshow(groups.Length, 2f, 0.7f, shuffled: true, random.Next, groups: groups);
			Assert.Equal(Enumerable.Range(0, 7), show.Order.OrderBy(i => i));
			Assert.Equal(3, Pairs(show, groups));
		}
		// Nothing but one group, and a single picture: the order as it is.
		Assert.Equal(2, new CSlideshow(2, 2f, 0.7f, true, random.Next, groups: new[] { 0, 0 }).Count);
		Assert.Equal(new[] { 0 }, new CSlideshow(1, 2f, 0.7f, true, random.Next, groups: new[] { 0 }).Order);
	}

	[Fact]
	public void WithoutGroupsTheOrderIsDrawnAsItWas()
	{
		for (int seed = 0; seed < 50; seed++)
		{
			int[] plain = new CSlideshow(9, 2f, 0.7f, true, new Random(seed).Next, notFirst: 4).Order;
			Assert.Equal(plain, new CSlideshow(9, 2f, 0.7f, true, new Random(seed).Next, 4, Enumerable.Repeat(-1, 9).ToArray()).Order);
		}
		// By name the groups change nothing.
		Assert.Equal(new[] { 0, 1, 2, 3 }, new CSlideshow(4, 2f, 0.7f, false, _ => 0, groups: new[] { 0, 0, 1, 1 }).Order);
	}

	[Fact]
	public void ASlideshowCarriesOnWithThePictureAfterItsLast()
	{
		var first = new CSlideshow(4, hold: 2f, fade: 0.5f, shuffled: true, new Random(5).Next);
		first.Advance(1.5, true);
		first.Advance(0.5, true);
		Assert.Equal(first.Order[1], first.Current.Shown);
		CSlideshow second = first.CarriedOn();
		Assert.Equal(first.Order, second.Order);
		Assert.Equal((first.Order[2], -1, 1f), second.Current);
		// It holds its whole time from the beginning, and is stopped here in the fade: the one coming in counts as seen.
		second.Advance(1.4, true);
		Assert.False(second.Fading);
		second.Advance(0.1, true);
		Assert.True(second.Fading);
		Assert.Equal(first.Order[0], second.CarriedOn().Current.Shown);
		Assert.Equal((-1, -1, 0f), new CSlideshow(0, 2f, 0.5f, true, _ => 0).CarriedOn().Current);
	}

	[Fact]
	public void ASlideshowsGroupsAreReadAndFoundByTheFilesNames()
	{
		var problems = new List<string>();
		CLoadingSlideshowLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = {
				carry_on = yes
				groups = { north = { one Two.JPG } south = { three one missing } }
			}
			""", problems.Add).Slideshow!;
		Assert.Empty(problems);
		Assert.True(look.CarryOn);
		Assert.Equal(new[] { "north", "south" }, look.Groups.Select(group => group.Name));
		string[] files = { "/mod/pictures/four.png", "/mod/pictures/One.jpg", "/mod/pictures/three.dds", "/mod/pictures/two.jpg" };
		Assert.Equal(new[] { -1, 0, 1, 0 }, look.GroupsOf(files, problems.Add));
		Assert.Equal(2, problems.Count);
		Assert.Contains(problems, p => p.Contains("'one' is in two groups, north and south"));
		Assert.Contains(problems, p => p.Contains("'missing', which is no picture"));

		problems.Clear();
		CLoadingSlideshowLook plain = CFrontEndLookReader.Parse("loading_slideshow = { }", problems.Add).Slideshow!;
		Assert.False(plain.CarryOn);
		Assert.Empty(plain.Groups);
		Assert.Empty(problems);
		CFrontEndLookReader.Parse("loading_slideshow = { groups = { a = { x } a = { y } loose } }", problems.Add);
		Assert.Equal(2, problems.Count);
	}

	[Fact]
	public void ACoveringPictureFillsTheScreenAndIsCentred()
	{
		// A 16:9 picture on a 16:10 screen: scaled to the height, the sides cut equally.
		(Vector2 at, Vector2 size) = CLoadingLayout.Cover(1680f, 1050f, 1920f, 1080f);
		Assert.Equal(1050f, size.Y, 3);
		Assert.Equal(1866.667f, size.X, 2);
		Assert.Equal(-(size.X - 1680f) / 2f, at.X, 3);
		Assert.Equal(0f, at.Y, 3);
	}

	[Fact]
	public void TheIntroGoesBackBeforeTheDropAndFadesInLoudness()
	{
		Assert.Null(CTitleCue.IntroSeek(42.9, drop: 43f, introLoop: 4.5f));
		Assert.Equal(4.5, CTitleCue.IntroSeek(43.0, 43f, 4.5f));
		Assert.Equal(1f, CTitleCue.FadeGain(0, 0.6f));
		Assert.Equal(0.5f, CTitleCue.FadeGain(0.3, 0.6f), 4);
		Assert.Equal(0f, CTitleCue.FadeGain(0.7, 0.6f));
		// Half the loudness is six decibels down.
		Assert.Equal(-6.02f, CTitleCue.Decibels(0f, 0.5f), 2);
		Assert.Equal(-80f, CTitleCue.Decibels(-3f, 0f));
	}

	[Fact]
	public void AStrikeFlashesItsFlashesDiesAwayAndBringsItsThunder()
	{
		var look = new CLightningLook
		{
			EveryMin = 5f, EveryMax = 5f, FlashesMin = 2, FlashesMax = 2, Flash = 0.1f, Gap = 0.1f, Afterglow = 0.5f,
			Sounds = new List<string> { "a.wav", "b.wav" }, SoundDelayMin = 1f, SoundDelayMax = 1f,
		};
		// Every draw the top of its range: the strengths 1, the second sound.
		var lightning = new CLightning(look, () => 0.999999);
		Assert.Equal(double.PositiveInfinity, lightning.NextStrike);
		lightning.Strike(10);
		Assert.Equal(15, lightning.NextStrike, 3);
		Assert.Equal(0f, lightning.Flash(10));
		Assert.Equal(1f, lightning.Flash(10.01), 2);
		// Dark between the two flashes, the second at 10.2, and the last dying away over the afterglow.
		Assert.Equal(0f, lightning.Flash(10.15));
		Assert.Equal(1f, lightning.Flash(10.21), 2);
		Assert.InRange(lightning.Flash(10.5), 0.1f, 0.9f);
		Assert.Equal(0f, lightning.Flash(10.8));
		Assert.Empty(lightning.Thunders(10.9));
		Assert.Equal(new[] { 1 }, lightning.Thunders(11.0));
		Assert.Empty(lightning.Thunders(12));
		// The lightning's own strike when it is due.
		lightning.Advance(15);
		Assert.Equal(1f, lightning.Flash(15.01), 2);
		// The entrance's strike is at full strength whatever the draw.
		var dim = new CLightning(look, () => 0.0);
		dim.Strike(0);
		Assert.Equal(0.55f, dim.Flash(0.01), 2);
		dim.Strike(10, full: true);
		Assert.Equal(1f, dim.Flash(10.01), 2);
		// And the greatest the look allows: as many flashes as it gives a strike, though the draw would give the fewest.
		var few = new CLightning(look with { FlashesMin = 1, FlashesMax = 3 }, () => 0.0);
		few.Strike(0);
		Assert.True(few.Flash(0.41) < 0.1f);
		few.Strike(10, full: true);
		Assert.Equal(1f, few.Flash(10.21), 2);
		Assert.Equal(1f, few.Flash(10.41), 2);
	}

	[Fact]
	public void ThePushCreepsInAndBackEasedAtBothEnds()
	{
		Assert.Equal(1f, CMenuPush.Scale(1.06f, 40f, 0));
		Assert.Equal(1.03f, CMenuPush.Scale(1.06f, 40f, 20), 4);
		Assert.Equal(1.06f, CMenuPush.Scale(1.06f, 40f, 40), 4);
		Assert.Equal(1f, CMenuPush.Scale(1.06f, 40f, 80), 4);
		// Slow at the ends: a tenth of the way in time is under a fortieth of the way in size.
		Assert.True(CMenuPush.Scale(1.06f, 40f, 4) - 1f < 0.06f / 40f);
		Assert.Equal(1f, CMenuPush.Scale(1f, 40f, 20));
	}

	[Fact]
	public void TheEntranceRevealsThenBringsInEachElementInTurn()
	{
		var entrance = new CEntrance(new CEntranceLook
		{
			Reveal = 0.4f, Elements = new List<string> { "a", "b" }, From = new Vector2(0f, 60f), Delay = 0.5f, Stagger = 0.2f, Time = 0.5f,
		});
		Assert.Equal(0f, entrance.Revealed(0));
		Assert.Equal(1f, entrance.Revealed(0.4));
		Assert.Equal((new Vector2(0f, 60f), 0f, false), entrance.Element(0, 0.5));
		(Vector2 offset, float alpha, bool arrived) = entrance.Element(0, 0.75);
		// Halfway in time, seven eighths of the way: it eases out.
		Assert.Equal(7.5f, offset.Y, 3);
		Assert.Equal(0.875f, alpha, 3);
		Assert.False(arrived);
		Assert.True(entrance.Element(0, 1.0).Arrived);
		Assert.False(entrance.Element(1, 1.0).Arrived);
		Assert.False(entrance.Over(1.1));
		Assert.True(entrance.Over(1.21));
	}

	[Fact]
	public void ALoadingLineIsPlacedWhereItSaysAndDefaultsTheRest()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = {
				line = { align = right margin = 40 bottom = 70 shadow = 0.5 rule = 90 rule_color = { 1 0 0 } }
			}
			""", problems.Add);
		Assert.Empty(problems);
		Assert.Equal(new CLoadingLineLook(ELoadingLineAlign.Right, 40f, 70f, 0.5f, 90f, new Vector3(1f, 0f, 0f)), look.Slideshow!.Line);

		CFrontEndLook plain = CFrontEndLookReader.Parse("loading_slideshow = { line = { } }", problems.Add);
		Assert.Empty(problems);
		Assert.Equal(new CLoadingLineLook(ELoadingLineAlign.Left, CLoadingLineLook.DefaultMargin, CLoadingLineLook.DefaultBottom,
			CLoadingLineLook.DefaultShadow, 0f, CLoadingLineLook.DefaultRuleColour), plain.Slideshow!.Line);
		Assert.Null(CFrontEndLookReader.Parse("loading_slideshow = { }", problems.Add).Slideshow!.Line);

		CFrontEndLookReader.Parse("loading_slideshow = { line = { align = up } }", problems.Add);
		Assert.Single(problems);
	}

	[Fact]
	public void ALoadingSlideshowMayNameAScene()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = { scene = "interface/openhoi/scenes/loading.tscn" }
			""", problems.Add);
		Assert.Empty(problems);
		Assert.Equal("interface/openhoi/scenes/loading.tscn", look.Slideshow!.Scene);
		Assert.Null(CFrontEndLookReader.Parse("loading_slideshow = { }", problems.Add).Slideshow!.Scene);
	}

	[Fact]
	public void ALoadingLineMayStandOnAPlateNumberedOverItsSteps()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = {
				line = {
					number = yes
					plate = "gfx/openhoi/loading/plate.png"
					segments = { count = 24 width = 13 height = 8 gap = 6 left = 28 bottom = 40 }
				}
			}
			""", problems.Add);
		Assert.Empty(problems);
		CLoadingLineLook line = look.Slideshow!.Line!;
		Assert.True(line.Number);
		Assert.Equal("gfx/openhoi/loading/plate.png", line.Plate);
		Assert.Equal(new CLoadingSegmentsLook(24, 13f, 8f, 6f, 28f, 40f, CLoadingSegmentsLook.DefaultOff), line.Segments);

		CLoadingLineLook plain = CFrontEndLookReader.Parse("loading_slideshow = { line = { } }", problems.Add).Slideshow!.Line!;
		Assert.False(plain.Number);
		Assert.Null(plain.Plate);
		Assert.Null(plain.Segments);
	}

	[Fact]
	public void ButtonLooksAreFoundByTheirSpriteAndWhatIsNotKnownIsReported()
	{
		var problems = new List<string>();
		CButtonLooks looks = CButtonLookReader.Parse("""
			button_look = {
				sprite = "GFX_frontend_button"
				glass = { shape = over blur = 3 darken = 0.1 }
				over = "gfx/openhoi/interface/lit.png"
				over_in = 0.1
				over_out = 0.4
				over_text_color = { 1 1 1 }
				lightning = 0.9
			}
			button_look = { sprite = "GFX_other" text_color = { 0.5 0.5 0.5 } chosen = "mark.png" chosen_text_color = { 1 0 0 } shine = 2 }
			button_look = { sprite = "gfx_frontend_button" lightning = 3 }
			button_look = { over = "x.png" }
			buttons = { }
			""", problems.Add);
		Assert.Equal(2, looks.Count);
		CButtonLook look = looks.Find("gfx_FRONTEND_button")!;
		Assert.Equal(new CGlassLook(3f, 0.1f, CGlassLook.DefaultTint, CGlassLook.DefaultGrain, WithOver: true), look.Glass);
		Assert.Equal("gfx/openhoi/interface/lit.png", look.Over);
		Assert.Equal(0.1f, look.OverIn);
		Assert.Equal(0.4f, look.OverOut);
		Assert.Null(look.TextColour);
		Assert.Equal(Vector3.One, look.OverTextColour);
		Assert.Equal(0.9f, look.Lightning);

		CButtonLook other = looks.Find("GFX_other")!;
		Assert.Null(other.Glass);
		Assert.Equal("", other.Over);
		Assert.Equal(new Vector3(0.5f, 0.5f, 0.5f), other.TextColour);
		Assert.Null(other.OverTextColour);
		Assert.Equal("mark.png", other.Chosen);
		Assert.Equal(new Vector3(1f, 0f, 0f), other.ChosenTextColour);
		Assert.Equal("", look.Chosen);
		Assert.Null(look.ChosenTextColour);
		Assert.Null(looks.Find("GFX_nothing"));

		// shine unknown, the sprite twice, a look with no sprite, a block that is no look
		Assert.Equal(4, problems.Count);
		Assert.Contains(problems, p => p.Contains("shine"));
		Assert.Contains(problems, p => p.Contains("twice"));
		Assert.Contains(problems, p => p.Contains("names no sprite"));
		Assert.Contains(problems, p => p.Contains("'buttons'"));
	}

	[Fact]
	public void TheGameStartsLeaveIsReadAndIsNoughtWhereNotGiven()
	{
		var problems = new List<string>();
		Assert.Equal(1.4f, CFrontEndLookReader.Parse("game_start = { sound = \"a.wav\" leave = 1.4 }", problems.Add).GameStart!.Leave);
		Assert.Equal(0f, CFrontEndLookReader.Parse("game_start = { sound = \"a.wav\" }", problems.Add).GameStart!.Leave);
		Assert.Empty(problems);
	}

	[Fact]
	public void TheOpeningEventIsReadAndMayStandAlone()
	{
		var problems = new List<string>();
		Assert.Equal(59990, CFrontEndLookReader.Parse("game_start = { opening_event = 59990 }", problems.Add).GameStart!.OpeningEvent);
		Assert.Equal(0, CFrontEndLookReader.Parse("game_start = { sound = \"a.wav\" }", problems.Add).GameStart!.OpeningEvent);
		Assert.Empty(problems);
	}

	[Fact]
	public void TheLobbyLaysItsShieldsUnlessAModsSceneShowsTheMajorsItself()
	{
		var problems = new List<string>();
		Assert.True(CFrontEndLookReader.Parse("lobby = { fade = 1 }", problems.Add).Lobby!.Shields);
		Assert.False(CFrontEndLookReader.Parse("lobby = { shields = no }", problems.Add).Lobby!.Shields);
		Assert.Empty(problems);
	}

	[Fact]
	public void TheLobbysArrivalIsReadAndItsCameraComesUpToTheLobbysView()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			lobby = {
				fade = 1.24
				camera = { tilt = 0.95 height = 260 from = { 0 170 } time = 4 }
				focus = { blur = 5 dark = 0.6 delay = 1 time = 2 }
				group = { elements = { a b } from = { -320 0 } delay = 2 stagger = 0.5 time = 1 }
				group = { elements = { c } }
				spin = 3
			}
			""", problems.Add);
		CLobbyLook lobby = look.Lobby!;
		Assert.Equal(1.24f, lobby.Fade);
		Assert.Equal(0.95f, lobby.Camera!.Tilt);
		Assert.Equal(260f, lobby.Camera.Height);
		Assert.Equal(new Vector2(0, 170), lobby.Camera.From);
		Assert.Equal(new CLobbyFocusLook { Blur = 5f, Dark = 0.6f, Delay = 1f, Time = 2f }, lobby.Focus);
		Assert.Equal(2, lobby.Groups.Count);
		Assert.Equal(new[] { "a", "b" }, lobby.Groups[0].Elements);
		Assert.Single(problems);
		Assert.Contains("spin", problems[0]);

		var arrival = new CLobbyArrival(lobby);
		// The menu over the map at first, gone after its fade.
		Assert.Equal(1f, arrival.Menu(0));
		Assert.Equal(0f, arrival.Menu(1.24));
		// The camera from its start, leant back and low, south of the lobby's middle, to the lobby's own view.
		(float tilt, float height, Vector2 offset) = arrival.Camera(0, 900f);
		Assert.Equal(0.95f, tilt, 3);
		Assert.Equal(260f, height, 1);
		Assert.Equal(new Vector2(0, 170), offset);
		(tilt, height, offset) = arrival.Camera(2, 900f);
		Assert.Equal(0.475f, tilt, 3);
		Assert.Equal(MathF.Sqrt(260f * 900f), height, 1);
		(tilt, height, offset) = arrival.Camera(4, 900f);
		Assert.Equal(0f, tilt);
		Assert.Equal(900f, height, 1);
		Assert.Equal(Vector2.Zero, offset);
		// The map out of focus and dark until its delay, half way at the middle of its time, sharp and light after.
		Assert.Equal((5f, 0.6f), arrival.Focus(0.5));
		(float blur, float dark) = arrival.Focus(2);
		Assert.Equal(2.5f, blur, 3);
		Assert.Equal(0.3f, dark, 3);
		Assert.Equal((0f, 0f), arrival.Focus(3));
		// The second of a group starts its stagger after the first; nothing is over before the last element has come.
		Assert.Equal(0f, arrival.Element(0, 1, 2.4).Alpha);
		Assert.True(arrival.Element(0, 1, 3.5).Arrived);
		Assert.False(arrival.Over(3.9));
		Assert.True(arrival.Over(arrival.Length));
		Assert.True(arrival.Over(4));
	}

	[Fact]
	public void AMapLookIsReadWithWhatItLeavesAsDefaultMapSays()
	{
		var problems = new List<string>();
		OpenHOI3.Content.Map.CMapLook look = OpenHOI3.Content.Map.CMapLookReader.Parse("""
			map_look = { near_at_every_height = yes border_cutoff = 3000 glow = 1 }
			map_look = { border_cutoff = 10 }
			""", problems.Add);
		Assert.True(look.NearAtEveryHeight);
		Assert.Equal(3000f, look.BorderCutoff);
		// glow unknown; a second look not read
		Assert.Equal(2, problems.Count);
		OpenHOI3.Content.Map.CMapLook plain = OpenHOI3.Content.Map.CMapLookReader.Parse("map_look = { }", problems.Add);
		Assert.False(plain.NearAtEveryHeight);
		Assert.Null(plain.BorderCutoff);
		Assert.Null(plain.CountryColours);

		problems.Clear();
		OpenHOI3.Content.Map.CMapLook coloured = OpenHOI3.Content.Map.CMapLookReader.Parse("""
			map_look = { country_colours = { GER = { 86 109 95 } ITA = { 110 151 300 } FRA = { 99 131 } GER = { 0 0 0 } } }
			""", problems.Add);
		Assert.Single(coloured.CountryColours!);
		Assert.Equal(new OpenHOI3.Sim.CColor(86 / 255f, 109 / 255f, 95 / 255f), coloured.CountryColours!["GER"]);
		// ITA's 300, FRA's two figures, GER twice
		Assert.Equal(3, problems.Count);
	}

	[Fact]
	public void AWindowsViewTakesTheElementsItNamesAndOneWantingAPartIsLeftOut()
	{
		var problems = new List<string>();
		CWindowMotions motions = CWindowMotionReader.Parse("""
			window_view = {
				window = "country_technology"
				at = { 256 105 }
				size = { 608 560 }
				scale = 1.3
				elements = { tech_tree bg_tech_* }
				in = { time = 0.32 zoom = 0.86 }
			}
			window_view = { window = "other" size = { 10 10 } }
			window_motion = { window = "tech_tree" change = { time = 0.2 } }
			window_motion = { window = "openhoi_tech_home" out = { zoom = 9 } }
			""", problems.Add);
		Assert.Equal(1, motions.ViewCount);
		CWindowViewLook view = motions.FindView("COUNTRY_TECHNOLOGY")!;
		Assert.Equal(new Vector2(256f, 105f), view.At);
		Assert.Equal(new Vector2(608f, 560f), view.Size);
		Assert.Equal(1.3f, view.Scale);
		Assert.True(view.Takes("tech_tree"));
		Assert.True(view.Takes("bg_tech_nation_folder"));
		Assert.False(view.Takes("tech_details"));
		Assert.NotNull(motions.Find("tech_tree"));
		// A view's ways in and out, and a motion's zoom - 1 where not written, a figure past its range held to it.
		Assert.Equal(0.86f, view.In!.Zoom);
		Assert.True(view.In.Fade);
		Assert.Null(view.Out);
		Assert.Equal(1f, motions.Find("tech_tree")!.Change!.Zoom);
		Assert.Equal(4f, motions.Find("openhoi_tech_home")!.Out!.Zoom);
		Assert.Null(motions.FindView("other"));
		Assert.Contains(problems, p => p.Contains("left out", StringComparison.Ordinal));
		Assert.Equal(2, problems.Count);     // and the zoom past its range
	}

	[Fact]
	public void AWayInMayBringTheWindowsPartsInOneAfterAnother()
	{
		var problems = new List<string>();
		CWindowMotions motions = CWindowMotionReader.Parse("""
			window_motion = { window = "menu_panel" in = { time = 0.2 stagger = { step = 0.06 time = 0.35 slide = { -48 0 } } } }
			window_motion = { window = "menu_save" in = { stagger = { } } out = { time = 0.2 } }
			window_motion = { window = "plain" in = { time = 0.2 } }
			""", problems.Add);
		CWindowStaggerLook stagger = motions.Find("menu_panel")!.In!.Stagger!;
		Assert.Equal(0.06f, stagger.Step);
		Assert.Equal(0.35f, stagger.Time);
		Assert.Equal(new Vector2(-48f, 0f), stagger.Slide);
		// Not written: a twentieth of a second apart, three tenths each, from where they rest.
		Assert.Equal(new CWindowStaggerLook(), motions.Find("menu_save")!.In!.Stagger);
		Assert.Null(motions.Find("plain")!.In!.Stagger);
		Assert.Empty(problems);
	}

	[Fact]
	public void AWindowMayHushTheMusicWhileItIsShown()
	{
		var problems = new List<string>();
		CWindowMotions motions = CWindowMotionReader.Parse("""
			window_hush = { window = "menu_settings" fade = 0.7 back = 1.2 echo = 0.4 level = 0.3 }
			window_hush = { window = "menu_settings_ingame" }
			window_hush = { fade = 1 }
			window_motion = { window = "menu_settings" in = { time = 0.3 } }
			""", problems.Add);
		Assert.Equal(2, motions.HushCount);
		CWindowHushLook hush = motions.FindHush("MENU_SETTINGS")!;
		Assert.Equal(0.7f, hush.Fade);
		Assert.Equal(1.2f, hush.Back);
		Assert.Equal(0.4f, hush.Echo);
		Assert.Equal(0.3f, hush.Level);
		// Not written: six tenths to die away, eight to come back, the echo at half.
		Assert.Equal(new CWindowHushLook { Window = "menu_settings_ingame" }, motions.FindHush("menu_settings_ingame"));
		Assert.NotNull(motions.Find("menu_settings"));
		Assert.Null(motions.FindHush("menu"));
		Assert.Single(problems);       // the hush naming no window
	}

	[Fact]
	public void AButtonLookMayPutItsWordsLeftOrRightOnItsPicture()
	{
		var problems = new List<string>();
		CButtonLooks looks = CButtonLookReader.Parse("""
			button_look = { sprite = "GFX_left" text_align = left text_inset = 40 }
			button_look = { sprite = "GFX_right" text_align = right }
			button_look = { sprite = "GFX_plain" }
			button_look = { sprite = "GFX_odd" text_align = sideways }
			""", problems.Add);
		Assert.Equal(EButtonTextAlign.Left, looks.Find("GFX_left")!.TextAlign);
		Assert.Equal(40f, looks.Find("GFX_left")!.TextInset);
		Assert.Equal(EButtonTextAlign.Right, looks.Find("GFX_right")!.TextAlign);
		Assert.Equal(EButtonTextAlign.Centre, looks.Find("GFX_plain")!.TextAlign);
		Assert.Equal(EButtonTextAlign.Centre, looks.Find("GFX_odd")!.TextAlign);
		Assert.Single(problems);
	}

	[Fact]
	public void WindowMotionsAreFoundByTheirWindowAndWhatIsNotKnownIsReported()
	{
		var problems = new List<string>();
		CWindowMotions motions = CWindowMotionReader.Parse("""
			window_motion = {
				window = "victory_conditions_window"
				in = { time = 0.32 slide = { 560 0 } blur = 12 delay = 0.25 }
				out = { time = 9 slide = { 560 0 } fade = no shake = 1 }
			}
			window_motion = { window = "VICTORY_conditions_window" in = { time = 1 } }
			window_motion = { window = "other" change = { time = 0.2 slide = { 0 0 } } }
			window_motion = { in = { time = 1 } }
			windows = { }
			""", problems.Add);
		Assert.Equal(2, motions.Count);
		CWindowMotionLook look = motions.Find("Victory_Conditions_Window")!;
		Assert.Equal(new CWindowMoveLook { Time = 0.32f, Slide = new Vector2(560f, 0f), Fade = true, Blur = 12f, Delay = 0.25f }, look.In);
		// A figure out of its range is held to it and reported; a key the engine does not know is reported.
		Assert.Equal(new CWindowMoveLook { Time = 5f, Slide = new Vector2(560f, 0f), Fade = false, Blur = 0f }, look.Out);
		CWindowMotionLook other = motions.Find("other")!;
		Assert.Null(other.In);
		Assert.Null(other.Out);
		// A change alone: how what the window shows goes when a screen shows other things in it.
		Assert.Equal(new CWindowMoveLook { Time = 0.2f }, other.Change);
		Assert.Null(look.Change);
		Assert.Null(motions.Find("nothing"));
		Assert.Contains(problems, p => p.Contains("time", StringComparison.Ordinal));
		Assert.Contains(problems, p => p.Contains("shake", StringComparison.Ordinal));
		Assert.Contains(problems, p => p.Contains("twice", StringComparison.Ordinal));
		Assert.Contains(problems, p => p.Contains("names no window", StringComparison.Ordinal));
		Assert.Contains(problems, p => p.Contains("'windows'", StringComparison.Ordinal));
		Assert.Equal(5, problems.Count);
	}

	[Fact]
	public void A_scene_and_a_slideshow_of_a_themes_stand_beside_those_that_say_none()
	{
		var problems = new List<string>();
		CFrontEndLook look = CFrontEndLookReader.Parse("""
			loading_slideshow = { folder = "gfx/a" hold = 3 }
			loading_slideshow = { theme = military folder = "gfx/b" }
			main_menu = {
				scene = { darken = 0.4 layer = { texture = "a.jpg" } }
				scene = { theme = military darken = 0.1 layer = { texture = "b.jpg" } }
			}
			""", problems.Add);
		Assert.Empty(problems);
		Assert.Equal(("gfx/a", "gfx/b", "gfx/a"), (look.SlideshowFor("")!.Folder, look.SlideshowFor("Military")!.Folder, look.SlideshowFor("other")!.Folder));
		CMainMenuLook menu = look.MainMenu!;
		Assert.Equal(0.4f, menu.Scene!.Darken);
		Assert.Same(menu.Scene, menu.SceneFor(new[] { "black_ice" }));
		Assert.Same(menu.Themed[0], menu.SceneFor(new[] { "military_night", "military", "black_ice" }));
	}
}
