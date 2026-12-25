using System.Collections.Generic;
using OpenHOI3.Content.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Conditions;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Tree;

namespace OpenHOI3.UiCheck;

/// <summary>A window as the check laid it out under one look (<see cref="CUiCheckRun"/>).</summary>
/// <param name="Type">Its <c>.gui</c> declaration; null where the install has none.</param>
/// <param name="Guessed">The nodes whose words, or some of them, only a running game knows.</param>
/// <param name="Screen">The screen it stands on; null for a row, or a window put in another, which only that places.</param>
internal sealed record CUiCheckLaid(CUiTree Tree, CUiBox Root, CUiLayoutBuilder Builder, CUiConditionSet Conditions, CGuiWindowType? Type,
	IReadOnlySet<int> Guessed, CUiRect? Screen);
