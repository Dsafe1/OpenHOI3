using System;
using Godot;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Screens;

namespace OpenHOI3.Screens;

/// <summary>A decision group's header, with buttons to fold it and change whether its decisions count for the alert.</summary>
public sealed class CDecisionGroupEntry
{
	private CDecisionGroupEntry(CGuiWindow window, CGuiContext context, CDecisionGroup group, bool collapsed,
		bool allowAlert, float? rowHeight)
	{
		// A list's rows are all the first's height apart (CGuiListBox.ShowFrom), and a header is often the first: it is
		// made as high as a decision's row, whatever height its own declaration gives it (events.md, section 12).
		if (rowHeight is > 0f and var height && !Mathf.IsEqualApprox(window.Size.Y, height))
		{
			window.Size = new Vector2(window.Size.X, height);
		}
		Window = window;
		Group = group;

		CGuiButton? toggle = window.TryFindButton(CDecisionGroupText.ToggleButtonName);
		CGuiButton? toggleAvailable = window.TryFindButton(CDecisionGroupText.ToggleAvailableButtonName);
		bool highlight = group.HasActiveAvailable;
		CGuiButton? activeToggle = highlight && toggleAvailable is not null ? toggleAvailable : toggle;
		if (toggle is not null)
		{
			toggle.Visible = ReferenceEquals(toggle, activeToggle);
		}
		if (toggleAvailable is not null)
		{
			toggleAvailable.Visible = ReferenceEquals(toggleAvailable, activeToggle);
		}

		bool effectiveCollapsed = activeToggle is not null && collapsed;
		IsCollapsed = effectiveCollapsed;

		CGuiTextBox? count = window.TryFindElement(CDecisionGroupText.CountTextName) as CGuiTextBox;
		CGuiTextBox? countAvailable = window.TryFindElement(CDecisionGroupText.CountAvailableTextName) as CGuiTextBox;
		CGuiTextBox? activeCount = highlight && countAvailable is not null ? countAvailable : count;
		if (count is not null)
		{
			count.Visible = ReferenceEquals(count, activeCount);
		}
		if (countAvailable is not null)
		{
			countAvailable.Visible = ReferenceEquals(countAvailable, activeCount);
		}
		string label = activeCount is not null
			? CDecisionGroupText.TitleLabel(context.Localisation.Localise, group, effectiveCollapsed)
			: CDecisionGroupText.HeaderLabel(context.Localisation.Localise, group, effectiveCollapsed);
		if (activeCount is not null)
		{
			activeCount.Text = CDecisionGroupText.CountLabel(group);
		}

		CGuiTextBox? name = window.TryFindElement(CDecisionGroupText.NameTextName) as CGuiTextBox;
		CGuiTextBox? nameAvailable = window.TryFindElement(CDecisionGroupText.NameAvailableTextName) as CGuiTextBox;
		CGuiTextBox? activeName = highlight && nameAvailable is not null ? nameAvailable : name;
		if (name is not null)
		{
			name.Visible = ReferenceEquals(name, activeName);
		}
		if (nameAvailable is not null)
		{
			nameAvailable.Visible = ReferenceEquals(nameAvailable, activeName);
		}
		if (activeName is not null)
		{
			activeName.Text = label;
		}
		else
		{
			activeToggle?.SetText(label);
		}
		if (activeToggle is not null)
		{
			activeToggle.Pressed += () => TogglePressed?.Invoke(this);
			activeToggle.Tooltip = () => CDecisionGroupText.ToggleTooltip(context.Localisation.Localise, group, effectiveCollapsed);
		}
		if (window.TryFindElement(CDecisionGroupText.AvailableIconName) is { } availableIcon)
		{
			availableIcon.Visible = highlight;
			if (availableIcon is CGuiButton badge && activeToggle is not null)
			{
				badge.Pressed += () => TogglePressed?.Invoke(this);
				badge.Tooltip = () => CDecisionGroupText.ToggleTooltip(context.Localisation.Localise, group, effectiveCollapsed);
			}
		}
		if (window.TryFindButton(CDecisionGroupText.AlertButtonName) is { } alert)
		{
			_alert = alert;
			if (!allowAlert)
			{
				alert.Visible = false;
			}
			else
			{
				alert.Pressed += () => AlertPressed?.Invoke(this, group.NextCountsOnClick, alert.LastPressCtrl);
				SyncAlert();
				alert.Tooltip = () => CDecisionGroupText.AlertTooltip(context.Localisation.Localise, group.AlertState, group.TotalCount);
			}
		}
	}

	private readonly CGuiButton? _alert;

	public CGuiWindow Window { get; }
	public CDecisionGroup Group { get; }
	public bool IsCollapsed { get; }

	public event Action<CDecisionGroupEntry>? TogglePressed;
	public event Action<CDecisionGroupEntry, bool, bool>? AlertPressed;

	/// <summary>Restores the alert button's mark and checkbox frame to match <see cref="Group"/>'s current state.</summary>
	public void SyncAlert()
	{
		if (_alert is null)
		{
			return;
		}
		_alert.SetText(CDecisionGroupText.AlertMark(Group.AlertState));
		if (_alert.IsCheckbox)
		{
			_alert.Checked = Group.AlertState != EDecisionGroupAlert.AllQuiet;
		}
	}

	/// <summary>Makes the header where the mod declares its window.</summary>
	public static CDecisionGroupEntry? Create(CGuiContext context, CDecisionGroup group, bool collapsed,
		bool allowAlert = true, float? rowHeight = null)
	{
		CGuiWindow? window = CGuiWindow.CreateEntry(context, CDecisionGroupText.WindowName);
		return window is null ? null : new CDecisionGroupEntry(window, context, group, collapsed, allowAlert, rowHeight);
	}
}
