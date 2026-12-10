using System;
using System.Collections.Generic;
using System.Text;
using OpenHOI3.Content.Clausewitz;

namespace OpenHOI3.Tests.Content;

/// <summary>
/// The text format's reader as it was before 2026-12-10, when it read the whole text into a string and then into a list
/// of tokens: kept here unchanged but for where it reports, as the reference <c>ClausewitzParser</c>'s streaming reader
/// is checked against (<c>ClausewitzStreamTests</c>). Each report is handed to the caller as its line and message.
/// </summary>
public static class CReferenceClausewitzParser
{
	public static ClausewitzNode Parse(string text, Action<int, string> problem, bool wordAfterKey = false)
	{
		var tokens = Tokenize(text);
		var root = new ClausewitzNode();
		int index = 0;
		ParseInto(root, tokens, ref index, topLevel: true, new CParse(problem) { WordAfterKey = wordAfterKey });
		return root;
	}

	/// <summary>What a parse keeps across blocks: the value the last pair read, as the original's parse context does.</summary>
	private sealed class CParse(Action<int, string> problem)
	{
		public Action<int, string> Problem { get; } = problem;
		public string LastValue { get; set; } = "";
		public bool WordAfterKey { get; init; }
	}

	/// <summary>A bare word met in a block: its node, the value read before it, its line and what came straight after.</summary>
	private readonly record struct CBare(ClausewitzNode Node, string Previous, int Line, TokenKind Next);

	private enum TokenKind
	{
		Word,
		Equals,
		OpenBrace,
		CloseBrace,
	}

	private readonly record struct Token(TokenKind Kind, string Text, bool Quoted = false, int Line = 0);

	private static List<Token> Tokenize(string text)
	{
		var tokens = new List<Token>();
		int i = 0;
		int line = 1;
		while (i < text.Length)
		{
			char c = text[i];
			if (c == '#')
			{
				while (i < text.Length && text[i] != '\n')
				{
					i++;
				}
				continue;
			}
			if (char.IsWhiteSpace(c))
			{
				if (c == '\n')
				{
					line++;
				}
				i++;
				continue;
			}
			switch (c)
			{
				case '=':
					tokens.Add(new Token(TokenKind.Equals, "=", Line: line));
					i++;
					continue;
				case '{':
					tokens.Add(new Token(TokenKind.OpenBrace, "{", Line: line));
					i++;
					continue;
				case '}':
					tokens.Add(new Token(TokenKind.CloseBrace, "}", Line: line));
					i++;
					continue;
			}
			if (c == '"')
			{
				int quoteLine = line;
				i++;
				var sb = new StringBuilder();
				while (i < text.Length && text[i] != '"')
				{
					if (text[i] == '\n')
					{
						line++;
					}
					// The files escape path separators as "gfx\\interface\\x.dds" - and here
					// and there forget to, writing "gfx\mapitems\\x.tga". Both name a file
					// that is there, so a backslash on its own is a backslash too and only
					// a doubled one, or one before a quote, is an escape.
					if (text[i] == '\\' && i + 1 < text.Length && (text[i + 1] == '\\' || text[i + 1] == '"'))
					{
						i++;
					}
					sb.Append(text[i]);
					i++;
				}
				i++;                                  // closing quote
				tokens.Add(new Token(TokenKind.Word, sb.ToString(), Quoted: true, Line: quoteLine));
				continue;
			}
			int start = i;
			while (i < text.Length && !char.IsWhiteSpace(text[i]) &&
				text[i] != '=' && text[i] != '{' && text[i] != '}' && text[i] != '#')
			{
				i++;
			}
			tokens.Add(new Token(TokenKind.Word, text[start..i], Line: line));
		}
		return tokens;
	}

	private static void ParseInto(ClausewitzNode parent, List<Token> tokens, ref int i,
		bool topLevel, CParse parse)
	{
		var bare = new List<CBare>();
		while (i < tokens.Count)
		{
			Token token = tokens[i];
			if (token.Kind == TokenKind.CloseBrace)
			{
				if (topLevel)
				{
					i++;                              // stray brace; skip rather than abort
					continue;
				}
				i++;
				Settle(parent, bare, parse);
				return;
			}
			// A block with no key - a save's list of finished battles is a run of them - holds its own entries,
			// and its closing brace closes it and not the block around it.
			if (token.Kind == TokenKind.OpenBrace)
			{
				i++;
				var anonymous = new ClausewitzNode { Line = token.Line };
				ParseInto(anonymous, tokens, ref i, topLevel: false, parse);
				parent.Children.Add(anonymous);
				continue;
			}
			if (token.Kind != TokenKind.Word)
			{
				i++;
				continue;
			}

			// key = value | key = { ... }
			if (i + 1 < tokens.Count && tokens[i + 1].Kind == TokenKind.Equals)
			{
				string key = token.Text;
				i += 2;
				if (i >= tokens.Count)
				{
					break;
				}
				if (tokens[i].Kind == TokenKind.OpenBrace)
				{
					// The original's parse context holds the block's opening brace as the pair's value.
					parse.LastValue = "{";
					i++;
					var block = new ClausewitzNode { Key = key, Line = token.Line };
					ParseInto(block, tokens, ref i, topLevel: false, parse);
					parent.Children.Add(block);
				}
				else
				{
					parse.LastValue = tokens[i].Text;
					parent.Children.Add(new ClausewitzNode { Key = key, Value = tokens[i].Text, IsQuoted = tokens[i].Quoted, Line = token.Line });
					i++;
				}
				continue;
			}

			// Bare value inside a list block - or, in a block of pairs, a key whose `=` is missing (Settle).
			var node = new ClausewitzNode { Value = token.Text, IsQuoted = token.Quoted, Line = token.Line };
			parent.Children.Add(node);
			TokenKind next = i + 1 < tokens.Count ? tokens[i + 1].Kind : TokenKind.CloseBrace;
			bare.Add(new CBare(node, parse.LastValue, token.Line, next));
			i++;
		}
		Settle(parent, bare, parse);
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
			if (word.Next == TokenKind.Word && after is { Key: null, IsBlock: false })
			{
				if (parse.WordAfterKey)
				{
					// The fix: the line is read as it plainly says.
					parse.Problem(word.Line,
						$"'{key} {after.Value}' has no '='; read as '{key} = {after.Value}', where the original reads " +
						$"'{key} = {word.Previous}', the value the pair before it gave");
					parent.Children[at] = new ClausewitzNode { Key = key, Value = after.Value, IsQuoted = after.IsQuoted, Line = word.Line };
					parent.Children.RemoveAt(at + 1);
					taken.Add(after);
					continue;
				}
				// The value token is lost and the key takes the value the pair before it read.
				parse.Problem(word.Line,
					$"'{key} {after.Value}' has no '='; read as the original reads it, '{key} = {word.Previous}' - the value " +
					$"the pair before it gave - and '{after.Value}' lost");
				parent.Children[at] = new ClausewitzNode { Key = key, Value = word.Previous, Line = word.Line };
				parent.Children.RemoveAt(at + 1);
				taken.Add(after);
			}
			else if (word.Next == TokenKind.OpenBrace && after is { Key: null, IsBlock: true })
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
