using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImGuiNET;
using OpenHOI3.Content.MapEdit;
using OpenHOI3.Interface.MapInspect;
using OpenHOI3.Screens;

namespace OpenHOI3.MapInspector;

/// <summary>The Mend tab (<c>docs/mapeditor.md</c>, section 2): the provinces painted too cold or too warm, a kind at a time, what would put them right shown on the map before it is painted.</summary>
public sealed partial class CMapInspector
{
	private bool _toMend, _mendInFront;
	private List<CMendKind> _kinds = new();
	private string? _kind;
	private readonly HashSet<int> _without = new();
	private CMendPlan? _plan;
	private int _kindsOf = -1;
	private (int Version, string? Kind, int Without) _planOf = (-1, null, 0);

	private int MapVersion => _editor?.Version ?? 0;

	private void DrawMend(float em)
	{
		if (_kindsOf != MapVersion)
		{
			_kindsOf = MapVersion;
			_kinds = CMender.Kinds(_content.Report);
		}
		if (_kinds.Count == 0)
		{
			Wrapped(Dim, "No province is painted too cold or too warm.");
			_plan = null;
			return;
		}
		Wrapped(Dim, $"{_kinds.Sum(kind => kind.Provinces.Count)} provinces get the wrong weather from their paint. Take one kind at a time: what would be painted is shown on the map first. " +
			"Once a kind is mended, others beside it can stand out that did not before.");
		ImGui.SetNextItemWidth(24 * em);
		CMendKind? chosen = _kinds.FirstOrDefault(kind => kind.Wanted.Name == _kind);
		if (ImGui.BeginCombo("Kind", chosen is null ? "Choose a kind" : KindName(chosen), ImGuiComboFlags.HeightLarge))
		{
			foreach (CMendKind kind in _kinds)
			{
				if (ImGui.Selectable(KindName(kind), ReferenceEquals(kind, chosen)))
				{
					ChooseKind(kind.Wanted.Name);
					chosen = kind;
				}
			}
			ImGui.EndCombo();
		}
		if (chosen is null)
		{
			_plan = null;
			return;
		}
		if (_planOf != (MapVersion, _kind, _without.Count))
		{
			_planOf = (MapVersion, _kind, _without.Count);
			_plan = CMender.Plan(_content.Report, chosen, _without);
		}
		if (!chosen.HasColour)
		{
			DrawSpare(chosen, em);
		}
		CMendPlan plan = _plan!;
		int provinces = plan.Provinces.Count(one => one.Terrain is not null && !_without.Contains(one.Province));
		bool take = Button($"Paint {Number(provinces)} province{(provinces == 1 ? "" : "s")} ({Number(plan.Pixels.Count)} pixels)", _editor is not null && plan.Pixels.Count > 0,
			_editor is null ? "Switch editing on first, in the Edit tab." : "Paints what is shown on the map. It can be undone.");
		DrawMended(plan, em);
		if (take)
		{
			string wanted = chosen.Wanted.Name;
			Show(_editor!.Do(new CPaintChange($"mend {provinces} {wanted}", EMapPicture.Terrain, plan.Pixels)), whole: true);
			_without.Clear();
			Note($"Painted {Number(plan.Pixels.Count)} pixels in {provinces} provinces");
		}
	}

	private static string Number(int value) => value.ToString("N0", CultureInfo.InvariantCulture);

	private static string KindName(CMendKind kind) => CImGuiText.Shown($"{kind.Wanted.Name}: {kind.Provinces.Count} province{(kind.Provinces.Count == 1 ? "" : "s")}");

	private void ChooseKind(string wanted)
	{
		_kind = wanted;
		_without.Clear();
		ShowAll();
		if (_view is not (EInspectorView.TerrainPixels or EInspectorView.Plain or EInspectorView.TerrainPalette))
		{
			Look(EInspectorView.TerrainPixels);
		}
	}

	/// <summary>A terrain no colour stands for offered one that is painted nowhere.</summary>
	private void DrawSpare(CMendKind kind, float em)
	{
		List<CMapColour> colours = Colours();
		Wrapped(Amiss, $"No colour of terrain.bmp stands for {kind.Wanted.Name}, so the nearest there is would be painted instead. The land can look different for it.");
		if (kind.Spare is not { } spare)
		{
			Wrapped(Dim, colours.Any(colour => colour.IsSpare) ? "The colours painted nowhere are offered to the kinds with the most provinces first."
				: "Every colour is painted somewhere, so there is none to spare for it.");
			return;
		}
		CMapColour look = colours[kind.Look];
		Wrapped(Dim, $"Colour {spare} ({colours[spare].Entry}) is painted nowhere. It can stand for {kind.Wanted.Name} and look like colour {look.Index} ({look.Entry}), " +
			"which is painted most in these provinces. That changes its entry in terrain.txt.");
		Swatch(look.Priority, 2.2f * em);
		ImGui.SameLine();
		string? why = _editor is null ? "Switch editing on first, in the Edit tab." : _editor.MayRecolour(spare);
		if (Button($"Let colour {spare} stand for {kind.Wanted.Name}", why is null, why ?? "Another look can be chosen in the Colours tab."))
		{
			Recolour(spare, kind.Wanted, look.Priority);
		}
	}

	private void Recolour(byte index, OpenHOI3.Sim.Provinces.CTerrain terrain, int priority) =>
		Show(_editor!.Recolour(index, System.Array.FindIndex(Facts.Definition.Categories, one => ReferenceEquals(one, terrain)), priority), whole: true);

	private void DrawMended(CMendPlan plan, float em)
	{
		int goes = 0;
		if (ImGui.BeginChild("mended") && ImGui.BeginTable("provinces", 5, ImGuiTableFlags.SizingFixedFit | ImGuiTableFlags.RowBg))
		{
			ImGui.TableSetupColumn("");
			ImGui.TableSetupColumn("Province", ImGuiTableColumnFlags.WidthStretch);
			ImGui.TableSetupColumn("Painted with");
			ImGui.TableSetupColumn("Pixels");
			ImGui.TableSetupColumn("Off its neighbours");
			ImGui.TableHeadersRow();
			foreach (CMendedProvince one in plan.Provinces)
			{
				ImGui.PushID(one.Province);
				ImGui.TableNextRow();
				ImGui.TableNextColumn();
				bool taken = !_without.Contains(one.Province);
				if (ImGui.Checkbox("##take", ref taken))
				{
					if (taken)
					{
						_without.Remove(one.Province);
					}
					else
					{
						_without.Add(one.Province);
					}
				}
				ImGui.TableNextColumn();
				if (ImGui.Selectable(CImGuiText.Shown($"{one.Province} {Called(one.Province)}"), one.Province == _province))
				{
					goes = one.Province;
				}
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(CImGuiText.Shown(one.Terrain?.Name ?? "nothing fits"));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(Number(one.Pixels));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted($"{Signed(one.Off)} to {Signed(one.OffThen)}");
				ImGui.PopID();
			}
			ImGui.EndTable();
		}
		ImGui.EndChild();
		if (goes > 0)
		{
			GoTo(goes);
			_toProvince = false;
		}
	}

	private static string Signed(double value) => value.ToString("+0;-0;0", CultureInfo.InvariantCulture) + "°";
}
