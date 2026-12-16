namespace OpenHOI3.Content.Map;

/// <summary>
/// The walk a way between two provinces is measured by (<c>docs/mechanics/movement.md</c>, section 2): from one point to another a pixel
/// at a time, east or west - the short way round the map - and north or south in the same step. A pixel is counted before it is left, so
/// the last is not.
/// </summary>
public struct CMapWalk
{
	private readonly CMapPosition _end;
	private readonly int _width;
	private int _across;

	public CMapWalk(CMapPosition start, CMapPosition end, int width)
	{
		(X, Y, _end, _width) = (start.X, start.Y, end, width);
		_across = start.X - end.X;
	}

	public int X { get; private set; }

	public int Y { get; private set; }

	public readonly bool Ended => X == _end.X && Y == _end.Y;

	public void Step()
	{
		if (System.Math.Abs(_across) > _width / 2)
		{
			// The other way round the map is shorter: step away, and wrap.
			if (_end.X < X)
			{
				X++;
				_across++;
			}
			else if (X < _end.X)
			{
				X--;
				_across--;
			}
			if (X < 0)
			{
				X += _width;
				_across += _width;
			}
			if (X >= _width)
			{
				X -= _width;
				_across -= _width;
			}
		}
		else if (X < _end.X)
		{
			X++;
			_across++;
		}
		else if (X > _end.X)
		{
			X--;
			_across--;
		}

		if (Y < _end.Y)
		{
			Y++;
		}
		else if (Y > _end.Y)
		{
			Y--;
		}
	}
}
