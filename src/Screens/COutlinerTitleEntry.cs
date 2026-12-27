using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;
using OpenHOI3.Interface.Tooltips;

namespace OpenHOI3.Screens;

/// <summary>
/// A section's title in the outliner: an <c>outliner_header_entry</c> window with the title in <c>entry_text</c> and
/// nothing else - no count, no tooltip, no collapse. See <c>docs/mechanics/outliner.md</c>, section 2. In an enhanced game
/// the mod's button for a new group lies over the fleets' and the air units', with the one that changes between groups and
/// headquarters, and one that closes the section under its text
/// (section 10).
/// </summary>
public sealed class COutlinerTitleEntry
{
	private COutlinerTitleEntry(CGuiWindow window)
	{
		Window = window;
	}

	public CGuiWindow Window { get; }

	public static COutlinerTitleEntry? Create(CGuiContext context, EOutlinerSection section)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, "outliner_header_entry");
		if (window is null)
		{
			return null;
		}
		if (window.FindTextBox("entry_text") is { } text)
		{
			text.Text = COutlinerText.Title(context.Localisation.Localise, section);
		}
		return new COutlinerTitleEntry(window);
	}

	/// <summary>
	/// The mod's button that closes and opens the section, the whole title, put under its text. Answered is what brings
	/// its count and its mark up to date each frame, or none where the mod has no such window.
	/// </summary>
	public Action? AddSection(CGuiContext context, COutlinerRow row, Action pressed)
	{
		if (context.Types.FindWindow(COutlinerGroupText.SectionWindow) is null
			|| CGuiWindow.Create(context, COutlinerGroupText.SectionWindow) is not { } under)
		{
			return null;
		}
		Window.AddChild(under);
		under.MouseFilter = Control.MouseFilterEnum.Ignore;
		if (Window.FindTextBox("entry_text") is { } title && title.GetParent() == Window)
		{
			Window.MoveChild(under, title.GetIndex());
		}
		under.SetTooltips(_ => COutlinerGroupText.Section(context.Localisation.Localise, row));
		if (under.FindButton(COutlinerGroupText.SectionRow) is { } button)
		{
			button.Pressed += pressed;
		}
		under.FindIcon(COutlinerGroupText.SectionArrow)?.SetFrame(row.IsClosed ? 1 : 2);
		CGuiTextBox? count = under.FindTextBox(COutlinerGroupText.SectionCount);
		CGuiIcon? mark = under.FindIcon(COutlinerGroupText.SectionMark);
		void Update()
		{
			if (count is not null)
			{
				count.Text = row.IsClosed ? COutlinerGroupText.Count(row.Held!) : "";
			}
			COutlinerGroupEntry.ShowMark(mark, row.IsClosed ? COutlinerGroupText.Mark(row.Held!) : 0);
		}
		Update();
		return Update;
	}

	/// <summary>The mod's button that shows the section by headquarters, or in groups again, put over the title.</summary>
	public void AddSwitch(CGuiContext context, bool byHeadquarters, Action pressed)
	{
		if (context.Types.FindWindow(COutlinerGroupText.SwitchWindow) is null
			|| CGuiWindow.Create(context, COutlinerGroupText.SwitchWindow) is not { } over)
		{
			return;
		}
		Window.AddChild(over);
		over.MouseFilter = Control.MouseFilterEnum.Ignore;
		over.SetTooltips(_ => COutlinerGroupText.Switch(context.Localisation.Localise, byHeadquarters));
		if (over.FindButton(COutlinerGroupText.SwitchButton) is { } button)
		{
			button.Pressed += pressed;
		}
		over.FindIcon(COutlinerGroupText.SwitchPicture)?.SetFrame(byHeadquarters ? 2 : 1);
	}

	/// <summary>The mod's button for a new group put over the title.</summary>
	public void AddNewGroup(CGuiContext context, Action pressed)
	{
		if (context.Types.FindWindow(COutlinerGroupText.NewWindow) is null
			|| CGuiWindow.Create(context, COutlinerGroupText.NewWindow) is not { } over)
		{
			return;
		}
		Window.AddChild(over);
		over.MouseFilter = Control.MouseFilterEnum.Ignore;
		if (over.FindButton(COutlinerGroupText.NewButton) is { } button)
		{
			button.Tooltip = () => new CTooltip { Text = context.Localisation.Localise(COutlinerGroupText.NewKey) };
			button.Pressed += pressed;
		}
	}
}
