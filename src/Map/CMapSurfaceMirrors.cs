using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Interface.Map;

namespace OpenHOI3.Map;

/// <summary>
/// The surface's off-screen views (<see cref="CMapMirror"/>; <c>docs/mechanics/mapdraw.md</c>, section 7): each draws the
/// meshes its camera sees through materials of its own, copied from the surface's, whose province colour lookups, border
/// lookup and fog are the view's, and whose camera is its own. Nothing of the surface's is changed for one but the ways
/// and sea techniques made where none was yet, which it would make in a while anyway.
/// </summary>
public partial class CMapSurface
{
	private readonly List<CMapMirror> _mirrors = new();

	/// <summary>Each of the surface's shaders as an off-screen view draws it: the camera and the clock its own.</summary>
	private readonly Dictionary<Shader, Shader> _mirrorShaders = new();

	/// <summary>The off-screen views' copy of the corners, made on a thread of its own the first time one is asked for.</summary>
	private Task<CBorderCache?>? _mirrorCorners;

	/// <summary>
	/// The land borders' corners as read from the map cache, which nothing writes to (<see cref="CMapSurfaceKeeper"/>): the
	/// off-screen views work their junctions out on a copy of them, never on the game's view's, whose bytes carry over from
	/// one change of hands to the next.
	/// </summary>
	public CBorderCache? CornersRead { get; set; }

	/// <summary>A new off-screen view of the surface, its viewport a child of <paramref name="parent"/>.</summary>
	public CMapMirror Mirror(Node parent)
	{
		if (_mirrorCorners is null)
		{
			CBorderCache? read = CornersRead;
			_mirrorCorners = Task.Run(() => read?.Copy());
		}
		var mirror = new CMapMirror(this, parent);
		_mirrors.Add(mirror);
		return mirror;
	}

	internal bool MirrorCornersReady => _mirrorCorners is null or { IsCompleted: true };

	/// <summary>
	/// A view aimed (<see cref="CMapMirror.Aim"/>): the meshes it had let go, and every mesh of the political styles' way
	/// for its height, the land borders under the cutoff, the rivers, the sea zones' borders and the surf of its height that
	/// its camera sees taken through materials of its own, with the sea of its height. The way and the sea's technique are
	/// made where the surface has not made them yet.
	/// </summary>
	internal void AimMirror(CMapMirror mirror, System.Numerics.Vector2 centre, float zoom, Vector2I size)
	{
		ClearMirror(mirror);
		size = new Vector2I(Math.Max(1, size.X), Math.Max(1, size.Y));
		mirror.Viewport.Size = size;
		var camera = new CMapSurfaceCamera(centre, zoom, new System.Numerics.Vector2(size.X, size.Y), _map.Width, _map.Height);
		bool far = _map.Level(camera.Height) > 0;
		// The political style's way, General near and General_Low far, as every mode but terrain and weather draws the land.
		int way = 2 + (far ? 1 : 0);
		MakeWay(way);
		string sea = _simpleWater ? "WaterSimple" : far ? "WaterFar" : "WaterNear";
		MakeSea(sea);
		bool borders = camera.Height < _map.BorderCutoff;
		int picture = BorderPicture(camera.Height);
		Texture2D? borderPicture = File(picture == 0 ? "borders.tga" : $"borders{picture + 1}.tga");
		uint layers = BaseLayer | WayLayer(way) | (far ? SurfFarLayer : SurfNearLayer);
		float aspect = (float)size.X / size.Y;
		foreach ((MeshInstance3D instance, float middleX, uint _) in _culling.Seen(camera, aspect, layers))
		{
			if (instance.Mesh is { } mesh && instance.MaterialOverride is ShaderMaterial game && game.Shader is not null)
			{
				AddMirrored(mirror, mesh, MirrorMaterial(mirror, game, camera, middleX, borderPicture), instance.SortingOffset);
			}
		}
		// The land borders by what their pixels cover: the culling's rectangle for them is the corner flags' ±1000 (section
		// 4), which would take in every tile for a thousand pixels about.
		foreach (CSurfaceTile part in borders ? _parts : new List<CSurfaceTile>())
		{
			if (part.BorderInstance is { Mesh: { } mesh } instance && part.Border is { Shader: not null } game)
			{
				(float x0, float z0, float x1, float z1) = BorderCover(part);
				(int middleX, _) = part.Tile.Middle(_columns);
				if (CMapCulling.Sees(camera, aspect, x0, z0, x1, z1, middleX))
				{
					AddMirrored(mirror, mesh, MirrorMaterial(mirror, game, camera, middleX, borderPicture), instance.SortingOffset);
				}
			}
		}
		if (_seaWays.TryGetValue(sea, out var water) && water.Material.Shader is not null)
		{
			ShaderMaterial made = MirrorMaterial(mirror, water.Material, camera, camera.X, borderPicture);
			SetSeaCamera(made, water.Translations, camera);
			AddMirrored(mirror, _seaMesh, made, 0f);
		}
	}

	/// <summary>
	/// The rectangle of the map a tile's land borders cover, in the world's x and z: each vertex's x and z the tile's own,
	/// its corner flag of ±1000 taken off as the effect takes it (<c>mapdraw.md</c>, section 4). Worked out once a tile.
	/// </summary>
	private (float X0, float Z0, float X1, float Z1) BorderCover(CSurfaceTile part)
	{
		if (part.BorderCover is { } cover)
		{
			return cover;
		}
		static float Unflagged(short value) => value > 500 ? value - 1000 : value < -500 ? value + 1000 : value;
		short[] shorts = part.Tile.BorderShorts;
		float x0 = float.MaxValue, z0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
		for (int i = 0; i + 1 < shorts.Length; i += 4)
		{
			float x = Unflagged(shorts[i]), z = Unflagged(shorts[i + 1]);
			x0 = MathF.Min(x0, x);
			x1 = MathF.Max(x1, x);
			z0 = MathF.Min(z0, z);
			z1 = MathF.Max(z1, z);
		}
		(int midX, int midY) = part.Tile.Middle(_columns);
		cover = x0 > x1 ? (midX, midY, midX, midY) : (midX + x0, midY + z0, midX + x1, midY + z1);
		part.BorderCover = cover;
		return cover;
	}

	/// <summary>
	/// A material of the surface's as a view draws it: the same effect, with its view and projection those of the view's
	/// camera, its clock stopped at nought, a world matrix moved to the copy of the map nearest the view's camera, and every
	/// texture the same but the province colour lookups, the border lookup and the fog, which are the view's, and the
	/// border picture, the one for the view's height. Every other parameter as the surface's material has it.
	/// </summary>
	private ShaderMaterial MirrorMaterial(CMapMirror mirror, ShaderMaterial game, CMapSurfaceCamera camera, float middleX, Texture2D? borderPicture)
	{
		Shader shader = MirrorShader(game.Shader);
		var made = new ShaderMaterial { Shader = shader, RenderPriority = game.RenderPriority };
		float shift = camera.Shift(middleX);
		// How far the view's copy of the map lies from the one the game's camera has the mesh drawn at.
		float moved = shift - (_camera?.Shift(middleX) ?? 0f);
		foreach (Godot.Collections.Dictionary uniform in shader.GetShaderUniformList())
		{
			string name = uniform["name"].AsString();
			Variant value = name switch
			{
				SharedView => Matrix(camera.ViewAt),
				SharedProjection => Matrix(camera.Projection),
				SharedTime => 0f,
				_ => game.GetShaderParameter(name),
			};
			if (value.VariantType == Variant.Type.Projection && name == "WorldMatrix")
			{
				Projection world = value.AsProjection();
				world.W.X += moved;
				value = world;
			}
			else if (value.VariantType == Variant.Type.Projection && name == "WorldViewProjectionMatrix")
			{
				// The sea zones' borders: their copy's world, the view and the projection in one (section 4).
				value = Matrix(CD3DMatrix.Multiply(CD3DMatrix.Translation(shift, 0, 0), CD3DMatrix.Multiply(camera.ViewAt, camera.Projection)));
			}
			else if (value.VariantType == Variant.Type.Object && value.AsGodotObject() is Texture2D texture)
			{
				value = MirroredTexture(mirror, texture, borderPicture);
			}
			if (value.VariantType != Variant.Type.Nil)
			{
				made.SetShaderParameter(name, value);
			}
		}
		mirror.Materials.Add(made);
		return made;
	}

	/// <summary>A texture of the surface's as a view takes it: its own in place of the lookups and the fog, the border picture of its height.</summary>
	private Texture2D MirroredTexture(CMapMirror mirror, Texture2D texture, Texture2D? borderPicture)
	{
		Rid rid = texture.GetRid();
		if (rid == _lookup0Texture.GetRid())
		{
			return mirror.Lookup0;
		}
		if (rid == _lookup1Texture.GetRid())
		{
			return mirror.Lookup1;
		}
		if (rid == _borderLookupTexture.GetRid())
		{
			return mirror.BorderLookup;
		}
		if (rid == _fogTexture.GetRid())
		{
			return mirror.Fog;
		}
		if (borderPicture is not null)
		{
			foreach (string name in new[] { "borders.tga", "borders2.tga", "borders3.tga" })
			{
				if (File(name) is { } picture && picture.GetRid() == rid)
				{
					return borderPicture;
				}
			}
		}
		return texture;
	}

	/// <summary>
	/// A shader of the surface's whose view, projection and clock are each material's own: the global uniforms the surface's
	/// tiles share (<c>shaders.md</c>, section 3.11) made plain ones, the code otherwise the same. Made once for each shader.
	/// </summary>
	private Shader MirrorShader(Shader shader)
	{
		if (!_mirrorShaders.TryGetValue(shader, out Shader? made))
		{
			made = shader.Code.Contains("global uniform ", StringComparison.Ordinal)
				? new Shader { Code = shader.Code.Replace("global uniform ", "uniform ", StringComparison.Ordinal) }
				: shader;
			_mirrorShaders[shader] = made;
		}
		return made;
	}

	private static void AddMirrored(CMapMirror mirror, Mesh mesh, ShaderMaterial material, float sortingOffset)
	{
		MeshInstance3D instance = Instance("Mirrored", mesh, material);
		// Drawn in the order the surface draws them, its transparent meshes sorted by the order they were made (CMapCulling).
		instance.SortingOffset = sortingOffset;
		mirror.Root.AddChild(instance);
	}

	/// <summary>
	/// A view's colours (<see cref="CMapMirror.Paint"/>): its two lookups written in the political style, each colour as
	/// written (<c>mapdraw.md</c>, section 5.1).
	/// </summary>
	internal void PaintMirror(CMapMirror mirror, Func<int, uint> colour, Func<int, uint> second)
	{
		int count = Math.Min(_map.ProvinceCount, LookupSize * LookupSize);
		var bytes0 = new byte[LookupSize * LookupSize * 4];
		var bytes1 = new byte[LookupSize * LookupSize * 4];
		for (int id = 1; id < count; id++)
		{
			Put(bytes0, id, colour(id));
			Put(bytes1, id, second(id));
		}
		using (Image image = Image.CreateFromData(LookupSize, LookupSize, false, Image.Format.Rgba8, bytes0))
		{
			mirror.Lookup0.Update(image);
		}
		using (Image image = Image.CreateFromData(LookupSize, LookupSize, false, Image.Format.Rgba8, bytes1))
		{
			mirror.Lookup1.Update(image);
		}
	}

	/// <summary>
	/// A view's land borders (<see cref="CMapMirror.Border"/>): the junctions worked out for its holders on the views' copy of
	/// the corners, as the game's view works them out for the controllers, and its border lookup from both as the map's is
	/// made (<c>mapdraw.md</c>, section 4).
	/// </summary>
	internal void BorderMirror(CMapMirror mirror, Func<int, int, bool> sameHolder, Func<int, int> holder)
	{
		CBorderCache? corners = _mirrorCorners is { IsCompleted: true } copied ? copied.Result : null;
		if (corners is not null)
		{
			CBorderCorners.Refresh(corners, _map.Width, _map.Height, _map.ProvinceAt, id => id > 0 && id < _map.ProvinceCount && !_map.IsSea(id),
				holder);
		}
		using (Image image = Image.CreateFromData(BorderLookupSize, BorderLookupSize, false, Image.Format.Rgba8, BorderBytes(sameHolder, corners)))
		{
			mirror.BorderLookup.Update(image);
		}
	}

	/// <summary>The meshes a view draws let go, with their materials.</summary>
	private static void ClearMirror(CMapMirror mirror)
	{
		foreach (Node node in mirror.Root.GetChildren())
		{
			if (node is MeshInstance3D instance)
			{
				instance.Mesh = null;
				instance.MaterialOverride = null;
			}
			mirror.Root.RemoveChild(node);
			node.QueueFree();
		}
		foreach (ShaderMaterial material in mirror.Materials)
		{
			material.Dispose();
		}
		mirror.Materials.Clear();
	}

	/// <summary>A view let go: its meshes, materials, textures and viewport.</summary>
	internal void FreeMirror(CMapMirror mirror)
	{
		if (!mirror.Alive)
		{
			return;
		}
		mirror.Alive = false;
		_mirrors.Remove(mirror);
		if (GodotObject.IsInstanceValid(mirror.Viewport))
		{
			ClearMirror(mirror);
			mirror.Viewport.QueueFree();
		}
		foreach (GodotObject made in new GodotObject[] { mirror.Lookup0, mirror.Lookup1, mirror.BorderLookup, mirror.Fog })
		{
			made.Dispose();
		}
	}

	/// <summary>Every view let go, as the surface gives back what they draw through.</summary>
	private void ReleaseMirrors()
	{
		foreach (CMapMirror mirror in _mirrors.ToArray())
		{
			FreeMirror(mirror);
		}
		foreach ((Shader shader, Shader made) in _mirrorShaders)
		{
			// A shader with nothing shared is the surface's own, which the surface gives back.
			if (!ReferenceEquals(shader, made))
			{
				made.Dispose();
			}
		}
		_mirrorShaders.Clear();
		_mirrorCorners = null;
	}

	/// <summary>The off-screen views held: a check that each is let go, as <c>video:leave</c> tells.</summary>
	public int MirrorCount => _mirrors.Count;
}
