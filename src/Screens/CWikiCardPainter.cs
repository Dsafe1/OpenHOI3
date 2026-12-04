using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Godot;
using ImGuiNET;
using Vec2 = System.Numerics.Vector2;

namespace OpenHOI3.Screens;

/// <summary>
/// Paints a Wiki card off the screen (<c>docs/mechanics/wiki.md</c>, section 5, <i>Cards and squares</i>): the window's
/// own drawing, run in a Dear ImGui context of the card's - its own atlas at twice the normal text size, the window's
/// look copied - for a few frames of its own inside one of the game's, its draw lists then drawn by the rendering server
/// into a viewport of the card's size, off the screen, and that viewport's picture handed back a frame or two later. The
/// window's own context is current again before this returns; nothing of the window's frame changes.
/// </summary>
public sealed partial class CWikiCardPainter : Node
{
	/// <summary>How much larger than the normal text size a card is drawn: a picture of 800 pixels across for a card 400 wide.</summary>
	public const float Scale = 2f;

	/// <summary>The frames a card's context is run for before its lists are taken: a child sized to its contents takes a frame or two to know them.</summary>
	private const int Frames = 3;

	private (ImFontAtlasPtr Atlas, ImageTexture Texture)? _atlas;
	private bool _atlasTried;

	/// <summary>The card being painted: its viewport, its canvas and items, the frames still to wait, and who is handed the picture.</summary>
	private SubViewport? _view;
	private Rid _canvas;
	private readonly List<Rid> _items = new();
	private int _wait;
	private Action<Image?>? _done;

	[UnsafeAccessor(UnsafeAccessorKind.Constructor)]
	private static extern Rid ConstructRid(ulong id);

	/// <summary>Whether a card is being painted: one at a time.</summary>
	public bool Busy => _view is not null;

	public override void _Ready()
	{
		Name = "WikiCardPainter";
		ProcessMode = ProcessModeEnum.Always;
	}

	/// <summary>
	/// A card <paramref name="width"/> wide in the card's units, as high as what <paramref name="draw"/> draws - which is
	/// run in the card's context, a window at its top left with nothing of its own, and returns where its contents end -
	/// at most <paramref name="tallest"/>, painted on <paramref name="background"/> and handed to <paramref name="done"/>
	/// once drawn, or null where it could not be. False, and nothing asked, where one is being painted or the typefaces
	/// did not load. Null, and nothing painted, where <paramref name="draw"/> said on its last frame that what it draws is
	/// not ready - a map whose picture is still to be drawn - for it to be painted again on a later frame.
	/// </summary>
	public unsafe bool? Paint(float width, float tallest, Color background, Func<float?> draw, Action<Image?> done)
	{
		if (Busy)
		{
			return false;
		}
		if (!_atlasTried)
		{
			_atlasTried = true;
			_atlas = CImGuiTypeface.CardAtlas(Scale);
		}
		if (_atlas is not { } atlas)
		{
			return false;
		}
		IntPtr main = ImGui.GetCurrentContext();
		ImGuiStyle* look = ImGui.GetStyle().NativePtr;
		IntPtr context = ImGui.CreateContext(atlas.Atlas);
		float height = 0;
		float? drawn = null;
		var lists = new List<(Vector2[] Points, Color[] Colours, Vector2[] Uvs, List<(int[] Indices, int Offset, Rect2 Clip, ulong Texture)> Commands)>();
		try
		{
			ImGui.SetCurrentContext(context);
			ImGuiStylePtr style = ImGui.GetStyle();
			*style.NativePtr = *look;
			style.ScaleAllSizes(Scale);
			ImGuiIOPtr io = ImGui.GetIO();
			io.NativePtr->IniFilename = null;
			io.NativePtr->LogFilename = null;
			io.DisplaySize = new Vec2(width, tallest);
			io.DisplayFramebufferScale = Vec2.One;
			io.DeltaTime = 1f / 60f;
			io.BackendFlags |= ImGuiBackendFlags.RendererHasVtxOffset;
			for (int frame = 0; frame < Frames; frame++)
			{
				ImGui.NewFrame();
				ImGui.SetNextWindowPos(Vec2.Zero);
				ImGui.SetNextWindowSize(new Vec2(width, tallest));
				ImGui.Begin("card", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoBackground | ImGuiWindowFlags.NoSavedSettings
					| ImGuiWindowFlags.NoInputs | ImGuiWindowFlags.NoNav | ImGuiWindowFlags.NoScrollWithMouse);
				drawn = draw();
				height = drawn ?? 0;
				ImGui.End();
				ImGui.Render();
			}
			if (drawn is null)
			{
				return null;
			}
			// Taken now, while the context that holds them lives.
			ImDrawDataPtr data = ImGui.GetDrawData();
			for (int n = 0; n < data.CmdLists.Size; n++)
			{
				ImDrawListPtr list = data.CmdLists[n];
				int count = list.VtxBuffer.Size;
				var points = new Vector2[count];
				var colours = new Color[count];
				var uvs = new Vector2[count];
				for (int i = 0; i < count; i++)
				{
					ImDrawVertPtr v = list.VtxBuffer[i];
					points[i] = new Vector2(v.pos.X, v.pos.Y);
					uint c = v.col;
					colours[i] = new Color((c & 0xFF) / 255f, ((c >> 8) & 0xFF) / 255f, ((c >> 16) & 0xFF) / 255f, ((c >> 24) & 0xFF) / 255f);
					uvs[i] = new Vector2(v.uv.X, v.uv.Y);
				}
				var commands = new List<(int[] Indices, int Offset, Rect2 Clip, ulong Texture)>();
				for (int c = 0; c < list.CmdBuffer.Size; c++)
				{
					ImDrawCmdPtr command = list.CmdBuffer[c];
					if (command.ElemCount == 0 || command.UserCallback != IntPtr.Zero)
					{
						continue;
					}
					var indices = new int[command.ElemCount];
					for (int i = 0; i < indices.Length; i++)
					{
						indices[i] = list.IdxBuffer[(int)command.IdxOffset + i];
					}
					var clip = new Rect2(command.ClipRect.X, command.ClipRect.Y, command.ClipRect.Z - command.ClipRect.X, command.ClipRect.W - command.ClipRect.Y);
					commands.Add((indices, (int)command.VtxOffset, clip, (ulong)command.GetTexID()));
				}
				lists.Add((points, colours, uvs, commands));
			}
		}
		catch (Exception failed)
		{
			GD.PushError($"Wiki card not drawn: {failed.Message}");
			lists.Clear();
		}
		finally
		{
			ImGui.SetCurrentContext(main);
			ImGui.DestroyContext(context);
			ImGui.SetCurrentContext(main);
		}
		if (lists.Count == 0)
		{
			done(null);
			return true;
		}

		// The lists drawn by the rendering server into a viewport of the card's size, as the library's canvas renderer draws
		// the screen's: a canvas item a command, clipped to its rectangle, over the card's ground.
		var size = new Vector2I((int)MathF.Ceiling(width), (int)MathF.Ceiling(Math.Clamp(height, 1, tallest)));
		_view = new SubViewport
		{
			Size = size,
			Disable3D = true,
			TransparentBg = false,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Once,
			RenderTargetClearMode = SubViewport.ClearMode.Always,
		};
		AddChild(_view);
		_canvas = RenderingServer.CanvasCreate();
		RenderingServer.ViewportAttachCanvas(_view.GetViewportRid(), _canvas);
		Rid root = RenderingServer.CanvasItemCreate();
		RenderingServer.CanvasItemSetParent(root, _canvas);
		RenderingServer.CanvasItemAddRect(root, new Rect2(Vector2.Zero, size), new Color(background, 1f));
		_items.Add(root);
		int index = 0;
		foreach ((Vector2[] points, Color[] colours, Vector2[] uvs, var commands) in lists)
		{
			foreach ((int[] indices, int offset, Rect2 clip, ulong texture) in commands)
			{
				Vector2[] p = points, uv = uvs;
				Color[] col = colours;
				if (offset > 0)
				{
					p = points[offset..];
					col = colours[offset..];
					uv = uvs[offset..];
				}
				Rid item = RenderingServer.CanvasItemCreate();
				RenderingServer.CanvasItemSetParent(item, root);
				RenderingServer.CanvasItemSetDrawIndex(item, index++);
				RenderingServer.CanvasItemSetClip(item, true);
				RenderingServer.CanvasItemSetCustomRect(item, true, clip);
				RenderingServer.CanvasItemAddTriangleArray(item, indices, p, col, uv, null, null, ConstructRid(texture), -1);
				_items.Add(item);
			}
		}
		_done = done;
		_wait = 2;
		return true;
	}

	public override void _Process(double delta)
	{
		if (_view is null || --_wait > 0)
		{
			return;
		}
		Image? picture = null;
		try
		{
			picture = _view.GetTexture().GetImage();
		}
		finally
		{
			foreach (Rid item in _items)
			{
				RenderingServer.FreeRid(item);
			}
			_items.Clear();
			RenderingServer.FreeRid(_canvas);
			_view.QueueFree();
			_view = null;
			Action<Image?>? done = _done;
			_done = null;
			done?.Invoke(picture);
		}
	}

	public override void _ExitTree()
	{
		if (_view is not null)
		{
			foreach (Rid item in _items)
			{
				RenderingServer.FreeRid(item);
			}
			_items.Clear();
			RenderingServer.FreeRid(_canvas);
		}
		if (_atlas is { } atlas)
		{
			atlas.Atlas.Destroy();
			_atlas = null;
		}
	}
}
