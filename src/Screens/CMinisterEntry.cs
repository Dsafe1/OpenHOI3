using System;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Countries;
using OpenHOI3.Sim.Politics;

namespace OpenHOI3.Screens;

/// <summary>
/// A row of the politics screen's cabinet, a <c>minister_entry</c>, or of the choice of a minister, a
/// <c>minister_select_entry</c>: the post's name on a cabinet row, the minister's name, personality and what it does, his
/// party's colour and his portrait, and the button - Replace on a cabinet row, SELECT on a choice. A cabinet row shows
/// the post's holder and is drawn again only when he changes, its Replace button with him. See
/// <c>docs/mechanics/politics.md</c>, section 11.
/// </summary>
public sealed class CMinisterEntry
{
	public const string CabinetWindowName = "minister_entry";
	public const string ElectionWindowName = "minister_entry2";
	public const string ChoiceWindowName = "minister_select_entry";
	private const string PortraitFolder = "gfx/pictures/portraits/";
	private const string EmptyPortrait = "empty_position";

	/// <summary>
	/// What a mod says beside a type of minister's own figures, by its name: the words a declared row's <c>minister_note</c> are
	/// (docs/mechanics/politics.md, section 11).
	/// </summary>
	private const string NotePrefix = "OPENHOI_MINISTER_";

	private readonly CGuiContext _context;
	private readonly CGameState _state;
	private readonly CCountry _country;
	private readonly CGovernmentPosition _post;
	private readonly CMinister? _own;
	private readonly CGuiButton? _button;
	private CMinister? _drawn;
	private bool _everDrawn;

	/// <summary>What a declared row says of its minister, its fact <c>minister_tip</c>: made as he is drawn.</summary>
	private string _tip = "";

	private CMinisterEntry(CGuiWindow window, CGuiContext context, CGameState state, CCountry country,
		CGovernmentPosition post, CMinister? own)
	{
		Window = window;
		_context = context;
		_state = state;
		_country = country;
		_post = post;
		_own = own;
		Func<string, string> localise = context.Localisation.Localise;
		_button = window.TryFindButton("replace_minister");
		if (own is null)
		{
			if (window.FindTextBox("title") is { } title)
			{
				title.Text = localise(post.Name);
			}
			if (_button is not null)
			{
				// The row words its button itself, whatever the file wrote on it: REPLACE_MINISTER_B, as a choice's row
				// words its own SELECT (politics.md, section 11; reversing/findings/FINDINGS-government.md).
				_button.SetText(localise("REPLACE_MINISTER_B"));
				_button.Pressed += () => ReplacePressed?.Invoke(_post);
				// Only while it cannot be pressed.
				_button.Tooltip = () => _button.Disabled
					? new CTooltip { Text = localise("NO_REPLACE_MINISTER") }
					: new CTooltip();
			}
		}
		else if (_button is not null)
		{
			_button.SetText(localise("SELECT"));
			// Ours, in a row a mod declares: the minister who holds the post is told as in office, and is no choice; the
			// original gives him a SELECT with the rest.
			bool holds = country.Government.TryGetValue(post.Name, out CMinister? holder) && holder == own;
			window.Publish("in_office", holds ? "yes" : "no");
			_button.Disabled = !post.Changeable || holds && window.IsDeclared;
			_button.Pressed += () => SelectPressed?.Invoke(_own!);
		}
		if ((own is null || window.IsDeclared) && window.TryFindIcon("legend_color") is { } legend)
		{
			legend.Tooltip = () => new CTooltip { Text = CPoliticsTooltips.Affiliation(localise, _state, _country, Minister) };
		}
		if (_button is not null && window.IsDeclared)
		{
			// Ours, in a row a mod declares: who he is, over what the original says of the button.
			_button.Tooltip = () => new CTooltip { Text = _tip };
		}
		Refresh();
	}

	public CGuiWindow Window { get; }

	/// <summary>A cabinet row's Replace pressed, with its post.</summary>
	public event Action<CGovernmentPosition>? ReplacePressed;

	/// <summary>A choice's SELECT pressed, with its minister.</summary>
	public event Action<CMinister>? SelectPressed;

	/// <summary>The row's own minister, or on a cabinet row the post's holder.</summary>
	private CMinister? Minister => _own ?? (_country.Government.TryGetValue(_post.Name, out CMinister? holder) ? holder : null);

	public static CMinisterEntry? CreateCabinetRow(CGuiContext context, CGameState state, CCountry country, CGovernmentPosition post)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, CabinetWindowName);
		return window is null ? null : new CMinisterEntry(window, context, state, country, post, null);
	}

	/// <summary>A row of the election popup's lists: the post and who holds it now, with no button.</summary>
	public static CMinisterEntry? CreateElectionRow(CGuiContext context, CGameState state, CCountry country, CGovernmentPosition post)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, ElectionWindowName);
		return window is null ? null : new CMinisterEntry(window, context, state, country, post, null);
	}

	public static CMinisterEntry? CreateChoice(CGuiContext context, CGameState state, CCountry country, CGovernmentPosition post,
		CMinister minister)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, ChoiceWindowName);
		return window is null ? null : new CMinisterEntry(window, context, state, country, post, minister);
	}

	/// <summary>Nothing is done while the minister is the one already drawn.</summary>
	public void Refresh()
	{
		CMinister? minister = Minister;
		if (_everDrawn && ReferenceEquals(minister, _drawn))
		{
			return;
		}
		_everDrawn = true;
		_drawn = minister;
		Func<string, string> localise = _context.Localisation.Localise;
		CGuiIcon? legend = Window.TryFindIcon("legend_color");
		string note = minister?.TypeIn(_post.Name) is { } type ? _context.Localisation.Find(NotePrefix + type.Name) ?? "" : "";
		Window.Publish("minister_note", note);
		if (minister is null)
		{
			// The photo is left as it was.
			SetText("name", "???");
			SetText("personality", "???");
			SetText("ability", "");
			if (legend is not null)
			{
				legend.Visible = false;
			}
		}
		else
		{
			SetText("name", minister.Name);
			SetText("personality", CPoliticsScreenText.Personality(localise, minister, _post.Name));
			SetText("ability", CPoliticsScreenText.Ability(localise, _state, minister, _post.Name));
			if (legend is not null)
			{
				legend.Visible = true;
				if (_state.Ideology(minister.Ideology) is { } ideology)
				{
					legend.Tint(ideology.Colour.ToGodot());
				}
			}
			ShowPortrait(_context, Window, minister);
		}
		if (_own is null && _button is not null)
		{
			_button.Disabled = !CPoliticsScreenText.MayReplace(_state, _country, _post);
		}
		_tip = CPoliticsTooltips.Minister(localise, _state, _country, minister, note, _own is null && _button is { Disabled: true });
		Window.Publish("minister_tip", _tip);
	}

	/// <summary>A minister's portrait in a row's <c>photo</c>, or the empty post's where he has none.</summary>
	internal static void ShowPortrait(CGuiContext context, CGuiWindow window, CMinister minister)
	{
		if (window.TryFindIcon("photo") is not { } photo)
		{
			return;
		}
		string picture = minister.Picture.Length > 0 ? minister.Picture : EmptyPortrait;
		string path = PortraitFolder + picture + ".tga";
		if (context.Textures.Exists(path) && context.Textures.LoadFromGamePath(path) is { } texture)
		{
			photo.ShowPicture(texture);
		}
	}

	private void SetText(string name, string text)
	{
		if (Window.FindTextBox(name) is { } box)
		{
			box.Text = text;
		}
	}
}
