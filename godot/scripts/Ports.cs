using Godot;

namespace Ironhaven;

// Port arrows (hand test 2 Dec 2026: the guide says "drag a belt from the drill's outlet (the arrow)", but no arrow was
// shown): an amber arrow on the tile where a drill, sawmill or machine puts its product out, and a blue arrow on the
// tile where a machine takes its input in. Shown on the placement ghost and on the selected building.
public partial class HarbourSlice
{

	static ArrayMesh ArrowMesh()
	{
		// A flat arrow in the XZ plane pointing +x, about one tile long.
		var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
		Vector3[] p = { new(-.38f, 0, -.13f), new(.05f, 0, -.13f), new(.05f, 0, .13f), new(-.38f, 0, .13f), new(.05f, 0, -.32f), new(.42f, 0, 0), new(.05f, 0, .32f) };
		int[] tri = { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
		foreach (int i in tri) { st.SetNormal(Vector3.Up); st.AddVertex(p[i]); }
		// A frame round the tile itself, so the exact port tile reads (hand test 2 Dec 2026: a belt began one tile off).
		void Bar(float x0, float z0, float x1, float z1)
		{
			foreach (var v in new Vector3[] { new(x0, 0, z0), new(x1, 0, z0), new(x1, 0, z1), new(x0, 0, z0), new(x1, 0, z1), new(x0, 0, z1) }) { st.SetNormal(Vector3.Up); st.AddVertex(v); }
		}
		const float o = .48f, w = .06f;
		Bar(-o, -o, o, -o + w); Bar(-o, o - w, o, o); Bar(-o, -o, -o + w, o); Bar(o - w, -o, o, o);
		return st.Commit();
	}

	MeshInstance3D PortArrow(Color c)
	{
		var mi = new MeshInstance3D
		{
			Mesh = ArrowMesh(), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			// Drawn over props and belts: yard crates and barrels hid the outlet (hand test 2 Dec 2026).
			MaterialOverride = new StandardMaterial3D { AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled, NoDepthTest = true, RenderPriority = 10 },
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

	// Called every frame: follows the ghost while placing, else the selected building. With a conveyor or bridge in hand,
	// every machine near the cursor shows its ports, so belts can start and end on the right tile.
	readonly System.Collections.Generic.List<MeshInstance3D> outPool = new(), inPool = new();
	int outsUsed, insUsed;
	MeshInstance3D NextPort(bool output)
	{
		var pool = output ? outPool : inPool; int used = output ? outsUsed++ : insUsed++;
		if (pool.Count <= used) pool.Add(PortArrow(new Color(output ? "#f0a040" : "#5fb3d9")));
		return pool[used];
	}
	void ShowPorts(ColonySim.Kind k, int x, int z, int dir, int inDir)
	{
		if (k.Role is not (ColonySim.Role.Extractor or ColonySim.Role.Machine)) return;
		PlacePort(NextPort(true), x, z, k.Size, dir, dir);
		if (k.Role == ColonySim.Role.Machine) PlacePort(NextPort(false), x, z, k.Size, inDir, (inDir + 2) % 4);
	}
	void UpdatePorts()
	{
		foreach (var a in outPool) a.Visible = false;
		foreach (var a in inPool) a.Visible = false;
		outsUsed = insUsed = 0;
		if (sim == null) return;
		if (colony.ActiveTool is "belt" or "bridge")
		{
			foreach (var b in sim.Buildings)
				if (Mathf.Abs(b.X - colony.HoverX) < 30 && Mathf.Abs(b.Z - colony.HoverZ) < 30) ShowPorts(b.Kind, b.X, b.Z, b.Dir, b.InDir);
		}
		else if (colony.ActiveTool is string tool && colony.Placement is { } fit && ColonySim.Kinds.TryGetValue(tool, out var tk))
			ShowPorts(tk, fit.X, fit.Z, placeDir, (placeDir + 2) % 4);
		else if (colony.SelectedId is int id && sim.Find(id) is { } sel)
			ShowPorts(sel.Kind, sel.X, sel.Z, sel.Dir, sel.InDir);
	}
}