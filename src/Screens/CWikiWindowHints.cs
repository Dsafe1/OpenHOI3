using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using Vec2 = System.Numerics.Vector2;
using Vec4 = System.Numerics.Vector4;

namespace OpenHOI3.Screens;

/// <summary>
/// The hints in the Wiki's window (<c>docs/mechanics/wiki.md</c>, section 4, <i>Notes and hints</i>, and section 5): a
/// small raised "[?]" in the link's colour beside a section's heading, a block's subheading or top right, or a run's
/// words; its text in a wrapped tooltip on hover; a click pins it open, printed as a note is, and a second puts it away.
/// "Show explanations", under "Aa", prints every one.
/// </summary>
public sealed partial class CWikiWindow
{
	// ---- Hints --------------------------------------------------------------------------------------------------------

	/// <summary>"Show explanations": every hint printed, as the notes were; kept with the player's settings, as the text's size is.</summary>
	private static bool _hintsShown;

	/// <summary>A hint's text as one muted run, made once a holder: apart from <see cref="_plainTexts"/>, as a block may have a note too.</summary>
	private readonly ConditionalWeakTable<object, List<CWikiRun>> _hintTexts = new();

	/// <summary>How wide a fitted table was last drawn, for its block's "[?]" at its top right.</summary>
	private readonly ConditionalWeakTable<CWikiTable, StrongBox<float>> _tableWidths = new();

	/// <summary>The developer's <c>hint:N</c>: the Nth marker drawn shows its tooltip as if hovered; -1 for none. Counted each frame.</summary>
	private int _forcedHint = -1, _hintsDrawn;

	/// <summary>The developer's <c>hint:pin:N</c>: the Nth marker drawn is clicked once; -1 for none.</summary>
	private int _forcedPin = -1;

	/// <summary>The size the marker is drawn at: three quarters of the body's.</summary>
	private static float HintSize(ImFontPtr font) => font.FontSize * 0.75f;

	private static ImFontPtr HintFont() => CImGuiTypeface.Wiki(EWikiFont.Body) ?? ImGui.GetFont();

	private string HintWord() => _wiki.Words.Text("WIKI_HINT_MARK", "[?]");

	/// <summary>How wide a marker is, with the gap before it.</summary>
	private float HintWidth()
	{
		ImFontPtr font = HintFont();
		return font.CalcTextSizeA(HintSize(font), float.MaxValue, 0, HintWord()).X + 3;
	}

	/// <summary>The key a hint's pin is kept by, apart from what else its holder opens (a run's event text).</summary>
	private string HintKey(object holder) => PartKey(holder) + "?";

	/// <summary>Whether a hint is printed: pinned, or every one shown.</summary>
	private bool HintPinned(object holder) => _hintsShown || Expanded(HintKey(holder));

	/// <summary>
	/// A "[?]" at the cursor, raised to the line's top, in the link's colour, on a faint ground where pinned: its text in a
	/// wrapped tooltip on hover, a click pins it or puts it away. Nothing on a card, which prints no notes.
	/// </summary>
	private void HintMarker(object holder, string hint)
	{
		if (_carding)
		{
			return;
		}
		ImFontPtr font = HintFont();
		float size = HintSize(font);
		string word = HintWord();
		Vec2 wide = font.CalcTextSizeA(size, float.MaxValue, 0, word);
		Vec2 at = ImGui.GetCursorScreenPos() + new Vec2(3, 0);
		bool pinned = HintPinned(holder);
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		if (pinned)
		{
			draw.AddRectFilled(at - new Vec2(1, 0), at + wide + new Vec2(1, 0), ImGui.GetColorU32(new Vec4(LinkColour.X, LinkColour.Y, LinkColour.Z, 0.18f)), 2f);
		}
		draw.AddText(font, size, at, ImGui.GetColorU32(LinkColour), word);
		ImGui.Dummy(new Vec2(wide.X + 3, wide.Y));
		int number = _hintsDrawn++;
		if (ImGui.IsItemHovered() || number == _forcedHint)
		{
			ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
			string? foot = _hintsShown ? null : pinned ? _wiki.Words.Text("WIKI_HINT_UNPIN", "Click to put it away")
				: _wiki.Words.Text("WIKI_HINT_PIN", "Click to keep it open");
			// In the body's face, whatever the heading the marker stands in pushed.
			PushFont(EWikiFont.Body);
			Tooltip(hint, foot);
			ImGui.PopFont();
		}
		if (!_hintsShown && (ImGui.IsItemClicked(ImGuiMouseButton.Left) || number == _forcedPin))
		{
			_forcedPin = -1;
			Flip(HintKey(holder));
		}
	}

	/// <summary>
	/// "Show explanations", in the bar's menu after the text's size: every hint printed under what it explains, as the
	/// notes once were.
	/// </summary>
	private void DrawHintsSwitch()
	{
		CWikiWords w = _wiki.Words;
		// A check mark in the Classic look, a switch in a browser look.
		bool hovered;
		if (Browser)
		{
			if (SwitchItem(w.Text("WIKI_SHOW_HINTS", "Show explanations"), "hints", _hintsShown, out hovered))
			{
				_hintsShown = !_hintsShown;
				SettingChosen();
			}
		}
		else
		{
			if (ImGui.MenuItem(w.Text("WIKI_SHOW_HINTS", "Show explanations") + "##hints", "", _hintsShown))
			{
				_hintsShown = !_hintsShown;
				SettingChosen();
			}
			hovered = ImGui.IsItemHovered();
		}
		if (hovered)
		{
			Tooltip(w.Text("WIKI_SHOW_HINTS_TIP", "Print the text behind every [?] under what it explains, rather than on hover."));
		}
	}

	/// <summary>A hint printed where it is pinned: muted, wrapped at a width, marked where find in page found it.</summary>
	private void DrawHintText(object holder, string hint, float width) =>
		DrawRuns(_hintTexts.GetValue(holder, _ => new List<CWikiRun> { new(hint, Muted: true) }), width, holder: holder, @in: EWikiFindIn.Hint);

	/// <summary>
	/// A block's "[?]" where it has no subheading: at its top right, on a short line of its own - the right of its table
	/// as last drawn where the table is fitted to its figures.
	/// </summary>
	private void BlockHintMarker(CWikiBlock block, string hint, float width)
	{
		if (_carding)
		{
			return;
		}
		float right = block.Table is { Fit: true } table && _tableWidths.TryGetValue(table, out StrongBox<float>? drawn) ? Math.Min(width, drawn.Value) : width;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + Math.Max(0, right - HintWidth()));
		HintMarker(block, hint);
	}

	/// <summary>
	/// The developer's <c>hint:</c> steps, counting the markers in the order drawn from 0: <c>hint:N</c> shows the Nth's
	/// tooltip as if hovered, <c>hint:off</c> none, <c>hint:pin:N</c> clicks the Nth, <c>hint:all</c> flips "Show explanations".
	/// </summary>
	private void TryHint(string rest)
	{
		if (rest == "all")
		{
			_hintsShown = !_hintsShown;
		}
		else if (rest == "off")
		{
			_forcedHint = -1;
		}
		else if (rest.StartsWith("pin:", StringComparison.Ordinal) && int.TryParse(rest[4..], out int pin))
		{
			_forcedPin = pin;
		}
		else if (int.TryParse(rest, out int shown))
		{
			_forcedHint = shown;
		}
	}
}
