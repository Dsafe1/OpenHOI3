using System.Collections.Generic;
using Godot;
using OpenHOI3.Content.Memory;

namespace OpenHOI3.Debug;

/// <summary>
/// The engine's objects whose size can be told, each named, for the largest of them to be listed
/// (<c>docs/mechanics/logs.md</c>, section 7): an image by the bytes it holds; a texture by its size and its format, which
/// is about what the card holds for it without its smaller copies; a mesh by its vertices and indices and what each
/// vertex carries. A node, a material or a shader holds little of its own and is not sized. Each is named by its class
/// and what tells it from the next: its size, its file's name without its folders, the node that draws it.
/// </summary>
public static class CMemoryObjects
{
	/// <summary>Those among the objects held that can be sized; a freed one, and one that shares another's picture, left out.</summary>
	public static List<CMemoryObject> Sized(IReadOnlyList<GodotObject> held)
	{
		// The node that draws a mesh names it, where the mesh has no name of its own.
		var drawnBy = new Dictionary<ulong, string>();
		foreach (GodotObject one in held)
		{
			if (one is MeshInstance3D instance && GodotObject.IsInstanceValid(instance) && instance.Mesh is { } drawn)
			{
				drawnBy.TryAdd(drawn.GetInstanceId(), instance.Name.ToString());
			}
		}
		var sized = new List<CMemoryObject>();
		foreach (GodotObject one in held)
		{
			if (!GodotObject.IsInstanceValid(one))
			{
				continue;
			}
			switch (one)
			{
				case Image image when !image.IsEmpty():
					sized.Add(new CMemoryObject(
						$"Image {image.GetWidth()} x {image.GetHeight()} {image.GetFormat()}{Named(image)}", image.GetDataSize(), About: false));
					break;
				// A piece of another texture and a viewport's picture hold nothing of their own that is not counted elsewhere.
				case Texture2D texture when texture is not AtlasTexture and not ViewportTexture:
				{
					int width = texture.GetWidth(), height = texture.GetHeight();
					Rid rid = texture.GetRid();
					if (width <= 0 || height <= 0 || !rid.IsValid)
					{
						break;
					}
					Image.Format format = RenderingServer.TextureGetFormat(rid);
					sized.Add(new CMemoryObject($"{texture.GetType().Name} {width} x {height} {format}{Named(texture)}",
						(long)((long)width * height * BytesAPixel(format)), About: true));
					break;
				}
				case ArrayMesh mesh:
				{
					long bytes = 0, vertices = 0;
					int surfaces = mesh.GetSurfaceCount();
					for (int surface = 0; surface < surfaces; surface++)
					{
						int count = mesh.SurfaceGetArrayLen(surface);
						vertices += count;
						bytes += (long)count * BytesAVertex(mesh.SurfaceGetFormat(surface))
							+ (long)mesh.SurfaceGetArrayIndexLen(surface) * (count > ushort.MaxValue ? 4 : 2);
					}
					string by = drawnBy.TryGetValue(mesh.GetInstanceId(), out string? node) ? $", drawn by {node}" : "";
					sized.Add(new CMemoryObject($"ArrayMesh of {vertices} vertices{Named(mesh)}{by}", bytes, About: true));
					break;
				}
			}
		}
		return sized;
	}

	/// <summary>A resource's own name or its file's, without its folders, where it has either.</summary>
	private static string Named(Resource resource)
	{
		string name = resource.ResourceName;
		if (name.Length == 0 && resource.ResourcePath is { Length: > 0 } path)
		{
			name = path[(path.LastIndexOfAny(new[] { '/', '\\' }) + 1)..];
		}
		return name.Length > 0 ? $" '{name}'" : "";
	}

	/// <summary>The bytes a pixel takes in a format, a compressed one's by its blocks; four where the format is none of these.</summary>
	private static double BytesAPixel(Image.Format format) => format switch
	{
		Image.Format.L8 or Image.Format.R8 => 1,
		Image.Format.La8 or Image.Format.Rg8 or Image.Format.Rgba4444 or Image.Format.Rgb565 or Image.Format.Rh => 2,
		Image.Format.Rgb8 => 3,
		Image.Format.Rgba8 or Image.Format.Rf or Image.Format.Rgh or Image.Format.Rgbe9995 => 4,
		Image.Format.Rgbh => 6,
		Image.Format.Rgf or Image.Format.Rgbah => 8,
		Image.Format.Rgbf => 12,
		Image.Format.Rgbaf => 16,
		Image.Format.Dxt1 or Image.Format.RgtcR or Image.Format.Etc or Image.Format.Etc2Rgb8 or Image.Format.Etc2R11 => 0.5,
		Image.Format.Dxt3 or Image.Format.Dxt5 or Image.Format.RgtcRg or Image.Format.BptcRgba or Image.Format.BptcRgbf
			or Image.Format.BptcRgbfu or Image.Format.Etc2Rgba8 or Image.Format.Etc2Rg11 or Image.Format.Astc4X4 => 1,
		_ => 4,
	};

	/// <summary>The bytes a vertex takes with what a surface's format says it carries.</summary>
	private static int BytesAVertex(Mesh.ArrayFormat format)
	{
		int bytes = 0;
		void Carries(Mesh.ArrayFormat what, int size)
		{
			if ((format & what) != 0)
			{
				bytes += size;
			}
		}
		Carries(Mesh.ArrayFormat.FormatVertex, 12);
		Carries(Mesh.ArrayFormat.FormatNormal, 4);
		Carries(Mesh.ArrayFormat.FormatTangent, 4);
		Carries(Mesh.ArrayFormat.FormatColor, 4);
		Carries(Mesh.ArrayFormat.FormatTexUV, 8);
		Carries(Mesh.ArrayFormat.FormatTexUV2, 8);
		Carries(Mesh.ArrayFormat.FormatCustom0, 4);
		Carries(Mesh.ArrayFormat.FormatCustom1, 4);
		Carries(Mesh.ArrayFormat.FormatCustom2, 4);
		Carries(Mesh.ArrayFormat.FormatCustom3, 4);
		Carries(Mesh.ArrayFormat.FormatBones, 8);
		Carries(Mesh.ArrayFormat.FormatWeights, 8);
		return bytes;
	}
}
