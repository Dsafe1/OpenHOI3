using System.Threading.Tasks;
using Godot;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// Ours, for an enhanced mod's map look (<c>docs/mechanics/mapdraw.md</c>, section 9): how far the land is from a front
/// (<see cref="CMapFronts"/>), given to a land effect as <see cref="FrontsTexture"/> - every texel far until a front is
/// made, and made again on a worker whenever the map view says the fronts changed.
/// </summary>
public partial class CMapSurface
{
	/// <summary>The texture's name in an effect file.</summary>
	public const string FrontsTexture = "OpenhoiFronts";

	private CMapFronts? _frontMaker;
	private ImageTexture? _frontsTexture;
	private Task<byte[]>? _frontTask;
	private (int[] Controllers, bool[] Enemies, int Count)? _frontsAgain;
	private int _frontsGeneration;

	/// <summary>
	/// Every texel far again and any run under way dropped: the surface is kept from one game to the next, so the last
	/// game's fronts must not show in the lobby or the next game.
	/// </summary>
	public void ClearFronts()
	{
		_frontsGeneration++;
		_frontsAgain = null;
		if (_frontsTexture is not null && _frontMaker is { } maker)
		{
			var far = new byte[maker.Width * maker.Height];
			System.Array.Fill(far, (byte)255);
			using Image cleared = Image.CreateFromData(maker.Width, maker.Height, false, Image.Format.R8, far);
			_frontsTexture.Update(cleared);
		}
	}

	/// <summary>The fronts' texture, every texel far, made the first time a material asks.</summary>
	private ImageTexture Fronts()
	{
		if (_frontsTexture is null)
		{
			int w = _map.Width / CMapFronts.Step;
			int h = _map.Height / CMapFronts.Step;
			var far = new byte[w * h];
			System.Array.Fill(far, (byte)255);
			_frontsTexture = ImageTexture.CreateFromImage(Image.CreateFromData(w, h, false, Image.Format.R8, far));
		}
		return _frontsTexture;
	}

	/// <summary>
	/// The fronts made again for each province's controller (an index; below nought for none) and which controllers are
	/// at war, <paramref name="enemies"/>[a * count + b]: on a worker, the last asked for followed once a run is done.
	/// </summary>
	public void SetFronts(int[] controllerOf, bool[] enemies, int count)
	{
		if (_frontTask is not null)
		{
			_frontsAgain = (controllerOf, enemies, count);
			return;
		}
		_frontMaker ??= new CMapFronts(_map.Width, _map.Height, _map.Raster);
		CMapFronts maker = _frontMaker;
		int generation = _frontsGeneration;
		_frontTask = Task.Run(() => maker.Make(controllerOf, enemies, count));
		_frontTask.ContinueWith(_ => Callable.From(() => FrontsDone(generation)).CallDeferred());
	}

	private void FrontsDone(int generation)
	{
		Task<byte[]>? task = _frontTask;
		_frontTask = null;
		if (!IsInstanceValid(this) || task is null)
		{
			return;
		}
		if (task.IsCompletedSuccessfully && generation == _frontsGeneration && _frontMaker is { } maker)
		{
			using Image made = Image.CreateFromData(maker.Width, maker.Height, false, Image.Format.R8, task.Result);
			Fronts().Update(made);
		}
		else if (task.IsFaulted)
		{
			GD.PushError($"Map fronts: {task.Exception?.GetBaseException().Message}");
		}
		if (_frontsAgain is { } again)
		{
			_frontsAgain = null;
			SetFronts(again.Controllers, again.Enemies, again.Count);
		}
	}
}
