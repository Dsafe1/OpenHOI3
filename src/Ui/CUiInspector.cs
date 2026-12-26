using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using ImGuiNET;
using OpenHOI3.Content.Ui.Values;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Check;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Hits;
using OpenHOI3.Interface.Ui.Layout;
using OpenHOI3.Interface.Ui.Styles;
using OpenHOI3.Interface.Ui.Tree;
using Vector2 = Godot.Vector2;

namespace OpenHOI3.Ui;

/// <summary>
/// The interface language's inspector (<c>docs/mechanics/uilanguage.md</c>, section 20.4), modelled on RmlUi's debugger and
/// drawn with the Dear ImGui that is already there: **Ctrl+Shift+U** shows and hides it. It shows the node of a declared
/// window under the pointer - its kind and name, **its file and line**, the template and the window it came from - its
/// rectangle and its hit area drawn over the screen, its states, and for each key of its face **where it came from**
/// (the style, the state, the <c>when</c>, the node) and for each token it names **the layer that gave it** (the theme,
/// the density); the surface's count of canvas items, of those drawn through a material and of buffers, and how many
/// were drawn by its last change; and the findings the check would report for the window as it stands. It chooses the
/// theme and the density live, and reads the files again. It reads nothing of the game.
/// </summary>
public partial class CUiInspector : Node
{
	private readonly CUiClient _client;
	private bool _shown;

	public CUiInspector(CUiClient client)
	{
		_client = client;
	}

	public override void _Ready()
	{
		ProcessMode = ProcessModeEnum.Always;
		SetProcess(false);
	}

	public override void _Input(InputEvent @event)
	{
		if (@event is InputEventKey { Pressed: true, Echo: false, Keycode: Key.U, CtrlPressed: true, ShiftPressed: true })
		{
			_shown = !_shown;
			SetProcess(_shown);
			GetViewport().SetInputAsHandled();
		}
	}

	public override void _Process(double delta)
	{
		bool open = true;
		ImGui.SetNextWindowPos(new System.Numerics.Vector2(40, 120), ImGuiCond.FirstUseEver);
		ImGui.SetNextWindowSize(new System.Numerics.Vector2(560, 640), ImGuiCond.FirstUseEver);
		if (ImGui.Begin("Interface language###uilanguage_inspector", ref open))
		{
			Choices();
			ImGui.Separator();
			if (Under() is { } under)
			{
				Describe(under.Surface, under.Box);
			}
			else
			{
				ImGui.TextWrapped("No declared window under the pointer.");
			}
		}
		ImGui.End();
		if (!open)
		{
			_shown = false;
			SetProcess(false);
		}
	}

	private void Choices()
	{
		ImGui.TextUnformatted($"{_client.Set.Files.Count} files, {_client.Set.Windows.Count} windows; "
			+ $"{_client.Surfaces.Count} surfaces made; theme {_client.Look.Theme}, density {_client.Look.Density}");
		string[] themes = new[] { "" }.Concat(_client.Set.Themes.Keys).ToArray();
		string[] densities = new[] { "", "default" }.Concat(_client.Set.Densities.Keys).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
		Combo("Theme", themes, _client.ChosenTheme, chosen => _client.Choose(chosen, null));
		Combo("Density", densities, _client.ChosenDensity, chosen => _client.Choose(null, chosen));
		if (ImGui.Button("Read the files again"))
		{
			_client.Reload();
		}
		(int compiled, int refused) = _client.Materials.Count;
		ImGui.SameLine();
		ImGui.TextUnformatted($"materials: {compiled} compiled, {refused} fallen back");
	}

	private static void Combo(string label, string[] names, string chosen, Action<string> choose)
	{
		string shown = chosen.Length == 0 ? "(default)" : chosen;
		if (!ImGui.BeginCombo(label, shown))
		{
			return;
		}
		foreach (string name in names)
		{
			if (ImGui.Selectable(name.Length == 0 ? "(default)" : name, name.Equals(chosen, StringComparison.OrdinalIgnoreCase)))
			{
				choose(name);
			}
		}
		ImGui.EndCombo();
	}

	/// <summary>The uppermost laid node of a shown surface under the pointer.</summary>
	private (CUiSurface Surface, CUiBox Box)? Under()
	{
		for (int i = _client.Surfaces.Count - 1; i >= 0; i--)
		{
			CUiSurface surface = _client.Surfaces[i];
			if (!IsInstanceValid(surface) || !surface.IsVisibleInTree() || surface.Root is null)
			{
				continue;
			}
			Vector2 at = surface.GetLocalMousePosition();
			CUiBox? found = null;
			foreach (CUiBox box in CUiDrawOrder.Walk(surface.Root, surface.Tree))
			{
				if (box.Rect.Contains(at.X, at.Y))
				{
					found = box;
				}
			}
			if (found is not null)
			{
				return (surface, found);
			}
		}
		return null;
	}

	private void Describe(CUiSurface surface, CUiBox box)
	{
		CUiTreeNode node = surface.Tree.Nodes[box.Node];
		ImGui.TextUnformatted($"{node}  in window {surface.WindowName}");
		ImGui.TextUnformatted($"{node.File}:{node.Line}" + (node.Template.Length > 0 ? $"  (template {node.Template})" : "")
			+ (node.Window.Length > 0 && !node.Window.Equals(surface.WindowName, StringComparison.OrdinalIgnoreCase) ? $"  (window {node.Window})" : ""));
		ImGui.TextUnformatted($"rectangle {box.Rect}; unsnapped {box.Exact}");
		CUiHitArea? area = surface.Hits.Areas.FirstOrDefault(a => a.Node == box.Node);
		ImGui.TextUnformatted(area is null ? "takes no pointer" : $"hit area {CUiPolygonBounds(area)}{(area.Presses ? ", takes a press" : ", swallows the pointer")}"
			+ (area?.Declared == true ? ", declared otherwise than its shape" : ""));
		if (box.Text is { } text)
		{
			ImGui.TextUnformatted($"words at {box.TextSize.ToString("0.#", CultureInfo.InvariantCulture)}, {box.Lines} lines"
				+ (box.TextCut ? ", cut" : "") + (box.Wrapped ? ", wrapped for want of room" : "") + $": {text}");
		}
		Overlay(surface, box, area);
		if (surface.Styles.TryGetValue(box.Node, out CUiComputedStyle? style))
		{
			if (ImGui.CollapsingHeader("Face: where each key came from", ImGuiTreeNodeFlags.DefaultOpen))
			{
				ImGui.TextUnformatted($"style {(style.Name.Length > 0 ? style.Name : "(none)")}, {style.Layers.Count} layers");
				foreach ((string key, string from) in style.From.OrderBy(pair => pair.Key, StringComparer.Ordinal))
				{
					ImGui.BulletText($"{key}: {from}");
				}
			}
		}
		if (ImGui.CollapsingHeader("Tokens it names", ImGuiTreeNodeFlags.DefaultOpen))
		{
			foreach (CUiProp prop in node.Props.All)
			{
				if (prop.Value.Token is { } token)
				{
					string from = surface.Look.Source(token.Group, token.Name) ?? "given nowhere";
					ImGui.BulletText($"{prop.Key} = @{token.Group}.{token.Name}: {from}");
				}
			}
		}
		if (surface.Painter is { } painter && ImGui.CollapsingHeader("Surface", ImGuiTreeNodeFlags.DefaultOpen))
		{
			ImGui.TextUnformatted($"{surface.DrawList.Commands.Count} commands; {painter.Items} canvas items, {painter.MaterialItems} through a "
				+ $"material, 0 buffers; the last change drew {painter.LastDrawn}");
			ImGui.TextUnformatted($"elements built: {string.Join(", ", surface.Seats.Select(seat => seat.Name))}");
		}
		if (ImGui.CollapsingHeader("What the check would report"))
		{
			foreach (CUiFinding finding in Findings(surface))
			{
				ImGui.BulletText(finding.ToString());
			}
		}
	}

	private static string CUiPolygonBounds(CUiHitArea area) => OpenHOI3.Interface.Ui.Shapes.CUiPolygon.Bounds(area.Outline).ToString();

	/// <summary>The check's findings for a window as it is laid out now (section 20.2).</summary>
	public static List<CUiFinding> Findings(CUiSurface surface)
	{
		var laid = new CUiLaidWindow(surface.Tree, surface.Root, surface.Styles, surface.PixelScale());
		var findings = new List<CUiFinding>();
		var typeNames = (surface.Client.Context.Types.FindWindow(surface.WindowName)?.Children ?? new List<Content.Gui.CGuiType>())
			.Select(child => child.Name).Where(name => name.Length > 0).ToList();
		findings.AddRange(CUiCheck.Elements(laid, typeNames));
		findings.AddRange(CUiCheck.Fits(laid));
		findings.AddRange(CUiCheck.Outside(laid, new CUiRect(0, 0, surface.Placed.W, surface.Placed.H)));
		findings.AddRange(CUiCheck.Overlaps(laid, surface.Hits));
		findings.AddRange(CUiCheck.Sizes(laid, surface.Hits, surface.Look.Number("least_text", 11)));
		findings.AddRange(CUiCheck.Themeable(laid));
		return findings;
	}

	/// <summary>The node's rectangle and its hit area drawn over the screen.</summary>
	private static void Overlay(CUiSurface surface, CUiBox box, CUiHitArea? area)
	{
		Transform2D toScreen = surface.GetViewport().GetFinalTransform() * surface.GetGlobalTransformWithCanvas();
		ImDrawListPtr draw = ImGui.GetForegroundDrawList();
		System.Numerics.Vector2 Screen(double x, double y)
		{
			Vector2 at = toScreen * new Vector2((float)x, (float)y);
			return new System.Numerics.Vector2(at.X, at.Y);
		}
		uint rectangle = ImGui.GetColorU32(new System.Numerics.Vector4(1f, 0.8f, 0.2f, 1f));
		uint hit = ImGui.GetColorU32(new System.Numerics.Vector4(1f, 0.33f, 0.2f, 1f));
		draw.AddRect(Screen(box.Rect.Left, box.Rect.Top), Screen(box.Rect.Right, box.Rect.Bottom), rectangle);
		if (area is null)
		{
			return;
		}
		for (int i = 0; i < area.Outline.Count; i++)
		{
			System.Numerics.Vector2 a = area.Outline[i], b = area.Outline[(i + 1) % area.Outline.Count];
			draw.AddLine(Screen(a.X, a.Y), Screen(b.X, b.Y), hit, 1.5f);
		}
	}
}
