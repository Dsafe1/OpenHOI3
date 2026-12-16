using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Content.MapCheck;
using OpenHOI3.Interface.MapInspect;

namespace OpenHOI3.MapInspector;

/// <summary>
/// A developer's steps in the map inspector: <c>--inspectortry=</c> with steps between <c>;</c> - <c>province:2046</c>,
/// <c>view:TerrainPixels</c>, <c>region:poland_region</c>, <c>list:painted_temperature</c>, <c>find:pinsk</c>,
/// <c>zoom:20</c>, <c>tab:mend</c>, <c>edit</c> or <c>edit:C:/a/mod</c>, <c>tool:Terrain</c>, <c>number:226</c>,
/// <c>brush:5</c>, <c>kind:swamp</c>, <c>save</c>, <c>wait:2</c>, <c>shot:path.png</c>, <c>reload</c>, <c>quit</c>, and <c>click:</c> with one step of
/// <c>--click=</c>'s after it (<see cref="Debug.CClickScript"/>) - which reaches the map, and not this window.
/// </summary>
public sealed partial class CMapInspector
{
	private const string StepsSwitch = "--inspectortry=";

	/// <summary>The steps left, kept over a reload.</summary>
	private static Queue<string>? _steps;
	private double _waits = 1;
	private System.Threading.Tasks.Task? _clicking;

	private void Step(double delta)
	{
		_steps ??= new Queue<string>(CSession.Argument(StepsSwitch)?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>());
		_waits -= delta;
		if (_waits > 0 || _clicking is { IsCompleted: false } || !_steps.TryDequeue(out string? step))
		{
			return;
		}
		_waits = 0.3;
		int colon = step.IndexOf(':');
		string what = colon < 0 ? step : step[..colon], of = colon < 0 ? "" : step[(colon + 1)..];
		GD.Print($"Map inspector try: {step}");
		switch (what)
		{
			case "province" when int.TryParse(of, NumberStyles.None, CultureInfo.InvariantCulture, out int province):
				GoTo(province);
				break;
			case "view" when Enum.TryParse(of, ignoreCase: true, out EInspectorView view):
				Look(view);
				break;
			case "region":
				ShowRegion(of);
				break;
			case "list":
				_toList = true;
				if (CMapChecks.Named(of) is { } check)
				{
					_opens = check;
					foreach (CMapFinding finding in _content.Report.New)
					{
						if (finding.Check == check)
						{
							GoTo(finding.Province, finding);
							_toProvince = false;
							break;
						}
					}
				}
				break;
			case "find":
				_search = of;
				break;
			case "zoom" when float.TryParse(of, NumberStyles.Float, CultureInfo.InvariantCulture, out float zoom):
				_mapView.View = (_mapView.View.Centre, zoom);
				break;
			case "wait" when double.TryParse(of, NumberStyles.Float, CultureInfo.InvariantCulture, out double seconds):
				_waits = seconds;
				break;
			case "shot":
				using (Image? screen = GetViewport()?.GetTexture()?.GetImage())
				{
					GD.Print($"Map inspector try: {(screen?.SavePng(of) == Error.Ok ? "saved" : "could not save")} {of}");
				}
				break;
			case "click":
				_clicking = new Debug.CClickScript(this).Run(of);
				break;
			case "tab":
				(_toProvince, _toList, _toEdit, _toMend, _toColours) = (of == "province", of == "list", of == "edit", of == "mend", of == "colours");
				break;
			case "edit":
				if (of.Length > 0)
				{
					_folderText = of;
				}
				else if (_folderText.Length == 0)
				{
					_folderText = _directories.Mods[0].Folder ?? "";
				}
				_startEditing = true;
				break;
			case "tool" when Enum.TryParse(of, ignoreCase: true, out EMapTool tool):
				Use(tool);
				break;
			case "number" when byte.TryParse(of, NumberStyles.None, CultureInfo.InvariantCulture, out byte number):
				(_terrainNumber, _climateNumber) = _tool == EMapTool.Climate ? (_terrainNumber, number) : (number, _climateNumber);
				break;
			case "brush" when int.TryParse(of, NumberStyles.None, CultureInfo.InvariantCulture, out int size):
				_brush = size;
				break;
			case "kind":
				_toMend = true;
				ChooseKind(of);
				break;
			case "part":
				// As a drag of the cut: part:3150,1740,3160,1730.
				if (of.Split(',').Select(one => double.Parse(one, CultureInfo.InvariantCulture)).ToArray() is [var fromX, var fromY, var toX, var toY])
				{
					Cut((fromX, fromY), (toX, toY));
				}
				break;
			case "point" when of.Split(',') is [var pointX, var pointY]:
				// As a click of the tool in hand: point:3150,1740 - of a river's to draw, or to choose.
				int at = int.Parse(pointY, CultureInfo.InvariantCulture) * Facts.Map.Width + int.Parse(pointX, CultureInfo.InvariantCulture);
				if (_tool == EMapTool.Stretch)
				{
					Pick(Facts.Rivers.Nearest(at, 2));
				}
				else
				{
					SetPoint(at);
				}
				break;
			case "other" when int.TryParse(of, NumberStyles.None, CultureInfo.InvariantCulture, out int other):
				_other = other;
				break;
			case "name":
				_splitName = of;
				break;
			case "save":
				SaveMap();
				break;
			case "reload":
				Leave(EMapLeave.Reload);
				break;
			case "quit":
				GetTree().Quit();
				break;
			default:
				GD.PrintErr($"Map inspector try: '{step}' is no step");
				break;
		}
	}
}
