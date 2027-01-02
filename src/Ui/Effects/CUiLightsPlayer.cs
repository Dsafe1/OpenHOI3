using System;
using Godot;
using OpenHOI3.Interface.Ui;
using OpenHOI3.Interface.Ui.Draw;
using OpenHOI3.Interface.Ui.Effects;
using OpenHOI3.Interface.Ui.Tokens;

namespace OpenHOI3.Ui.Effects;

/// <summary>
/// An effect of the atmosphere made of lights, on the client (<c>docs/mechanics/uilanguage.md</c>, section 15.1): the guns' of
/// <see cref="CUiGunfire"/>, worked on by the wall's clock and drawn into the canvas item the surface gives it, each frame it is
/// seen. Every light is one of two soft pictures, made once for the run: a round glow, and a streak's fall-off across it.
/// </summary>
public sealed class CUiLightsPlayer : IUiLights
{
	private static Texture2D? _glow;
	private static Texture2D? _across;

	private readonly CUiGunfire _guns;
	private readonly ShaderMaterial _material = new() { Shader = CUiEngineShaders.Lights };
	private CUiRect _rect;
	private double _last = -1;
	private Rid _item;

	/// <summary>What the arrays a streak is handed over in hold: the same ones for every streak.</summary>
	private static readonly Vector2[] Corners = new Vector2[4];
	private static readonly Color[] Colours = new Color[4];
	private static readonly Vector2[] Across = { new(0, 0), new(0, 1), new(1, 1), new(1, 0) };

	public CUiLightsPlayer(CUiDrawEffect effect)
	{
		Kind = effect.Kind;
		int seed = effect.Keys.Get("seed") is { } written ? (int)written.Number : Random.Shared.Next();
		_guns = new CUiGunfire(Kind, new Random(seed));
	}

	public string Kind { get; }

	/// <summary>Its rectangle and its keys as the surface has them now, and the item it is drawn by.</summary>
	/// <param name="before">The picture of its <c>behind</c>, that stands before it; null where it names none.</param>
	public void Set(Rid item, CUiDrawEffect effect, CUiLook look, Texture2D? before)
	{
		_item = item;
		_rect = effect.Rect;
		double Figure(string key, double without) => effect.Keys.Get(key) is { } value ? look.NumberOf(value) : without;
		_guns.Rate = Figure("rate", Kind switch { "flak" => 0.32, "tracers" => 0.5, _ => 0.625 });
		_guns.Reach = Figure("reach", Kind == "tracers" ? 880 : 120);
		_guns.Size = Figure("size", 1);
		_guns.Speed = Figure("speed", 1);
		_guns.Amount = Figure("amount", 1);
		_guns.Opens = effect.Keys.Get("opens")?.IsTrue == true;
		_guns.Tint = effect.Keys.Get("colour") is { } colour ? look.ColourOf(colour) : CUiRgba.White;
		_material.SetShaderParameter("has_before", before is null ? 0f : 1f);
		if (before is not null)
		{
			_material.SetShaderParameter("before", before);
			_material.SetShaderParameter("before_rect", new Vector4((float)effect.Within.X, (float)effect.Within.Y, (float)Math.Max(1, effect.Within.W), (float)Math.Max(1, effect.Within.H)));
		}
		RenderingServer.CanvasItemSetMaterial(item, _material.GetRid());
		RenderingServer.CanvasItemSetModulate(item, new Color(1f, 1f, 1f, (float)effect.Alpha));
	}

	/// <summary>On to now, and drawn.</summary>
	public void Play(double now)
	{
		_guns.Advance(_last < 0 ? 0 : now - _last, _rect);
		_last = now;
		RenderingServer.CanvasItemClear(_item);
		_guns.Draw(this);
	}

	public void Glow(double x, double y, double radius, CUiRgba colour)
	{
		if (colour.A > 0.002)
		{
			RenderingServer.CanvasItemAddTextureRect(_item, new Rect2((float)(x - radius), (float)(y - radius), (float)(2 * radius), (float)(2 * radius)),
				GlowPicture.GetRid(), false, ToColor(colour));
		}
	}

	public void Streak(double fromX, double fromY, double toX, double toY, double half, CUiRgba from, CUiRgba to)
	{
		var a = new Vector2((float)fromX, (float)fromY);
		var b = new Vector2((float)toX, (float)toY);
		if (a.DistanceSquaredTo(b) < 0.01f)
		{
			return;
		}
		Vector2 side = (b - a).Orthogonal().Normalized() * (float)half;
		(Corners[0], Corners[1], Corners[2], Corners[3]) = (a - side, a + side, b + side, b - side);
		(Colours[0], Colours[2]) = (ToColor(from), ToColor(to));
		(Colours[1], Colours[3]) = (Colours[0], Colours[2]);
		RenderingServer.CanvasItemAddPolygon(_item, Corners, Colours, Across, AcrossPicture.GetRid());
	}

	private static Color ToColor(CUiRgba colour) => new((float)colour.R, (float)colour.G, (float)colour.B, (float)colour.A);

	private static Texture2D GlowPicture => _glow ??= new GradientTexture2D
	{
		Gradient = new Gradient { Offsets = new[] { 0f, 0.4f, 1f }, Colors = new[] { Colors.White, new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0) } },
		Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
	};

	private static Texture2D AcrossPicture => _across ??= new GradientTexture2D
	{
		Gradient = new Gradient
		{
			Offsets = new[] { 0f, 0.18f, 0.5f, 0.82f, 1f },
			Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 0.35f), Colors.White, new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) },
		},
		Width = 4, Height = 64, FillFrom = Vector2.Zero, FillTo = new Vector2(0f, 1f),
	};
}
