using System;
using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Gfx;
using OpenHOI3.Gui;
using OpenHOI3.Interface.Map;
using OpenHOI3.Sim;
using OpenHOI3.Sim.Agents;
using OpenHOI3.Sim.Leaders;
using OpenHOI3.Sim.Units;

namespace OpenHOI3.Map;

/// <summary>
/// The hierarchy of a selected unit, drawn on the map under the counters: a band from
/// each unit to the unit that commands it, in the original's own picture, with its
/// arrowheads running from the commander down to the unit. The original draws it while
/// its <c>render_hierarchy</c> setting is on, which the H key switches. See
/// <c>docs/mechanics/mapunits.md</c>, section 8.
/// </summary>
public partial class CHierarchyLayer : Node2D
{
	/// <summary>Its redraws, put off while the game's hours run beside the frame (<see cref="CHeldRedraw"/>).</summary>
	public CHeldRedraw Redraw => _redraw ??= new CHeldRedraw(this);

	private CHeldRedraw? _redraw;

	/// <summary>The picture: arrowheads in its left half, a broken line in its right.</summary>
	private const string TextureFile = "gfx/mapitems/hierarchy_line.tga";

	private CMap _map = null!;
	private CGameState _state = null!;
	private Texture2D? _texture;
	private CUnit? _unit;
	private bool _shown = true;
	private bool _garrisonsHidden;
	private double _phase;
	private readonly Vector2[] _quad = new Vector2[4];
	private readonly Vector2[] _picture = new Vector2[4];
	private readonly Color[] _colours = new Color[4];

	/// <summary>
	/// The commands the game has run, <c>CSimulation.Executed</c>, which every change to a unit's tree, its place and its
	/// leader's reach is: the surface's lines are worked out again only where it moved, or the unit, the setting, whether
	/// the layer is seen or the surface changed - where they were worked out every frame, a walk of the whole tree of a
	/// theatre's headquarters (docs/performance.md, section 19). Null in a tool: every frame.
	/// </summary>
	public Func<long>? Executed { get; set; }

	/// <summary>What the surface's lines were last worked out for (<see cref="Executed"/>).</summary>
	private (CUnit? Unit, bool Drawn, bool GarrisonsHidden, long Executed, CMapSurface? Surface)? _linesFor;

	public void Setup(CMap map, CGameState state, CGuiContext gui)
	{
		_map = map;
		_state = state;
		if (gui.Textures.Exists(TextureFile))
		{
			_texture = gui.Textures.LoadFromGamePath(TextureFile);
		}
		// The picture is repeated along a line, and drawn under whatever its parent draws.
		TextureRepeat = TextureRepeatEnum.Enabled;
		TextureFilter = TextureFilterEnum.Linear;
		ShowBehindParent = true;
	}

	/// <summary>Whether the lines are drawn at all: the original's setting. On when a game starts.</summary>
	public bool Shown
	{
		get => _shown;
		set
		{
			_shown = value;
			Redraw.Request();
		}
	}

	/// <summary>
	/// Whether the garrisons under the selected unit are left without their lines: a switch of the debug menu's, ours. The
	/// AI puts them straight under the theatre, whose hierarchy they then cover.
	/// </summary>
	public bool GarrisonsHidden
	{
		get => _garrisonsHidden;
		set
		{
			_garrisonsHidden = value;
			Redraw.Request();
		}
	}

	/// <summary>The unit whose hierarchy is drawn, or null.</summary>
	public CUnit? Unit
	{
		get => _unit;
		set
		{
			_unit = value;
			Redraw.Request();
		}
	}

	/// <summary>
	/// The map's surface, where there is one: the lines are then drawn by it, through the install's own hierarchy.fx
	/// (<c>docs/mechanics/mapdraw.md</c>, section 4), and this layer only says which.
	/// </summary>
	public CMapSurface? Surface { get; set; }

	/// <summary>
	/// Ours, where a mod's map look has the counters travel (<c>mapunits.md</c>, section 13): the lines' ends travel with their
	/// units, over the same time. Null, and in a tool, they are where they are at once.
	/// </summary>
	public CCounterMotion? Motion { get; set; }

	/// <summary>The lines as they come to be, the two units of each, and how far each unit's point still is from its province's.</summary>
	private List<CHierarchyLine> _goals = new();
	private readonly List<(CUnit Unit, CUnit Commander)> _ends = new();
	private readonly CPointGlides<int> _points = new();
	private CUnit? _pointsOf;

	/// <summary>The lines' points told again as they are now: another unit's lines are where they are at once.</summary>
	private void TellPoints(CCounterMotion motion)
	{
		if (!ReferenceEquals(_pointsOf, _unit))
		{
			_pointsOf = _unit;
			_points.Clear();
		}
		System.Func<float, float> seconds = motion.WaySeconds;
		_points.Begin();
		foreach ((CUnit unit, CUnit commander) in _ends)
		{
			_points.Tell(unit.Id, MapPointOf(unit.Location), seconds, motion.LongestWay, _map.Width);
			_points.Tell(commander.Id, MapPointOf(commander.Location), seconds, motion.LongestWay, _map.Width);
		}
		_points.End();
	}

	/// <summary>The lines from where their units are drawn now, from what was last made of the game.</summary>
	private List<CHierarchyLine> Drawn()
	{
		if (!_points.Runs)
		{
			return _goals;
		}
		var lines = new List<CHierarchyLine>(_goals.Count);
		for (int index = 0; index < _goals.Count; index++)
		{
			CHierarchyLine line = _goals[index];
			lines.Add(line with
			{
				From = line.From + _points.ShiftOf(_ends[index].Unit.Id),
				To = line.To + _points.ShiftOf(_ends[index].Commander.Id),
			});
		}
		return lines;
	}

	private static readonly int LinesSection = Debug.CFrameSections.Register("hierarchy lines");

	public override void _Process(double delta)
	{
		// On their way with their units, whatever hours run: nothing of the game is asked for it.
		if (Motion is not null && Surface is { } travelled && _points.Step((float)delta))
		{
			travelled.SetHierarchy(Drawn());
		}
		// The lines are made from the unit's tree, which is the hours' while they run beside the frame: the last stay.
		if (Redraw.Held)
		{
			return;
		}
		bool drawn = _unit is not null && _shown && _texture is not null && IsVisibleInTree();
		if (Surface is { } surface && (Executed is null
			|| _linesFor != (_unit, drawn, _garrisonsHidden, Executed(), surface)))
		{
			var started = Debug.CFrameSections.Start();
			_linesFor = Executed is null ? null : (_unit, drawn, _garrisonsHidden, Executed(), surface);
			// In the map's own coordinates, y north, a unit point as the original takes it.
			_ends.Clear();
			_goals = drawn ? Lines(_unit!, MapPointOf, Motion is null ? null : _ends) : new List<CHierarchyLine>();
			if (Motion is { } motion && drawn)
			{
				TellPoints(motion);
				surface.SetHierarchy(Drawn());
			}
			else
			{
				_points.Clear();
				_pointsOf = null;
				surface.SetHierarchy(_goals);
			}
			Debug.CFrameSections.Stop(LinesSection, started);
		}
		if (!drawn)
		{
			return;
		}
		_phase += delta * CHierarchyLines.PhaseASecond;
		if (_phase > CHierarchyLines.PhaseEnd)
		{
			_phase -= CHierarchyLines.PhaseEnd;
		}
		if (Surface is { } shown)
		{
			shown.SetHierarchyPhase((float)_phase);
			return;
		}
		Redraw.Request();                                       // the arrowheads run
	}

	private List<CHierarchyLine> Lines(CUnit selected, Func<int, System.Numerics.Vector2> pointOf,
		List<(CUnit Unit, CUnit Commander)>? ends = null)
	{
		return CHierarchyLines.Build(selected, pointOf, _map.Width, unit => CCommandReach.IsOutOfRange(_state, unit),
			_garrisonsHidden ? CAgentUnits.IsGarrison : null, ends);
	}

	private System.Numerics.Vector2 MapPointOf(int province)
	{
		CMapPosition position = _map.Positions[province];
		return new System.Numerics.Vector2(position.X, position.Y);
	}

	public override void _Draw()
	{
		if (_unit is null || !_shown || _texture is null || Surface is not null)
		{
			return;
		}
		List<CHierarchyLine> lines = Lines(_unit, PointOf);
		Span<System.Numerics.Vector2> corners = stackalloc System.Numerics.Vector2[4];
		float slide = (float)_phase * CHierarchyLines.SlideAPhase;
		foreach (CHierarchyLine line in lines)
		{
			if (!CHierarchyLines.Corners(line, corners, out float pictures))
			{
				continue;
			}
			// The left half of the picture runs; the right half, for a broken line, stands.
			float left = line.IsBroken ? 0.5f : 0f;
			float start = line.IsBroken ? 0f : slide;
			var colour = line.Colour.ToGodot();
			for (int index = 0; index < 4; index++)
			{
				_colours[index] = colour;
			}
			_picture[0] = new Vector2(left, start);
			_picture[1] = new Vector2(left + 0.5f, start);
			_picture[2] = new Vector2(left + 0.5f, start + pictures);
			_picture[3] = new Vector2(left, start + pictures);
			for (int copy = -1; copy <= 1; copy++)
			{
				var shift = new Vector2(copy * _map.Width, 0f);
				_quad[0] = new Vector2(corners[0].X, corners[0].Y) + shift;
				_quad[1] = new Vector2(corners[1].X, corners[1].Y) + shift;
				_quad[2] = new Vector2(corners[3].X, corners[3].Y) + shift;
				_quad[3] = new Vector2(corners[2].X, corners[2].Y) + shift;
				DrawPrimitive(_quad, _colours, _picture, _texture);
			}
		}
	}

	private System.Numerics.Vector2 PointOf(int province)
	{
		CMapPosition position = _map.Positions[province];
		return new System.Numerics.Vector2(position.X + 0.5f, _map.DisplayRow(position.Y) + 0.5f);
	}
}
