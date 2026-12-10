using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using OpenHOI3.Content.Clausewitz;
using OpenHOI3.Content.Saves;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The text format's reader reads as it streams since 2026-12-10 (<c>docs/performance.md</c>, section 10): a token at a
/// time through a buffer, a block's entries listed once it closes, short words shared and a long bare word kept as bytes.
/// What it reads must be what the reader before it read, to the line and the report - a misreading here is a wrong
/// game, not an error. So each text is read by both, from a string and from a stream of its bytes, with buffers from one
/// character up so that every token, escape and line break falls across a buffer's end somewhere.
/// </summary>
public class ClausewitzStreamTests
{
	private static readonly int[] Chunks = { 1, 2, 3, 5, 7, 16, 61, ClausewitzTokenizer.ChunkChars };

	/// <summary>Texts in the format, written for these tests: every shape the reader treats on its own.</summary>
	private static readonly string[] Fixtures =
	{
		"",
		"   \n\t  ",
		"# only a comment",
		"a = 1",
		"a=1 b=\"two words\" c = { x = 1 y = -2.5 } d = { 1 2 3 } e = { GER ITA }",
		"guiTypes = {\r\n\twindowType = {\r\n\t\tname = \"mainmenu_panel\"\r\n\t\tsize = { x = 420 y = 500 }\r\n\t}\r\n}\r\n",
		"combat = { history = { history = { { location = 5639 type = 5 } { location = 5650 type = 5 } } } } after = 1",
		"# leading\nwindow = {   # trailing\n\tname = \"panel\"\n#\tbutton = { name = \"out\" }\n}\n",
		"word#comment = 1\nnext = 2#tail",
		"texturefile = \"gfx\\\\interface\\\\frontend_button.dds\" other = \"gfx\\mapitems\\resources\\\\a_small.tga\"",
		"quote = \"say \\\"hi\\\"\" end = \"ends in a backslash\\\\\" lone = \"a\\b\"",
		"open = \"never closed",
		"open = \"never closed\\",
		"multi = \"two\nlines\" after = 3\nlast = 4",
		"} } a = 1 }",
		"a = { b = { c = 1 ",
		"a = } b = = c = { }",
		"a =",
		"a = { b =",
		"owner = HUN\ninfra = 5\nmanpower 0.66\nterrain = plains\n",
		"regiment = { type = hq_brigade name \"17th Mechanised Corps HQ\" historical_model = 0 }\nother = { a = 1 }\nstray \"x\"\n",
		"last_election = 1936.9.15\ntheatre {\n\tname = \"Southern Expeditionary Theater\"\n\tlocation = 5809\n}\n",
		"a = 1 alone = 2 lonely } b = 3",
		"a = 1 lonely = 2 x lonely",
		"block = { a = 1 word }\nblock = { a = 1 word = 2 }\nlist = { word { } }",
		"a = { x = 1 b { y = 2 } c { } d \"q\" e f }",
		"name = \"Fran\u00e7ois\" caf\u00e9 = \u00e9t\u00e9 nb\u00a0sp = 1 nel\u0085x = 2 t = \u00ff\u00fe",
		"1960.1.1 = { owner = GER } 1234 = { controller = SOV } \"quoted key\" = 5",
		"a\r\n=\r\n{\r\n1\r\n2\r\n}\r\n",
		"\"\" = \"\" empty = \"\" { } { { } }",
		"id = { id = 12 type = 41 } unit = 5 count = 1234567890123",
	};

	[Fact]
	public void EachFixtureReadsAsTheReaderBeforeItReadIt()
	{
		foreach (string text in Fixtures)
		{
			AllTheSame(text);
		}
	}

	[Fact]
	public void LongWordsReadAsTheReaderBeforeItReadThem()
	{
		string letters = Letters(5000, seed: 1);
		string quoted = new('q', 3000);
		AllTheSame($"year = {{ 1945 365 {letters} }} key = {letters} \"{quoted}\" = 1 {letters} = 2 tail = {quoted}x");
		AllTheSame($"stray {letters} a = 1 more {letters}");
		AllTheSame(letters);
		AllTheSame(new string('w', ClausewitzTokenizer.BytesFrom) + " " + new string('v', ClausewitzTokenizer.BytesFrom + 1));
	}

	[Fact]
	public void RandomTextsReadAsTheReaderBeforeItReadThem()
	{
		// Words, numbers, quotes, escapes, braces, comments and line breaks thrown together.
		string[] pieces =
		{
			"a", "key", "1.5", "-3", "GER", "=", "=", "{", "}", "{", "}", "\"", "\\", "\\\\", "\\\"", "#", " ", " ", "\t", "\n",
			"\r\n", "\u00e9", "\u00a0", "\u0085", "yes", "\"quoted text\"", "x=", "{a", "b}",
		};
		var random = new Random(20261210);
		for (int text = 0; text < 400; text++)
		{
			var built = new StringBuilder();
			int count = random.Next(1, 80);
			for (int piece = 0; piece < count; piece++)
			{
				built.Append(pieces[random.Next(pieces.Length)]);
			}
			AllTheSame(built.ToString(), chunks: new[] { 1, 3, 7, 4096 });
		}
	}

	[Fact]
	public void ATextOfCharactersPastLatin1ReadsAsBefore()
	{
		// A text the caller has read as UTF-8 - the launcher's files, a battle plan sent over the wire - may hold any
		// character; white space beyond Latin-1 still ends a word, and a long word of such characters stays a string.
		string text = "name = \"\u0416\u0443\u043a\u043e\u0432\" em\u2003space = 1 arrow = \u2192 long = " + new string('\u0416', 2000);
		var problems = new List<(int, string)>();
		ClausewitzNode expected = CReferenceClausewitzParser.Parse(text, (line, message) => problems.Add((line, message)));
		foreach (int chunk in Chunks)
		{
			var ours = new List<(int, string)>();
			using var tokens = new ClausewitzTokenizer(text, chunk);
			Assert.Equal(Tree(expected), Tree(ClausewitzParser.Parse(tokens, (line, message) => ours.Add((line, message)))));
			Assert.Equal(problems, ours);
		}
		ClausewitzNode read = ClausewitzParser.Parse(text);
		Assert.False(read.Get("long")!.TryGetValueBytes(out _));
		Assert.Equal("1", read.GetString("space"));
	}

	[Fact]
	public void ALongBareWordIsKeptAsItsBytesAndGivesTheSameText()
	{
		string letters = Letters(ClausewitzTokenizer.BytesFrom + 1, seed: 2);
		ClausewitzNode root = ClausewitzParser.Parse($"long = {letters} short = {letters[..ClausewitzTokenizer.BytesFrom]} quoted = \"{letters}\"");

		Assert.True(root.Get("long")!.TryGetValueBytes(out ReadOnlySpan<byte> bytes));
		Assert.Equal(Encoding.Latin1.GetBytes(letters), bytes.ToArray());
		Assert.Equal(letters, root.GetString("long"));
		Assert.False(root.Get("long")!.IsBlock);
		Assert.False(root.Get("short")!.TryGetValueBytes(out _));
		Assert.False(root.Get("quoted")!.TryGetValueBytes(out _));
		Assert.Equal(letters, root.GetString("quoted"));
	}

	[Fact]
	public void AWordsBytesDecodeAsItsText()
	{
		// Every length's remainder by four, letters - and _ among them, + and / as well, and words that are no base64: a
		// letter outside the alphabet, one past ASCII. (An = would end the word.)
		var words = new List<string>();
		for (int extra = 0; extra < 4; extra++)
		{
			words.Add(Letters(ClausewitzTokenizer.BytesFrom + 1 + extra, seed: 10 + extra));
		}
		string good = Letters(ClausewitzTokenizer.BytesFrom + 4, seed: 20);
		words.Add(good[..100] + "+/" + good[102..]);
		words.Add(good[..100] + "!" + good[101..]);
		words.Add(good[..100] + (char)0xE9 + good[101..]);
		foreach (string word in words)
		{
			ClausewitzNode node = ClausewitzParser.Parse("w = " + word).Get("w")!;
			Assert.True(node.TryGetValueBytes(out _));
			Assert.Equal(CSaveStatistics.Bytes(word), CSaveStatistics.Bytes(node));
		}
		// And a word kept as text, or a block, as Bytes of its text.
		ClausewitzNode small = ClausewitzParser.Parse("w = AQID b = { }");
		Assert.Equal(new byte[] { 1, 2, 3 }, CSaveStatistics.Bytes(small.Get("w")!));
		Assert.Equal(CSaveStatistics.Bytes(""), CSaveStatistics.Bytes(small.Get("b")!));
	}

	[Fact]
	public void AScalarHasNoListUntilOneIsAskedFor()
	{
		ClausewitzNode root = ClausewitzParser.Parse("a = 1 b = { } c = { 1 }");
		ClausewitzNode a = root.Get("a")!;

		Assert.Null(a.Get("x"));
		Assert.Empty(a.All("x"));
		Assert.Empty(a.Children);
		Assert.Same(a.Children, a.Children);
		Assert.Empty(root.Get("b")!.Children);
		Assert.Single(root.Get("c")!.Children);
		// A list asked for is the node's: what is added to it stays.
		var built = new ClausewitzNode { Key = "built" };
		built.Children.Add(new ClausewitzNode { Key = "x", Value = "1" });
		Assert.Equal("1", built.GetString("x"));
	}

	/// <summary>A text read by the reference and by the streaming reader, from the text and from its bytes at every chunk size: the same tree and the same reports.</summary>
	private static void AllTheSame(string text, int[]? chunks = null)
	{
		foreach (bool wordAfterKey in new[] { false, true })
		{
			var problems = new List<(int, string)>();
			ClausewitzNode expected = CReferenceClausewitzParser.Parse(text, (line, message) => problems.Add((line, message)), wordAfterKey);
			string tree = Tree(expected);
			byte[] bytes = Encoding.Latin1.GetBytes(text);
			foreach (int chunk in chunks ?? Chunks)
			{
				var fromText = new List<(int, string)>();
				using (var tokens = new ClausewitzTokenizer(text, chunk))
				{
					Assert.Equal(tree, Tree(ClausewitzParser.Parse(tokens, (line, message) => fromText.Add((line, message)), wordAfterKey)));
				}
				Assert.Equal(problems, fromText);

				var fromBytes = new List<(int, string)>();
				using (var tokens = new ClausewitzTokenizer(new MemoryStream(bytes), bytes.Length, chunk))
				{
					Assert.Equal(tree, Tree(ClausewitzParser.Parse(tokens, (line, message) => fromBytes.Add((line, message)), wordAfterKey)));
				}
				Assert.Equal(problems, fromBytes);

				// A stream whose length is not known.
				using (var tokens = new ClausewitzTokenizer(new MemoryStream(bytes), -1, chunk))
				{
					Assert.Equal(tree, Tree(ClausewitzParser.Parse(tokens, (_, _) => { }, wordAfterKey)));
				}
			}
		}
	}

	/// <summary>A tree written out whole: every node's key, value, quoting, line and kind, its entries indented under it.</summary>
	private static string Tree(ClausewitzNode root)
	{
		var text = new StringBuilder();
		void Write(ClausewitzNode node, int depth)
		{
			text.Append(' ', depth).Append(node.Key is null ? "<none>" : "[" + node.Key + "]")
				.Append(node.IsBlock ? " {" : " = [" + node.Value + "]").Append(node.IsQuoted ? " quoted" : "")
				.Append(" line ").Append(node.Line).Append('\n');
			if (node.IsBlock)
			{
				foreach (ClausewitzNode child in node.Children)
				{
					Write(child, depth + 1);
				}
			}
			else
			{
				Assert.Empty(node.Children);
			}
		}
		Write(root, 0);
		return text.ToString();
	}

	/// <summary>Base64 letters as a save writes them, - and _ among them.</summary>
	private static string Letters(int length, int seed)
	{
		const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";
		var random = new Random(seed);
		return new string(Enumerable.Range(0, length).Select(_ => alphabet[random.Next(alphabet.Length)]).ToArray());
	}
}
