using System;
using System.Collections.Generic;
using Godot;

namespace OpenHOI3.Map;

/// <summary>
/// An off-screen view of the map's surface with a palette of its own (<c>docs/mechanics/mapdraw.md</c>, section 7): the
/// surface's own meshes, effects and textures drawn into a view of a fixed size by a camera of its own, through materials
/// of its own whose province colours, land borders and fog are this view's and never the game's - so that a picture of
/// the map as it was, or as a page colours it, looks as the map does, and the game's map does not change for it. Made by
/// <see cref="CMapSurface.Mirror"/>; drawn only when asked (<see cref="Render"/>), once. Its world is its own, so the
/// game's camera never sees what it draws, nor it the game's.
/// </summary>
public sealed class CMapMirror
{
	/// <summary>The province colour lookups' size, and the border lookup's, as the surface's (mapdraw.md, sections 4 and 5).</summary>
	internal const int LookupSize = 256;
	internal const int BorderLookupSize = 512;

	internal CMapMirror(CMapSurface surface, Node parent)
	{
		Surface = surface;
		Viewport = new SubViewport
		{
			Name = "MapMirror",
			OwnWorld3D = true,
			TransparentBg = false,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled,
			RenderTargetClearMode = SubViewport.ClearMode.Always,
			Size = new Vector2I(1, 1),
		};
		// The surface's own clear: the original's mid-grey, which a blended beach lets through (mapdraw.md, section 6).
		Viewport.AddChild(new Camera3D
		{
			Name = "Camera",
			Current = true,
			Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color(0x808080FF) },
		});
		Viewport.AddChild(Root);
		parent.AddChild(Viewport);
		Lookup0 = ImageTexture.CreateFromImage(Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8));
		Lookup1 = ImageTexture.CreateFromImage(Image.CreateEmpty(LookupSize, LookupSize, false, Image.Format.Rgba8));
		BorderLookup = ImageTexture.CreateFromImage(Image.CreateEmpty(BorderLookupSize, BorderLookupSize, false, Image.Format.Rgba8));
		// Every province known well: a picture of the map tells of what was, not of what the player knows.
		Fog = ImageTexture.CreateFromImage(Image.CreateFromData(1, 1, false, Image.Format.L8, new byte[] { 255 }));
	}

	internal CMapSurface Surface { get; }

	internal SubViewport Viewport { get; }

	/// <summary>The meshes drawn, each an instance of the surface's mesh through a material of this view's.</summary>
	internal Node3D Root { get; set; } = new() { Name = "Surface" };

	internal List<ShaderMaterial> Materials { get; } = new();

	/// <summary>The instances of the meshes drawn, as made, under <see cref="Root"/>.</summary>
	internal List<MeshInstance3D> Instances { get; } = new();

	/// <summary>This view's province colour lookups, its border lookup and its fog, in place of the surface's.</summary>
	internal ImageTexture Lookup0 { get; }
	internal ImageTexture Lookup1 { get; }
	internal ImageTexture BorderLookup { get; }
	internal ImageTexture Fog { get; }

	/// <summary>False once let go, or once its surface has been given back: then it draws nothing again.</summary>
	public bool Alive { get; internal set; } = true;

	/// <summary>
	/// Whether its meshes and materials have been let go once drawn (<see cref="Strip"/>): its picture stands, and drawing
	/// it again needs an aim.
	/// </summary>
	public bool Stripped { get; internal set; }

	/// <summary>
	/// Lets its meshes and materials go once it has drawn, keeping its picture, its lookups and its view: a view of a whole
	/// world holds some thousands of each, which a picture that only stands has no use for. The next <see cref="Aim"/> takes
	/// them again.
	/// </summary>
	public void Strip() => Surface.StripMirror(this);

	/// <summary>
	/// Whether it draws the near look at any height (<c>mapdraw.md</c>, section 7): the land in the General way over its
	/// greyed terrain, the near sea and surf, and the land borders - where the map would draw its far paper with no land
	/// borders above <c>terrain_sheet_heights</c> and <c>border_cutoff</c>. A video of the war's view asks for it, so that a
	/// continent looks as the game's own map does near. Read at the next aim.
	/// </summary>
	public bool AlwaysNear { get; set; }

	/// <summary>The meshes it draws now, each through a material of its own: none once stripped.</summary>
	public int MeshCount => Materials.Count;

	/// <summary>
	/// Whether it can be painted whole: the junctions of the land borders are worked out on a copy of the map cache's
	/// corners, made on a thread of its own as the first view is asked for.
	/// </summary>
	public bool Ready => Alive && Surface.MirrorCornersReady && Corners is null or { IsCompleted: true };

	/// <summary>
	/// Its own copy of the corners where it was made with one (<see cref="CMapSurface.Mirror"/>), made on a thread of its own;
	/// else null, and its junctions are worked out on the copy every view shares.
	/// </summary>
	internal System.Threading.Tasks.Task<Content.Map.CBorderCache?>? Corners { get; set; }

	/// <summary>
	/// Aims its camera: the 2D map's point in its middle, in map pixels with rows counting down, the screen pixels a map
	/// pixel, and its size - the height of the camera, and with it the way the land is drawn and whether its borders are,
	/// following from those as they do on the map. The meshes the camera sees are taken then.
	/// </summary>
	public void Aim(System.Numerics.Vector2 centre, float zoom, Vector2I size)
	{
		if (Alive)
		{
			Surface.AimMirror(this, centre, zoom, size);
		}
	}

	/// <summary>
	/// Its colours: each province's, 0xAARRGGBB, as a map mode's lookup holds it - the political style's, every province
	/// its colour as written - and its second, which the stripes lay in, where given, else the first.
	/// </summary>
	public void Paint(Func<int, uint> colour, Func<int, uint>? second = null)
	{
		if (Alive)
		{
			Surface.PaintMirror(this, colour, second ?? colour);
		}
	}

	/// <summary>
	/// Its land borders: whether two provinces are held alike - a province's line between them, else a country's - and a
	/// number for who holds each, for the borders' junctions.
	/// </summary>
	public void Border(Func<int, int, bool> sameHolder, Func<int, int> holder)
	{
		if (Alive)
		{
			Surface.BorderMirror(this, sameHolder, holder);
		}
	}

	/// <summary>The view's picture, drawn by the GPU when <see cref="Render"/> asks.</summary>
	public Texture2D Texture => Viewport.GetTexture();

	/// <summary>Draws it once, on the next frame drawn.</summary>
	public void Render()
	{
		if (Alive)
		{
			Viewport.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
		}
	}

	/// <summary>Lets it go: its materials, its textures and its view.</summary>
	public void Free()
	{
		Surface.FreeMirror(this);
	}
}
