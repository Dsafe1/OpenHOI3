using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.AiDebug;
using OpenHOI3.Sim.Agents.Journal;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Debug.AiDebug;

/// <summary>
/// The AI debugger's writing on the map (<c>docs/aidebug.md</c>, section 4): labels at provinces, the plan's axis, the
/// chosen unit's ring and lines. A child of the map, so its coordinates are map pixels; its text and lines are kept the
/// same size on the screen whatever the zoom. **It draws from the snapshot alone** and never reads the game, so it may
/// draw while the game's hours run.
/// </summary>
public partial class CAiDebugLayer : Node2D
{
	private const string FontPath = "res://fonts/LiberationSans-Bold.ttf";
	private const int FontSize = 32;

	/// <summary>How tall a label stands on the screen, in pixels, and how thick a line is.</summary>
	private const float TextPixels = 14f;
	private const float LinePixels = 2f;

	private static readonly Color Outline = new(0f, 0f, 0f, 0.85f);
	private static readonly Color Short = new(1f, 0.45f, 0.4f);
	private static readonly Color Over = new(1f, 0.9f, 0.35f);
	private static readonly Color Even = new(0.85f, 1f, 0.85f);
	private static readonly Color RoleColour = new(0.75f, 0.9f, 1f);
	private static readonly Color ObjectiveColour = new(1f, 0.85f, 0.2f);
	private static readonly Color AxisColour = new(0.3f, 0.95f, 1f, 0.9f);
	private static readonly Color HoldColour = new(0.6f, 1f, 0.6f);
	private static readonly Color CommandColour = new(1f, 0.5f, 1f);
	private static readonly Color BoundColour = new(0.4f, 1f, 0.4f);
	private static readonly Color WayColour = new(1f, 1f, 1f, 0.9f);

	private CMap _map = null!;
	private Font? _font;
	private CAiDebugSnapshot? _snapshot;
	private int _theatre = -1;
	private int _unit;
	private EAiDebugOverlay _overlays;
	private float _drawnAtZoom;

	/// <summary>Whether the camera is in the far view, where labels would lie on top of each other and none is written.</summary>
	private Func<bool> _farView = () => false;
	private bool _drawnFar;

	public void Setup(CMap map, Func<bool> farView)
	{
		_map = map;
		_farView = farView;
		_font = GD.Load<FontFile>(FontPath);
		Name = "AiDebugLayer";
		// Over the map's own layers and counters.
		ZIndex = 50;
	}

	/// <summary>
	/// What to draw: the snapshot, the theatre chosen by its index, the unit chosen (0 for none), the overlays, and the
	/// chosen agent's journal entries of the hour shown; and the units whose sectors alone are drawn, or null for all of the
	/// theatre's.
	/// </summary>
	public void Show(CAiDebugSnapshot? snapshot, int theatre, int unit, EAiDebugOverlay overlays, List<CJournalEntry> hourEntries,
		List<int>? sectorsOf)
	{
		_snapshot = snapshot;
		_theatre = theatre;
		_unit = unit;
		_overlays = overlays;
		_hourEntries = hourEntries;
		_sectorsOf = sectorsOf;
		QueueRedraw();
	}

	private List<CJournalEntry> _hourEntries = new();

	private List<int>? _sectorsOf;

	private static readonly Color JoinedColour = new(0.35f, 1f, 0.35f);
	private static readonly Color SupportColour = new(0.4f, 0.65f, 1f);
	private static readonly Color PassedColour = new(0.75f, 0.75f, 0.75f, 0.85f);
	private static readonly Color NotCandidateColour = new(0.6f, 0.6f, 0.6f, 0.4f);
	private static readonly Color LaunchedColour = new(0.4f, 1f, 0.4f);
	private static readonly Color CalledOffColour = new(1f, 0.65f, 0.3f);
	private static readonly Color NotLaunchedColour = new(0.8f, 0.8f, 0.8f);

	/// <summary>
	/// The attack of the hour shown: a line from each candidate to its target, coloured by what became of it and with the
	/// test's word partway along where it was passed over; at each target its rank, the odds against the bar and the outcome.
	/// </summary>
	private void DrawAttacks(float pixel)
	{
		bool notCandidates = Has(EAiDebugOverlay.NotCandidates);
		foreach (CJournalCandidate candidate in _hourEntries.OfType<CJournalCandidate>())
		{
			bool wasCandidate = CAiDebugJournalText.WasCandidate(candidate.Outcome);
			if ((!wasCandidate && !notCandidates) || candidate.From <= 0)
			{
				continue;
			}
			Vector2 from = UnitPlace(candidate.From);
			Vector2 to = UnitPlace(candidate.Target);
			switch (candidate.Outcome)
			{
				case EJournalCandidate.Joined:
					DrawLine(from, to, JoinedColour, LinePixels * 1.5f * pixel);
					break;
				case EJournalCandidate.JoinedMustStay:
					DrawDashedLine(from, to, SupportColour, LinePixels * 1.5f * pixel, 6f * pixel);
					break;
				default:
					Color colour = wasCandidate ? PassedColour : NotCandidateColour;
					DrawLine(from, to, colour, LinePixels * 0.75f * pixel);
					Label(from.Lerp(to, 0.35f), CAiDebugJournalText.CandidateShort(candidate.Outcome), colour, pixel, -0.5f);
					break;
			}
		}
		// The defenders falling back out of a losing battle: an orange line to the way each was sent, and "back" at the battle.
		foreach (CJournalFallBack fallBack in _hourEntries.OfType<CJournalFallBack>().Where(each => each.Outcome == EJournalFallBack.FellBack))
		{
			Vector2 battle = UnitPlace(fallBack.Province);
			foreach (CJournalSend send in fallBack.Sent)
			{
				DrawLine(battle, UnitPlace(send.To), CalledOffColour, LinePixels * 1.5f * pixel);
			}
			Label(battle, "back " + CAiDebugText.Thousandths(fallBack.AttackerShare), CalledOffColour, pixel, 1.2f);
		}
		var ranks = _hourEntries.OfType<CJournalTarget>().Where(target => target.Dropped == EJournalDrop.None)
			.GroupBy(target => target.Province).ToDictionary(group => group.Key, group => group.First().Rank);
		foreach (CJournalAttack attack in _hourEntries.OfType<CJournalAttack>())
		{
			Color colour = attack.Outcome == EJournalAttackOutcome.Launched ? LaunchedColour
				: attack.Outcome == EJournalAttackOutcome.CalledOff ? CalledOffColour : NotLaunchedColour;
			string rank = ranks.TryGetValue(attack.Target, out int r) ? "#" + r.ToString(CultureInfo.InvariantCulture) + " " : "";
			Label(UnitPlace(attack.Target), rank + CAiDebugJournalText.OddsShort(attack.Odds) + "/" + CAiDebugText.Thousandths(attack.AttackBar),
				colour, pixel, -2.6f);
		}
	}

	public override void _Process(double delta)
	{
		// Kept the same size on the screen: drawn again when the zoom has moved.
		float zoom = Zoom();
		if (Visible && _snapshot is not null && (Math.Abs(zoom - _drawnAtZoom) > 0.02f * _drawnAtZoom || _farView() != _drawnFar))
		{
			QueueRedraw();
		}
	}

	private float Zoom() => GetViewport()?.GetCamera2D()?.Zoom.X is float zoom && zoom > 0f ? zoom : 1f;

	public override void _Draw()
	{
		_drawnAtZoom = Zoom();
		_drawnFar = _farView();
		if (_snapshot is not { } snapshot || _font is null)
		{
			return;
		}
		// One pixel of the screen in pixels of the map.
		float pixel = 1f / _drawnAtZoom;
		CAiDebugTheatre? theatre = _theatre >= 0 && _theatre < snapshot.Theatres.Count ? snapshot.Theatres[_theatre] : null;

		if (theatre is not null)
		{
			// Near, where the surface shows a province's colour faintly, the colours are marks beside each name instead.
			if (Has(EAiDebugOverlay.Colours) && !_drawnFar)
			{
				DrawMarks(theatre, pixel);
			}
			if (Has(EAiDebugOverlay.Objectives))
			{
				DrawWay(theatre.Axis, AxisColour, pixel);
				DrawWay(theatre.Axis2, AxisColour, pixel);
				foreach (CObjective objective in theatre.Objectives)
				{
					string text = (objective.Hold ? "HOLD " : objective.Invasion ? "INV " : "OBJ ")
						+ objective.Priority.ToString(CultureInfo.InvariantCulture);
					Label(TextPlace(objective.Province), text, ObjectiveColour, pixel, -1.2f);
				}
			}
			if (Has(EAiDebugOverlay.Positions))
			{
				IReadOnlyList<CAiDebugPosition> positions = theatre.LineOnHoldPositions ? theatre.HoldPositions : theatre.Positions;
				foreach (CAiDebugPosition position in positions)
				{
					int balance = CAiDebugText.PositionBalance(position);
					Color colour = balance < 0 ? Short : balance > 0 ? Over : Even;
					Label(TextPlace(position.Province), CAiDebugText.PositionLabel(position), colour, pixel, 1.1f);
				}
			}
			if (Has(EAiDebugOverlay.HoldProvinces))
			{
				foreach ((int province, long score) in theatre.HoldProvinces)
				{
					Label(TextPlace(province), "H " + CAiDebugText.Thousandths(score), HoldColour, pixel, 2.2f);
				}
			}
			if (Has(EAiDebugOverlay.CommandProvince) && theatre.CommandProvince > 0)
			{
				Label(TextPlace(theatre.CommandProvince), "CMD", CommandColour, pixel, -2.3f);
			}
			if (Has(EAiDebugOverlay.Roles))
			{
				DrawRoles(snapshot, pixel);
			}
			if (Has(EAiDebugOverlay.Attacks))
			{
				DrawAttacks(pixel);
			}
		}
		if (Has(EAiDebugOverlay.Sectors))
		{
			DrawSectors(snapshot, theatre, pixel);
		}
		if (Has(EAiDebugOverlay.ChosenUnit) && _unit != 0 && snapshot.Units.TryGetValue(_unit, out CAiDebugUnit? unit))
		{
			DrawChosen(unit, pixel);
		}
	}

	private bool Has(EAiDebugOverlay overlay) => (_overlays & overlay) != 0;

	private static readonly Color TheatreMark = new(0.7f, 0.72f, 0.78f, 0.9f);
	private static readonly Color AreaMark = new(0.3f, 0.6f, 1f);
	private static readonly Color FrontMark = new(1f, 0.3f, 0.25f);
	private static readonly Color TargetMark = new(1f, 0.6f, 0.1f);
	private static readonly Color ThreatenedMark = new(1f, 0.95f, 0.2f);

	/// <summary>How far left of a province's name its mark stands, in pixels of the screen.</summary>
	private const float MarkOffset = 34f;

	/// <summary>
	/// A mark left of each province's name: a small grey dot for the theatre, a blue dot for the area of operations, a red
	/// one for the front; an orange ring round it for a target, a yellow one for a province threatened from the sea.
	/// </summary>
	private void DrawMarks(CAiDebugTheatre theatre, float pixel)
	{
		var shift = new Vector2(-MarkOffset * pixel, 0f);
		foreach (int province in theatre.TheatreProvinces)
		{
			DrawCircle(TextPlace(province) + shift, 2.5f * pixel, TheatreMark);
		}
		foreach (int province in theatre.Area)
		{
			DrawCircle(TextPlace(province) + shift, 5f * pixel, AreaMark);
		}
		foreach (int province in theatre.FrontProvinces)
		{
			DrawCircle(TextPlace(province) + shift, 5f * pixel, FrontMark);
		}
		foreach (int province in theatre.TargetProvinces)
		{
			DrawArc(TextPlace(province) + shift, 8f * pixel, 0f, Mathf.Tau, 20, TargetMark, LinePixels * pixel);
		}
		foreach (int province in theatre.Threatened)
		{
			DrawArc(TextPlace(province) + shift, 11f * pixel, 0f, Mathf.Tau, 20, ThreatenedMark, LinePixels * pixel);
		}
	}

	/// <summary>Beneath each province's counters, the chosen theatre's divisions there by role: <c>L2 HB1 G1</c>.</summary>
	private void DrawRoles(CAiDebugSnapshot snapshot, float pixel)
	{
		var byProvince = new Dictionary<int, int[]>();
		foreach (CAiDebugUnit unit in snapshot.Units.Values)
		{
			if (unit.Theatre != _theatre || unit.Kind != EUnitKind.Division || unit.Location <= 0)
			{
				continue;
			}
			if (!byProvince.TryGetValue(unit.Location, out int[]? counts))
			{
				counts = new int[Enum.GetValues<EAiDebugRole>().Length];
				byProvince[unit.Location] = counts;
			}
			counts[(int)unit.Role]++;
		}
		foreach ((int province, int[] counts) in byProvince)
		{
			string text = string.Join(" ", Enum.GetValues<EAiDebugRole>()
				.Where(role => counts[(int)role] > 0)
				.Select(role => CAiDebugText.RoleTag(role) + counts[(int)role].ToString(CultureInfo.InvariantCulture)));
			Label(UnitPlace(province), text, RoleColour, pixel, 1.6f);
		}
	}

	/// <summary>
	/// Each command's sector in a colour of its own: a ring at each position of the line and a square at each garrison post,
	/// inside each other where several share one, its name at the first; and from each of its divisions elsewhere a thin line
	/// to the nearest place of it. Where only the selected units' are asked for, those of whatever theatre.
	/// </summary>
	private void DrawSectors(CAiDebugSnapshot snapshot, CAiDebugTheatre? theatre, float pixel)
	{
		var rings = new Dictionary<int, int>();
		var homes = new Dictionary<int, (Color Colour, IReadOnlyList<int> Provinces)>();
		IReadOnlyList<CAiDebugSector> sectors = _sectorsOf is { } selected
			? CAiDebugSectors.Of(snapshot, selected) : theatre?.Sectors ?? new List<CAiDebugSector>();
		for (int index = 0; index < sectors.Count; index++)
		{
			CAiDebugSector sector = sectors[index];
			// The golden ratio's steps round the wheel, so that neighbours in number are far apart in colour.
			Color colour = Color.FromHsv(index * 0.618034f % 1f, index % 2 == 0 ? 0.85f : 0.5f, 1f);
			homes[sector.Command] = (colour, sector.Provinces);
			foreach (int province in sector.Provinces)
			{
				int ring = rings.GetValueOrDefault(province);
				rings[province] = ring + 1;
				float reach = (22f + 5f * ring) * pixel;
				if (sector.Posts.Contains(province))
				{
					DrawRect(new Rect2(UnitPlace(province) - new Vector2(reach, reach), new Vector2(reach, reach) * 2f), colour, filled: false,
						LinePixels * 1.75f * pixel);
				}
				else
				{
					DrawArc(UnitPlace(province), reach, 0f, Mathf.Tau, 32, colour, LinePixels * 1.75f * pixel);
				}
			}
			Label(UnitPlace(sector.Provinces[0]), sector.Name + (sector.Above.Length > 0 ? " / " + sector.Above : ""), colour, pixel,
				-2.2f - rings[sector.Provinces[0]]);
		}
		foreach (CAiDebugUnit unit in snapshot.Units.Values)
		{
			if (unit.Kind != EUnitKind.Division || unit.Location <= 0 || !homes.TryGetValue(unit.ParentId, out var home)
				|| home.Provinces.Contains(unit.Location))
			{
				continue;
			}
			Vector2 at = UnitPlace(unit.Location);
			Vector2 nearest = home.Provinces.Select(UnitPlace).MinBy(place => place.DistanceSquaredTo(at));
			DrawLine(at, nearest, new Color(home.Colour, 0.6f), LinePixels * 0.75f * pixel);
		}
	}

	/// <summary>The chosen unit: a ring where it stands, its way to where it walks, and a line to where the AI has it bound.</summary>
	private void DrawChosen(CAiDebugUnit unit, float pixel)
	{
		if (unit.Location <= 0)
		{
			return;
		}
		Vector2 at = UnitPlace(unit.Location);
		DrawArc(at, 16f * pixel, 0f, Mathf.Tau, 32, BoundColour, LinePixels * pixel);
		if (unit.Destination > 0 && unit.Destination != unit.Location)
		{
			DrawDashedLine(at, UnitPlace(unit.Destination), WayColour, LinePixels * pixel, 8f * pixel);
		}
		if (unit.AiBound > 0 && unit.AiBound != unit.Location)
		{
			Vector2 bound = UnitPlace(unit.AiBound);
			DrawLine(at, bound, BoundColour, LinePixels * pixel);
			Label(bound, "AI bound", BoundColour, pixel, -1.2f);
		}
	}

	private void DrawWay(IReadOnlyList<int> way, Color colour, float pixel)
	{
		for (int index = 1; index < way.Count; index++)
		{
			if (way[index - 1] > 0 && way[index] > 0)
			{
				DrawLine(UnitPlace(way[index - 1]), UnitPlace(way[index]), colour, LinePixels * 1.5f * pixel);
			}
		}
	}

	/// <summary>A label centred on a place, <paramref name="lines"/> lines of text below it (above where negative), outlined.</summary>
	private void Label(Vector2 place, string text, Color colour, float pixel, float lines)
	{
		if (text.Length == 0 || _drawnFar)
		{
			return;
		}
		float scale = TextPixels * pixel / FontSize;
		Vector2 size = _font!.GetStringSize(text, HorizontalAlignment.Left, -1, FontSize) * scale;
		var origin = new Vector2(place.X - size.X / 2f, place.Y + lines * TextPixels * pixel);
		DrawSetTransform(origin, 0f, new Vector2(scale, scale));
		DrawStringOutline(_font, Vector2.Zero, text, HorizontalAlignment.Left, -1, FontSize, 8, Outline);
		DrawString(_font, Vector2.Zero, text, HorizontalAlignment.Left, -1, FontSize, colour);
		DrawSetTransform(Vector2.Zero);
	}

	/// <summary>Where a province's name stands.</summary>
	private Vector2 TextPlace(int province) => Place(_map.TextPositions, province);

	/// <summary>Where a province's counters stand.</summary>
	private Vector2 UnitPlace(int province) => Place(_map.Positions, province);

	private Vector2 Place(IReadOnlyList<CMapPosition> positions, int province)
	{
		if (province <= 0 || province >= positions.Count)
		{
			return Vector2.Zero;
		}
		CMapPosition position = positions[province];
		return new Vector2(position.X + 0.5f, _map.DisplayRow(position.Y) + 0.5f);
	}
}
