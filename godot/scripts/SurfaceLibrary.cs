using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Building materials from the shared library (assets/models/materials.json, written by the Blender build). Building
// GLBs carry no images; each named material becomes one cached ShaderMaterial over the shared scan textures.
public static class SurfaceLibrary
{
	static Godot.Collections.Dictionary library;
	static readonly Dictionary<string, ShaderMaterial> cache = new();
	static Shader shader;

	public static Material Get(string name)
	{
		if (string.IsNullOrEmpty(name)) return null;
		if (cache.TryGetValue(name, out var hit)) return hit;
		if (library == null)
		{
			using var file = FileAccess.Open("res://assets/models/materials.json", FileAccess.ModeFlags.Read);
			library = file == null ? new() : (Godot.Collections.Dictionary)Json.ParseString(file.GetAsText());
			shader = GD.Load<Shader>("res://shaders/surface.gdshader");
		}
		if (!library.TryGetValue(name, out var entry)) return null;
		var e = (Godot.Collections.Dictionary)entry;
		string surface = (string)e["surface"], dir = $"res://assets/textures/{surface}";
		var tint = (Godot.Collections.Array)e["tint"];
		var mat = new ShaderMaterial { Shader = shader, ResourceName = name };
		mat.SetShaderParameter("albedo_tex", GD.Load<Texture2D>($"{dir}/color.jpg"));
		mat.SetShaderParameter("normal_tex", GD.Load<Texture2D>($"{dir}/normal.jpg"));
		mat.SetShaderParameter("arm_tex", GD.Load<Texture2D>($"{dir}/arm.jpg"));
		mat.SetShaderParameter("tint", new Vector3((float)tint[0], (float)tint[1], (float)tint[2]));
		mat.SetShaderParameter("uv_scale", (float)e["scale"]);
		mat.SetShaderParameter("saturation", (float)e["saturation"]);
		mat.SetShaderParameter("rough_override", (float)e["rough"]);
		mat.SetShaderParameter("metal_override", (float)e["metal"]);
		cache[name] = mat;
		return mat;
	}

	public static void Release()
	{
		foreach (var m in cache.Values) m.Dispose();
		cache.Clear(); shader?.Dispose(); shader = null; library = null;
	}

	// Give every surface of a building model its library material (names match the Blender materials).
	public static void Apply(Node root)
	{
		foreach (var node in root.FindChildren("*", "MeshInstance3D", true, false))
		{
			var mi = (MeshInstance3D)node;
			for (int s = 0; s < mi.Mesh.GetSurfaceCount(); s++)
				if (Get(mi.Mesh.SurfaceGetMaterial(s)?.ResourceName) is Material m) mi.SetSurfaceOverrideMaterial(s, m);
		}
	}
}
