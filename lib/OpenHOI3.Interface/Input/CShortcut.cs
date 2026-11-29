namespace OpenHOI3.Interface.Input;

/// <summary>
/// A button's shortcut, as the original reads one out of an interface file's <c>shortcut</c> or a screen gives one
/// (<c>docs/mechanics/interface.md</c>, section 7; <c>reversing/findings/FINDINGS-editbox.md</c>, section 7.1): either a key that
/// answers as it goes down - one of nineteen names, matched with case - or a character that answers as it is typed.
/// <b>A single character is the typed character, so its case counts</b>: <c>n</c> is n typed alone and <c>N</c> is N
/// typed with Shift or Caps Lock, and a letter with Ctrl held types none [exe]. <c>SPACE</c> and <c>ENTER</c> are the
/// characters 32 and 13. Any other text names no key, and the button has none.
/// </summary>
/// <param name="Key">The key a named shortcut answers to as it goes down; <see cref="EShortcutKey.None"/> for a character.</param>
/// <param name="Character">The character a shortcut answers to as it is typed; nought for a named key or none.</param>
public readonly record struct CShortcut(EShortcutKey Key, char Character)
{
	/// <summary>No shortcut: nothing answers.</summary>
	public static readonly CShortcut None = default;

	/// <summary>Whether there is no shortcut.</summary>
	public bool IsNone => Key == EShortcutKey.None && Character == '\0';

	/// <summary>Whether the shortcut is a typed character rather than a key going down.</summary>
	public bool IsCharacter => Character != '\0';

	/// <summary>The character <c>ENTER</c> stands for, which the number pad's Enter types too.</summary>
	public const char Enter = '\r';

	/// <summary>
	/// The shortcut a text names: a single character as itself, else one of the original's names, compared byte for byte
	/// - <c>RIGHT</c>, <c>LEFT</c>, <c>UP</c>, <c>DOWN</c>, <c>ESCAPE</c>, <c>SPACE</c>, <c>ENTER</c>, <c>PAGE_UP</c>,
	/// <c>PAGE_DOWN</c>, <c>F1</c> to <c>F8</c> and <c>DEL</c> [exe]. Anything else is <see cref="None"/>, and so is
	/// <c>escape</c>, <c>TAB</c> or <c>F9</c>.
	/// </summary>
	public static CShortcut Parse(string? text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return None;
		}
		if (text.Length == 1)
		{
			return new CShortcut(EShortcutKey.None, text[0]);
		}
		return text switch
		{
			"RIGHT" => new CShortcut(EShortcutKey.Right, '\0'),
			"LEFT" => new CShortcut(EShortcutKey.Left, '\0'),
			"UP" => new CShortcut(EShortcutKey.Up, '\0'),
			"DOWN" => new CShortcut(EShortcutKey.Down, '\0'),
			"ESCAPE" => new CShortcut(EShortcutKey.Escape, '\0'),
			"SPACE" => new CShortcut(EShortcutKey.None, ' '),
			"ENTER" => new CShortcut(EShortcutKey.None, Enter),
			"PAGE_UP" => new CShortcut(EShortcutKey.PageUp, '\0'),
			"PAGE_DOWN" => new CShortcut(EShortcutKey.PageDown, '\0'),
			"F1" => new CShortcut(EShortcutKey.F1, '\0'),
			"F2" => new CShortcut(EShortcutKey.F2, '\0'),
			"F3" => new CShortcut(EShortcutKey.F3, '\0'),
			"F4" => new CShortcut(EShortcutKey.F4, '\0'),
			"F5" => new CShortcut(EShortcutKey.F5, '\0'),
			"F6" => new CShortcut(EShortcutKey.F6, '\0'),
			"F7" => new CShortcut(EShortcutKey.F7, '\0'),
			"F8" => new CShortcut(EShortcutKey.F8, '\0'),
			"DEL" => new CShortcut(EShortcutKey.Delete, '\0'),
			_ => None,
		};
	}

	/// <summary>Whether a typed character is this shortcut's: the same character, case and all.</summary>
	public bool IsTyped(long unicode)
	{
		return IsCharacter && unicode == Character;
	}

	/// <summary>
	/// Whether the shortcut presses again and again while its key is held, as a held key repeats: every one but Escape,
	/// which closes a window and would then open the in-game menu and close it again.
	/// </summary>
	public bool Repeats => Key != EShortcutKey.Escape;
}
