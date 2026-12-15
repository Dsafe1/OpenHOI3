using System;
using System.Collections.Generic;
using System.Linq;

namespace OpenHOI3.Sim.Rules;

/// <summary>
/// The rules a game is played by beyond the original's: whether it is an enhanced game, which of the enhanced mode's
/// fixes it goes without, and which of the mod's choices it is played with. A game carries its own - on the game state,
/// in an enhanced save, in the state's hash and in the play checksum - and a rule that differs asks here at the place it
/// differs. With nothing set it is the faithful game, which is every game of the base game's and of a mod written for
/// the original. <c>docs/enhanced.md</c>, <i>The shape</i>.
/// </summary>
public sealed class CRules
{
	/// <summary>What <see cref="Text"/> begins with for an enhanced game.</summary>
	private const string EnhancedWord = "enhanced";

	/// <summary>What stands in <see cref="Text"/> in front of the fixes a game goes without.</summary>
	private const string WithoutWord = "without";

	/// <summary>What stands in <see cref="Text"/> in front of the choices a game is played with.</summary>
	private const string WithWord = "with";

	private readonly HashSet<EFix> _without = new();

	private readonly HashSet<EChoice> _with = new();

	/// <summary>The faithful game's rules.</summary>
	public CRules()
	{
	}

	/// <summary>An enhanced game's rules, with every fix but those named and none of the mod's choices but those named.</summary>
	public CRules(IEnumerable<EFix> without, IEnumerable<EChoice>? with = null)
	{
		Enhanced = true;
		_without.UnionWith(without);
		if (with is not null)
		{
			_with.UnionWith(with);
		}
	}

	/// <summary>Whether this is an enhanced game. Where not, every rule is the original's.</summary>
	public bool Enhanced { get; private set; }

	/// <summary>
	/// How many times these rules have changed - a save's loaded over them, a fix switched - so that what was told of
	/// them, a mod's Lua, can tell it is behind. Not part of a game: never saved or hashed.
	/// </summary>
	public int Changes { get; private set; }

	/// <summary>The fixes an enhanced game goes without, in the order of their names.</summary>
	public IEnumerable<EFix> Without => CFixes.All.Where(_without.Contains);

	/// <summary>The fixes this game is played with, in the order of their names: none in a faithful game.</summary>
	public IEnumerable<EFix> Fixes => CFixes.All.Where(Has);

	/// <summary>Whether a fix is on: an enhanced game's, and not one it goes without.</summary>
	public bool Has(EFix fix)
	{
		return Enhanced && !_without.Contains(fix);
	}

	/// <summary>The mod's choices an enhanced game is played with, in the order of their names: none in a faithful game.</summary>
	public IEnumerable<EChoice> With => CChoices.All.Where(Chooses);

	/// <summary>Whether a choice of the mod's is on: an enhanced game's, and one it names.</summary>
	public bool Chooses(EChoice choice)
	{
		return Enhanced && _with.Contains(choice);
	}

	/// <summary>
	/// The rules as one line, the same wherever they are the same: empty for the faithful game, <c>enhanced</c> for an
	/// enhanced one, <c>enhanced without a b</c> where it goes without fixes and <c>enhanced without a b with c d</c>
	/// where it is played with choices too - either part left out where it names nothing, the names of each in order.
	/// What a save and the play checksum hold.
	/// </summary>
	public string Text
	{
		get
		{
			if (!Enhanced)
			{
				return "";
			}
			string text = EnhancedWord;
			string[] without = Without.Select(CFixes.Name).ToArray();
			if (without.Length > 0)
			{
				text += " " + WithoutWord + " " + string.Join(" ", without);
			}
			string[] with = With.Select(CChoices.Name).ToArray();
			if (with.Length > 0)
			{
				text += " " + WithWord + " " + string.Join(" ", with);
			}
			return text;
		}
	}

	/// <summary>
	/// The rules a line of <see cref="Text"/> says. A fix's or a choice's name this engine does not know - a later
	/// engine's - is handed to <paramref name="unknown"/> and left out; anything else that is not such a line gives null.
	/// </summary>
	/// <param name="beforeFixesMoved">
	/// A line written before 2026-12-15, when the rules of <see cref="CChoices.FormerFixes"/> were fixes: each of them it
	/// names among the fixes gone without is off, and each it does not name is played, as it was when the line was written.
	/// </param>
	public static CRules? Parse(string text, Action<string>? unknown = null, bool beforeFixesMoved = false)
	{
		string[] words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
		if (words.Length == 0)
		{
			return new CRules();
		}
		if (words[0] != EnhancedWord || (words.Length > 1 && words[1] != WithoutWord && words[1] != WithWord))
		{
			return null;
		}
		var without = new List<EFix>();
		var with = new List<EChoice>();
		var formerFixesWithout = new HashSet<EChoice>();
		// The fixes gone without come first and the choices after them: once the choices have begun, a name is a choice's.
		bool choices = false;
		foreach (string name in words.Skip(words.Length > 1 && words[1] == WithoutWord ? 2 : 1))
		{
			if (!choices && name == WithWord)
			{
				choices = true;
			}
			else if (!choices && CFixes.Named(name) is { } fix)
			{
				without.Add(fix);
			}
			else if (!choices && beforeFixesMoved && CChoices.Named(name) is { } former && CChoices.FormerFixes.Contains(former))
			{
				formerFixesWithout.Add(former);
			}
			else if (choices && CChoices.Named(name) is { } choice)
			{
				with.Add(choice);
			}
			else
			{
				unknown?.Invoke(name);
			}
		}
		if (beforeFixesMoved)
		{
			with.AddRange(CChoices.FormerFixes.Where(former => !formerFixesWithout.Contains(former) && !with.Contains(former)));
		}
		return new CRules(without, with);
	}

	/// <summary>
	/// Switches one fix of an enhanced game on or off, as <see cref="Commands.CSetFixCommand"/> does in a running
	/// game. Nothing in a faithful one, which has no fixes. Answers whether anything changed.
	/// </summary>
	public bool Set(EFix fix, bool on)
	{
		if (!Enhanced)
		{
			return false;
		}
		bool changed = on ? _without.Remove(fix) : _without.Add(fix);
		if (changed)
		{
			Changes++;
		}
		return changed;
	}

	/// <summary>
	/// Switches one of a mod's choices on or off in an enhanced game, as <see cref="Commands.CSetChoiceCommand"/> does
	/// in a running game. Nothing in a faithful one, which has no choices. Answers whether anything changed.
	/// </summary>
	public bool Set(EChoice choice, bool on)
	{
		if (!Enhanced)
		{
			return false;
		}
		bool changed = on ? _with.Add(choice) : _with.Remove(choice);
		if (changed)
		{
			Changes++;
		}
		return changed;
	}

	/// <summary>These rules set to another's.</summary>
	public void CopyFrom(CRules other)
	{
		Enhanced = other.Enhanced;
		_without.Clear();
		_without.UnionWith(other._without);
		_with.Clear();
		_with.UnionWith(other._with);
		Changes++;
	}
}
