using System;
using System.Collections.Generic;
using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// The fights as they stand on the map between one look at the game and the next (<c>docs/mechanics/mapbattles.md</c>, section 3).
/// It is told what fights there are (<see cref="CBattleScenes"/>) and stepped each frame by the seconds gone, and from those
/// alone: a figure the game changes at once comes to its new value in a second or so, a fight that is over dies away with its
/// smoke drifting off, and while the game is paused the clock the shots go by all but stops. Nothing of the game is asked, so it
/// goes on while the game's hours run beside the frame. The shots themselves are the shader's, from the clock and a fight's seed.
/// </summary>
public sealed class CBattleStage
{
	/// <summary>Four figures' vectors to a fight, as the shader's <c>lanes</c> has them.</summary>
	public const int VectorsEach = 4;

	/// <summary>An hour of the shots' clock that does not come.</summary>
	public const float Never = 1e9f;

	/// <summary>The clocks' first hour: far enough on that a battle found already going has a past.</summary>
	private const float First = 1000f;

	/// <summary>What is left of the shots' clock while the game is paused, and of the smoke's.</summary>
	public const float PausedShots = 0.04f;
	public const float PausedSmoke = 0.45f;

	/// <summary>The seconds a fight's last smoke takes to drift off, from its end.</summary>
	public const float SmokeSeconds = 9f;

	/// <summary>A shift of place farther than this is not travelled, in map pixels.</summary>
	private const float Jump = 60f;

	/// <summary>The clock is wound back when nothing is on the map and it is past this.</summary>
	private const float LongRun = 3600f;

	private readonly Dictionary<(int, EBattleScene, int, int), CBattleLane> _lanes = new();
	private readonly List<CBattleLane> _all = new();
	private readonly List<CBattleLane> _seen = new();
	private bool _looked;
	private float _pace = 1f;
	private bool _moved;

	/// <summary>The clock the shots go by, in seconds.</summary>
	public float Clock { get; private set; } = First;

	/// <summary>The clock the smoke and the fires go by.</summary>
	public float Drift { get; private set; } = First;

	/// <summary>How much of the shots' light shows: 1, and nought while the game is paused.</summary>
	public float Breath => _pace * _pace * (3f - 2f * _pace);

	/// <summary>The fights on the map, those dying away among them.</summary>
	public IReadOnlyList<CBattleLane> Lanes => _all;

	public bool Any => _all.Count > 0;

	/// <summary>Everything let go: the player's option off, or another game.</summary>
	public void Clear()
	{
		_lanes.Clear();
		_all.Clear();
		_seen.Clear();
		_looked = false;
	}

	/// <summary>
	/// The fights there are now. At the first look those found have been going for a while; later a new one begins, and one no
	/// longer there ends.
	/// </summary>
	public void Take(IReadOnlyList<CBattleScene> scenes, bool paused)
	{
		if (!_looked)
		{
			_pace = paused ? 0f : 1f;
		}
		foreach (CBattleLane lane in _all)
		{
			lane.There = false;
		}
		foreach (CBattleScene scene in scenes)
		{
			if (!_lanes.TryGetValue(scene.Key, out CBattleLane? lane))
			{
				lane = new CBattleLane(scene) { Begun = _looked ? Clock : 0f, Smoke = _looked ? 0f : 1f, Clear = _looked ? 0f : 1f };
				_lanes.Add(scene.Key, lane);
				_all.Add(lane);
			}
			else if (lane.Ended != Never)
			{
				// Taken up again before its smoke was gone: aircraft fly on, and shots there were none of stay unfired.
				(lane.Begun, lane.Ended, lane.Gone) = (IsFlown(scene.Kind) ? lane.Begun : Clock, Never, 0f);
			}
			lane.There = true;
			lane.Told = scene;
		}
		foreach (CBattleLane lane in _all)
		{
			if (!lane.There && lane.Ended == Never)
			{
				lane.Ended = EndOf(lane);
			}
		}
		_looked = true;
		_moved = true;
	}

	/// <summary>The seconds of the shots' clock a raid takes, from one formation coming to the next, the shader's.</summary>
	public const float RaidSeconds = 14f;

	/// <summary>The seconds an air battle is shown at the least.</summary>
	public const float DogfightSeconds = 9f;

	private static bool IsFlown(EBattleScene kind) => kind is EBattleScene.Air or EBattleScene.Bombs or EBattleScene.BombsAtSea;

	/// <summary>
	/// When a fight no longer in the game ends on the map: at once, but for aircraft, whose four hours are over in a moment at a
	/// high speed: a raid that has come flies over, and fighters turn about each other for some seconds.
	/// </summary>
	private float EndOf(CBattleLane lane)
	{
		if (!IsFlown(lane.Told.Kind))
		{
			return Clock;
		}
		if (lane.Told.Kind == EBattleScene.Air)
		{
			return MathF.Max(Clock, lane.Begun + DogfightSeconds);
		}
		// The end of the raid in the air now, its smoke being the last three seconds and what follows.
		float raids = MathF.Ceiling(MathF.Max(Clock - lane.Begun, 0.01f) / RaidSeconds);
		return MathF.Max(Clock, lane.Begun + raids * RaidSeconds - 3f);
	}

	/// <summary>A frame gone.</summary>
	public void Step(float seconds, bool paused)
	{
		seconds = Math.Clamp(seconds, 0f, 0.1f);
		_pace += Math.Clamp((paused ? 0f : 1f) - _pace, -seconds / 0.7f, seconds / 0.5f);
		Clock += seconds * (PausedShots + (1f - PausedShots) * Breath);
		Drift += seconds * (PausedSmoke + (1f - PausedSmoke) * Breath);
		if (_all.Count == 0)
		{
			if (Clock > LongRun)
			{
				Clock = Drift = First;
			}
			return;
		}
		float near = 1f - MathF.Exp(-seconds * 7f), slow = 1f - MathF.Exp(-seconds * 1.4f);
		for (int index = _all.Count - 1; index >= 0; index--)
		{
			CBattleLane lane = _all[index];
			if (lane.Ended != Never)
			{
				if (Clock < lane.Ended)
				{
					lane.Clear = Math.Min(1f, lane.Clear + seconds / 0.8f);
					lane.Smoke = Math.Min(1f, lane.Smoke + seconds / 6f);
					_moved = true;
					continue;
				}
				lane.Gone += seconds;
				lane.Smoke = Math.Min(lane.Smoke, Math.Clamp(1f - (lane.Gone - 2f) / (SmokeSeconds - 2f), 0f, 1f));
				lane.Clear = Math.Min(lane.Clear, Math.Clamp((SmokeSeconds - lane.Gone) / 3f, 0f, 1f));
				_moved = true;
				if (lane.Gone >= SmokeSeconds)
				{
					_all.RemoveAt(index);
					_lanes.Remove(lane.Told.Key);
				}
				continue;
			}
			CBattleScene told = lane.Told;
			if (lane.Clear < 1f || lane.Smoke < 1f)
			{
				lane.Clear = Math.Min(1f, lane.Clear + seconds / 0.8f);
				lane.Smoke = Math.Min(1f, lane.Smoke + seconds / 6f);
				_moved = true;
			}
			if (lane.From != told.From || lane.To != told.To || lane.Share != told.Share || lane.Size != told.Size)
			{
				lane.From = Near(lane.From, told.From, near);
				lane.To = Near(lane.To, told.To, near);
				lane.Share = Near(lane.Share, told.Share, slow);
				lane.Size = Near(lane.Size, told.Size, slow);
				_moved = true;
			}
		}
	}

	private static Vector2 Near(Vector2 at, Vector2 to, float share)
	{
		float left = Vector2.DistanceSquared(at, to);
		return left < 0.0025f || left > Jump * Jump ? to : Vector2.Lerp(at, to, share);
	}

	private static float Near(float at, float to, float share) => MathF.Abs(to - at) < 0.002f ? to : at + (to - at) * share;

	/// <summary>How far from the middle of a fight anything of it is drawn, in map pixels.</summary>
	public static float Reach(CBattleLane lane) => lane.Told.Kind switch
	{
		EBattleScene.Land => Vector2.Distance(lane.From, lane.To) * 0.5f + WidthOf(lane) + 18f,
		EBattleScene.Sea => 34f,
		_ => 44f,
	};

	/// <summary>How far to either side of the way between the two the fighting spreads.</summary>
	public static float WidthOf(CBattleLane lane) => lane.Told.Kind switch
	{
		EBattleScene.Land => Math.Clamp(Vector2.Distance(lane.From, lane.To) * 0.6f, 10f, 14f),
		EBattleScene.Sea => lane.Told.Room,
		EBattleScene.Air => 16f,
		_ => 9f,
	};

	/// <summary>Whether what <see cref="Write"/> gives may be otherwise than it last gave for the same view.</summary>
	public bool Moved => _moved;

	/// <summary>
	/// The fights in a view written as the shader reads them, the player's own first and the largest of them where there are more than <paramref name="most"/>;
	/// how many. Nothing is made on the heap.
	/// </summary>
	public int Write(Vector2 least, Vector2 greatest, float mapWidth, int most, Span<Vector4> into)
	{
		_moved = false;
		_seen.Clear();
		foreach (CBattleLane lane in _all)
		{
			Vector2 middle = (lane.From + lane.To) / 2f;
			float reach = Reach(lane), centre = (least.X + greatest.X) / 2f;
			float across = MathF.IEEERemainder(middle.X - centre, mapWidth);
			if (MathF.Abs(across) <= (greatest.X - least.X) / 2f + reach && middle.Y >= least.Y - reach && middle.Y <= greatest.Y + reach)
			{
				_seen.Add(lane);
			}
		}
		most = Math.Min(most, into.Length / VectorsEach);
		if (_seen.Count > most)
		{
			_seen.Sort(OwnAndLargestFirst);
		}
		int count = Math.Min(_seen.Count, most);
		for (int index = 0; index < count; index++)
		{
			Write(_seen[index], into.Slice(index * VectorsEach, VectorsEach));
		}
		return count;
	}

	private static readonly Comparison<CBattleLane> OwnAndLargestFirst = (a, b) =>
		a.Told.OfFriends != b.Told.OfFriends ? a.Told.OfFriends.CompareTo(b.Told.OfFriends)
		: a.Told.Size != b.Told.Size ? b.Told.Size.CompareTo(a.Told.Size) : a.Told.Seed.CompareTo(b.Told.Seed);

	/// <summary>A fight as four vectors, in the order the shader's <c>lane_of</c> takes them.</summary>
	public static void Write(CBattleLane lane, Span<Vector4> into)
	{
		CBattleScene told = lane.Told;
		into[0] = new Vector4(lane.From, lane.To.X, lane.To.Y);
		into[1] = new Vector4(lane.Share, lane.Size, told.Seed, (int)told.Kind);
		// Aircraft have no artillery to tell of, and it says there whether they are over water.
		into[2] = new Vector4(IsFlown(told.Kind) ? told.OverWater ? 1f : 0f : told.Guns, told.Armour, (told.Defends ? 1f : 0f) + (told.FromTheSea ? 2f : 0f), WidthOf(lane));
		into[3] = new Vector4(lane.Begun, lane.Ended, lane.Smoke, lane.Clear);
	}
}
