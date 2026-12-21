using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content;
using OpenHOI3.Content.Ui;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui.Check;

namespace OpenHOI3.Ui;

/// <summary>
/// The check in the client (<c>docs/mechanics/uilanguage.md</c>, section 20.2), the developer switch <c>--uicheck</c>: at
/// the main menu, every declared window made by name as a screen makes it, left to lay out and draw, and then switched
/// live through every theme and density the files declare - each time the same elements kept, laid out again and
/// painted - and for each what was built, laid, drawn and found said in the log: the elements made, the nodes laid out,
/// the display list's commands, the canvas items drawing it, and the check's findings from the rectangles actually laid
/// out. Then the run ends: with 1 where a window was not built from its declaration, an element was made again by a
/// switch, or a finding is more than a note; else 0. Nothing is filled by a screen at the main menu: an element's words
/// are what its <c>.gui</c> declaration gives it.
/// </summary>
public static class CUiCheckRun
{
	public const string Switch = "--uicheck";

	/// <summary>
	/// The check with nothing else of the client: the words and the interface files read on the main thread, every
	/// declared window made in a layer of its own over nothing - no front end, no map, no loading screen, which waits for
	/// frames drawn and so runs headless too.
	/// </summary>
	public static async Task RunAlone(Node parent, CDirectorySettings directories, CLocalisation.Language language,
		Audio.CSoundEffects? sounds, CGameCursors? cursors)
	{
		var clock = System.Diagnostics.Stopwatch.StartNew();
		CLocalisation localisation = CLocalisation.Load(directories, language);
		CGuiContext context = CGuiContext.Load(directories, localisation);
		context.Sounds = sounds;
		context.Cursors = cursors;
		GD.Print($"{Switch}: the interface files read in {clock.ElapsedMilliseconds} ms.");
		await Run(parent, context);
	}

	public static async Task Run(Node parent, CGuiContext context)
	{
		if (context.UiLanguage is not { } client)
		{
			GD.Print($"{Switch}: no window is declared in the interface language (a faithful game, or no layer has {CUiLoader.Folder}/)");
			parent.GetTree().Quit(0);
			return;
		}
		var layer = new CanvasLayer { Name = "UiCheck", Layer = 90 };
		parent.AddChild(layer);
		var holder = new Control { Name = "Screen", MouseFilter = Control.MouseFilterEnum.Ignore };
		holder.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
		layer.AddChild(holder);
		var themes = new List<string> { "" };
		themes.AddRange(client.Set.Themes.Keys);
		var densities = new List<string> { "" };
		densities.AddRange(client.Set.Densities.Keys);
		int faults = 0;
		foreach (CUiWindow declared in client.Set.Windows.Values.Where(window => !window.Failed).OrderBy(window => window.Name, StringComparer.Ordinal))
		{
			CGuiWindow? made = CGuiWindow.Create(context, declared.Window, declared.Within.Length > 0 ? declared.Within : null);
			if (made is null)
			{
				GD.Print($"{Switch}: {declared.Name}: no .gui file declares the window");
				faults++;
				continue;
			}
			holder.AddChild(made);
			await Frames(parent, 3);
			if (made.GetChildren().OfType<CUiSurface>().FirstOrDefault() is not { } surface)
			{
				GD.Print($"{Switch}: {declared.Name}: built from its .gui declaration, not from its declaration");
				faults++;
				made.QueueFree();
				continue;
			}
			var seats = surface.Seats.Select(seat => seat.Control).ToList();
			faults += await Pushed(parent, declared.Name, surface, client);
			foreach (string theme in themes)
			{
				foreach (string density in densities)
				{
					client.Choose(theme, density);
					await Frames(parent, 2);
					faults += Report(declared.Name, surface, client, theme.Length == 0 && density.Length == 0);
					if (!surface.Seats.Select(seat => seat.Control).SequenceEqual(seats) || seats.Any(seat => !GodotObject.IsInstanceValid(seat)))
					{
						GD.Print($"{Switch}: {declared.Name}: the switch made or freed an element");
						faults++;
					}
				}
			}
			made.QueueFree();
			await Frames(parent, 1);
		}
		client.Choose("", "");
		GD.Print($"{Switch}: {client.Set.Windows.Count} windows declared; {faults} faults.");
		parent.GetTree().Quit(faults > 0 ? 1 : 0);
	}

	private static int Report(string name, CUiSurface surface, CUiClient client, bool commands)
	{
		CUiCanvasPainter? painter = surface.Painter;
		(int compiled, int refused) = client.Materials.Count;
		GD.Print($"{Switch}: {name} under theme '{surface.Look.Theme}', density '{surface.Look.Density}': "
			+ $"{surface.Seats.Count} elements built ({string.Join(", ", surface.Seats.Select(seat => seat.Name))}), "
			+ $"{surface.Styles.Count} nodes laid out in {surface.Placed}, {surface.DrawList.Commands.Count} commands, "
			+ $"{painter?.Items ?? 0} canvas items ({painter?.MaterialItems ?? 0} through a material), "
			+ $"{surface.Hits.Areas.Count} hit areas; materials {compiled} compiled, {refused} fallen back");
		int faults = 0;
		foreach (CUiFinding finding in CUiInspector.Findings(surface))
		{
			GD.Print($"{Switch}:   {finding}");
			if (!finding.IsNote)
			{
				faults++;
			}
		}
		foreach (Interface.Ui.Draw.CUiDrawCommand command in surface.DrawList.Commands.Take(commands ? 64 : 0))
		{
			GD.Print($"{Switch}:     {command.GetType().Name["CUiDraw".Length..]} of {surface.Tree.Nodes[command.Node]}: " + command switch
			{
				Interface.Ui.Draw.CUiDrawText text => $"\"{text.Text}\" in {text.Box} at {text.Size}, {text.Lines} lines",
				Interface.Ui.Draw.CUiDrawPolygon polygon => $"{polygon.Points.Count} points, {polygon.Colour}",
				Interface.Ui.Draw.CUiDrawLine line => $"{line.Points.Count} points {line.Width} wide, {line.Colour}",
				Interface.Ui.Draw.CUiDrawShadow shadow => $"{shadow.Rect} blur {shadow.Blur}, {shadow.Colour}",
				Interface.Ui.Draw.CUiDrawMaterial material => $"{material.Material} over {material.Rect}, base {material.Base}",
				_ => "",
			});
		}
		return faults + (refused > 0 ? 1 : 0);
	}

	/// <summary>
	/// What a screen and the pointer do, done to the window's elements: each text written something else and each button
	/// hovered; the surface told and, in the animator's turn, laid out again and painted, the hovered faces easing; then
	/// all set back, and once everything has come to rest the animator advancing nothing - a window at rest costs nothing.
	/// </summary>
	private static async Task<int> Pushed(Node parent, string name, CUiSurface surface, CUiClient client)
	{
		var before = surface.DrawList.Commands.OfType<Interface.Ui.Draw.CUiDrawText>().Select(text => text.Text).ToList();
		var written = new Dictionary<CGuiTextBox, string>();
		foreach (CUiSeat seat in surface.Seats)
		{
			switch (seat.Control)
			{
				case CGuiTextBox text:
					written[text] = text.Text;
					text.Text = text.Text + " (written by a screen)";
					break;
				case CGuiButton button:
					button.SetHovered(true);
					break;
			}
		}
		await Frames(parent, 2);
		CUiAnimator animator = client.Animator(surface);
		var after = surface.DrawList.Commands.OfType<Interface.Ui.Draw.CUiDrawText>().Select(text => text.Text).ToList();
		int lifts = surface.DrawList.Commands.OfType<Interface.Ui.Draw.CUiDrawTransform>().Count(transform => transform.Push);
		GD.Print($"{Switch}: {name}: texts written and buttons hovered as a screen and the pointer would: words drawn "
			+ $"[{string.Join(" | ", before)}] became [{string.Join(" | ", after)}]; {lifts} faces lifted; the last change drew "
			+ $"{surface.Painter?.LastDrawn ?? 0} of {surface.Painter?.Items ?? 0} canvas items; {animator.Moving} surfaces moving");
		foreach ((CGuiTextBox text, string was) in written)
		{
			text.Text = was;
		}
		foreach (CUiSeat seat in surface.Seats)
		{
			if (seat.Control is CGuiButton button)
			{
				button.SetHovered(false);
			}
		}
		await parent.ToSignal(parent.GetTree().CreateTimer(1.5), SceneTreeTimer.SignalName.Timeout);
		await Frames(parent, 2);
		bool rest = animator.Moving == 0 && !animator.IsProcessing();
		GD.Print($"{Switch}: {name}: set back, and at rest {(rest ? "the animator advances nothing and is not processed" : $"{animator.Moving} surfaces still moving")}; "
			+ $"{surface.DrawList.Commands.OfType<Interface.Ui.Draw.CUiDrawTransform>().Count()} transforms drawn");
		return (after.SequenceEqual(before) ? 1 : 0) + (rest ? 0 : 1);
	}

	private static async Task Frames(Node node, int count)
	{
		for (int i = 0; i < count; i++)
		{
			await node.ToSignal(node.GetTree(), SceneTree.SignalName.ProcessFrame);
		}
	}
}
