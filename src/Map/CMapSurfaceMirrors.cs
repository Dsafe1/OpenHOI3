using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using OpenHOI3.Content.Map;
using OpenHOI3.Content.Shaders;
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

	/// <summary>
	/// A new off-screen view of the surface, its viewport a child of <paramref name="parent"/>. With
	/// <paramref name="ownCorners"/> its land borders' junctions are worked out on a copy of the corners of its own, which no
	/// other view's passes leave their state in (section 7): for two views drawn by turns frame after frame, such as a
	/// video's land before and after its sweeps.
	/// </summary>
	public CMapMirror Mirror(Node parent, bool ownCorners = false)
	{
		CBorderCache? read = CornersRead;
		if (_mirrorCorners is null)
		{
			_mirrorCorners = Task.Run(() => read?.Copy());
		}
		var mirror = new CMapMirror(this, parent);
		if (ownCorners)
		{
			mirror.Corners = Task.Run(() => read?.Copy());
		}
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
		// The view's materials are worked out from the game's, so every tile's has to be where the game's camera wants it.
		PlaceTiles(every: true);
		size = new Vector2I(Math.Max(1, size.X), Math.Max(1, size.Y));
		mirror.Viewport.Size = size;
		// The near look seen from high up is drawn at twice the picture's size each way and averaged down to it: its terrain
		// sheet and its lines of a map pixel would otherwise sparkle and break at a pixel or so a map pixel.
		bool supersampled = mirror.AlwaysNear && zoom < SupersampledUnder;
		mirror.Viewport.Scaling3DMode = Viewport.Scaling3DModeEnum.Bilinear;
		mirror.Viewport.Scaling3DScale = supersampled ? 2f : 1f;
		var camera = new CMapSurfaceCamera(centre, zoom, new System.Numerics.Vector2(size.X, size.Y), _map.Width, _map.Height);
		// A view that asks for it keeps the near look at any height: the far paper and its want of land borders are left out.
		bool far = !mirror.AlwaysNear && _map.Level(camera.Height) > 0;
		// The political style's way, General near and General_Low far, as every mode but terrain and weather draws the land.
		int way = 2 + (far ? 1 : 0);
		MakeWay(way);
		string sea = _simpleWater ? "WaterSimple" : far ? "WaterFar" : "WaterNear";
		MakeSea(sea);
		bool borders = mirror.AlwaysNear || camera.Height < _map.BorderCutoff;
		int picture = BorderPicture(camera.Height);
		Texture2D? borderPicture = File(picture == 0 ? "borders.tga" : $"borders{picture + 1}.tga");
		uint layers = BaseLayer | WayLayer(way) | (far ? SurfFarLayer : SurfNearLayer);
		float aspect = (float)size.X / size.Y;
		BeginAim(camera, borderPicture);
		mirror.Stripped = false;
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

	/// <summary>The screen pixels a map pixel under which a view kept near is drawn at twice its size and averaged down.</summary>
	private const float SupersampledUnder = 2.5f;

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
		foreach ((string name, StringName key, CShaderAsked? asked) in MirrorUniforms(shader, game.Shader))
		{
			Variant value = name switch
			{
				SharedView => _aimView,
				SharedProjection => _aimProjection,
				SharedTime => 0f,
				_ => game.GetShaderParameter(key),
			};
			// What an enhanced mod's map look is handed of the live game (mapdraw.md, section 9) a view of another moment is
			// not shown: every Wiki map mode is a colouring of the political style's; no night; the distance fields, made for
			// the live game's borders, not fresh; every province known, none selected, no front.
			if (asked is { } fx && (fx.Texture ? MirrorTexture(fx.FxName) : MirrorFigure(fx.FxName)) is { } standIn)
			{
				made.SetShaderParameter(key, standIn);
				continue;
			}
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
				made.SetShaderParameter(key, value);
			}
		}
		mirror.Materials.Add(made);
		return made;
	}

	/// <summary>
	/// Each shader's uniforms, by name, read once from the engine: a view of a whole world takes some thousands of meshes, and
	/// the engine's list of a shader's uniforms, asked for each, was most of an aim's time.
	/// </summary>
	private readonly Dictionary<Shader, (string Name, StringName Key, CShaderAsked? Asked)[]> _mirrorUniforms = new();

	/// <summary>
	/// A mirror's shader's uniforms, each with the effect's name for it where the translation it was made from has one - a
	/// parameter's name, or the texture a sampler reads - so that a view swaps by what the effect asks for.
	/// </summary>
	private (string Name, StringName Key, CShaderAsked? Asked)[] MirrorUniforms(Shader shader, Shader original)
	{
		if (!_mirrorUniforms.TryGetValue(shader, out var uniforms))
		{
			IReadOnlyDictionary<string, CShaderAsked>? askedFor = _gui.Effects.TranslationOf(original)?.AskedFor();
			var list = new List<(string, StringName, CShaderAsked?)>();
			foreach (Godot.Collections.Dictionary uniform in shader.GetShaderUniformList())
			{
				string name = uniform["name"].AsString();
				list.Add((name, new StringName(name), askedFor is not null && askedFor.TryGetValue(name, out CShaderAsked asked) ? asked : null));
			}
			_mirrorUniforms[shader] = uniforms = list.ToArray();
		}
		return uniforms;
	}

	/// <summary>
	/// The figure a view gives an enhanced mod's map look in place of the live game's (mapdraw.md, sections 7 and 9), by the
	/// effect's name for the parameter; null for one taken as the surface's material has it. Apart from the textures': an
	/// effect may have a figure and a texture of one name, as BlackICE's land has its brightness and the lamp's light.
	/// </summary>
	private Variant? MirrorFigure(string fxName) => fxName switch
	{
		"OpenhoiPolitical" => 1f,
		"OpenhoiSun" => Vector4.Zero,
		"OpenhoiGlobe" => _globe,
		FreshName => 0f,
		LightShareName => 1f,
		_ => null,
	};

	/// <summary>The texture a view gives it so, by the effect's name for the texture (<see cref="MirrorFigure"/>).</summary>
	private Variant? MirrorTexture(string fxName)
	{
		switch (fxName)
		{
			case "OpenhoiCountryMap":
				return _mirrorAllKnown ??= ImageTexture.CreateFromImage(
					Image.CreateFromData(1, 1, false, Image.Format.Rgba8, new byte[] { 255, 255, 255, 255 }));
			case "OpenhoiSelection":
				return _mirrorNoneSelected ??= ImageTexture.CreateFromImage(
					Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[] { 0 }));
			case LightTexture:
			case LightOfTexture:
				return _mirrorAllLit ??= AllLit();
			case FrontsTexture:
				return _mirrorNoFronts ??= ImageTexture.CreateFromImage(
					Image.CreateFromData(1, 1, false, Image.Format.R8, new byte[] { 255 }));
			default:
				return null;
		}
	}

	/// <summary>A view's stand-ins for the live game's map of what is known, its selection, its fronts and its light.</summary>
	private ImageTexture? _mirrorAllLit, _mirrorAllKnown, _mirrorNoneSelected, _mirrorNoFronts;

	/// <summary>The view's camera and the textures a view swaps for its own, worked out once an aim rather than once a mesh.</summary>
	private Variant _aimView, _aimProjection;
	private Rid _aimLookup0, _aimLookup1, _aimBorderLookup, _aimFog;
	private readonly List<Rid> _aimBorderPictures = new();

	private void BeginAim(CMapSurfaceCamera camera, Texture2D? borderPicture)
	{
		_aimView = Matrix(camera.ViewAt);
		_aimProjection = Matrix(camera.Projection);
		_aimLookup0 = _lookup0Texture.GetRid();
		_aimLookup1 = _lookup1Texture.GetRid();
		_aimBorderLookup = _borderLookupTexture.GetRid();
		_aimFog = _fogTexture.GetRid();
		_aimBorderPictures.Clear();
		if (borderPicture is not null)
		{
			foreach (string name in new[] { "borders.tga", "borders2.tga", "borders3.tga" })
			{
				if (File(name) is { } picture)
				{
					_aimBorderPictures.Add(picture.GetRid());
				}
			}
		}
	}

	/// <summary>A texture of the surface's as a view takes it: its own in place of the lookups and the fog, the border picture of its height.</summary>
	private Texture2D MirroredTexture(CMapMirror mirror, Texture2D texture, Texture2D? borderPicture)
	{
		Rid rid = texture.GetRid();
		if (rid == _aimLookup0)
		{
			return mirror.Lookup0;
		}
		if (rid == _aimLookup1)
		{
			return mirror.Lookup1;
		}
		if (rid == _aimBorderLookup)
		{
			return mirror.BorderLookup;
		}
		if (rid == _aimFog)
		{
			return mirror.Fog;
		}
		if (borderPicture is not null && _aimBorderPictures.Contains(rid))
		{
			return borderPicture;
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
		mirror.Instances.Add(instance);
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
		CBorderCache? corners = (mirror.Corners ?? _mirrorCorners) is { IsCompleted: true } copied ? copied.Result : null;
		if (corners is not null)
		{
			CBorderCorners.Refresh(corners, _map.Width, _map.Height, _map.ProvinceAt, id => id > 0 && id < _map.ProvinceCount && !_map.IsSea(id),
				holder);
		}
		using (Image image = Image.CreateFromData(BorderLookupSize, BorderLookupSize, false, Image.Format.Rgba8,
			BorderBytes(sameHolder, corners, new byte[BorderLookupSize * BorderLookupSize * 4])))
		{
			mirror.BorderLookup.Update(image);
		}
	}

	/// <summary>
	/// The meshes a view draws let go, with their materials, an empty node put in place of the one that held them. Stripped
	/// (<paramref name="gradually"/>), the node stays in the view, which draws nothing until asked, and its meshes are
	/// taken out a thousand a frame (<see cref="FreeMirrorsLetGo"/>): a world's view holds some thousands, which taken out
	/// at once cost a frame of 55 ms. Aimed again or let go, the view's meshes still held - this aim's and any a strip left -
	/// go at once.
	/// </summary>
	private void ClearMirror(CMapMirror mirror, bool gradually = false)
	{
		for (int i = _mirrorsLetGo.Count - 1; i >= 0; i--)
		{
			if (_mirrorsLetGo[i].Mirror == mirror)
			{
				Drop(_mirrorsLetGo[i].Held, _mirrorsLetGo[i].Materials);
				_mirrorsLetGo.RemoveAt(i);
			}
		}
		var materials = new List<ShaderMaterial>(mirror.Materials);
		var instances = new List<MeshInstance3D>(mirror.Instances);
		mirror.Materials.Clear();
		mirror.Instances.Clear();
		if (instances.Count > 0 || materials.Count > 0)
		{
			Node3D held = mirror.Root;
			mirror.Root = new Node3D { Name = "Surface" };
			mirror.Viewport.AddChild(mirror.Root);
			if (gradually)
			{
				_mirrorsLetGo.Add((held, mirror, instances, materials));
			}
			else
			{
				Drop(held, materials);
			}
		}
	}

	/// <summary>A node of a view's meshes taken out of the view and freed, with them and their materials.</summary>
	private static void Drop(Node3D held, List<ShaderMaterial> materials)
	{
		if (GodotObject.IsInstanceValid(held))
		{
			held.GetParent()?.RemoveChild(held);
			held.QueueFree();
		}
		foreach (ShaderMaterial material in materials)
		{
			material.Dispose();
		}
		materials.Clear();
	}

	/// <summary>
	/// The meshes stripped views have let go, still in each view under the node that held them, and their materials: freed
	/// together a thousand a frame, as freeing a world's thousands at once held a frame 55 ms. Each taken from the list
	/// kept of them, not asked of the node by its place, which made each ask go over all that were left.
	/// </summary>
	private readonly List<(Node3D Held, CMapMirror Mirror, List<MeshInstance3D> Instances, List<ShaderMaterial> Materials)> _mirrorsLetGo = new();

	/// <summary>How many of the meshes stripped views have let go are taken out a frame.</summary>
	private const int MirrorMeshesFreedAFrame = 1000;

	/// <summary>Each frame, some of the meshes stripped views have let go taken out of their views and freed.</summary>
	private void FreeMirrorsLetGo()
	{
		int left = MirrorMeshesFreedAFrame;
		while (left > 0 && _mirrorsLetGo.Count > 0)
		{
			(Node3D held, _, List<MeshInstance3D> instances, List<ShaderMaterial> materials) = _mirrorsLetGo[0];
			if (!GodotObject.IsInstanceValid(held))
			{
				instances.Clear();
			}
			if (instances.Count == 0 && materials.Count == 0)
			{
				Drop(held, materials);
				_mirrorsLetGo.RemoveAt(0);
				continue;
			}
			int taken = Math.Min(instances.Count, left);
			for (int i = instances.Count - 1; i >= instances.Count - taken; i--)
			{
				held.RemoveChild(instances[i]);
				instances[i].QueueFree();
			}
			instances.RemoveRange(instances.Count - taken, taken);
			int disposed = Math.Min(materials.Count, Math.Max(taken, left - taken));
			for (int i = materials.Count - 1; i >= materials.Count - disposed; i--)
			{
				materials[i].Dispose();
			}
			materials.RemoveRange(materials.Count - disposed, disposed);
			left -= Math.Max(taken, disposed);
		}
	}

	/// <summary>
	/// A view drawn stripped of its meshes and materials (<see cref="CMapMirror.Strip"/>), its picture, lookups and viewport
	/// kept: the next aim takes them again.
	/// </summary>
	internal void StripMirror(CMapMirror mirror)
	{
		if (mirror.Alive && !mirror.Stripped && GodotObject.IsInstanceValid(mirror.Viewport))
		{
			ClearMirror(mirror, gradually: true);
			mirror.Stripped = true;
		}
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
		foreach ((string _, StringName key, CShaderAsked? _) in _mirrorUniforms.Values.SelectMany(uniforms => uniforms))
		{
			key.Dispose();
		}
		_mirrorUniforms.Clear();
		_mirrorAllKnown?.Dispose();
		_mirrorNoneSelected?.Dispose();
		_mirrorNoFronts?.Dispose();
		_mirrorAllKnown = _mirrorNoneSelected = _mirrorNoFronts = null;
		_mirrorCorners = null;
	}

	/// <summary>The off-screen views held: a check that each is let go, as <c>video:leave</c> tells.</summary>
	public int MirrorCount => _mirrors.Count;
}
