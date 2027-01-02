using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using OpenHOI3.Content.Gui;
using OpenHOI3.Content.Messages;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Messages;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Gfx;

namespace OpenHOI3.Screens;

/// <summary>
/// One message's popup, <c>DefaultPopup</c>: the header, the lines that say something one under the
/// other, the background as tall as they need and the buttons 70 above its bottom - one button, or two
/// with a "Goto" where the type has <c>option</c>. Any button closes it; a message of an event or a
/// decision goes to nothing. See <c>docs/mechanics/messages.md</c>, section 4.
/// </summary>
public sealed partial class CMessagePopup : Control, Ui.IUiDeckHolder
{
	public const string WindowName = "DefaultPopup";
	public const string CombatWindowName = "CombatStartPopup";
	public const string ElectionWindowName = "ElectionResultPopup";

	/// <summary>How far below the bottom's offset an election's OK stands.</summary>
	private const float ElectionButtonDrop = 17f;

	/// <summary>Where the lines start below the header's text, and how much lower the second goes.</summary>
	private const float LineGap = 0f;
	private const float SecondLineGap = 15f;

	/// <summary>How far above the background's bottom the buttons stand, and how much more the background takes.</summary>
	private const float ButtonsAbove = 70f;
	private const float BelowButtons = 50f;

	private CGuiContext _context = null!;
	private CMessage _message = null!;
	private CSimulation _simulation = null!;

	public CGuiWindow? Window { get; private set; }

	/// <summary>Raised when the popup is closed.</summary>
	public event Action? Closed;

	/// <summary>Raised by a right click on the background or a button: the settings of the message's type.</summary>
	public event Action<CMessageType>? SettingsAsked;

	/// <summary>
	/// An enhanced game's fix <c>popups_on_screen</c>: the lines are cut to what a popup no taller than the screen has
	/// room for, the last of those kept saying how many are left out (<see cref="CPopupPlacement"/>).
	/// </summary>
	private bool _keepOnScreen;

	/// <summary>Has to be called before the node enters the tree.</summary>
	public void Setup(CGuiContext context, CSimulation simulation, CMessage message, bool keepOnScreen = false)
	{
		_context = context;
		_message = message;
		_simulation = simulation;
		_keepOnScreen = keepOnScreen;
	}

	public override void _Ready()
	{
		Name = "Message" + _message.Type.Name;
		MouseFilter = MouseFilterEnum.Ignore;
		SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
		bool combat = CMessageText.IsCombatStart(_message.Type.Name);
		bool election = CMessageText.IsElection(_message.Type.Name);
		Window = CGuiWindow.Create(_context, election ? ElectionWindowName : combat ? CombatWindowName : WindowName);
		if (Window is null)
		{
			return;
		}
		Window.ComesUpBehind = true;
		// Where a mod gives the popup a motion it is readied hidden and shown once it stands in its place, so its way in
		// plays (CMessagePopups.Open; frontendlook.md, section 8).
		if (Window.HasMotion)
		{
			Window.ShowQuietly(false);
		}
		AddChild(Window);
		foreach (string name in new[] { "CenterOK", "AgreeButton", "DeclineButton" })
		{
			if (Window.TryFindButton(name) is { } button)
			{
				button.RightPressed += AskSettings;
				// Ours, where a mod declares the popup: Enter and Escape are for what lies on top, and not for a report under an event or an offer.
				button.HearsKey = _ => Window?.OwnSurface?.UnderAnotherDeck != true;
			}
		}
		if ((Window.FindChild("Background", recursive: false, owned: false) ?? Window.GetChild(0)) is Control background)
		{
			background.GuiInput += input =>
			{
				if (input is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: false })
				{
					AskSettings();
				}
			};
		}
		Func<string, string> localise = _context.Localisation.Localise;
		if (election)
		{
			FillElection(localise);
			return;
		}

		float y = 0f;
		if (Window.FindTextBox("Header") is { } header)
		{
			header.Text = CMessageText.Header(localise, _message);
			y = header.OffsetTop + header.DrawnHeight;
		}
		float tallest = CPopupPlacement.TallestOnScreen(GetViewportRect().Size.Y);
		for (int i = 1; i <= 6; i++)
		{
			if (Window.TryFindElement("Line" + i) is not CGuiTextBox line)
			{
				continue;
			}
			string text = CMessageText.Line(localise, _message, i);
			if (Window.IsDeclared && i > 1)
			{
				// Ours: what the files break over up to five lines for the original's box, as the sentences it is.
				text = i > 2 ? "" : CMessageText.Told(Enumerable.Range(2, 5).Select(at => CMessageText.Line(localise, _message, at)));
				if (combat)
				{
					text = CMessageText.LeadingOn(text);         // the sentence goes on with the two sides under it
				}
			}
			line.Text = text;
			float top = y + (i == 2 ? SecondLineGap : LineGap);
			// One a mod declares is kept on the screen by its own place, what is too long in it scrolled: nothing is cut.
			if (_keepOnScreen && !Window.IsDeclared && text.Length > 0)
			{
				// A text with more lines than the screen has room for - a technology's list of what it does, in a mod
				// whose technologies do hundreds of things - is cut to those that fit, the last saying how many are not shown.
				int room = CPopupPlacement.LinesThatFit(top, line.LineHeight, line.BorderHeight, ButtonsAbove + BelowButtons, tallest);
				if (line.LineCount > room)
				{
					text = CPopupPlacement.Cut(line.Broken(text), room,
						_context.Localisation.Find(CPopupPlacement.MoreKey) ?? CPopupPlacement.NoWords, line.LinesInAll(text));
					line.Text = text;
				}
			}
			if (text.Length == 0)
			{
				line.Visible = false;
				continue;
			}
			line.OffsetBottom = top + line.DrawnHeight;
			line.OffsetTop = top;
			y = top + line.DrawnHeight;
		}

		if (combat)
		{
			y = LayColumns(y);
		}

		// The flags: the first country's on the left, the second's on the right, one alone on both.
		CCountryTag? left = _message.FirstCountry ?? _message.SecondCountry;
		CCountryTag? right = _message.SecondCountry ?? _message.FirstCountry;
		if (_simulation.State.Country(left) is { } leftCountry)
		{
			Window.TryFindIcon("LeftShield")?.SetCountry(leftCountry);
		}
		if (_simulation.State.Country(right) is { } rightCountry)
		{
			Window.TryFindIcon("RightShield")?.SetCountry(rightCountry);
		}

		// The background as tall as the lines need, and the buttons above its bottom.
		float height = y + ButtonsAbove + BelowButtons;
		Window.OffsetBottom = Window.OffsetTop + height;
		bool two = _message.Type.Option;
		Button("CenterOK", !two, "_BTN1", height);
		Button("AgreeButton", two, "_BTN2", height);
		Button("DeclineButton", two, "_BTN3", height);
	}

	private void AskSettings()
	{
		SettingsAsked?.Invoke(_message.Type);
	}

	/// <summary>
	/// The result of an election: its two texts, the pie of the scores and the new cabinet in two lists, with OK at the
	/// picture's foot - the arithmetic there is the default popup's, and a picture keeps its own size.
	/// </summary>
	private void FillElection(Func<string, string> localise)
	{
		if (Window is not { } window)
		{
			return;
		}
		if (window.TryFindElement("Title") is CGuiTextBox title)
		{
			title.Text = CMessageText.Text(localise, _message, "_HEADER");
		}
		if (window.TryFindElement("Description") is CGuiTextBox description)
		{
			description.Text = CMessageText.Text(localise, _message, "_1");
		}
		CGameState state = _simulation.State;
		if (state.Country(_message.FirstCountry) is not { } country)
		{
			return;
		}
		if (_message.Scores is { } scores && window.TryFindIcon("result_chart") is { } chart)
		{
			List<(int Percent, CColor Colour)> slices = CMessageText.ElectionSlices(state, scores);
			if (window.IsDeclared)
			{
				// Ours: a party nobody voted for has no slice, as it has no line under the ring; the original gives it one of a hundredth.
				slices = slices.Select((slice, at) => scores[at + 1] > 0 ? slice : (0, slice.Colour)).ToList();
			}
			chart.SetSlices(slices.Select(slice => (slice.Percent, slice.Colour.ToGodot())).ToList());
			chart.Tooltip = () =>
			{
				int slice = chart.SliceAt(chart.MouseAt);
				return slice < 0 || slice >= slices.Count ? new Interface.Tooltips.CTooltip()
					: new Interface.Tooltips.CTooltip { Text = Interface.Screens.CPartyText.Qualified(localise, state.Ideologies[slice + 1].Name, country.Tag.Value) + " - §Y" + slices[slice].Percent + "%§W" };
			};
			ShowParties(window, state, country, scores, slices);
		}
		var posts = state.GovernmentPositions;
		int left = posts.Count / 2;
		for (int index = 0; index < posts.Count; index++)
		{
			if (window.FindListBox(index < left ? "minister_list1" : "minister_list2") is { } list
				&& CMinisterEntry.CreateElectionRow(_context, state, country, posts[index]) is { } row)
			{
				row.Refresh();
				list.Add(row.Window);
			}
		}
		float top = (window.GetChild(0) is Control picture ? picture.Size.Y : window.Size.Y) - ButtonsAbove + ElectionButtonDrop;
		foreach ((string name, bool shown) in new[] { ("CenterOK", true), ("AgreeButton", false), ("DeclineButton", false) })
		{
			if (window.TryFindButton(name) is not { } button)
			{
				continue;
			}
			button.Visible = shown;
			button.Position = new Vector2(button.Position.X, top);
			if (shown)
			{
				button.SetText(CMessageText.Text(localise, _message, "_BTN1"));
				button.Pressed += Close;
			}
		}
	}

	/// <summary>Ours: a mod's window with the parties of an election in a list, and a row of it.</summary>
	public const string PartiesWindowName = "openhoi_election_parties";
	public const string PartyRowName = "openhoi_election_party";

	/// <summary>
	/// Ours, where a mod declares it: what the pie's colours are, a row for each party that has votes, the strongest first - its
	/// colour, its name and by the fact <c>party_share</c> its share of a hundred.
	/// </summary>
	private void ShowParties(CGuiWindow window, CGameState state, CCountry country, long[] scores, List<(int Percent, CColor Colour)> slices)
	{
		if (!window.PutsIn(PartiesWindowName) || CGuiWindow.CreateDeclared(_context, PartiesWindowName) is not { } parties)
		{
			return;
		}
		window.AddChild(parties);
		if (parties.FindListBox("list") is not { } list)
		{
			return;
		}
		foreach (int party in Enumerable.Range(0, slices.Count).Where(at => scores[at + 1] > 0).OrderByDescending(at => scores[at + 1]))
		{
			if (CGuiWindow.CreateEntry(_context, PartyRowName) is not { } row)
			{
				return;
			}
			if (row.FindTextBox("title") is { } name)
			{
				name.Text = Interface.Screens.CPartyText.Name(_context.Localisation.Localise, state.Ideologies[party + 1].Name, country.Tag.Value);
			}
			row.TryFindIcon("legend_color")?.Tint(slices[party].Colour.ToGodot());
			row.Publish("party_share", slices[party].Percent.ToString(System.Globalization.CultureInfo.InvariantCulture));
			list.Add(row);
		}
	}

	/// <summary>
	/// A battle's divider and its two columns under the lines: the divider and the names at the same height, the totals under
	/// the names by the right-hand name box's height, and the next thing under the totals by the right-hand total's.
	/// </summary>
	private float LayColumns(float y)
	{
		if (Window?.TryFindElement("combatstart_divider") is Control divider)
		{
			float height = divider.OffsetBottom - divider.OffsetTop;
			divider.OffsetTop = y;
			divider.OffsetBottom = y + height;
		}
		PlaceColumn("Line_left_1", "ATTDETAIL", y);
		y += PlaceColumn("Line_right_1", "DEFDETAIL", y);
		PlaceColumn("Line_left_2", "ATTTOTAL", y);
		return y + PlaceColumn("Line_right_2", "DEFTOTAL", y);
	}

	/// <summary>A column at a height, keeping its own x; answers how high it is, a fixed box being its whole height.</summary>
	private float PlaceColumn(string box, string variable, float y)
	{
		if (Window?.TryFindElement(box) is not CGuiTextBox text)
		{
			return 0f;
		}
		string column = CMessageText.Column(_message, variable);
		// A mod's column wraps: its units by their whole names, which the original cuts to twenty letters.
		if (Window.IsDeclared && CMessageText.Column(_message, variable + CMessages.Whole) is { Length: > 0 } whole)
		{
			column = whole;
		}
		text.Text = Window.IsDeclared ? column.Trim('\n') : column;      // the original's empty line stands the next box off
		var type = (CGuiTextBoxType)text.GuiType;
		float height = type.FixedSize ? type.MaxHeight : text.DrawnHeight;
		text.OffsetTop = y;
		text.OffsetBottom = y + height;
		return height;
	}

	/// <summary>Set by the owner: goes where the message's Goto goes, answering whether the popup stays.</summary>
	public Func<CMessage, bool>? Goto { get; set; }

	private void PressGoto()
	{
		if (Goto?.Invoke(_message) != true)
		{
			Close();
		}
	}

	private void Button(string name, bool shown, string suffix, float height)
	{
		if (Window?.TryFindButton(name) is not { } button)
		{
			return;
		}
		button.Visible = shown;
		if (!shown)
		{
			return;
		}
		button.SetText(CMessageText.Text(_context.Localisation.Localise, _message, suffix));
		float top = height - ButtonsAbove;
		float size = button.OffsetBottom - button.OffsetTop;
		button.OffsetTop = top;
		button.OffsetBottom = top + size;
		// The Goto: where it answers that it went somewhere the popup stays, and otherwise closes too (messages.md, section 4.1).
		if (name == "DeclineButton")
		{
			button.Pressed += PressGoto;
			return;
		}
		button.Pressed += Close;
	}

	private bool _closed;

	/// <summary>A report asks nothing: it may go with its deck.</summary>
	public bool MayClose => !_closed;

	/// <summary>Closed with its whole deck, as by its OK.</summary>
	public void CloseWithDeck() => Close(withDeck: true);

	public void Close() => Close(withDeck: false);

	private void Close(bool withDeck)
	{
		if (_closed)
		{
			return;
		}
		_closed = true;
		Closed?.Invoke();
		if (Window is { IsDeclared: true })
		{
			CGuiWindow.FreeGoing(this, Window, withDeck);
			return;
		}
		// Hidden first where a mod gives it a way out, and gone once that has played: the picture of the window that
		// plays it stands beside the window, under this node.
		if (Window is { Visible: true, HasMotion: true } window && IsInsideTree())
		{
			window.Visible = false;
			CGuiWindow.FreeAfter(this, window.MotionOut + 0.05f);
			return;
		}
		QueueFree();
	}
}
