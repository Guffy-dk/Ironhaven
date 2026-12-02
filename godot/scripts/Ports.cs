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
	// Storage takes a belt from any side: a blue arrow on every tile where a belt's last tile can point in (hand test
	// 2 Dec 2026: the lighthouse tower is 3×3 on a wider stone base, and a plates belt ran past it and stopped).
	void ShowStorageInlets(ColonySim.Building b)
	{
		int r = (b.Size - 1) / 2;
		for (int side = 0; side < 4; side++)
		{
			var (dx, dz) = ColonySim.Dirs[side];
			for (int t = -r; t <= r; t++)
			{
				int x = b.X + dx * (r + 1) + (dz != 0 ? t : 0), z = b.Z + dz * (r + 1) + (dx != 0 ? t : 0);
				if (sim.At(x, z) is { } there && there.Kind.Role != ColonySim.Role.Belt) continue;
				var arrow = NextPort(false); var (px, pz) = ColonySim.Dirs[(side + 2) % 4];
				arrow.Position = new Vector3(x, Height(x, z) + .12f, z); arrow.Rotation = new Vector3(0, Mathf.Atan2(-pz, px), 0); arrow.Visible = true;
			}
		}
	}

	// Belt route preview (beta plan A2): while a conveyor is dragged, every tile of the route as an arrow, green when the
	// whole route can be built, the tile in the way red; the tip says what it costs or why not.
	readonly System.Collections.Generic.List<MeshInstance3D> routePool = new();
	MeshInstance3D badTile;
	void UpdateRoute()
	{
		foreach (var a in routePool) a.Visible = false;
		if (badTile != null) badTile.Visible = false;
		colony.RouteNote = null;
		if (sim == null || colony.ActiveTool is not ("belt" or "wall") || beltFrom is not { } from) return;
		var to = (Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ));
		var plan = colony.ActiveTool == "wall" ? BuildTools.PlanWall(sim, from, to, beltZFirst) : BuildTools.PlanBelt(sim, from, to, beltZFirst, placeDir);
		for (int i = 0; i < plan.Tiles.Count; i++)
		{
			if (routePool.Count <= i) routePool.Add(PortArrow(new Color("#7fd18b")));
			var t = plan.Tiles[i]; var (dx, dz) = ColonySim.Dirs[t.Dir]; var a = routePool[i];
			((StandardMaterial3D)a.MaterialOverride).AlbedoColor = new Color(plan.Error == null ? "#7fd18b" : "#d9a25f");
			a.Position = new Vector3(t.X, Height(t.X, t.Z) + .14f, t.Z); a.Rotation = new Vector3(0, Mathf.Atan2(-dz, dx), 0); a.Visible = true;
		}
		if (plan.Bad is { } bad)
		{
			badTile ??= PortArrow(new Color("#e0533f"));
			badTile.Position = new Vector3(bad.x, Height(bad.x, bad.z) + .14f, bad.z); badTile.Visible = true;
		}
		colony.RouteOk = plan.Error == null;
		colony.RouteNote = plan.Error ?? plan.Summary;
	}

	// Paste preview (beta plan A3): every piece of the blueprint as a translucent footprint, green where it can stand and
	// red where it cannot, with its facing; the tip gives the total price or the reason.
	readonly System.Collections.Generic.List<MeshInstance3D> pastePool = new();
	void UpdatePaste()
	{
		foreach (var m in pastePool) m.Visible = false;
		colony.PasteNote = null;
		if (sim == null) return;
		int ax = Deposits.Tile(colony.HoverX), az = Deposits.Tile(colony.HoverZ);
		if (moving != null) { UpdateMove(ax, az); return; }
		if (pasting == null) return;
		var plan = BuildTools.PlanPaste(sim, pasting, ax, az);
		for (int i = 0; i < plan.Pieces.Count; i++)
		{
			var (p, x, z) = plan.Pieces[i];
			DrawPiece(i, p.Kind, x, z, p.Dir, plan.Bad.Contains((x, z)));
		}
		colony.PasteOk = plan.Error == null; colony.PasteX = ax; colony.PasteZ = az; colony.PasteCount = pasting.Count; colony.PasteHead = "BLUEPRINT";
		colony.PasteNote = (plan.Error ?? $"{plan.Summary} · level 1") + "   ·   Click places all · R turns · Esc cancels";
	}

	// Move preview (beta plan A4): the same footprints, from a dry run of the move itself, red where a piece cannot stand.
	void UpdateMove(int ax, int az)
	{
		var moves = BuildTools.Moves(sim, moving, ax, az); var unfit = new System.Collections.Generic.List<ColonySim.Building>();
		string why = sim.Move(moves, false, true, unfit);
		for (int i = 0; i < moves.Count; i++) DrawPiece(i, moves[i].B.Kind.Id, moves[i].X, moves[i].Z, moves[i].Dir, unfit.Contains(moves[i].B));
		colony.PasteOk = unfit.Count == 0 && why == null; colony.PasteX = ax; colony.PasteZ = az; colony.PasteCount = moves.Count;
		colony.PasteHead = moves.Count == 1 ? $"MOVE  ·  {moves[0].B.Kind.Name.ToUpperInvariant()}" : "MOVE";
		colony.PasteNote = (why ?? "Click moves") + (why != null && unfit.Count > 0 ? "" : " · Shift+click packs what cannot stand") + " · R turns · Esc cancels";
	}

	void DrawPiece(int i, string kind, int x, int z, int dir, bool bad)
	{
		{
			if (pastePool.Count <= i)
			{
				var box = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1, .1f, 1) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
					MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, RenderPriority = 8 } };
				AddChild(box); pastePool.Add(box);
			}
			var m = pastePool[i]; int size = ColonySim.Kinds[kind].Size;

			((StandardMaterial3D)m.MaterialOverride).AlbedoColor = bad ? new Color(.88f, .33f, .25f, .55f) : new Color(.5f, .82f, .55f, .45f);
			m.Position = new Vector3(x, Height(x, z) + .2f, z); m.Scale = new Vector3(size - .1f, 1, size - .1f); m.Visible = true;
			// Its facing: an arrow on the tile it puts out to, or along the belt.
			if (ColonySim.Kinds[kind].Role is ColonySim.Role.Belt or ColonySim.Role.Extractor or ColonySim.Role.Machine)
			{
				var arrow = NextPort(true); var (ex, ez) = size == 1 ? (x, z) : ColonySim.Edge(x, z, size, dir); var (dx, dz) = ColonySim.Dirs[dir];
				arrow.Position = new Vector3(ex, Height(ex, ez) + .22f, ez); arrow.Rotation = new Vector3(0, Mathf.Atan2(-dz, dx), 0); arrow.Visible = true;
			}
		}
	}


	void UpdatePorts()
	{
		UpdateRoute(); UpdateOverlays();
		foreach (var a in outPool) a.Visible = false;
		foreach (var a in inPool) a.Visible = false;
		outsUsed = insUsed = 0;
		UpdatePaste(); // after the reset: it borrows port arrows for the pieces' facings
		if (sim == null) return;
		if (colony.ActiveTool is "belt" or "bridge")
		{
			foreach (var b in sim.Buildings)
				if (Mathf.Abs(b.X - colony.HoverX) < 30 && Mathf.Abs(b.Z - colony.HoverZ) < 30)
				{
					ShowPorts(b.Kind, b.X, b.Z, b.Dir, b.InDir);
					if (b.Kind.Role is ColonySim.Role.Hq or ColonySim.Role.Storage) ShowStorageInlets(b);
				}
		}
		else if (colony.ActiveTool is string tool && colony.Placement is { } fit && ColonySim.Kinds.TryGetValue(tool, out var tk))
			ShowPorts(tk, fit.X, fit.Z, placeDir, (placeDir + 2) % 4);
		else if (colony.SelectedId is int id && sim.Find(id) is { } sel)
			ShowPorts(sel.Kind, sel.X, sel.Z, sel.Dir, sel.InDir);
	}
}