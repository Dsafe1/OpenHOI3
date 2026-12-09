using System;
using ImGuiNET;
using OpenHOI3.Interface.Wiki;
using Vec2 = System.Numerics.Vector2;

namespace OpenHOI3.Screens;

/// <summary>
/// A page's filter bar in the Wiki's window (<c>docs/mechanics/wiki.md</c>, section 4, <i>Filters</i>): its filters, a
/// row of buttons or a list that drops down each, the box that searches names, how much is shown and the way back to all.
/// Every choice is an address, opened in the tab as a link is - Back undoes it - so that the window keeps nothing of its
/// own but what is being typed.
/// </summary>
public sealed partial class CWikiWindow
{
	/// <summary>
	/// A filter bar under the lead, its parts flowing onto as many lines as the width needs. What is typed in its search box
	/// is kept by the tab (<see cref="CWikiTab.FilterTyped"/>) over the page itself and what its address searched for - not
	/// over the bar, a new one each time the page is made: another filter chosen, the page made again as the game runs on,
	/// another tab shown and this one again keep it; a search made or cleared sets it from the address.
	/// </summary>
	private void DrawFilters(CWikiFilterBar bar, float width)
	{
		CWikiWords w = _wiki.Words;
		string over = bar.Address.Identity + "#" + bar.SearchKey + "=" + bar.SearchText;
		if (Tab.FilterTyped.Over != over)
		{
			Tab.FilterTyped = (over, bar.SearchText);
		}
		string typed = Tab.FilterTyped.Text;
		ImGui.Dummy(new Vec2(0, 4));
		float left = ImGui.GetCursorPosX(), right = left + width;
		bool first = true;
		// The next part on this line where it fits, else on the next.
		void Place(float partWidth)
		{
			if (!first)
			{
				ImGui.SameLine(0, 10 * Em);
				if (ImGui.GetCursorPosX() + partWidth > right)
				{
					ImGui.NewLine();
				}
			}
			first = false;
		}
		float spacing = ImGui.GetStyle().ItemSpacing.X;
		ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vec2(6, 1) * Em);
		float padding = ImGui.GetStyle().FramePadding.X * 2;
		for (int g = 0; g < bar.Groups.Count; g++)
		{
			CWikiFilterGroup group = bar.Groups[g];
			if (group.Chosen is not { } chosen)
			{
				continue;
			}
			float labelWidth = ImGui.CalcTextSize(group.Label).X + spacing;
			if (group.Style == EWikiFilterStyle.Chips)
			{
				float chips = labelWidth;
				foreach (CWikiFilterOption option in group.Options)
				{
					chips += ImGui.CalcTextSize(ChipText(option)).X + padding + 4 * Em;
				}
				Place(chips);
				ImGui.AlignTextToFramePadding();
				Coloured(Muted, group.Label);
				for (int o = 0; o < group.Options.Count; o++)
				{
					CWikiFilterOption option = group.Options[o];
					ImGui.SameLine(0, o == 0 ? spacing : 4 * Em);
					if (option.Chosen)
					{
						ImGui.PushStyleColor(ImGuiCol.Button, ImGui.GetColorU32(ImGuiCol.ButtonActive));
					}
					if (ImGui.Button($"{ChipText(option)}##filter{g}-{o}") && !option.Chosen)
					{
						_go = option.Address;
					}
					if (option.Chosen)
					{
						ImGui.PopStyleColor();
					}
				}
				continue;
			}
			// A list that drops down: the choice made and its count in the box, every choice with its count in the list.
			float boxWidth = (group.Options.Count > 12 ? 200 : 150) * Em;
			Place(labelWidth + boxWidth);
			ImGui.AlignTextToFramePadding();
			Coloured(Muted, group.Label);
			ImGui.SameLine(0, spacing);
			ImGui.SetNextItemWidth(boxWidth);
			if (ImGui.BeginCombo($"##filter{g}", ChipText(chosen), ImGuiComboFlags.HeightLarge))
			{
				for (int o = 0; o < group.Options.Count; o++)
				{
					CWikiFilterOption option = group.Options[o];
					if (option.Depth > 0)
					{
						ImGui.Indent(option.Depth * 10 * Em);
					}
					if (ImGui.Selectable($"{option.Label}##filter{g}-{o}", option.Chosen) && !option.Chosen)
					{
						_go = option.Address;
					}
					if (option.Chosen && ImGui.IsWindowAppearing())
					{
						ImGui.SetScrollHereY();
					}
					if (option.Count.Length > 0)
					{
						ImGui.SameLine(0, 6 * Em);
						Coloured(Muted, option.Count);
					}
					if (option.Depth > 0)
					{
						ImGui.Unindent(option.Depth * 10 * Em);
					}
				}
				ImGui.EndCombo();
			}
		}
		// The search box: Enter opens the page searched for, its other filters kept; the cross clears what was searched.
		if (bar.SearchKey.Length > 0)
		{
			float boxWidth = 180 * Em;
			Place(ImGui.CalcTextSize(bar.SearchLabel).X + spacing + boxWidth + (bar.SearchText.Length > 0 ? 24 * Em : 0));
			ImGui.AlignTextToFramePadding();
			Coloured(Muted, bar.SearchLabel);
			ImGui.SameLine(0, spacing);
			ImGui.SetNextItemWidth(boxWidth);
			if (ImGui.InputTextWithHint("##filtersearch", bar.SearchHint, ref typed, 128, ImGuiInputTextFlags.EnterReturnsTrue))
			{
				_go = bar.Searched(typed);
			}
			Tab.FilterTyped = (over, typed);
			CImGuiText.Typed(typed);
			if (bar.SearchText.Length > 0)
			{
				ImGui.SameLine(0, 4 * Em);
				if (ImGui.Button("×##filterclear"))
				{
					_go = bar.Searched("");
				}
				if (ImGui.IsItemHovered(ImGuiHoveredFlags.DelayNormal))
				{
					Tooltip(w.Text("WIKI_FILTER_CLEAR_TIP", "Search no more"));
				}
			}
		}
		ImGui.PopStyleVar();
		// How much is shown, and the way back to all of it.
		if (bar.Shown.Length > 0 || bar.Reset is not null)
		{
			Coloured(Muted, bar.Shown);
			if (bar.Reset is { } reset)
			{
				ImGui.SameLine(0, 10 * Em);
				Coloured(LinkColour, bar.ResetLabel);
				Clickable(reset, bar.ResetLabel);
			}
		}
		foreach (string fault in bar.Faults)
		{
			ImGui.PushStyleColor(ImGuiCol.Text, BrokenColour);
			Wrapped(fault, left + width);
			ImGui.PopStyleColor();
		}
		ImGui.Dummy(new Vec2(0, 4));
	}

	/// <summary>A choice's words with its count, "Land (2,071)": on a button, and in a list's box.</summary>
	private static string ChipText(CWikiFilterOption option) => option.Count.Length > 0 ? $"{option.Label} ({option.Count})" : option.Label;
}
