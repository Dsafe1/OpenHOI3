using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Content.Frontend;

/// <summary>
/// Reads a mod's <c>interface/openhoi/frontend.txt</c> (<c>docs/mechanics/frontendlook.md</c>, section 1): in an enhanced
/// game alone, each of its three blocks from the frontmost layer whose file has it. A key the engine does not know is
/// reported and passed over, a figure out of its range reported and held to it.
/// </summary>
public static class CFrontEndLookReader
{
	/// <summary>The file, relative to a layer, in the folder the original never opens.</summary>
	public const string FileName = "interface/openhoi/frontend.txt";

	public const string SlideshowKey = "loading_slideshow";
	public const string TitleMusicKey = "title_music";
	public const string GameStartKey = "game_start";
	public const string MainMenuKey = "main_menu";
	public const string LobbyKey = "lobby";

	/// <summary>What the folders declare; <see cref="CFrontEndLook.None"/> in a faithful game and where no layer has the file.</summary>
	public static CFrontEndLook Read(CDirectorySettings directories, Action<string>? warn = null)
	{
		warn ??= CDiagnostics.Problem;
		if (!Rules.CRulesReader.IsEnhanced(directories))
		{
			return CFrontEndLook.None;
		}
		CFrontEndLook look = CFrontEndLook.None;
		foreach (string folder in directories.LayerFolders(Path.GetDirectoryName(FileName)!.Replace('\\', '/')))
		{
			if (CPathCase.Find(Path.Combine(folder, Path.GetFileName(FileName))) is not { } path)
			{
				continue;
			}
			try
			{
				CFrontEndLook its = Read(ClausewitzParser.ParseFile(path), path, warn);
				look = new CFrontEndLook(look.Slideshow ?? its.Slideshow, look.TitleMusic ?? its.TitleMusic, look.MainMenu ?? its.MainMenu,
					look.Lobby ?? its.Lobby, look.GameStart ?? its.GameStart)
				{
					ThemedSlideshows = look.ThemedSlideshows.Concat(its.ThemedSlideshows).ToList(),
				};
			}
			catch (Exception e) when (e is IOException or FormatException)
			{
				warn(CDiagnostics.Located(path, 0, $"could not be read: {e.Message}"));
			}
		}
		return look;
	}

	/// <summary>One file's text. For tests, which have no folder.</summary>
	public static CFrontEndLook Parse(string text, Action<string>? warn = null)
	{
		return Read(ClausewitzParser.Parse(text), "text", warn ?? CDiagnostics.Problem);
	}

	private static CFrontEndLook Read(ClausewitzNode root, string file, Action<string> warn)
	{
		CLoadingSlideshowLook? slideshow = null;
		var themed = new List<CLoadingSlideshowLook>();
		CTitleMusicLook? music = null;
		CMainMenuLook? menu = null;
		CLobbyLook? lobby = null;
		CGameStartLook? start = null;
		foreach (ClausewitzNode node in root.Children)
		{
			var block = new CBlock(node, file, warn);
			switch (node.Key?.ToLowerInvariant())
			{
				case SlideshowKey when node.IsBlock:
					CLoadingSlideshowLook read = Slideshow(block);
					if (read.Theme.Length > 0)
					{
						themed.Add(read);
						break;
					}
					slideshow = read;
					break;
				case TitleMusicKey when node.IsBlock:
					music = Music(block);
					break;
				case MainMenuKey when node.IsBlock:
					menu = Menu(block);
					break;
				case GameStartKey when node.IsBlock:
					start = Start(block);
					break;
				case LobbyKey when node.IsBlock:
					lobby = Lobby(block);
					break;
				default:
					warn(CDiagnostics.Located(file, node.Line, $"'{node.Key ?? node.Value}' is not a block of {FileName}; it may hold "
						+ $"{SlideshowKey}, {TitleMusicKey}, {GameStartKey}, {MainMenuKey} and {LobbyKey}"));
					break;
			}
		}
		return new CFrontEndLook(slideshow, music, menu, lobby, start) { ThemedSlideshows = themed };
	}

	private static CLoadingSlideshowLook Slideshow(CBlock block)
	{
		float hold = block.Float("hold", CLoadingSlideshowLook.DefaultHold, CLoadingSlideshowLook.MinimumHold, 3600f);
		var look = new CLoadingSlideshowLook(
			block.Text("folder", CLoadingSlideshowLook.DefaultFolder),
			hold,
			block.Float("fade", Math.Min(CLoadingSlideshowLook.DefaultFade, hold), 0f, hold),
			block.Choice("order", "shuffled", "name", "shuffled") == "shuffled",
			block.Block("line") is { } line ? Line(line) : null)
		{
			Theme = block.Text("theme", ""),
			Groups = SlideGroups(block),
			CarryOn = block.Bool("carry_on", false),
		};
		block.Done();
		return look;
	}

	/// <summary><c>groups = { name = { picture picture } ... }</c>.</summary>
	private static IReadOnlyList<CLoadingSlideGroup> SlideGroups(CBlock block)
	{
		IReadOnlyList<string> names = block.Entries("groups").Where(entry => entry.Key is not null).Select(entry => entry.Key!)
			.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
		if (names.Count == 0 || block.Block("groups") is not { } groups)
		{
			return Array.Empty<CLoadingSlideGroup>();
		}
		List<CLoadingSlideGroup> read = names.Select(name => new CLoadingSlideGroup(name, groups.Words(name))).ToList();
		groups.Done();
		return read;
	}

	private static CLoadingLineLook Line(CBlock block)
	{
		var look = new CLoadingLineLook(
			block.Choice("align", "left", "left", "centre", "right") switch
			{
				"centre" => ELoadingLineAlign.Centre,
				"right" => ELoadingLineAlign.Right,
				_ => ELoadingLineAlign.Left,
			},
			block.Float("margin", CLoadingLineLook.DefaultMargin, 0f, 4000f),
			block.Float("bottom", CLoadingLineLook.DefaultBottom, 0f, 4000f),
			block.Float("shadow", CLoadingLineLook.DefaultShadow, 0f, 1f),
			block.Float("rule", 0f, 0f, 4000f),
			block.Triple("rule_color", CLoadingLineLook.DefaultRuleColour, 0f, 1f))
		{
			Plate = block.Text("plate", "") is { Length: > 0 } plate ? plate : null,
			Number = block.Bool("number", false),
			Segments = block.Block("segments") is { } segments ? Segments(segments) : null,
		};
		block.Done();
		return look;
	}

	private static CLoadingSegmentsLook Segments(CBlock block)
	{
		var look = new CLoadingSegmentsLook(
			(int)block.Float("count", 12f, 1f, 200f),
			block.Float("width", 12f, 1f, 400f),
			block.Float("height", 8f, 1f, 400f),
			block.Float("gap", 6f, 0f, 400f),
			block.Float("left", 0f, 0f, 4000f),
			block.Float("bottom", 30f, 0f, 4000f),
			block.Triple("off_color", CLoadingSegmentsLook.DefaultOff, 0f, 1f));
		block.Done();
		return look;
	}

	private static CTitleMusicLook? Music(CBlock block)
	{
		string file = block.Text("file", "");
		float drop = block.Float("drop", 0f, 0f, 3600f);
		var look = new CTitleMusicLook(file, drop, block.Float("fade_out", CTitleMusicLook.DefaultFadeOut, 0f, 30f),
			block.Float("intro_loop", 0f, 0f, drop), block.Float("hit", drop, drop, drop + 60f));
		block.Done();
		if (file.Length == 0)
		{
			block.Report("title_music names no file, and is left out");
			return null;
		}
		return look;
	}

	private static CGameStartLook? Start(CBlock block)
	{
		var look = new CGameStartLook(block.Text("sound", ""), block.Text("music", ""),
			block.Float("dim", CGameStartLook.DefaultDim, 0f, 1f), block.Float("fade_in", CGameStartLook.DefaultFadeIn, 0f, 60f),
			block.Float("leave", 0f, 0f, 10f), (int)block.Float("opening_event", 0f, 0f, 9999999f));
		block.Done();
		if (look.Sound.Length == 0 && look.Music.Length == 0 && look.OpeningEvent == 0)
		{
			block.Report("game_start names neither a sound, music nor an opening event, and is left out");
			return null;
		}
		return look;
	}

	private static CMainMenuLook Menu(CBlock block)
	{
		List<CMenuSceneLook> scenes = block.Blocks("scene").Select(Scene).ToList();
		var look = new CMainMenuLook
		{
			QuickStart = block.Bool("quick_start", true),
			Hide = block.Words("hide"),
			Scene = scenes.FirstOrDefault(scene => scene.Theme.Length == 0),
			Themed = scenes.Where(scene => scene.Theme.Length > 0).ToList(),
			Entrance = block.Block("entrance") is { } entrance ? Entrance(entrance) : null,
		};
		block.Done();
		return look;
	}

	private static CMenuSceneLook Scene(CBlock block)
	{
		var look = new CMenuSceneLook
		{
			Theme = block.Text("theme", ""),
			Darken = block.Float("darken", 0f, 0f, 1f),
			Grain = block.Float("grain", 0f, 0f, 1f),
			Vignette = block.Float("vignette", 0f, 0f, 1f),
			Push = block.Float("push", 1f, 1f, 2f),
			PushTime = block.Float("push_time", 40f, 1f, 3600f),
			Rise = block.Float("rise", 0f, 0f, 0.5f),
			Layers = block.Blocks("layer").Select(Layer).Where(layer => layer is not null).Select(layer => layer!).ToList(),
			Lightning = block.Block("lightning") is { } lightning ? Lightning(lightning) : null,
		};
		block.Done();
		return look;
	}

	private static CMenuLayerLook? Layer(CBlock block)
	{
		var look = new CMenuLayerLook
		{
			Texture = block.Text("texture", ""),
			ByHeight = block.Choice("fit", "cover", "cover", "height") == "height",
			Alpha = block.Float("alpha", 1f, 0f, 1f),
			Lit= block.Float("lit", 0f, 0f, 100f),
			LitTint = block.Triple("lit_tint", Vector3.One, 0f, 1f),
			CropStart = block.Pair("crop_start", Vector2.Zero, 0f, 0.45f),
			CropEnd = block.Pair("crop_end", Vector2.One, 0.55f, 1f),
			Drift = block.Pair("drift", Vector2.Zero, -10f, 10f),
			Flow = block.Pair("flow", Vector2.Zero, -1f, 1f),
			FlowCycle = block.Float("flow_cycle", 6f, 0.5f, 600f),
			FlowTurbulence = block.Float("flow_turbulence", 0f, 0f, 10f),
			Warp = block.Float("warp", 0f, 0f, 1f),
			WarpSpeed = block.Float("warp_speed", 0.05f, 0f, 100f),
			WarpScale = block.Float("warp_scale", 3f, 0.01f, 1000f),
			Mask = block.Text("mask", ""),
			Clip = block.Text("clip", ""),
			Flicker = block.Float("flicker", 0f, 0f, 1f),
			FlickerSpeed = block.Float("flicker_speed", 3f, 0f, 100f),
			Glitch = block.Float("glitch", 0f, 0f, 1f),
			Blend = block.Choice("blend", "mix", "mix", "add", "screen") switch
			{
				"add" => EMenuLayerBlend.Add,
				"screen" => EMenuLayerBlend.Screen,
				_ => EMenuLayerBlend.Mix,
			},
		};
		// The alpha at a full flash is the alpha's own where the layer says nothing of it: a flash then changes its colour alone.
		look = look with { LitAlpha = block.Float("lit_alpha", look.Alpha, 0f, 1f) };
		block.Done();
		if (look.Texture.Length == 0)
		{
			block.Report("a layer names no texture, and is left out");
			return null;
		}
		return look;
	}

	private static CLightningLook Lightning(CBlock block)
	{
		Vector2 every = block.Pair("every", new Vector2(5f, 14f), 0.1f, 3600f);
		Vector2 flashes = block.Pair("flashes", new Vector2(1f, 3f), 1f, 20f);
		Vector2 delay = block.Pair("sound_delay", new Vector2(0.2f, 1.4f), 0f, 30f);
		var look = new CLightningLook
		{
			EveryMin = Math.Min(every.X, every.Y),
			EveryMax = Math.Max(every.X, every.Y),
			FlashesMin = (int)Math.Min(flashes.X, flashes.Y),
			FlashesMax = (int)Math.Max(flashes.X, flashes.Y),
			Flash = block.Float("flash", 0.09f, 0.01f, 5f),
			Gap = block.Float("gap", 0.07f, 0f, 5f),
			Afterglow = block.Float("afterglow", 0.6f, 0f, 10f),
			Sounds = block.Words("sounds"),
			SoundDelayMin = Math.Min(delay.X, delay.Y),
			SoundDelayMax = Math.Max(delay.X, delay.Y),
		};
		block.Done();
		return look;
	}

	private static CLobbyLook Lobby(CBlock block)
	{
		var look = new CLobbyLook
		{
			Fade = block.Float("fade", 1.2f, 0f, 30f),
			Camera = block.Block("camera") is { } camera ? LobbyCamera(camera) : null,
			Focus = block.Block("focus") is { } focus ? LobbyFocus(focus) : null,
			Groups = block.Blocks("group").Select(Entrance).ToList(),
		};
		block.Done();
		return look;
	}

	private static CLobbyCameraLook LobbyCamera(CBlock block)
	{
		var look = new CLobbyCameraLook
		{
			Tilt = block.Float("tilt", 0.9f, 0f, 1.1f),
			Height = block.Float("height", 330f, 40f, 3000f),
			From = block.Pair("from", new Vector2(0f, 250f), -6000f, 6000f),
			Delay = block.Float("delay", 0f, 0f, 60f),
			Time = block.Float("time", 3f, 0f, 60f),
		};
		block.Done();
		return look;
	}

	private static CLobbyFocusLook LobbyFocus(CBlock block)
	{
		var look = new CLobbyFocusLook
		{
			Blur = block.Float("blur", 4f, 0f, 8f),
			Dark = block.Float("dark", 0.6f, 0f, 1f),
			Delay = block.Float("delay", 0f, 0f, 60f),
			Time = block.Float("time", 3f, 0f, 60f),
		};
		block.Done();
		return look;
	}

	private static CEntranceLook Entrance(CBlock block)
	{
		var look = new CEntranceLook
		{
			Reveal = block.Float("reveal", 0.35f, 0f, 30f),
			Elements = block.Words("elements"),
			From = block.Pair("from", new Vector2(0f, 60f), -4000f, 4000f),
			Delay = block.Float("delay", 0.5f, 0f, 60f),
			Stagger = block.Float("stagger", 0.12f, 0f, 60f),
			Time = block.Float("time", 0.5f, 0f, 60f),
		};
		block.Done();
		return look;
	}

	/// <summary>
	/// A block being read: each key asked for is marked, and <see cref="Done"/> reports those that were not - a key the
	/// engine does not know, or one written twice, the first of which is the one read.
	/// </summary>
	internal sealed class CBlock
	{
		private readonly ClausewitzNode _node;
		private readonly string _file;
		private readonly Action<string> _warn;
		private readonly HashSet<ClausewitzNode> _read = new(ReferenceEqualityComparer.Instance);

		public CBlock(ClausewitzNode node, string file, Action<string> warn)
		{
			_node = node;
			_file = file;
			_warn = warn;
		}

		public void Report(string message)
		{
			_warn(CDiagnostics.Located(_file, _node.Line, message));
		}

		private void Report(ClausewitzNode at, string message)
		{
			_warn(CDiagnostics.Located(_file, at.Line, message));
		}

		private ClausewitzNode? Take(string key)
		{
			ClausewitzNode? found = _node.Get(key);
			if (found is not null)
			{
				_read.Add(found);
			}
			return found;
		}

		public string Text(string key, string fallback)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return fallback;
			}
			if (node.IsBlock)
			{
				Report(node, $"{_node.Key}'s {key} is a word, not a block");
				return fallback;
			}
			return node.Value!.Replace('\\', '/');
		}

		public float Float(string key, float fallback, float min, float max)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return fallback;
			}
			if (node.IsBlock || !float.TryParse(node.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float value)
				|| !float.IsFinite(value))
			{
				Report(node, $"{_node.Key}'s {key} is not a figure");
				return fallback;
			}
			return Held(node, key, value, min, max);
		}

		private float Held(ClausewitzNode node, string key, float value, float min, float max)
		{
			if (value < min || value > max)
			{
				float held = Math.Clamp(value, min, max);
				Report(node, $"{_node.Key}'s {key} of {value.ToString(CultureInfo.InvariantCulture)} is held to "
					+ held.ToString(CultureInfo.InvariantCulture));
				return held;
			}
			return value;
		}

		public bool Bool(string key, bool fallback)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return fallback;
			}
			switch (node.Value?.ToLowerInvariant())
			{
				case "yes":
					return true;
				case "no":
					return false;
				default:
					Report(node, $"{_node.Key}'s {key} is yes or no");
					return fallback;
			}
		}

		public string Choice(string key, string fallback, params string[] allowed)
		{
			string value = Text(key, fallback).ToLowerInvariant();
			if (!allowed.Contains(value))
			{
				Report(_node.Get(key)!, $"{_node.Key}'s {key} is one of {string.Join(", ", allowed)}");
				return fallback;
			}
			return value;
		}

		/// <summary>A block of three figures, <c>{ a b c }</c>, each held to the range.</summary>
		/// <summary>Whether the block writes the key at all; nothing is marked read.</summary>
		public bool Has(string key)
		{
			return _node.Get(key) is not null;
		}

		public Vector3 Triple(string key, Vector3 fallback, float min, float max)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return fallback;
			}
			float[] figures = Figures(node);
			if (figures.Length != 3 || figures.Any(float.IsNaN))
			{
				Report(node, $"{_node.Key}'s {key} is three figures in braces, {{ a b c }}");
				return fallback;
			}
			return new Vector3(Held(node, key, figures[0], min, max), Held(node, key, figures[1], min, max), Held(node, key, figures[2], min, max));
		}

		private static float[] Figures(ClausewitzNode node)
		{
			return node.IsBlock
				? node.Children.Where(child => child.Key is null && child.Value is not null)
					.Select(child => float.TryParse(child.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : float.NaN)
					.ToArray()
				: Array.Empty<float>();
		}

		/// <summary>A block of two figures, <c>{ a b }</c>, each held to the range.</summary>
		public Vector2 Pair(string key, Vector2 fallback, float min, float max)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return fallback;
			}
			float[] figures = node.IsBlock
				? node.Children.Where(child => child.Key is null && child.Value is not null)
					.Select(child => float.TryParse(child.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : float.NaN)
					.ToArray()
				: Array.Empty<float>();
			if (figures.Length != 2 || figures.Any(float.IsNaN))
			{
				Report(node, $"{_node.Key}'s {key} is two figures in braces, {{ a b }}");
				return fallback;
			}
			return new Vector2(Held(node, key, figures[0], min, max), Held(node, key, figures[1], min, max));
		}

		/// <summary>A block of words, <c>{ a b "c d" }</c>.</summary>
		public IReadOnlyList<string> Words(string key)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return new List<string>();
			}
			if (!node.IsBlock)
			{
				Report(node, $"{_node.Key}'s {key} is a list of words in braces");
				return new List<string>();
			}
			var words = new List<string>();
			foreach (ClausewitzNode child in node.Children)
			{
				if (child.Key is null && child.Value is { } word)
				{
					words.Add(word.Replace('\\', '/'));
				}
				else
				{
					Report(child, $"{_node.Key}'s {key} holds words alone");
				}
			}
			return words;
		}

		/// <summary>A block's entries as they stand, each a key and its node: for a table such as one of colours by tag.</summary>
		public IReadOnlyList<ClausewitzNode> Entries(string key)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return Array.Empty<ClausewitzNode>();
			}
			if (!node.IsBlock)
			{
				Report(node, $"{_node.Key}'s {key} is a block");
				return Array.Empty<ClausewitzNode>();
			}
			return node.Children;
		}

		/// <summary>Told of a fault at an entry of the block.</summary>
		public void ReportAt(ClausewitzNode at, string message)
		{
			Report(at, message);
		}

		public CBlock? Block(string key)
		{
			ClausewitzNode? node = Take(key);
			if (node is null)
			{
				return null;
			}
			if (!node.IsBlock)
			{
				Report(node, $"{_node.Key}'s {key} is a block");
				return null;
			}
			return new CBlock(node, _file, _warn);
		}

		public IEnumerable<CBlock> Blocks(string key)
		{
			foreach (ClausewitzNode node in _node.All(key))
			{
				_read.Add(node);
				if (node.IsBlock)
				{
					yield return new CBlock(node, _file, _warn);
				}
				else
				{
					Report(node, $"{_node.Key}'s {key} is a block");
				}
			}
		}

		/// <summary>Every entry of the block that nothing read reported.</summary>
		public void Done()
		{
			foreach (ClausewitzNode child in _node.Children)
			{
				if (_read.Contains(child))
				{
					continue;
				}
				Report(child, child.Key is null
					? $"{_node.Key} does not take a bare '{child.Value}'"
					: _node.Get(child.Key) is { } first && !ReferenceEquals(first, child)
						? $"{_node.Key}'s {child.Key} is written twice; the first is read"
						: $"{_node.Key} does not take '{child.Key}'");
			}
		}
	}
}
