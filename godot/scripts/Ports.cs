using Godot;

namespace Ironhaven;

// Port arrows (hand test 2 Dec 2026: the guide says "drag a belt from the drill's outlet (the arrow)", but no arrow was
// shown): an amber arrow on the tile where a drill, sawmill or machine puts its product out, and a blue arrow on the
// tile where a machine takes its input in. Shown on the placement ghost and on the selected building.
public partial class HarbourSlice
{
	MeshInstance3D portOut, portIn;

	static ArrayMesh ArrowMesh()
	{
		// A flat arrow in the XZ plane pointing +x, about one tile long.
		var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
		Vector3[] p = { new(-.38f, 0, -.13f), new(.05f, 0, -.13f), new(.05f, 0, .13f), new(-.38f, 0, .13f), new(.05f, 0, -.32f), new(.42f, 0, 0), new(.05f, 0, .32f) };
		int[] tri = { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
		foreach (int i in tri) { st.SetNormal(Vector3.Up); st.AddVertex(p[i]); }
		return st.Commit();
	}

	MeshInstance3D PortArrow(Color c)
	{
		var mi = new MeshInstance3D
		{
			Mesh = ArrowMesh(), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = new StandardMaterial3D { AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled },
		};
		AddChild(mi);
		return mi;
	}

	void PlacePort(MeshInstance3D arrow, int x, int z, int size, int side, int pointDir)
	{
		var (ex, ez) = ColonySim.Edge(x, z, size, side);
		var (dx, dz) = ColonySim.Dirs[pointDir];
		arrow.Position = new Vector3(ex, Height(ex, ez) + .12f, ez);
		arrow.Rotation = new Vector3(0, Mathf.Atan2(-dz, dx), 0);
		arrow.Visible = true;
	}

	// Called every frame: follows the ghost while placing, else the selected building.
	void UpdatePorts()
	{
		portOut ??= PortArrow(new Color("#f0a040"));
		portIn ??= PortArrow(new Color("#5fb3d9"));
		portOut.Visible = portIn.Visible = false;
		if (sim == null) return;
		ColonySim.Kind k; int x, z, dir, inDir;
		if (colony.ActiveTool is string tool && colony.Placement is { } fit && ColonySim.Kinds.TryGetValue(tool, out var tk))
		{ k = tk; x = fit.X; z = fit.Z; dir = placeDir; inDir = (placeDir + 2) % 4; }
		else if (colony.SelectedId is int id && sim.Find(id) is { } b)
		{ k = b.Kind; x = b.X; z = b.Z; dir = b.Dir; inDir = b.InDir; }
		else return;
		if (k.Role is not (ColonySim.Role.Extractor or ColonySim.Role.Machine)) return;
		PlacePort(portOut, x, z, k.Size, dir, dir);
		if (k.Role == ColonySim.Role.Machine) PlacePort(portIn, x, z, k.Size, inDir, (inDir + 2) % 4);
	}
}
