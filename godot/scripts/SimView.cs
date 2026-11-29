using Godot;
using System;
using System.Collections.Generic;

namespace Ironhaven;

// The bridge from ColonySim to the scene and the HUD (owner, 29 Nov 2026: "make it playable in Windows").
// The simulation runs in fixed 0.05 s steps; models, belt tiles and cargo are created from its events and drawn
// between steps (cargo glides from its last position to its current one), and the HUD's ColonyView is filled from it
// every frame. Player input becomes simulation commands: build, belt rows, rotate, upgrade, pause, dismantle.
public partial class HarbourSlice
{
	ColonySim sim;
	readonly Dictionary<int, Node3D> simNodes = new();
	float simClock;
	int placeDir;                        // R turns the building being placed; 0 east, 1 south, 2 west, 3 north
	(int x, int z)? beltFrom;            // belt drag: the tile where the drag began
	string notice; float noticeUntil;    // a short message after a failed command
	readonly Queue<(float t, Dictionary<string, float> produced)> rateSamples = new();
	// Simulated seconds: also counts steps run outside the frame loop (the capture fast-forwards), so rates stay right.
	float simTime => sim == null ? 0 : sim.Tick * ColonySim.Step;

	void BuildSim()
	{
		sim = new ColonySim();
		sim.Added += OnSimAdded; sim.Removed += OnSimRemoved; sim.Changed += b => { OnSimRemoved(b); OnSimAdded(b); };
		sim.SeedFromLayout();
		BuildCargo();
	}

	// Model yaw from the building's facing. Drills and smelters are authored with their outlet on +x; assemblers take
	// plates in on +z; warehouses and the lighthouse keep their authored front to the camera.
	static float YawFor(string kind, int dir) => kind switch
	{
		"assembler" => (1 - (dir + 2) % 4) * 90f,
		"warehouse" or "lighthouse" => 0,
		_ => -90f * dir,
	};

	void OnSimAdded(ColonySim.Building b)
	{
		if (b.Kind.Role == ColonySim.Role.Hq) return; // the lighthouse model and its beam are built in BuildFactory
		Node3D node;
		if (b.Kind.Role == ColonySim.Role.Belt) node = BeltTile(b);
		else if (!ResourceLoader.Exists($"res://assets/models/{b.Kind.Id}-{b.Level}.glb")) { GD.PushWarning($"no model for {b.Kind.Id}-{b.Level}"); node = new Node3D(); AddChild(node); }
		else { node = Model($"{b.Kind.Id}-{b.Level}", new Vector3(b.X, 0, b.Z), YawFor(b.Kind.Id, b.Dir)); AttachEffects(node); }
		simNodes[b.Id] = node;
	}

	void OnSimRemoved(ColonySim.Building b)
	{
		if (!simNodes.Remove(b.Id, out var node)) return;
		bits.RemoveAll(p => node.IsAncestorOf(p.steel)); furnaces.RemoveAll(p => node.IsAncestorOf(p.light));
		node.QueueFree();
	}

	// ---------- belts and cargo ----------
	static BoxMesh beltRubber, beltRail, beltRoller; static PrismMesh beltArrow;
	static StandardMaterial3D rubberMat, railMat, arrowMat;
	Node3D BeltTile(ColonySim.Building b)
	{
		beltRubber ??= new BoxMesh { Size = new Vector3(.62f, .06f, 1f) }; beltRail ??= new BoxMesh { Size = new Vector3(.08f, .18f, 1f) };
		beltRoller ??= new BoxMesh { Size = new Vector3(.9f, .1f, .1f) }; beltArrow ??= new PrismMesh { Size = new Vector3(.28f, .3f, .015f) };
		rubberMat ??= new StandardMaterial3D { AlbedoColor = new Color(.08f, .08f, .09f), Roughness = .9f };
		railMat ??= Surface("steel-plate", new Color(.45f, .5f, .52f), 1.5f);
		// Direction arrows on the belt (owner: v0.16-style arrows, readable but not large and white).
		arrowMat ??= new StandardMaterial3D { AlbedoColor = new Color(.62f, .55f, .4f), Roughness = .7f };
		var (dx, dz) = ColonySim.Dirs[b.Dir];
		var frame = new Node3D { Position = new Vector3(b.X, Height(b.X, b.Z) + .2f, b.Z), Rotation = new Vector3(0, Mathf.Atan2(dx, dz), 0) };
		frame.AddChild(new MeshInstance3D { Mesh = beltRubber, MaterialOverride = rubberMat });
		foreach (var s in new[] { -.36f, .36f }) frame.AddChild(new MeshInstance3D { Mesh = beltRail, MaterialOverride = railMat, Position = new Vector3(s, .02f, 0) });
		frame.AddChild(new MeshInstance3D { Mesh = beltRoller, MaterialOverride = railMat, Position = new Vector3(0, -.18f, 0) });
		frame.AddChild(new MeshInstance3D { Mesh = beltArrow, MaterialOverride = arrowMat, Position = new Vector3(0, .035f, 0), RotationDegrees = new Vector3(90, 0, 0) });
		AddChild(frame);
		return frame;
	}

	readonly Dictionary<string, MultiMesh> cargo = new();
	void BuildCargo()
	{
		const int max = 6000;
		MultiMesh Make(Mesh mesh, Material mat)
		{
			var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = max, VisibleInstanceCount = 0 };
			AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, Name = "cargo" });
			return mm;
		}
		// Ore on the belts is the same broken ore that lies in the field.
		cargo["ore"] = Make(OreLumpMesh(1), IronOre());
		cargo["plate"] = Make(new BoxMesh { Size = new Vector3(.36f, .05f, .36f) }, Surface("steel-plate", new Color(.7f, .72f, .74f), 3f));
		cargo["gear"] = Make(new CylinderMesh { TopRadius = .17f, BottomRadius = .17f, Height = .07f, RadialSegments = 10 }, new StandardMaterial3D { AlbedoColor = new Color(.32f, .32f, .33f), Metallic = .7f, Roughness = .4f });
		cargo["wood"] = Make(new CylinderMesh { TopRadius = .08f, BottomRadius = .08f, Height = .5f, RadialSegments = 8 }, Surface("timber", new Color(.55f, .45f, .35f), 2f));
		cargo["steel"] = Make(new BoxMesh { Size = new Vector3(.4f, .12f, .2f) }, new StandardMaterial3D { AlbedoColor = new Color(.25f, .27f, .3f), Metallic = .8f, Roughness = .3f });
	}

	void DrawCargo(float alpha)
	{
		var counts = new Dictionary<string, int>();
		foreach (var b in sim.Buildings)
		{
			if (b.Kind.Role != ColonySim.Role.Belt) continue;
			foreach (var c in b.Cargo)
			{
				if (!cargo.TryGetValue(c.Item, out var mm)) mm = cargo["plate"];
				int i = counts.GetValueOrDefault(c.Item); if (i >= mm.InstanceCount) continue;
				float x = Mathf.Lerp(c.PrevX, c.X, alpha), z = Mathf.Lerp(c.PrevZ, c.Z, alpha);
				var basis = c.Item == "ore" ? new Basis(Vector3.Up, (x + z) * 2.1f).Scaled(Vector3.One * .46f) : c.Item == "wood" ? new Basis(Vector3.Forward, Mathf.Pi / 2) : Basis.Identity;
				mm.SetInstanceTransform(i, new Transform3D(basis, new Vector3(x, Height(x, z) + .3f, z)));
				counts[c.Item] = i + 1;
			}
		}
		foreach (var (item, mm) in cargo) mm.VisibleInstanceCount = counts.GetValueOrDefault(item);
	}

	// ---------- the step, from _Process ----------
	void StepSim(float dt)
	{
		if (sim == null) return;
		simClock += Mathf.Min(dt, .25f); // a long hitch does not run seconds of simulation in one frame
		while (simClock >= ColonySim.Step) { sim.Advance(); simClock -= ColonySim.Step; }
		DrawCargo(simClock / ColonySim.Step);
		FillView();
	}

	static readonly Dictionary<string, string> ItemNames = new() { ["ore"] = "IRON ORE", ["plate"] = "IRON PLATE", ["gear"] = "GEAR", ["steel"] = "STEEL", ["wood"] = "WOOD" };
	static readonly Dictionary<string, string> StockNames = new()
	{
		["wood"] = "WOOD", ["plate"] = "IRON PLATES", ["gear"] = "GEARS", ["copper"] = "COPPER", ["steel"] = "STEEL", ["circuit"] = "CIRCUITS", ["module"] = "COMPONENTS", ["coal"] = "COAL",
	};

	// Fill the HUD's ColonyView from the simulation (belts are left out: a badge per belt tile would bury the map).
	void FillView()
	{
		// Delivered per minute, over the last minute (or since the start).
		if (rateSamples.Count == 0 || simTime - rateSamples.ToArray()[^1].t >= 1f) rateSamples.Enqueue((simTime, new Dictionary<string, float>(sim.Produced)));
		while (rateSamples.Count > 61) rateSamples.Dequeue();
		var (t0, then) = rateSamples.Peek(); float span = Mathf.Max(simTime - t0, 1f);
		colony.Resources.Clear();
		foreach (var id in ColonySim.Stored)
			colony.Resources.Add(new(id, StockNames[id], sim.Stock[id], Mathf.RoundToInt((sim.Produced.GetValueOrDefault(id) - then.GetValueOrDefault(id)) * 60f / span)));
		colony.StorageUsed = sim.StoredTotal; colony.StorageCapacity = sim.Capacity;
		int? selected = colony.SelectedId;
		colony.Buildings.Clear();
		foreach (var b in sim.Buildings) if (b.Kind.Role != ColonySim.Role.Belt) colony.Buildings.Add(ViewOf(b));
		if (selected is int id2 && !colony.Buildings.Exists(v => v.Id == id2)) Select(null);
		if (notice != null && simTime > noticeUntil) notice = null;
		colony.Notice = notice;
	}

	ColonyView.Building ViewOf(ColonySim.Building b)
	{
		var k = b.Kind; var r = k.Recipe;
		string era = b.Level <= 4 ? "Timber and stone · c. 1905" : b.Level <= 8 ? "Brick and riveted steel · c. 1925" : "Concrete and steel · c. 1945";
		var view = new ColonyView.Building(b.Id, k.Id, k.Name, k.Icon, b.X, b.Z, k.Size, b.Level, k.MaxLevel, "", RecipeText(b), b.Hp, ColonySim.MaxHp(b), ColonySim.UpgradeCost(b))
		{
			Era = era, Rotates = k.Role is ColonySim.Role.Extractor or ColonySim.Role.Machine,
			Condition = b.Paused ? ColonyView.State.Paused : StateOf(b),
		};
		if (r == null)
			return k.Role == ColonySim.Role.Storage
				? view with { Recipe = $"Holds {200 + (b.Level - 1) * 30} items; deliveries count in shared storage at once.", Benefit = $"Capacity {200 + (b.Level - 1) * 30} → {200 + b.Level * 30} items" }
				: view with { Benefit = $"Storage +30 · power {18 + (b.Level - 1) * 3} → {18 + b.Level * 3}" };
		float speed = ColonySim.Speed(k, b.Level), next = ColonySim.Speed(k, b.Level + 1);
		var inputs = Array.ConvertAll(r.Inputs, i => new ColonyView.Ingredient(i.Item, i.Count, b.Held.GetValueOrDefault(i.Item)));
		string unit = r.Output == "plate" ? "plates" : r.Output + (r.Output.EndsWith("s") ? "" : "s");
		return view with
		{
			Inputs = inputs, Output = new(r.Output, r.OutputCount), Seconds = r.Seconds, Speed = speed, Cycle = b.Progress,
			Benefit = $"Speed {speed:0.00}× → {next:0.00}×  ·  {60 / r.Seconds * speed:0} → {60 / r.Seconds * next:0} {unit} / min",
		};
	}

	static ColonyView.State StateOf(ColonySim.Building b)
	{
		if (b.Kind.Recipe == null) return ColonyView.State.Running;
		if (b.Output >= ColonySim.OutputCapacity) return ColonyView.State.Blocked;
		if (b.Kind.Role == ColonySim.Role.Extractor) return (ColonySim.IsSawmill(b.Kind) ? b.Trees : b.OreTiles) > 0 ? ColonyView.State.Running : ColonyView.State.Waiting;
		return b.Working ? ColonyView.State.Running : ColonyView.State.Waiting;
	}

	static string RecipeText(ColonySim.Building b)
	{
		var r = b.Kind.Recipe; if (r == null) return "";
		string ins = r.Inputs.Length == 0 ? (ColonySim.IsSawmill(b.Kind) ? $"{b.Trees} TREES IN REACH" : "IRON DEPOSIT") : string.Join(" + ", Array.ConvertAll(r.Inputs, i => $"{i.Count} {ItemNames.GetValueOrDefault(i.Item, i.Item.ToUpperInvariant())}"));
		return $"{ins} → {r.OutputCount} {ItemNames.GetValueOrDefault(r.Output, r.Output.ToUpperInvariant())} / {r.Seconds:0.0} s";
	}

	// ---------- commands ----------
	void Say(string text) { notice = text; noticeUntil = simTime + 3f; }

	Deposits.Fit SimFit(string kind, float x, float z)
	{
		int cx = Deposits.Tile(x), cz = Deposits.Tile(z);
		if (!ColonySim.Kinds.TryGetValue(kind, out var k))
		{
			int size = Deposits.FootprintOf(kind);
			return new Deposits.Fit(cx, cz, size, 0, size * size, "Comes in a later step", false);
		}
		int ore = 0; foreach (var (tx, tz) in ColonySim.Footprint(cx, cz, k.Size)) if (Deposits.IsOreTile(tx, tz)) ore++;
		string blocked = sim.Blocker(kind, cx, cz);
		if (blocked == "No iron ore under it") blocked = null; // shown as "no ore" by the readout itself
		bool needsOre = k.Role == ColonySim.Role.Extractor && !ColonySim.IsSawmill(k);
		blocked ??= sim.Shortage(k);
		return new Deposits.Fit(cx, cz, k.Size, needsOre ? ore : 0, k.Size * k.Size, blocked, needsOre);
	}

	void TryBuild(string kind, int x, int z)
	{
		var error = sim.Build(kind, x, z, placeDir);
		if (error != null) Say(error);
	}

	// Belt rows: from the tile where the drag began to the tile under the cursor, along the longer axis, facing the drag.
	void BuildBeltRow((int x, int z) from, (int x, int z) to)
	{
		int dx = to.x - from.x, dz = to.z - from.z;
		bool alongX = Math.Abs(dx) >= Math.Abs(dz);
		int n = alongX ? Math.Abs(dx) : Math.Abs(dz), sx = alongX ? Math.Sign(dx) : 0, sz = alongX ? 0 : Math.Sign(dz);
		int dir = n == 0 ? placeDir : ColonySim.DirOf(sx, sz);
		int built = 0; string last = null;
		for (int i = 0; i <= n; i++)
		{
			var error = sim.Build("belt", from.x + sx * i, from.z + sz * i, dir);
			if (error == null) built++; else last = error;
		}
		if (built == 0 && last != null) Say(last);
	}

	public void Act(string action)
	{
		if (colony.SelectedId is not int id) return;
		string error = null;
		switch (action)
		{
			case "upgrade": error = sim.Upgrade(id); break;
			case "rotate": sim.Rotate(id); break;
			case "pause": sim.TogglePause(id); break;
			case "dismantle": if (!sim.Demolish(id)) error = "The lighthouse cannot be dismantled"; else Select(null); break;
		}
		if (error != null) Say(error);
	}
}
