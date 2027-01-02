using System.Numerics;

namespace OpenHOI3.Interface.Map;

/// <summary>
/// One fight as <see cref="CBattleStage"/> has it on the map: its figures on their way to the game's, when it began and when it
/// ended by the stage's clock, how thick its smoke is and how clear it is as a whole.
/// </summary>
public sealed class CBattleLane
{
	public CBattleLane(in CBattleScene scene)
	{
		Told = scene;
		(From, To, Share, Size) = (scene.From, scene.To, scene.Share, scene.Size);
	}

	/// <summary>What the game last said of it.</summary>
	public CBattleScene Told { get; set; }

	/// <summary>Whether the game still has it.</summary>
	public bool There { get; set; } = true;

	public Vector2 From { get; set; }
	public Vector2 To { get; set; }
	public float Share { get; set; }
	public float Size { get; set; }

	/// <summary>When it began and ended, by the shots' clock: a shot out of that time is not drawn.</summary>
	public float Begun { get; set; }
	public float Ended { get; set; } = CBattleStage.Never;

	/// <summary>The seconds since it ended.</summary>
	public float Gone { get; set; }

	public float Smoke { get; set; }
	public float Clear { get; set; }
}
