using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OpenHOI3.Content.Clausewitz;

/// <summary>
/// Reader for the Clausewitz script format shared by <c>.gui</c>, <c>.gfx</c> and the
/// game's <c>.txt</c> data files.
///
/// <para>
/// <b>A key with no <c>=</c></b> is read as the original reads it. Its key reader takes a key and one token, and takes a
/// value only when that token is <c>=</c>: otherwise the token is lost and the value is the one the pair before it
/// read (<c>docs/mechanics/clausewitz.md</c>, section 2). So in a block that holds <c>key = value</c> pairs - an object, where the
/// original reads pairs, and not a list of bare values - <c>manpower 0.66</c> is <c>manpower</c> with the value read
/// before it and 0.66 lost, and <c>theatre { ... }</c> is a <c>theatre</c> block, its <c>{</c> having been taken as the
/// <c>=</c>'s place. Each is reported where it is. A bare word in such a block followed by anything else is reported
/// and left as it is.
/// </para>
///
/// <para>
/// <b>The text is read as it streams</b>, a token at a time (<see cref="ClausewitzTokenizer"/>): a file or a save is never
/// held whole, and a block's list of entries is made once it closes, as long as it needs to be (section 1 of the spec;
/// <c>docs/performance.md</c>, section 10).
/// </para>
/// </summary>
public static class ClausewitzParser
{
	/// <summary>
	/// Game files predate UTF-8 and contain Windows-1252 bytes in localised strings.
	/// Latin1 round-trips every byte, so nothing is lost even where the two differ.
	/// </summary>
	public static ClausewitzNode ParseFile(string absolutePath)
	{
		return ParseFile(absolutePath, wordAfterKey: false);
	}

	/// <param name="wordAfterKey">
	/// An enhanced game's fix: a key whose <c>=</c> is missing takes the word after it as its value, and not the value of
	/// the pair before (<c>docs/mechanics/clausewitz.md</c>, section 2).
	/// </param>
	public static ClausewitzNode ParseFile(string absolutePath, bool wordAfterKey)
	{
		// No buffer of the stream's own: the reader reads its chunks straight into its own.
		using var file = new FileStream(absolutePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 1);
		return Parse(file, absolutePath, file.Length, wordAfterKey);
	}

	/// <param name="source">Where the text came from, for the reports of a key with no <c>=</c>.</param>
	public static ClausewitzNode Parse(string text, string source = "text", bool wordAfterKey = false)
	{
		using var tokens = new ClausewitzTokenizer(text);
		return Parse(tokens, new CParse(source, problem: null) { WordAfterKey = wordAfterKey });
	}

	/// <summary>A text read from a stream of its Latin-1 bytes, to the stream's end: a save's file or its zip entry.</summary>
	/// <param name="source">Where the text came from, for the reports of a key with no <c>=</c>.</param>
	/// <param name="length">The stream's length in bytes where it is known; -1 where not.</param>
	public static ClausewitzNode Parse(Stream stream, string source, long length = -1, bool wordAfterKey = false)
	{
		using var tokens = new ClausewitzTokenizer(stream, length);
		return Parse(tokens, new CParse(source, problem: null) { WordAfterKey = wordAfterKey });
	}

	/// <summary>The tests': a text read through a tokenizer they make, its reports handed to them as a line and a message.</summary>
	internal static ClausewitzNode Parse(ClausewitzTokenizer tokens, Action<int, string> problem, bool wordAfterKey = false)
	{
		return Parse(tokens, new CParse("text", problem) { WordAfterKey = wordAfterKey });
	}

	private static ClausewitzNode Parse(ClausewitzTokenizer tokens, CParse parse)
	{
		var root = new ClausewitzNode();
		ParseInto(root, tokens, topLevel: true, parse, depth: 0);
		return root;
	}

	/// <summary>What a parse keeps across blocks: the value the last pair read, as the original's parse context does.</summary>
	private sealed class CParse(string source, Action<int, string>? problem)
	{
		/// <summary>The value the last pair read: its text, or a long word's bytes (<see cref="ClausewitzTokenizer.CToken.Text"/>).</summary>
		public object LastValue { get; set; } = "";
		public bool WordAfterKey { get; init; }

		/// <summary>The entries of the block open at each depth, gathered until it closes; one list a depth, used again.</summary>
		private readonly List<List<ClausewitzNode>> _entries = new();

		public List<ClausewitzNode> Entries(int depth)
		{
			while (_entries.Count <= depth)
			{
				_entries.Add(new List<ClausewitzNode>());
			}
			List<ClausewitzNode> entries = _entries[depth];
			entries.Clear();
			return entries;
		}

		public void Problem(int line, string message)
		{
			if (problem is not null)
			{
				problem(line, message);
				return;
			}
			CDiagnostics.Problem(source, line, message);
		}
	}

	/// <summary>A bare word met in a block: its node, the value read before it, its line and what came straight after.</summary>
	private readonly record struct CBare(ClausewitzNode Node, object Previous, int Line, ClausewitzTokenizer.EKind Next);

	private static void ParseInto(ClausewitzNode parent, ClausewitzTokenizer tokens, bool topLevel, CParse parse, int depth)
	{
		List<ClausewitzNode> entries = parse.Entries(depth);
		List<CBare>? bare = null;
		while (tokens.Next(out ClausewitzTokenizer.CToken token))
		{
			if (token.Kind == ClausewitzTokenizer.EKind.CloseBrace)
			{
				if (topLevel)
				{
					continue;                         // stray brace; skip rather than abort
				}
				Close(parent, entries, bare, parse);
				return;
			}
			// A block with no key - a save's list of finished battles is a run of them - holds its own entries,
			// and its closing brace closes it and not the block around it.
			if (token.Kind == ClausewitzTokenizer.EKind.OpenBrace)
			{
				var anonymous = new ClausewitzNode { Line = token.Line };
				ParseInto(anonymous, tokens, topLevel: false, parse, depth + 1);
				entries.Add(anonymous);
				continue;
			}
			if (token.Kind != ClausewitzTokenizer.EKind.Word)
			{
				continue;
			}

			// key = value | key = { ... }
			if (tokens.Peek(out ClausewitzTokenizer.EKind following) && following == ClausewitzTokenizer.EKind.Equals)
			{
				string key = TextOf(token.Text);
				tokens.Next(out _);
				if (!tokens.Next(out ClausewitzTokenizer.CToken value))
				{
					break;
				}
				if (value.Kind == ClausewitzTokenizer.EKind.OpenBrace)
				{
					// The original's parse context holds the block's opening brace as the pair's value.
					parse.LastValue = "{";
					var block = new ClausewitzNode { Key = key, Line = token.Line };
					ParseInto(block, tokens, topLevel: false, parse, depth + 1);
					entries.Add(block);
				}
				else
				{
					parse.LastValue = value.Text;
					entries.Add(new ClausewitzNode { Key = key, ValueOrBytes = value.Text, IsQuoted = value.Quoted, Line = token.Line });
				}
				continue;
			}

			// Bare value inside a list block - or, in a block of pairs, a key whose `=` is missing (Settle).
			var node = new ClausewitzNode { ValueOrBytes = token.Text, IsQuoted = token.Quoted, Line = token.Line };
			entries.Add(node);
			ClausewitzTokenizer.EKind next = tokens.Peek(out ClausewitzTokenizer.EKind kind) ? kind : ClausewitzTokenizer.EKind.CloseBrace;
			(bare ??= new List<CBare>()).Add(new CBare(node, parse.LastValue, token.Line, next));
		}
		Close(parent, entries, bare, parse);
	}

	/// <summary>A block closed, or the text ended: its entries given to it in a list of their number, then its bare words settled.</summary>
	private static void Close(ClausewitzNode parent, List<ClausewitzNode> entries, List<CBare>? bare, CParse parse)
	{
		if (entries.Count > 0)
		{
			parent.SetChildren(new List<ClausewitzNode>(entries));
		}
		if (bare is not null)
		{
			Settle(parent, bare, parse);
		}
	}

	private static string TextOf(object text)
	{
		return text as string ?? Encoding.Latin1.GetString((byte[])text);
	}

	/// <summary>
	/// A block's bare words, once it is closed: in a list they are its values and nothing is said; in a block that holds
	/// <c>key = value</c> pairs each is a key whose <c>=</c> is missing, read as the original reads it (the class's
	/// summary) and reported.
	/// </summary>
	private static void Settle(ClausewitzNode parent, List<CBare> bare, CParse parse)
	{
		if (bare.Count == 0 || !parent.Children.Exists(child => child.Key is not null))
		{
			return;
		}
		var taken = new HashSet<ClausewitzNode>();
		foreach (CBare word in bare)
		{
			if (taken.Contains(word.Node))
			{
				continue;
			}
			int at = parent.Children.IndexOf(word.Node);
			ClausewitzNode? after = at + 1 < parent.Children.Count ? parent.Children[at + 1] : null;
			string key = word.Node.Value ?? "";
			if (word.Next == ClausewitzTokenizer.EKind.Word && after is { Key: null, IsBlock: false })
			{
				if (parse.WordAfterKey)
				{
					// The fix: the line is read as it plainly says.
					parse.Problem(word.Line,
						$"'{key} {after.Value}' has no '='; read as '{key} = {after.Value}', where the original reads " +
						$"'{key} = {TextOf(word.Previous)}', the value the pair before it gave");
					parent.Children[at] = new ClausewitzNode { Key = key, ValueOrBytes = after.ValueOrBytes, IsQuoted = after.IsQuoted, Line = word.Line };
					parent.Children.RemoveAt(at + 1);
					taken.Add(after);
					continue;
				}
				// The value token is lost and the key takes the value the pair before it read.
				parse.Problem(word.Line,
					$"'{key} {after.Value}' has no '='; read as the original reads it, '{key} = {TextOf(word.Previous)}' - the value " +
					$"the pair before it gave - and '{after.Value}' lost");
				parent.Children[at] = new ClausewitzNode { Key = key, ValueOrBytes = word.Previous, Line = word.Line };
				parent.Children.RemoveAt(at + 1);
				taken.Add(after);
			}
			else if (word.Next == ClausewitzTokenizer.EKind.OpenBrace && after is { Key: null, IsBlock: true })
			{
				// The brace is taken where the `=` should be, and the block is read as the key's.
				parse.Problem(word.Line, $"'{key} {{' has no '='; read as '{key} = {{', as the original reads it");
				var block = new ClausewitzNode { Key = key, Line = word.Line };
				block.Children.AddRange(after.Children);
				parent.Children[at + 1] = block;
				parent.Children.RemoveAt(at);
			}
			else
			{
				parse.Problem(word.Line,
					$"'{key}' stands alone among pairs, with no '=' and no value; passed over");
			}
		}
	}
}
