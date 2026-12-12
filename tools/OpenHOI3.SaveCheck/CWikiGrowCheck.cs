using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using OpenHOI3.Content;
using OpenHOI3.Content.Definitions;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Saves;
using OpenHOI3.Interface.Wiki;
using OpenHOI3.Lua;
using OpenHOI3.Sim;

/// <summary>
/// <c>OpenHOI3.SaveCheck wikigrow &lt;install&gt; &lt;save.hoi3&gt; [pages=N] [steps=H,H,...] [player=TAG] [address ...]</c>: whether
/// a Wiki that grows its indexes with the record says what one that reads the record whole says
/// (<c>CWikiRecord.GrowFrom</c>; <c>docs/mechanics/wiki.md</c>, section 5, <i>The indexes grown with the record</i>). An
/// enhanced save is loaded and played on in steps of so many hours, nobody playing; after each step every page of a
/// crawl from the main page - or the pages given - is made by a Wiki read whole there and then, and set beside the same
/// page of:
/// <list type="bullet">
/// <item>a second Wiki read whole - the control, which must say the same;</item>
/// <item>a Wiki that has lived since the load and never grows an index - a second control, of a Wiki's age;</item>
/// <item>the Wikis that have lived since the load and grow: one warmed and asked every page at every step, one asked
/// only at every other step, one never warmed and asked a seventh of the pages.</item>
/// </list>
/// A page is set beside another as everything public it holds, to any depth - its runs, tables, maps' frames, charts.
/// Each Wiki that has lived has its search's index made for the game as it stands before its pages are: a page's "other
/// uses" note reads the names two pages share as that index was last made, by design, and without it a Wiki whose
/// index is some days old says one note fewer than a Wiki read whole - its age's difference, not the growth's.
/// It tells how many pages differ from the step before, which shows the comparison sees a difference at all; the
/// search's answers to a few words; and the pages again after the window's letting go. Answers 0 where nothing
/// differs, 1 where anything does.
/// </summary>
internal static class CWikiGrowCheck
{
	private const string PagesWord = "pages=", StepsWord = "steps=", PlayerWord = "player=";

	public static int Run(string[] args)
	{
		if (args.Length < 3)
		{
			Console.Error.WriteLine("usage: OpenHOI3.SaveCheck wikigrow <install folder> <save.hoi3> [pages=N] [steps=H,H,...] [player=TAG] [mod=NAME] [address ...]");
			return 2;
		}
		int most = args.FirstOrDefault(a => a.StartsWith(PagesWord, StringComparison.Ordinal)) is { } pagesArgument
			&& int.TryParse(pagesArgument[PagesWord.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out int pagesGiven) ? pagesGiven : 300;
		int[] steps = (args.FirstOrDefault(a => a.StartsWith(StepsWord, StringComparison.Ordinal))?[StepsWord.Length..] ?? "1,23,24,168")
			.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(text => int.Parse(text, CultureInfo.InvariantCulture)).ToArray();
		string player = args.FirstOrDefault(a => a.StartsWith(PlayerWord, StringComparison.Ordinal))?[PlayerWord.Length..] ?? "GER";
		List<CWikiAddress>? given = args.Skip(3).Where(a => a.StartsWith(CWikiAddress.Scheme, StringComparison.OrdinalIgnoreCase))
			.Select(CWikiAddress.Parse).Where(a => a is not null).Select(a => a!.Value).ToList();
		if (given.Count == 0)
		{
			given = null;
		}

		var warnings = new List<string>();
		CDirectorySettings directories = CToolDirectories.At(args[1]);
		CLocalisation localisation = CLocalisation.Load(directories, warn: warnings.Add);
		CCountries countries = CCountries.Load(directories, localisation, warnings.Add);
		CMap map = CMap.Load(directories, warnings.Add);
		using var scripts = new CAiScripts(directories);
		var loading = Stopwatch.StartNew();
		(CGameState state, _) = CSaveLoader.Load(directories, map, localisation, countries, args[2], null, scripts, warnings.Add);
		if (!CWiki.Available(state))
		{
			Console.Error.WriteLine("wikigrow: the save has no playthrough record - an enhanced game's only");
			return 2;
		}
		var simulation = new CSimulation(state);
		Console.WriteLine($"loaded {Path.GetFileName(args[2])} at {state.Date}.{state.Hour} in {loading.ElapsedMilliseconds} ms; the record holds {state.Playthrough.Rows} rows");
		var check = new CRun(state, player, most, () => new CWiki(localisation.Localise) { Map = map, LaidMods = directories.Mods, Rotation = null });
		return check.Play(simulation, steps, given);
	}

	/// <summary>One run of the check: the game, the Wikis that live through it, and what was told so far.</summary>
	private sealed class CRun
	{
		private static readonly string[] Searches = { "cag", "inf", "berlin", "1.", "panzer", "battle of", "a", "von" };

		private readonly CGameState _state;
		private readonly string _player;
		private readonly int _most;
		private readonly Func<CWiki> _make;
		private readonly HashSet<string> _bigTold = new();

		public CRun(CGameState state, string player, int most, Func<CWiki> make)
		{
			_state = state;
			_player = player;
			_most = most;
			_make = make;
		}

		private CWiki Make(bool grows)
		{
			CWiki wiki = _make();
			wiki.GrowsIndexes = grows;
			return wiki;
		}

		public int Play(CSimulation simulation, int[] steps, List<CWikiAddress>? given)
		{
			CGameState state = _state;
			CWiki full = Make(true), sparse = Make(true), cold = Make(true), aged = Make(false);
			Warm(aged);
			Warm(full);
			Warm(sparse);
			List<CWikiAddress> pages = given ?? Crawl(Make(false));
			Console.WriteLine($"{pages.Count} pages: " + string.Join(", ", pages.GroupBy(p => p.Kind).OrderByDescending(g => g.Count()).Select(g => $"{g.Count()} {g.Key}")));
			foreach (CWikiAddress address in pages)
			{
				_ = full.Page(state, address, _player);
				_ = aged.Page(state, address, _player);
				_ = sparse.Page(state, address, _player);
			}
			_ = cold.Page(state, pages[0], _player);

			int failures = 0;
			var before = new Dictionary<string, string>();
			for (int step = 0; step < steps.Length; step++)
			{
				var playing = Stopwatch.StartNew();
				long rowsBefore = state.Playthrough.Rows;
				simulation.RunHours(steps[step]);
				Console.WriteLine($"\nstep {step + 1}: {steps[step]} hours to {state.Date}.{state.Hour} in {playing.ElapsedMilliseconds} ms, {state.Playthrough.Rows - rowsBefore} rows added");

				// The pages of this step: the crawl of the game as it stands, so that new battles and units are among them.
				CWiki whole = Make(false), control = Make(false);
				pages = given ?? Crawl(whole);
				var reference = new Dictionary<string, string>();
				foreach (CWikiAddress address in pages)
				{
					reference[address.ToString()] = Dump(whole.Page(state, address, _player));
				}
				int changed = reference.Count(p => before.TryGetValue(p.Key, out string? was) && was != p.Value);
				Console.WriteLine($"  {pages.Count} pages read whole; {changed} of the {reference.Count(p => before.ContainsKey(p.Key))} also made at the step before differ from then");
				before = reference;

				failures += Compare("control (whole again)", control, pages, reference);
				// The search's index of each Wiki that has lived made for the game as it stands, as the box clicked into makes
				// it: a page's "other uses" note reads the names two pages share as that index was last made, by design
				// (CWiki.AddOtherUses), and a Wiki read whole here has it fresh - so that what is set beside it is the
				// growth alone, not how long ago a search was made. A Wiki that grows takes the names' folding from its
				// index before, which this then tests too.
				FreshSearch(aged);
				failures += Compare("control (lived since the load, never grown)", aged, pages, reference);
				FreshSearch(full);
				failures += Compare("grown, every step", full, pages, reference);
				Console.WriteLine($"    grown: {Names(full, "GrownIndexes")}; made whole again: {Names(full, "RemadeIndexes")}");
				if (step % 2 == 1)
				{
					FreshSearch(sparse);
					failures += Compare("grown, every other step", sparse, pages, reference);
					Console.WriteLine($"    grown: {Names(sparse, "GrownIndexes")}; made whole again: {Names(sparse, "RemadeIndexes")}");
				}
				FreshSearch(cold);
				failures += Compare("grown, never warmed", cold, pages.Where((_, i) => i % 7 == step % 7).ToList(), reference);

				// The search itself.
				whole.WarmSearch(state);
				foreach (string text in Searches)
				{
					string a = string.Join("|", whole.Search(state, text, 40).Select(f => f.Address + " " + f.Name + " " + f.Kind));
					string b = string.Join("|", full.Search(state, text, 40).Select(f => f.Address + " " + f.Name + " " + f.Kind));
					if (a != b)
					{
						failures++;
						Console.WriteLine($"  !! search '{text}' differs:\n     whole {Cut(a)}\n     grown {Cut(b)}");
					}
				}
				Warm(full);
				Warm(aged);
			}

			// Let go and made again: what the window does as it is shut, and the whole letting go.
			CWiki last = Make(false);
			var wanted = pages.ToDictionary(a => a.ToString(), a => Dump(last.Page(state, a, _player)));
			full.LetGoPast();
			failures += Compare("after LetGoPast", full, pages, wanted);
			full.LetGo();
			failures += Compare("after LetGo", full, pages, wanted);
			Console.WriteLine(failures == 0 ? "\nNO DIFFERENCE in any comparison" : $"\n{failures} DIFFERENCES");
			return failures == 0 ? 0 : 1;
		}

		/// <summary>
		/// A Wiki's search index made for the game as it stands: a page first, which reads the record again - and grows its
		/// indexes, in a Wiki that grows - since the index is made again only for a record read since it was made
		/// (<c>CWiki.SearchIndex</c>).
		/// </summary>
		private void FreshSearch(CWiki wiki)
		{
			_ = wiki.Page(_state, CWikiAddress.Main, _player);
			wiki.WarmSearch(_state);
		}

		private void Warm(CWiki wiki)
		{
			for (int i = 0; i < 1000 && wiki.WarmWanted(_state); i++)
			{
				wiki.Warm(_state);
			}
		}

		/// <summary>The record a Wiki holds, which it keeps to itself.</summary>
		private static object? Record(CWiki wiki) => typeof(CWiki).GetField("_record", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(wiki);

		private static string Names(CWiki wiki, string list) =>
			Record(wiki) is { } record ? string.Join(", ", (List<string>)record.GetType().GetProperty(list)!.GetValue(record)!) : "-";

		/// <summary>
		/// A Wiki's pages set beside the reference's: how many differ, the first few told with what each says from the first
		/// line that differs.
		/// </summary>
		private int Compare(string name, CWiki wiki, List<CWikiAddress> addresses, Dictionary<string, string> reference)
		{
			int differing = 0;
			foreach (CWikiAddress address in addresses)
			{
				string made;
				try
				{
					made = Dump(wiki.Page(_state, address, _player));
				}
				catch (Exception thrown)
				{
					made = "THREW " + thrown;
				}
				string wanted = reference[address.ToString()];
				if (made == wanted)
				{
					continue;
				}
				differing++;
				if (differing <= 6)
				{
					string[] a = wanted.Split('\n'), b = made.Split('\n');
					int line = 0;
					while (line < a.Length && line < b.Length && a[line] == b[line])
					{
						line++;
					}
					Console.WriteLine($"  !! {name}: {address} differs at line {line} of {a.Length}/{b.Length}:\n     whole {Cut(Lines(a, line))}\n     this  {Cut(Lines(b, line))}");
				}
			}
			Console.WriteLine($"  {name}: {addresses.Count - differing} of {addresses.Count} pages the same" + (differing > 0 ? $"  !! {differing} DIFFER" : ""));
			return differing;
		}

		private static string Cut(string text) => text.Length > 900 ? text[..900] + "..." : text;

		/// <summary>What a page says from a line on: the lines that hold something, a few dozen of them.</summary>
		private static string Lines(string[] lines, int from) => from >= lines.Length ? "<end>"
			: string.Join(" / ", lines.Skip(from).Take(60).Where(l => l.Length > 0 && !l.EndsWith("=null", StringComparison.Ordinal) && !l.EndsWith("{", StringComparison.Ordinal) && l != "}"));

		/// <summary>
		/// The pages reached from the main page, the lists and the majors, breadth first, up to so many; and the newest
		/// battles by their numbers, which are what a growth touches, with a spread of the older ones.
		/// </summary>
		private List<CWikiAddress> Crawl(CWiki wiki)
		{
			CGameState state = _state;
			var seen = new HashSet<string>();
			var order = new List<CWikiAddress>();
			var queue = new Queue<CWikiAddress>();
			void Want(string? text)
			{
				if (text is not null && CWikiAddress.Parse(text) is { } address && seen.Add(address.ToString()))
				{
					queue.Enqueue(address);
				}
			}
			foreach (string start in new[] { "wiki://main", "wiki://records", "wiki://countries", "wiki://country/GER", "wiki://country/SOV", "wiki://country/USA",
				"wiki://country/JAP", "wiki://country/ENG", "wiki://country/CHI", "wiki://country/ITA", "wiki://country/FRA", "wiki://country/POL" })
			{
				Want(start);
			}
			for (int war = 1; war <= state.Wars.Count; war++)
			{
				Want("wiki://war/" + war);
				Want("wiki://battles/war-" + war);
			}
			_ = wiki.Page(state, CWikiAddress.Parse("wiki://main")!.Value, _player);
			List<int> battles = ((CWikiRecord)Record(wiki)!).AllBattles().ToList();
			foreach (int battle in battles.OrderByDescending(b => b).Take(_most / 4))
			{
				Want("wiki://battle/" + battle);
			}
			int every = Math.Max(1, battles.Count / Math.Max(1, _most / 8));
			foreach (int battle in battles.Where((_, i) => i % every == 0))
			{
				Want("wiki://battle/" + battle);
			}
			while (queue.Count > 0 && order.Count < _most)
			{
				CWikiAddress address = queue.Dequeue();
				CWikiPage? page;
				try
				{
					page = wiki.Page(state, address, _player);
				}
				catch (Exception thrown)
				{
					Console.WriteLine($"  !! {address} threw while crawled: {thrown.Message}");
					continue;
				}
				if (page is null)
				{
					continue;
				}
				order.Add(address);
				if (queue.Count < _most * 2)
				{
					foreach (string link in Links(page).Take(40))
					{
						Want(link);
					}
				}
			}
			return order;
		}

		private IEnumerable<string> Links(CWikiPage page)
		{
			var found = new List<string>();
			foreach (string line in Dump(page).Split('\n'))
			{
				int at = line.IndexOf(CWikiAddress.Scheme, StringComparison.Ordinal);
				if (at >= 0)
				{
					int end = line.IndexOfAny(new[] { ' ', '"', '|', ',', ')', ']' }, at);
					found.Add(end < 0 ? line[at..] : line[at..end]);
				}
			}
			return found.Distinct();
		}

		/// <summary>A page as text: everything public it holds, to any depth, within the Wiki's own types.</summary>
		private string Dump(CWikiPage? page)
		{
			if (page is null)
			{
				return "<no page>";
			}
			var text = new StringBuilder();
			try
			{
				Write(text, page, 0, new HashSet<object>(ReferenceEqualityComparer.Instance));
			}
			catch (InvalidOperationException tooLong)
			{
				Console.WriteLine($"  ?? {page.Address}: {tooLong.Message}");
				text.Length = Math.Min(text.Length, 4_000_000);
			}
			if (text.Length > 8_000_000 && _bigTold.Add(page.Address.ToString()))
			{
				Console.WriteLine($"  .. {page.Address} is {text.Length / 1024} KiB as text");
			}
			return text.ToString();
		}

		private static void Write(StringBuilder text, object? value, int depth, HashSet<object> path)
		{
			if (value is null)
			{
				text.Append("null\n");
				return;
			}
			Type type = value.GetType();
			if (text.Length > 40_000_000)
			{
				throw new InvalidOperationException($"over 40 MB of text, at a {type.FullName} {depth} deep");
			}
			if (value is string || type.IsPrimitive || type.IsEnum || value is decimal || value is DateTime)
			{
				text.Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n');
				return;
			}
			if (value is Delegate || value is Random)
			{
				text.Append('<').Append(type.Name).Append(">\n");
				return;
			}
			// An address by what it says: its properties make further addresses without end.
			if (value is CWikiAddress)
			{
				text.Append(value).Append('\n');
				return;
			}
			string name = type.FullName ?? "";
			bool tuple = name.StartsWith("System.ValueTuple", StringComparison.Ordinal) || name.StartsWith("System.Tuple", StringComparison.Ordinal)
				|| name.StartsWith("System.Collections.Generic.KeyValuePair", StringComparison.Ordinal) || name.StartsWith("System.Nullable", StringComparison.Ordinal);
			bool own = (type.Namespace ?? "").StartsWith("OpenHOI3.Interface", StringComparison.Ordinal);
			// What a page is made from is not what it says: not gone into.
			if (own && type.Name is "CWikiRecord" or "CWiki" or "CWikiRecordBook" or "CWikiWords" or "CWikiStories")
			{
				text.Append('<').Append(type.Name).Append(">\n");
				return;
			}
			if (depth > 24 || (!type.IsValueType && !path.Add(value)))
			{
				text.Append("<again ").Append(type.Name).Append(">\n");
				return;
			}
			if (value is IEnumerable sequence && !own)
			{
				var items = new List<string>();
				foreach (object? item in sequence)
				{
					var one = new StringBuilder();
					Write(one, item, depth + 1, path);
					items.Add(one.ToString());
				}
				// A set or a dictionary has no order of its own that a page shows: put in order, so that two filled in other orders compare.
				bool unordered = type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(HashSet<>) || type.GetGenericTypeDefinition() == typeof(Dictionary<,>))
					|| type.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ISet<>));
				if (unordered)
				{
					items.Sort(StringComparer.Ordinal);
				}
				text.Append(type.Name).Append('[').Append(items.Count).Append("]\n");
				foreach (string item in items)
				{
					text.Append(item);
				}
			}
			else if (own || tuple)
			{
				text.Append(type.Name).Append(" {\n");
				foreach (FieldInfo field in type.GetFields(BindingFlags.Instance | BindingFlags.Public).OrderBy(f => f.Name, StringComparer.Ordinal))
				{
					text.Append(field.Name).Append('=');
					Write(text, field.GetValue(value), depth + 1, path);
				}
				foreach (PropertyInfo property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public).OrderBy(p => p.Name, StringComparer.Ordinal))
				{
					// One that hands back its own type would be gone into for ever.
					if (property.GetIndexParameters().Length > 0 || !property.CanRead || property.PropertyType == type
						|| Nullable.GetUnderlyingType(property.PropertyType) == type)
					{
						continue;
					}
					text.Append(property.Name).Append('=');
					object? held;
					try
					{
						held = property.GetValue(value);
					}
					catch (Exception thrown)
					{
						text.Append("THREW ").Append((thrown.InnerException ?? thrown).GetType().Name).Append('\n');
						continue;
					}
					Write(text, held, depth + 1, path);
				}
				text.Append("}\n");
			}
			else
			{
				// The game's own objects and anything else: by what they call themselves.
				text.Append(type.Name).Append(':').Append(value).Append('\n');
			}
			if (!type.IsValueType)
			{
				path.Remove(value);
			}
		}
	}
}
