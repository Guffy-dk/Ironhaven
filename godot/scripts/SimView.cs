using Godot;
using System;
using System.Collections.Generic;

namespace Ironhaven;

// The bridge from ColonySim to the scene and the HUD (owner, 29 Nov 2026: "make it playable in Windows").
// The simulation runs at 60 ticks per second; models, belt tiles, cargo, hostiles and turret fire follow it and are
// drawn between ticks (positions glide from the last tick to the current one), and the HUD's ColonyView is filled from
// it every frame. Player input becomes simulation commands. --autoplay runs the scripted player (Playthrough) in real
// time and reports what it reached.
public partial class HarbourSlice
{
	ColonySim sim;
	readonly Dictionary<int, Node3D> simNodes = new();
	float simClock;
	bool dirByHand;                      // R was pressed for this tool: the storage snap keeps the player's facing
	int placeDir;                        // R turns the building being placed; 0 east, 1 south, 2 west, 3 north
	(int x, int z)? beltFrom;            // belt drag: the tile where the drag began
	string notice; float noticeUntil;    // a short message after a failed command
	readonly Queue<(float t, Dictionary<string, float> produced)> rateSamples = new();
	float simTime => sim == null ? 0 : sim.Time;
	int gameSpeed = 1; bool gamePaused;

	// Load game reloads the scene and builds the colony from the save instead of the starting layout.
	static string pendingLoad;
	// New game from the title (or Try again): the difficulty to start with after the scene reloads.
	static ColonySim.Difficulty? pendingNew; static bool pendingEndless;
	const string SavePath = "user://save.json", SettingsPath = "user://settings.cfg";
	static bool logged; public static string BuildInfo = "";
	// A crash file in user://logs beside Godot's own log, with the build line first (docs/BETA_TESTERS.md says where).
	public static void WriteCrash(string what)
	{
		try
		{
			string dir = ProjectSettings.GlobalizePath("user://logs"); System.IO.Directory.CreateDirectory(dir);
			System.IO.File.WriteAllText(System.IO.Path.Combine(dir, $"crash-{DateTime.Now:yyyyMMdd-HHmmss}.txt"), $"{BuildInfo}\n{DateTime.Now:O}\n\n{what}\n");
		}
		catch (Exception) { } // a crash report must never crash
	}	SaveSlots slots; bool autoSaves; float autosaveClock; long savedAt = -1;
	void RefreshSlots()
	{
		colony.Slots = slots.List(); colony.HasSave = colony.Slots.Exists(x => !x.TooNew);
		colony.RetryLabel = sim != null && slots.LatestCheckpoint(sim.Colony) is { } cp ? $"Retry from before swarm {cp.Wave + 1}" : null;
	}
	void WriteSlot(string name, string said)
	{
		try { KeepView(); slots.Write(name, sim.Save()); savedAt = sim.Tick; RefreshSlots(); Say(said); }
		catch (Exception e) { Say("Could not save the game: " + e.Message); }
	}
	// The camera goes into the save, so a loaded game opens where the player left it (hand test 3 Dec 2026).
	void KeepView() { if (camera != null && sim != null) sim.View = new[] { camera.Focus.X, camera.Focus.Z, camera.TargetZoom }; }
	void LoadSlot(string name)
	{
		var slot = colony.Slots.Find(x => x.Name == name);
		if (slot == null || slot.TooNew) { Say(slot == null ? "That save is gone" : slot.Line); Sfx("refuse"); return; }
		pendingLoad = slots.Read(name); colony.SlotsOpen = false; GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
	}
	// Unsaved progress (beta plan B3: confirm before quitting): more than half a minute played since the last save.
	public bool Unsaved => sim != null && !sim.Won && !sim.Lost && sim.Tick - Math.Max(savedAt, loadedAt) > 30 * ColonySim.TicksPerSecond;
	long loadedAt;
	// From the pause menu with unsaved progress, the first click asks (the button says so) and the second acts.
	bool Confirmed(string action)
	{
		if (!colony.MenuOpen || !Unsaved || colony.ConfirmSlot == action) { colony.ConfirmSlot = null; return true; }
		colony.ConfirmSlot = action; return false;
	}

	void BuildSim()
	{
		sim = new ColonySim();
		sim.Added += OnSimAdded; sim.Removed += OnSimRemoved; sim.Changed += b => { OnSimRemoved(b); OnSimAdded(b); };
		sim.Discovered += OnDiscovered;
		// A new launch shows the title over a fresh colony; New game and Try again start one at the chosen difficulty.
		// Review captures, benchmarks and the showcase keep the hero-test colony; other tooling starts a new game directly.
		var args = OS.GetCmdlineUserArgs();
		bool hero = Array.Exists(args, a => a.StartsWith("--capture") || a.StartsWith("--benchmark") || a == "--showcase");
		bool tooling = Array.Exists(args, a => a.StartsWith("--") && a != "--dusk");
		var asked = Array.Find(args, a => a.StartsWith("--difficulty="));
		if (pendingLoad != null) { sim.Load(pendingLoad); pendingLoad = null; loadedAt = sim.Tick; gamePaused = true; Say("Game loaded · paused, Space resumes"); }
		else if (pendingNew is { } level) { sim.StartNew(level, pendingEndless); pendingNew = null; pendingEndless = false; colony.Tutorial = pendingTutorial == true; pendingTutorial = null; }
		else if (hero) sim.SeedFromLayout();
		else if (tooling) sim.StartNew(asked != null ? Enum.Parse<ColonySim.Difficulty>(asked[13..], true) : ColonySim.Difficulty.Normal);
		else { sim.StartNew(ColonySim.Difficulty.Normal); colony.TitleOpen = true; colony.TitleStep = "main"; }
		// First steps show in games a player starts or loads (not in captures, benchmarks or the scripted player).
		colony.ShowGoals = !hero && !tooling;
		colony.Difficulty = sim.Rule.Name; colony.CountdownSpan = sim.Wave == 0 ? sim.Rule.Prep : sim.Rule.Interval;
		// Save slots (beta plan B3) in user://saves; the old single save becomes a slot. Captures, benchmarks and the scripted
		// player write no autosaves or checkpoints (the UI test still saves and loads by hand).
		// The UI test saves in its own folder: its save used to become the player's newest, and Continue opened it (3 Dec 2026).
		slots = new SaveSlots(ProjectSettings.GlobalizePath(Array.Exists(args, a => a is "--uitest" or "--uitest-display") ? "user://uitest-saves" : "user://saves"));
		string oldSave = ProjectSettings.GlobalizePath(SavePath);
		if (System.IO.File.Exists(oldSave)) slots.Adopt(oldSave, System.IO.File.GetLastWriteTime(oldSave));
		autoSaves = !hero && !tooling;
		RefreshSlots();
		// The top bar shows the real preview version (it said "0.1 PREVIEW" on 0.2.1).
		if (FileAccess.FileExists("res://preview-version.json") && Json.ParseString(FileAccess.GetFileAsString("res://preview-version.json")).AsGodotDictionary() is { } v && v.ContainsKey("version"))
			colony.Version = $"{v["version"]} PREVIEW";
		// Beta plan B9: the build id (written by the build script; "dev" when run from the editor) beside the version, and
		// one line in the log a tester can send, plus a crash file for anything thrown past the game.
		string commit = "dev", built = "";
		if (FileAccess.FileExists("res://build-id.json") && Json.ParseString(FileAccess.GetFileAsString("res://build-id.json")).AsGodotDictionary() is { } id && id.ContainsKey("commit"))
		{ commit = (string)id["commit"]; built = id.ContainsKey("built") ? (string)id["built"] : ""; }
		colony.Version += " · " + (commit.Length > 7 ? commit[..7] : commit).ToUpperInvariant();
		BuildInfo = $"Ironhaven {colony.Version} · build {commit} {built} · Godot {Engine.GetVersionInfo()["string"]} · {OS.GetName()} · {RenderingServer.GetVideoAdapterName()}";
		if (!logged) { logged = true; GD.Print(BuildInfo); AppDomain.CurrentDomain.UnhandledException += (_, e) => WriteCrash(e.ExceptionObject?.ToString()); }
		BuildCargo();
	}

	// Model yaw from the building's facing. Machines are authored with their outlet on +x (assemblers take plates in on
	// +z); warehouses, generators, lamps, walls and the lighthouse keep their authored front to the camera.
	// Stand-in models (known issue until each gets its own three-era model through the art gate): which existing model a
	// new building borrows. Used by the placed building and by the placement ghost.
	public static string StandIn(string kind) => kind switch
	{
		"researchOffice" => "circuitLab", "beacon" => "componentFactory", "kiln" => "smelter", "crusher" => "copperDrill",
		"rivetPress" => "assembler", "shellWorks" => "foundry", "accumulator" => "generator", "sorter" or "overflow" => "splitter",
		_ => kind,
	};
	static float YawFor(string kind, int dir) => StandIn(kind) switch
	{
		"assembler" => (1 - (dir + 2) % 4) * 90f,
		"warehouse" or "lighthouse" or "generator" or "coalGenerator" or "lamp" or "wall" or "turret" or "gunTurret" or "mortar" or "pulseTurret" => 0,
		_ => -90f * dir,
	};

	void OnSimAdded(ColonySim.Building b)
	{
		if (b.Kind.Role == ColonySim.Role.Hq) return; // the lighthouse model and its beam are built in BuildFactory
		HideClutter(b);
		Node3D node;
		// The Research office borrows the circuit assembler's model until its own three-era model is made (known stand-in).
		string model = b.Kind.Id is "lamp" or "searchlight" ? "nature-street_lamp_01" : $"{StandIn(b.Kind.Id)}-{Math.Min(b.Level * (b.Kind.Id == "beacon" ? 2 : 1), 11)}";
		if (b.Kind.Id == "bridge") { simNodes[b.Id] = BridgeNode(b); RefreshBridges(); return; }
		if (b.Kind.Id == "gate") node = GateNode(b);
		else if (b.Kind.Role == ColonySim.Role.Belt) node = BeltTile(b);
		else if (b.Kind.Role == ColonySim.Role.Trap) node = TrapNode(b);
		else if (b.Kind.Id == "searchlight") node = SearchlightNode(b, model);
		else if (b.Kind.Role == ColonySim.Role.Wall) { simNodes[b.Id] = WallNode(b); RejoinWalls(b.X, b.Z); return; }
		else if (!ResourceLoader.Exists($"res://assets/models/{model}.glb")) { GD.PushWarning($"no model {model}"); node = new Node3D(); AddChild(node); }
		else
		{
			node = Model(model, new Vector3(b.X, 0, b.Z), YawFor(b.Kind.Id, b.Dir), b.Kind.Id == "lamp" ? .55f : 1f);
			AttachEffects(node);
			if (b.Kind.Role == ColonySim.Role.Lamp)
				node.AddChild(new OmniLight3D { Position = new Vector3(0, 3.8f, 0), LightColor = new Color(1f, .72f, .42f), LightEnergy = dusk ? 2.2f : .5f, OmniRange = ColonySim.LampRadius(b) / .55f, ShadowEnabled = false });
		}
		simNodes[b.Id] = node;
	}

	// Content wave 1 presentation: a gate is a belt tile between two stone posts under a timber beam; traps are floor
	// pieces (spikes in a timber frame, a dark tar pool); a searchlight is a lamp post with a turning spot light.
	static StandardMaterial3D postMat, spikeMat, tarMat, frameMat;
	Node3D GateNode(ColonySim.Building b)
	{
		var node = BeltTile(b);
		postMat ??= new StandardMaterial3D { AlbedoColor = new Color(.42f, .4f, .37f), Roughness = .9f };
		frameMat ??= new StandardMaterial3D { AlbedoColor = new Color(.36f, .26f, .17f), Roughness = .85f };
		var (dx, dz) = ColonySim.Dirs[b.Dir]; var side = new Vector3(-dz, 0, dx);
		foreach (int s in new[] { -1, 1 })
			node.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.2f, 1.6f, .2f) }, MaterialOverride = postMat, Position = side * .46f * s + new Vector3(0, .8f, 0) });
		node.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(Mathf.Abs(side.X) * .9f + .12f, .14f, Mathf.Abs(side.Z) * .9f + .12f) }, MaterialOverride = frameMat, Position = new Vector3(0, 1.55f, 0) });
		return node;
	}
	Node3D TrapNode(ColonySim.Building b)
	{
		var node = new Node3D { Position = new Vector3(b.X, Height(b.X, b.Z), b.Z) }; AddChild(node);
		frameMat ??= new StandardMaterial3D { AlbedoColor = new Color(.36f, .26f, .17f), Roughness = .85f };
		if (b.Kind.Id == "tarTrap")
		{
			tarMat ??= new StandardMaterial3D { AlbedoColor = new Color(.05f, .045f, .04f), Roughness = .15f, Metallic = .1f };
			node.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .44f, BottomRadius = .46f, Height = .04f, RadialSegments = 18 }, MaterialOverride = tarMat, Position = new Vector3(0, .02f, 0) });
			return node;
		}
		spikeMat ??= new StandardMaterial3D { AlbedoColor = new Color(.35f, .34f, .33f), Metallic = .7f, Roughness = .45f };
		foreach (var (x, z, w, d) in new[] { (0f, -.45f, .95f, .08f), (0f, .45f, .95f, .08f), (-.45f, 0f, .08f, .95f), (.45f, 0f, .08f, .95f) })
			node.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(w, .1f, d) }, MaterialOverride = frameMat, Position = new Vector3(x, .05f, z) });
		var spike = new CylinderMesh { TopRadius = 0, BottomRadius = .045f, Height = .32f, RadialSegments = 6 };
		for (int i = 0; i < 9; i++) node.AddChild(new MeshInstance3D { Mesh = spike, MaterialOverride = spikeMat, Position = new Vector3(-.26f + i % 3 * .26f, .16f, -.26f + i / 3 * .26f) });
		return node;
	}
	readonly Dictionary<int, Node3D> searchPivots = new();
	Node3D SearchlightNode(ColonySim.Building b, string model)
	{
		var node = ResourceLoader.Exists($"res://assets/models/{model}.glb") ? Model(model, new Vector3(b.X, 0, b.Z), 0, .55f) : new Node3D();
		if (node.GetParent() == null) AddChild(node);
		var pivot = new Node3D { Position = new Vector3(0, 3.9f, 0) }; node.AddChild(pivot);
		pivot.AddChild(new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .2f, BottomRadius = .26f, Height = .45f, RadialSegments = 12 }, MaterialOverride = spikeMat ??= new StandardMaterial3D { AlbedoColor = new Color(.35f, .34f, .33f), Metallic = .7f, Roughness = .45f }, RotationDegrees = new Vector3(90, 0, 0) });
		pivot.AddChild(new SpotLight3D { LightColor = new Color(1f, .9f, .7f), LightEnergy = dusk ? 40f : 6f, SpotRange = ColonySim.SearchReach(b) / .55f, SpotAngle = 14, SpotAttenuation = .5f, ShadowEnabled = false, RotationDegrees = new Vector3(-14, 0, 0) });
		searchPivots[b.Id] = pivot;
		return node;
	}
	void DrawSearchlights()
	{
		foreach (var (id, pivot) in searchPivots)
			if (sim.Find(id) is { } b && GodotObject.IsInstanceValid(pivot))
				pivot.Rotation = new Vector3(0, Mathf.Atan2(-Mathf.Cos(b.Aim), -Mathf.Sin(b.Aim)), 0);
	}

	void OnSimRemoved(ColonySim.Building b)
	{
		searchPivots.Remove(b.Id);
		if (!simNodes.Remove(b.Id, out var node)) return;
		bits.RemoveAll(p => node.IsAncestorOf(p.steel)); furnaces.RemoveAll(p => node.IsAncestorOf(p.light));
		node.QueueFree();
		// The barricades beside a removed one close their runs (the sim has already freed its tile).
		if (b.Kind.Role == ColonySim.Role.Wall) RejoinWalls(b.X, b.Z);
		if (b.Kind.Id == "bridge") RefreshBridges(); // its partner (if any) is unpaired now
	}

	// Loose ore and outcrops lying where a building now stands are hidden, so nothing pokes through its floor.
	readonly List<(MultiMesh mm, Vector3[] at)> clutter = new();
	void Clutter(MultiMesh mm)
	{
		var at = new Vector3[mm.InstanceCount];
		for (int i = 0; i < at.Length; i++) at[i] = mm.GetInstanceTransform(i).Origin;
		clutter.Add((mm, at));
	}
	void HideClutter(ColonySim.Building b) => HideClutterAt(b.X, b.Z, b.Size / 2f + .3f);
	void HideClutterAt(float x, float z, float r)
	{
		foreach (var (mm, at) in clutter)
			for (int i = 0; i < at.Length; i++)
				if (Mathf.Abs(at[i].X - x) <= r && Mathf.Abs(at[i].Z - z) <= r) mm.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(Vector3.Zero), at[i]));
	}

	// ---------- belts and cargo ----------
	static BoxMesh beltRubber, beltRail, beltRoller; static PrismMesh beltArrow;
	static Material rubberMat; static StandardMaterial3D railMat, arrowMat;
	Node3D BeltTile(ColonySim.Building b)
	{
		beltRubber ??= new BoxMesh { Size = new Vector3(.62f, .06f, 1f) }; beltRail ??= new BoxMesh { Size = new Vector3(.08f, .18f, 1f) };
		beltRoller ??= new BoxMesh { Size = new Vector3(.9f, .1f, .1f) }; beltArrow ??= new PrismMesh { Size = new Vector3(.28f, .3f, .015f) };
		// The rubber's ribs move at the belt's own speed (shaders/belt.gdshader), so cargo rides the belt.
		rubberMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/belt.gdshader") };
		railMat ??= Surface("steel-plate", new Color(.45f, .5f, .52f), 1.5f);
		// Direction arrows on the belt (owner: v0.16-style arrows, readable but not large and white).
		arrowMat ??= new StandardMaterial3D { AlbedoColor = new Color(.62f, .55f, .4f), Roughness = .7f };
		var (dx, dz) = ColonySim.Dirs[b.Dir];
		var frame = new Node3D { Position = new Vector3(b.X, Height(b.X, b.Z) + .2f, b.Z), Rotation = new Vector3(0, Mathf.Atan2(dx, dz), 0) };
		AddChild(frame);
		if (b.CurveFrom >= 0 && b.Kind.Id == "belt") { CurveTile(frame, b); return frame; }
		var rubber = new MeshInstance3D { Mesh = beltRubber, MaterialOverride = rubberMat };
		rubber.SetInstanceShaderParameter("speed", ColonySim.BeltTilesPerSecond(b.Level));
		frame.AddChild(rubber);
		foreach (var s in new[] { -.36f, .36f }) frame.AddChild(new MeshInstance3D { Mesh = beltRail, MaterialOverride = railMat, Position = new Vector3(s, .02f, 0) });
		frame.AddChild(new MeshInstance3D { Mesh = beltRoller, MaterialOverride = railMat, Position = new Vector3(0, -.18f, 0) });
		frame.AddChild(new MeshInstance3D { Mesh = beltArrow, MaterialOverride = arrowMat, Position = new Vector3(0, .035f, -.3f), RotationDegrees = new Vector3(90, 0, 0) });
		return frame;
	}
	// A curve (a belt fed only from one side) is drawn as two half belts meeting in the middle of the tile: one from the
	// feeder's side to the centre, one from the centre to the front, with the frame closed round the outer corner.
	static BoxMesh halfRubber, halfRail, railStub, railLong;
	void CurveTile(Node3D frame, ColonySim.Building b)
	{
		halfRubber ??= new BoxMesh { Size = new Vector3(.62f, .06f, .5f) }; railLong ??= new BoxMesh { Size = new Vector3(.08f, .18f, .86f) };
		railStub ??= new BoxMesh { Size = new Vector3(.08f, .18f, .14f) };
		var (dx, dz) = ColonySim.Dirs[b.Dir]; var (sx, sz) = ColonySim.Dirs[b.CurveFrom];
		float sl = sx * dz - sz * dx; // the feeder's side in the frame: +1 local +X, -1 local -X
		float speed = ColonySim.BeltTilesPerSecond(b.Level);
		void Half(Vector3 at, float yaw) { var r = new MeshInstance3D { Mesh = halfRubber, MaterialOverride = rubberMat, Position = at, Rotation = new Vector3(0, yaw, 0) }; r.SetInstanceShaderParameter("speed", speed); frame.AddChild(r); }
		Half(new Vector3(0, 0, .25f), 0);                               // centre to front, ribs run forward
		Half(new Vector3(sl * .25f, 0, 0), -sl * Mathf.Pi / 2);          // feeder side to centre, ribs run inwards
		void Rail(Mesh m, Vector3 at, bool across) => frame.AddChild(new MeshInstance3D { Mesh = m, MaterialOverride = railMat, Position = at + new Vector3(0, .02f, 0), RotationDegrees = new Vector3(0, across ? 90 : 0, 0) });
		Rail(railLong, new Vector3(-sl * .36f, 0, .07f), false);         // outer side, round to the back
		Rail(railLong, new Vector3(sl * .07f, 0, -.36f), true);          // the back, closed
		Rail(railStub, new Vector3(sl * .36f, 0, .43f), false);          // inner corner posts
		Rail(railStub, new Vector3(sl * .43f, 0, .36f), true);
		frame.AddChild(new MeshInstance3D { Mesh = beltRoller, MaterialOverride = railMat, Position = new Vector3(0, -.18f, 0) });
		frame.AddChild(new MeshInstance3D { Mesh = beltArrow, MaterialOverride = arrowMat, Position = new Vector3(0, .035f, .22f), RotationDegrees = new Vector3(90, 0, 0) });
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
		StandardMaterial3D Metal(Color c, float rough = .4f, float metal = .75f) => new() { AlbedoColor = c, Metallic = metal, Roughness = rough };
		// Ores on the belts are the same broken rock that lies in their fields.
		cargo["ore"] = Make(OreLumpMesh(1), IronOre());
		cargo["copperOre"] = Make(OreLumpMesh(2), cargoLumps.copper ?? (Material)IronOre());
		cargo["coal"] = Make(OreLumpMesh(3), cargoLumps.coal ?? (Material)IronOre());
		cargo["wood"] = Make(new CylinderMesh { TopRadius = .08f, BottomRadius = .08f, Height = .5f, RadialSegments = 8 }, Surface("timber", new Color(.55f, .45f, .35f), 2f));
		// Bright rolled steel: the textured dark plate vanished against the black rubber (hand play 3 Dec 2026).
		cargo["plate"] = Make(new BoxMesh { Size = new Vector3(.34f, .06f, .34f) }, Metal(new Color(.82f, .84f, .86f), .32f, .55f));
		cargo["copper"] = Make(new BoxMesh { Size = new Vector3(.34f, .08f, .2f) }, Metal(new Color(.72f, .4f, .24f), .35f, .9f));
		cargo["gear"] = Make(new CylinderMesh { TopRadius = .17f, BottomRadius = .17f, Height = .07f, RadialSegments = 10 }, Metal(new Color(.6f, .58f, .54f), .35f, .7f));
		cargo["steel"] = Make(new BoxMesh { Size = new Vector3(.4f, .12f, .2f) }, Metal(new Color(.5f, .54f, .6f), .3f, .7f));
		cargo["circuit"] = Make(new BoxMesh { Size = new Vector3(.3f, .04f, .22f) }, new StandardMaterial3D { AlbedoColor = new Color(.22f, .5f, .28f), Roughness = .5f });
		cargo["module"] = Make(new BoxMesh { Size = new Vector3(.3f, .2f, .3f) }, Metal(new Color(.42f, .4f, .32f), .45f, .6f));
		cargo["crushedOre"] = Make(OreLumpMesh(1), IronOre());
		cargo["charcoal"] = Make(new BoxMesh { Size = new Vector3(.3f, .12f, .16f) }, new StandardMaterial3D { AlbedoColor = new Color(.08f, .075f, .07f), Roughness = .95f });
		cargo["rivet"] = Make(new CylinderMesh { TopRadius = .07f, BottomRadius = .07f, Height = .22f, RadialSegments = 8 }, Metal(new Color(.45f, .44f, .42f), .35f, .85f));
		cargo["shell"] = Make(new CylinderMesh { TopRadius = .06f, BottomRadius = .11f, Height = .4f, RadialSegments = 10 }, Metal(new Color(.62f, .48f, .24f), .3f, .9f));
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
				var basis = c.Item is "ore" or "copperOre" or "coal" ? new Basis(Vector3.Up, (x + z) * 2.1f).Scaled(Vector3.One * .46f)
					: c.Item == "crushedOre" ? new Basis(Vector3.Up, (x + z) * 2.1f).Scaled(Vector3.One * .28f)
					: c.Item == "wood" ? new Basis(Vector3.Forward, Mathf.Pi / 2) : Basis.Identity;
				// On a bridge the cargo rides the ramps and the deck (level with the on-ramp's ground across the span).
				float y = b.Kind.Id == "bridge" ? Height(b.X, b.Z) + .3f + BridgeLift(b, c) : Height(x, z) + .3f;
				mm.SetInstanceTransform(i, new Transform3D(basis, new Vector3(x, y, z)));
				counts[c.Item] = i + 1;
			}
		}
		foreach (var (item, mm) in cargo) mm.VisibleInstanceCount = counts.GetValueOrDefault(item);
	}

	// ---------- hostiles, turret fire and the beam ----------
	readonly Dictionary<int, (Node3D node, AnimationPlayer rig, float top)> hostileNodes = new();
	// Every species is a rigged, whole model now (scripts/blender/rig_*.py); the Drowned is 0.95 m tall at scale 1.
	static readonly Dictionary<string, float> SpeciesScale = new() { ["runner"] = 1f, ["guard"] = 1f, ["walker"] = 1.6f, ["drowned"] = 1.5f, ["spitter"] = .9f };
	// The Fog Spitter borrows the guard's rig under a mist-green sheen (stand-in until its own model); elites carry a
	// coloured sheen by mutator and stand a little larger; the boss walker is huge.
	static string CreatureModel(string species) => species == "spitter" ? "guard" : species;
	static readonly Dictionary<string, Color> Sheen = new()
	{
		["spitter"] = new Color(.45f, .85f, .55f, .35f), ["armoured"] = new Color(.55f, .65f, .8f, .4f), ["swift"] = new Color(1f, .85f, .3f, .35f),
		["regenerating"] = new Color(.3f, 1f, .45f, .35f), ["splitting"] = new Color(1f, .35f, .3f, .35f), ["boss"] = new Color(.8f, .2f, .15f, .3f),
	};
	// A glow at the silhouette's edge (fresnel), so the model's own detail stays readable under it (B8 review: a flat
	// alpha overlay turned the Boss walker into a red mannequin).
	static Shader sheenShader;
	static readonly Dictionary<Color, ShaderMaterial> sheenMats = new();
	static ShaderMaterial SheenOf(Color c)
	{
		if (sheenMats.TryGetValue(c, out var m)) return m;
		sheenShader ??= new Shader { Code = @"shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_back;
uniform vec4 tint : source_color;
void fragment() {
	float rim = pow(1.0 - clamp(dot(NORMAL, VIEW), 0.0, 1.0), 2.5);
	ALBEDO = tint.rgb * rim * tint.a * 2.5;
}
" };
		m = new ShaderMaterial { Shader = sheenShader }; m.SetShaderParameter("tint", c);
		return sheenMats[c] = m;
	}
	void DrawHostiles(float alpha)
	{
		var seen = new HashSet<int>();
		int created = 0;
		foreach (var h in sim.Hostiles)
		{
			seen.Add(h.Id);
			if (!hostileNodes.TryGetValue(h.Id, out var v))
			{
				// A landing swarm is spread over a few frames (run 3: 14-88 rigged models in one frame dropped to 13 fps).
				if (++created > 8) continue;
				float grow = h.Elite == "boss" ? 2.4f : h.Elite != null ? 1.25f : 1f;
				var node = Model($"creature-{CreatureModel(h.Species)}", new Vector3(h.X, 0, h.Z), 0, SpeciesScale.GetValueOrDefault(h.Species, 1f) * grow);
				v = (node, RigOf(node), SpeciesTop.GetValueOrDefault(h.Species, 1f) * grow); hostileNodes[h.Id] = v;
				if (Sheen.TryGetValue(h.Elite ?? h.Species, out var tint))
					foreach (var m in node.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)m).MaterialOverlay = SheenOf(tint);
				// In a big swarm only the first few cast shadows (each skinned shadow is drawn again per cascade).
				if (hostileNodes.Count > 30) foreach (var m in node.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)m).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
			}
			float x = Mathf.Lerp(h.PrevX, h.X, alpha), z = Mathf.Lerp(h.PrevZ, h.Z, alpha), dx = h.X - h.PrevX, dz = h.Z - h.PrevZ;
			float step = Mathf.Sqrt(dx * dx + dz * dz) * ColonySim.TicksPerSecond; // tiles per second
			v.node.Position = new Vector3(x, Height(x, z) + (v.rig == null && !h.Attacking ? Mathf.Abs(Mathf.Sin(simTime * 7 + h.Id)) * .06f : 0), z);
			if (step > .01f) v.node.Rotation = new Vector3(0, Mathf.Atan2(dx, dz), 0);
			else if (sim.Find(h.TargetId) is { } t) v.node.Rotation = new Vector3(0, Mathf.Atan2(t.X - x, t.Z - z), 0);
			if (v.rig != null)
			{
				// A fresh hit flinches a walking hostile; an attacking one keeps striking (its blows are what you watch).
				bool flinch = !h.Attacking && flinchUntil.TryGetValue(h.Id, out var until) && until > simTime;
				string want = h.Attacking ? "attack" : flinch ? "hit" : "walk";
				bool hitPlaying = v.rig.CurrentAnimation == "hit" && v.rig.IsPlaying();
				if (v.rig.CurrentAnimation != want && !(hitPlaying && want == "walk") && v.rig.HasAnimation(want)) v.rig.Play(want, want == "hit" ? .05f : .15f);
				// The walk cycle covers .9 tiles, so feet keep pace with the ground; the other actions play at the game's speed.
				v.rig.SpeedScale = v.rig.CurrentAnimation == "walk" ? Mathf.Max(step, .2f) / .9f * (float)v.rig.GetAnimation("walk").Length : gameSpeed;
			}
			HostileBar(h, v.node, v.top);
		}
		var gone = new List<int>(); foreach (var id in hostileNodes.Keys) if (!seen.Contains(id)) gone.Add(id);
		foreach (var id in gone) { var v = hostileNodes[id]; hostileNodes.Remove(id); HostileGone(id, v.node, v.rig); }
		DrawHostileMarkers();
	}

	// Phase 0 (2 Dec 2026): in fight frames the hostiles were hidden under tree crowns and behind barricades; only damage
	// numbers showed where the fight was. Every hostile now carries a small red chevron above it, drawn through trees and
	// walls (no depth test) and sized to the zoom so a swarm still reads from the overview. One multimesh, one draw call.
	MultiMeshInstance3D hostileMarkers;
	void DrawHostileMarkers()
	{
		if (hostileMarkers == null)
		{
			var img = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8);
			for (int x = 0; x < 32; x++) for (int y = 0; y < 32; y++)
			{
				// A down-pointing chevron: inside the triangle, outside a smaller one, with a dark rim.
				float u = Mathf.Abs(x - 15.5f) / 15.5f, v = y / 31f;
				bool outer = u <= 1 - v, inner = u <= .55f - v && v < .45f;
				bool rim = outer && (u > 1 - v - .12f || (u > .55f - v - .12f && v < .5f && !inner));
				img.SetPixel(x, y, !outer || inner ? new Color(0, 0, 0, 0) : rim ? new Color(.08f, .02f, .02f, .9f) : new Color(1, 1, 1, 1));
			}
			var mat = new StandardMaterial3D
			{
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
				BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoColor = Hud.Danger,
				AlbedoTexture = ImageTexture.CreateFromImage(img), RenderPriority = 8,
			};
			hostileMarkers = new MultiMeshInstance3D
			{
				Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = false, Mesh = new QuadMesh { Size = new Vector2(1, 1), Material = mat } },
				CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Name = "HostileMarkers",
			};
			AddChild(hostileMarkers);
		}
		var mm = hostileMarkers.Multimesh;
		if (mm.InstanceCount < hostileNodes.Count) mm.InstanceCount = Mathf.Max(64, hostileNodes.Count * 2);
		float size = Mathf.Clamp(camera.Zoom * .05f, .6f, 4f);
		int i = 0;
		foreach (var (id, v) in hostileNodes)
		{
			var at = v.node.Position + new Vector3(0, v.top + .45f + size * .6f, 0);
			mm.SetInstanceTransform(i, new Transform3D(Basis.Identity.Scaled(new Vector3(size, size, size)), at));
			i++;
		}
		mm.VisibleInstanceCount = i;
	}

	// Turrets turn to their target, and each shot draws a short-lived tracer (presentation only).
	readonly List<MeshInstance3D> tracers = new();
	static StandardMaterial3D tracerMat;
	void DrawFire()
	{
		tracerMat ??= new StandardMaterial3D { AlbedoColor = new Color(1f, .85f, .5f), EmissionEnabled = true, Emission = new Color(1f, .7f, .35f), EmissionEnergyMultiplier = 3, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
		int used = 0;
		foreach (var b in sim.Buildings)
		{
			if (b.Kind.Role != ColonySim.Role.Turret || b.TargetId == 0) continue;
			var h = sim.Hostiles.Find(o => o.Id == b.TargetId); if (h == null) continue;
			if (simNodes.TryGetValue(b.Id, out var node) && node is { } n) n.Rotation = new Vector3(0, Mathf.Atan2(-(h.Z - b.Z), h.X - b.X), 0);
			if (b.Recoil <= 0) continue;
			if (used == tracers.Count) { var t = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(.05f, .05f, 1f) }, MaterialOverride = tracerMat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(t); tracers.Add(t); }
			var tr = tracers[used++];
			// A short streak flying from the barrel to the target over the shot's flash (a full-length line read as a rope).
			var from = new Vector3(b.X, Height(b.X, b.Z) + .9f, b.Z); var to = new Vector3(h.X, Height(h.X, h.Z) + .3f, h.Z);
			float flight = 1 - b.Recoil / .08f, length = Mathf.Min(1.2f, from.DistanceTo(to));
			tr.Visible = true; tr.Position = from.Lerp(to, Mathf.Clamp(flight, .1f, .9f)); tr.Scale = new Vector3(1, 1, length);
			if (!tr.Position.IsEqualApprox(to)) tr.LookAt(to, Vector3.Up);
		}
		for (int i = used; i < tracers.Count; i++) tracers[i].Visible = false;
	}

	// ---------- the step, from _Process ----------
	void StepSim(float dt)
	{
		if (sim == null) return;
		if (camera != null) camera.Hold = colony.Blocking;
		if (!gamePaused && !colony.Blocking) simClock += Mathf.Min(dt, .25f) * gameSpeed; // a long hitch does not run seconds of simulation in one frame
		while (simClock >= ColonySim.Step)
		{
			sim.Advance(); simClock -= ColonySim.Step; TakeCombatEvents();
			if (sim.CheckpointWanted) { sim.CheckpointWanted = false; if (autoSaves) { KeepView(); slots.Checkpoint(sim.Wave, sim.Save()); RefreshSlots(); } }
			if (sim.Tick % ColonySim.TicksPerSecond == 0) autoplay?.Tick();
		}
		// Autosave every few minutes of play (beta plan B3), one slot overwritten each time.
		if (autoSaves && !gamePaused && !colony.Blocking && !sim.Won && !sim.Lost && colony.AutosaveMinutes > 0 && (autosaveClock += dt) >= colony.AutosaveMinutes * 60)
		{ autosaveClock = 0; KeepView(); slots.Write(SaveSlots.Auto, sim.Save()); RefreshSlots(); }
		float alpha = simClock / ColonySim.Step;
		RenderingServer.GlobalShaderParameterSet("belt_time", simTime + alpha * ColonySim.Step);
		DrawCargo(alpha); DrawHostiles(alpha); DrawFire(); DrawSearchlights(); DrawCombat(gamePaused || colony.Blocking ? 0 : dt); UpdatePorts();
		if (beamPivot != null) beamPivot.Rotation = new Vector3(0, Mathf.Atan2(-Mathf.Cos(sim.BeamHeading), -Mathf.Sin(sim.BeamHeading)), 0);
		FillView();
	}

	static readonly Dictionary<string, string> ItemNames = new()
	{
		["ore"] = "IRON ORE", ["copperOre"] = "COPPER ORE", ["coal"] = "COAL", ["wood"] = "WOOD", ["plate"] = "IRON PLATE", ["copper"] = "COPPER",
		["gear"] = "GEAR", ["steel"] = "STEEL", ["circuit"] = "CIRCUIT", ["module"] = "COMPONENT",
		["crushedOre"] = "CRUSHED ORE", ["charcoal"] = "CHARCOAL", ["rivet"] = "RIVET", ["shell"] = "SHELL",
		[ColonySim.Research1] = "SURVEY NOTE", [ColonySim.Research2] = "ENGINEERING DRAWING", [ColonySim.Research3] = "HARBOUR CHART",
	};
	static readonly Dictionary<string, string> StockNames = new()
	{
		["wood"] = "WOOD", ["plate"] = "IRON PLATES", ["gear"] = "GEARS", ["copper"] = "COPPER", ["steel"] = "STEEL", ["circuit"] = "CIRCUITS", ["module"] = "COMPONENTS", ["coal"] = "COAL",
		["charcoal"] = "CHARCOAL", ["rivet"] = "RIVETS", ["shell"] = "SHELLS",
	};

	// Fill the HUD's ColonyView from the simulation (belts are left out: a badge per belt tile would bury the map).
	int goalsMet = -1;
	void FillView()
	{
		// Delivered per minute, over the last minute (or since the start).
		if (rateSamples.Count == 0 || simTime - rateSamples.ToArray()[^1].t >= 1f) rateSamples.Enqueue((simTime, new Dictionary<string, float>(sim.Produced)));
		while (rateSamples.Count > 61) rateSamples.Dequeue();
		var (t0, then) = rateSamples.Peek(); float span = Mathf.Max(simTime - t0, 1f);
		colony.Resources.Clear();
		foreach (var id in ColonySim.Stored)
			colony.Resources.Add(new(id, StockNames[id], sim.Stock[id], Mathf.RoundToInt((sim.Produced.GetValueOrDefault(id) - then.GetValueOrDefault(id)) * 60f / span)));
		int most = 0; foreach (var s in ColonySim.Stored) most = Math.Max(most, sim.Stock[s]);
		colony.StorageUsed = most; colony.StorageCapacity = sim.Capacity; // the fullest resource against the per-resource capacity
		colony.PowerGenerated = Mathf.RoundToInt(sim.PowerSupply); colony.PowerLoad = Mathf.RoundToInt(sim.PowerLoad);
		colony.Threat = sim.Hostiles.Count > 0 ? sim.SwarmLevel : MathF.Floor(sim.Threat + MathF.Max(0, sim.Countdown) / 60f / ColonySim.ThreatMinutes);
		colony.Wave = sim.Wave; colony.Attacking = sim.Hostiles.Count > 0; colony.HostilesRemaining = sim.Hostiles.Count;
		colony.SwarmType = colony.Attacking ? sim.SwarmType : sim.NextType;
		sim.TrainingWait = colony.Tutorial; colony.SwarmWaits = sim.FirstSwarmWaits;
		colony.Elites = 0; foreach (var h in sim.Hostiles) if (h.Elite != null) colony.Elites++;
		colony.PowerStored = 0; colony.PowerStoreCapacity = 0;
		foreach (var b in sim.Buildings) if (b.Kind.Id == "accumulator") { colony.PowerStored += (int)b.Fuel; colony.PowerStoreCapacity += (int)ColonySim.AccumulatorCapacity(b); }
		colony.BeamHeading = sim.BeamHeading; colony.BeamReach = sim.NightSwarm ? ColonySim.BeamReach / 2 : ColonySim.BeamReach;
		if (sim.Tick % 15 == 0 || colony.SwarmMix == "") colony.SwarmMix = SwarmMixText(); // also at once after a load (paused, the list stood empty)
		colony.Countdown = Mathf.Max(0, sim.Countdown); colony.CountdownSpan = sim.Wave == 0 ? ColonySim.PrepSeconds : ColonySim.IntervalSeconds;
		colony.SwarmSide = ColonySim.Sides[colony.Attacking ? sim.WaveSide : sim.SwarmSide];
		colony.Hostiles.Clear(); foreach (var h in sim.Hostiles) colony.Hostiles.Add((h.X, h.Z));
		(colony.LandingX, colony.LandingZ) = MapMath.Landing(ColonySim.SideBearing[colony.Attacking ? sim.WaveSide : sim.SwarmSide]);
		colony.Day = 1 + (int)(simTime / 600); colony.Paused = gamePaused || colony.Blocking; colony.Speed = gameSpeed; colony.AutoLight = sim.BeamAuto;
		colony.Banner = sim.Won ? "THE GREAT BEACON IS LIT · VICTORY" : sim.Lost ? "THE LIGHTHOUSE HAS FALLEN" : null;
		colony.GameOver = sim.Won || sim.Lost; colony.GameWon = sim.Won; colony.Endless = sim.Endless;
		UpdateDiagnostics();
		UpdateResearchView();
		UpdateGroup();
		var (goal, met) = Objectives.Progress(sim);
		if (goalsMet >= 0 && met > goalsMet) Sfx("goal"); // a goal met chimes (not on load)
		goalsMet = met; bool first = goal < 0 ? false : Objectives.IsFirstStep(goal);
		// Two chapters: the first steps (the tutorial), then the harbour goals, each counted on its own.
		colony.GoalChapter = first ? "FIRST STEPS" : "HARBOUR GOALS";
		colony.GoalCount = first ? Objectives.FirstSteps : Objectives.Goals.Count - Objectives.FirstSteps;
		colony.GoalDone = first ? Math.Min(met, Objectives.FirstSteps) : Math.Max(0, met - Objectives.FirstSteps); colony.GoalIndex = goal;
		colony.GoalTitle = goal < 0 ? null : Objectives.Goals[goal].Title; colony.GoalHint = goal < 0 ? null : Objectives.Goals[goal].Hint;
		colony.Locked.Clear();
		foreach (var cards in BuildCatalog.Cards.Values) foreach (var card in cards) if (sim.Locked(card.Type) is string why) colony.Locked[card.Type] = why;
		colony.Packed = new(sim.Packed);
		colony.LockKey = string.Join(",", colony.Locked.Keys) + "|" + string.Join(",", sim.Packed); // a packed count change redraws the cards too
		UpdateTutorial(goal);
		var played = TimeSpan.FromSeconds(sim.Time);
		string clock = $"{(int)played.TotalHours}:{played.Minutes:00}:{played.Seconds:00}";
		colony.Summary = sim.Won ? $"{sim.Rule.Name} · the Great Beacon lit after {sim.Wave} swarms · {clock}"
			: sim.Endless ? $"{sim.Rule.Name} · endless · the lighthouse fell during swarm {sim.Wave} (threat {sim.SwarmLevel}) · {clock}"
			: $"{sim.Rule.Name} · the lighthouse fell during swarm {sim.Wave} (threat {sim.SwarmLevel}) · {clock}";
		colony.CountdownSpan = sim.Wave == 0 ? sim.Rule.Prep : sim.Rule.Interval;
		int? selected = colony.SelectedId;
		colony.Buildings.Clear();
		foreach (var b in sim.Buildings) if (b.Kind.Role != ColonySim.Role.Belt || b.Kind.Id == "gate") colony.Buildings.Add(ViewOf(b));
		if (selected is int id2 && !colony.Buildings.Exists(v => v.Id == id2)) Select(null);
		if (notice != null && Time.GetTicksMsec() / 1000f > noticeUntil) notice = null; // real seconds: a paused game kept "Game loaded" up for good
		colony.Notice = notice;
	}

	ColonyView.Building ViewOf(ColonySim.Building b)
	{
		var k = b.Kind; var r = k.Id == "researchOffice" ? (sim.RecipesOf(b) is { Length: > 0 } now ? now[0] : k.Recipes[0]) : b.Current ?? (k.Recipes != null ? k.Recipes[0] : null);
		string era = b.Level <= 4 ? "Timber and stone · c. 1905" : b.Level <= 8 ? "Brick and riveted steel · c. 1925" : "Concrete and steel · c. 1945";
		var view = new ColonyView.Building(b.Id, k.Id, k.Name, k.Icon, b.X, b.Z, k.Size, b.Level, k.MaxLevel, "", RecipeText(b), Mathf.RoundToInt(b.Hp), Mathf.RoundToInt(ColonySim.MaxHp(b)), b.Level < k.MaxLevel ? ColonySim.UpgradeCost(b) : null)
		{
			Era = era, Rotates = k.Role is ColonySim.Role.Extractor or ColonySim.Role.Machine or ColonySim.Role.Splitter || k.Id is "gate" or "searchlight",
			Condition = b.Paused ? ColonyView.State.Paused : StateOf(b), Why = sim.Diagnose(b),
		};
		if (r == null)
			return k.Role switch
			{
				ColonySim.Role.Storage => view with { Recipe = $"Every resource can hold {sim.Capacity}; this warehouse adds {200 + (b.Level - 1) * 30}.", Benefit = $"Capacity +{200 + (b.Level - 1) * 30} → +{200 + b.Level * 30} per resource" },
				ColonySim.Role.Generator when k.Id == "accumulator" => view with { Recipe = $"Stores {b.Fuel:0} of {ColonySim.AccumulatorCapacity(b):0} power-seconds: it charges from spare power and gives up to {ColonySim.AccumulatorRate(b):0} power when the load is more than the supply.", Benefit = $"Rate {ColonySim.AccumulatorRate(b):0} → {k.Supply * (1 + .3f * b.Level):0} · store +25 %", Condition = b.Working ? ColonyView.State.Running : ColonyView.State.Waiting },
				ColonySim.Role.Generator => view with { Recipe = $"Burns 1 {k.Fuel} from storage every {k.FuelSeconds / (1 + .12f * (b.Level - 1)):0.0} s for {k.Supply * (1 + .3f * (b.Level - 1)):0} power", Benefit = $"Power {k.Supply * (1 + .3f * (b.Level - 1)):0} → {k.Supply * (1 + .3f * b.Level):0}", Condition = b.Working ? ColonyView.State.Running : ColonyView.State.Waiting },
				ColonySim.Role.Turret => view with { Recipe = WeaponText(b), Benefit = $"Damage +10 %, range +0.1, faster fire" },
				ColonySim.Role.Lamp when k.Id == "searchlight" => view with { Recipe = $"A cone {ColonySim.SearchReach(b):0} tiles long that turns to follow the nearest hostile; what it lights slows to {LightRules.LitSpeed:P0} and is seen further.", Benefit = $"Reach {ColonySim.SearchReach(b):0} → {ColonySim.SearchReach(b) + 1:0} tiles", Condition = sim.PowerFactor > .5f ? ColonyView.State.Running : ColonyView.State.NoPower },
				ColonySim.Role.Lamp => view with { Recipe = $"Lights {ColonySim.LampRadius(b):0.0} tiles: hostiles in the light slow to {LightRules.LitSpeed:P0}", Benefit = $"Light radius {ColonySim.LampRadius(b):0.0} → {ColonySim.LampRadius(b) + .5f:0.0}", Condition = sim.PowerFactor > .5f ? ColonyView.State.Running : ColonyView.State.NoPower },
				ColonySim.Role.Wall => view with { Recipe = "Stops hostiles until it is broken", Benefit = "Health +25 %" },
				ColonySim.Role.Splitter when k.Id == "sorter" => view with { Recipe = $"Sends {(b.Filter == null ? "the first item it sees" : ItemNames.GetValueOrDefault(b.Filter, b.Filter).ToLowerInvariant())} straight on and everything else to its left and right. F or the Sort button picks the item.", Benefit = "Health +25 %", Filter = b.Filter == null ? "first seen" : ItemNames.GetValueOrDefault(b.Filter, b.Filter) },
				ColonySim.Role.Splitter when k.Id == "overflow" => view with { Recipe = "Sends items straight on while there is room; to its left and right only when the way ahead is full", Benefit = "Health +25 %" },
				ColonySim.Role.Splitter => view with { Recipe = "Sends items in turn to its front, left and right", Benefit = "Health +25 %" },
				ColonySim.Role.Trap => view with { Recipe = k.Id == "tarTrap" ? $"Slows each hostile that steps in for {3 + .5f * (b.Level - 1):0.0} s · {b.Shots} uses left, then it is gone" : $"Hurts each hostile that steps in for {60 * (1 + .25f * (b.Level - 1)):0} · {b.Shots} uses left, then it is gone", Benefit = "Stronger, and re-armed" },
				ColonySim.Role.Belt when k.Id == "gate" => view with { Recipe = "Belt items ride through it; hostiles must break it like a barricade", Benefit = "Health +25 %, faster belt" },
				ColonySim.Role.Belt => view,
				ColonySim.Role.Project => view with { Recipe = $"The campaign's goal: stage {b.Level} of {ColonySim.BeaconStages}. Swarms make for it first; raising the last stage wins.", Benefit = b.Level + 1 >= ColonySim.BeaconStages ? "The last stage: victory" : $"Stage {b.Level + 1} of {ColonySim.BeaconStages}" },
				_ => view with { Recipe = $"Main store and power ({sim.PowerSupply:0} supply / {sim.PowerLoad:0} load). The beam slows what it lights.", Benefit = $"Power {18 + (b.Level - 1) * 3} → {18 + b.Level * 3} · capacity +30" },
			};
		float speed = ColonySim.Speed(k, b.Level), next = ColonySim.Speed(k, b.Level + 1);
		var inputs = Array.ConvertAll(r.Inputs, i => new ColonyView.Ingredient(i.Item, i.Count, b.Held.GetValueOrDefault(i.Item)));
		string unit = ItemNames.GetValueOrDefault(r.Output, r.Output).ToLowerInvariant() + "s";
		return view with
		{
			Inputs = inputs, Output = new(r.Output, r.OutputCount), Seconds = r.Seconds, Speed = speed * (k.Power > 0 ? sim.PowerFactor : 1) * (ColonySim.IsSawmill(k) ? MathF.Sqrt(b.Trees / 6f) : 1), Cycle = b.Progress,
			Benefit = $"Speed {speed:0.00}× → {next:0.00}×  ·  {60 / r.Seconds * speed * r.OutputCount:0} → {60 / r.Seconds * next * r.OutputCount:0} {unit} / min",
		};
	}

	static string WeaponText(ColonySim.Building b)
	{
		var w = ColonySim.WeaponAt(b);
		string ammo = b.Kind.Id == "mortar" ? $" · 1 shell = 10 shots (first), 1 gear = {w.ShotsPerGear}" : w.ShotsPerGear > 0 ? $" · 1 gear = {w.ShotsPerGear} shots" : " · no ammunition needed";
		return $"{w.Damage:0} damage every {w.Interval:0.00} s · range {w.Range:0.0}{(w.Splash > 0 ? $" · splash {w.Splash:0.0}" : "")}{ammo}";
	}

	// Diagnostics (beta plan B6). Rates: totals made and used, sampled once a second of game time; the report shows the
	// change over the last minute (or over what has been played, scaled to a minute, early on).
	readonly List<(long Tick, Dictionary<string, float> Made, Dictionary<string, int> Used)> reportSamples = new();
	// ---------- research (owner-approved design, 2 Dec 2026) ----------
	readonly List<(float Time, float Made)> researchSamples = new();
	void UpdateResearchView()
	{
		if (researchSamples.Count == 0 || sim.Time - researchSamples[^1].Time >= 1) { researchSamples.Add((sim.Time, sim.ResearchMade)); if (researchSamples.Count > 61) researchSamples.RemoveAt(0); }
		if (!colony.ResearchOpen && colony.Techs.Count > 0) return;
		colony.Techs.Clear();
		int offices = sim.Buildings.FindAll(b => b.Kind.Id == "researchOffice").Count;
		foreach (var t in ColonySim.Techs)
		{
			int q = sim.ResearchQueue.IndexOf(t.Id);
			bool reachable = Array.TrueForAll(t.Needs, n => sim.Has(n) || sim.ResearchQueue.Contains(n));
			string state = sim.Researched.Contains(t.Id) || !sim.ResearchRules ? "done" : q == 0 ? "active" : q > 0 ? "queued" + (q + 1) : reachable ? "open" : "locked";
			string needs = string.Join(", ", Array.ConvertAll(Array.FindAll(t.Needs, n => !sim.Has(n)), n => ColonySim.TechById[n].Name));
			colony.Techs.Add(new(t.Id, t.Name, t.Tier, t.Cost, q == 0 ? sim.ResearchPoints : 0, t.Gives, needs, state, ResearchPrice(t)));
		}
		float span = researchSamples.Count > 1 ? researchSamples[^1].Time - researchSamples[0].Time : 0;
		float perMinute = span > 5 ? (researchSamples[^1].Made - researchSamples[0].Made) / span * 60 : 0;
		if (sim.Researching is string id)
		{
			var t = ColonySim.TechById[id]; float left = t.Cost - sim.ResearchPoints;
			string eta = perMinute > .1f ? $"about {Math.Ceiling(left / perMinute)} min left" : offices == 0 ? "build a Research office (Z → 0)" : span <= 5 ? (gamePaused ? "paused" : "measuring the pace") : "the offices are waiting for " + new[] { "", "plates and gears", "steel and circuits", "components and steel" }[t.Tier] + $" (storage needs more than {ColonySim.ResearchReserve})";
			colony.ResearchLine = $"Researching {t.Name}: {(int)sim.ResearchPoints} of {t.Cost} points · {eta}";
		}
		else colony.ResearchLine = offices == 0 ? "Build a Research office (Z → 0) anywhere, then pick a research. Research is paid from storage." : "Nothing queued: click a research to start it.";
		colony.ResearchRate = $"{offices} office{(offices == 1 ? "" : "s")} · {perMinute:0.#} points a minute · paid from storage, per point: tier I 2 plates + 1 gear, II 1 steel + 1 circuit, III 1 component + 2 steel · T closes";
	}
	// What a research takes from storage in all (points × its tier's goods per point), shown on its button.
	static string ResearchPrice(ColonySim.Tech t)
	{
		var r = ColonySim.Kinds["researchOffice"].Recipes[t.Tier - 1];
		return string.Join(" + ", Array.ConvertAll(r.Inputs, i => $"{i.Count * t.Cost} {ColonySim.Words(i.Item)}"));
	}
	void OnDiscovered(ColonySim.Tech t)
	{
		Sfx("goal");
		if (t.Id.StartsWith("era")) { Say(t.Id == "era2" ? "A new era: the colony builds in brick and riveted iron. Upgrades go on to level 8" : "A new era: concrete and steel. Upgrades go on to level 11"); Sfx("horn", .7f); }
		else Say($"Research done: {t.Name} · {t.Gives}");
		GD.Print($"Research done: {t.Id} at {sim.Time:0} s");
	}

	void UpdateDiagnostics()
	{
		colony.AmmoOut = 0;
		foreach (var t in sim.Buildings) if (t.Kind.Weapon is { ShotsPerGear: > 0 } && t.Shots <= 0 && !t.Paused && sim.Stock.GetValueOrDefault("gear") <= 0) colony.AmmoOut++;
		if (reportSamples.Count == 0 || sim.Tick - reportSamples[^1].Tick >= ColonySim.TicksPerSecond)
		{
			reportSamples.Add((sim.Tick, new(sim.Produced), new(sim.Consumed)));
			if (reportSamples.Count > 61) reportSamples.RemoveAt(0);
		}
		if (colony.ReportOpen && reportSamples.Count > 1)
		{
			var (t0, made0, used0) = reportSamples[0]; var (t1, made1, used1) = reportSamples[^1];
			// Over a full minute once there is one; before that, what really moved in the seconds so far (scaling a few
			// seconds up to a minute turned one build into "-104 wood / min": hand test 2 Dec 2026).
			int seconds = (int)((t1 - t0) / ColonySim.TicksPerSecond); float perMinute = 1; colony.ReportSeconds = seconds;
			colony.Report = new();
			foreach (var item in ColonySim.Stored)
				colony.Report.Add(new(item, ItemNames.GetValueOrDefault(item, item), sim.Stock.GetValueOrDefault(item), sim.Capacity,
					(made1.GetValueOrDefault(item) - made0.GetValueOrDefault(item)) * perMinute, (used1.GetValueOrDefault(item) - used0.GetValueOrDefault(item)) * perMinute));
		}
		colony.MarkerList.Clear();
		if (colony.Markers)
			foreach (var b in sim.Buildings)
				if (b.Kind.Role is not (ColonySim.Role.Belt or ColonySim.Role.Wall or ColonySim.Role.Storage or ColonySim.Role.Hq) && sim.Diagnose(b) is string why && !why.StartsWith("Resting")) // resting is by design, not a fault
					colony.MarkerList.Add(new(b.X, Height(b.X, b.Z) + b.Kind.Size * .9f + .6f, b.Z, ShortWhy(why), !why.StartsWith("Paused")));
	}
	static string ShortWhy(string why) =>
		why.StartsWith("Paused") ? "PAUSED" : why.StartsWith("Out of ammunition") ? "NO AMMO" : why.StartsWith("Power short") ? "LOW POWER"
		: why.StartsWith("Output full") ? "OUTPUT FULL" : why.StartsWith("Waiting") ? "NO INPUT" : why.StartsWith("No ") && why.Contains("burn") ? "NO FUEL" : "MISPLACED";

	ColonyView.State StateOf(ColonySim.Building b)
	{
		if (b.Kind.Weapon is { ShotsPerGear: > 0 } && b.Shots <= 0 && sim.Stock.GetValueOrDefault("gear") <= 0) return ColonyView.State.Waiting; // out of ammunition (B6)
		if (b.Kind.Recipes == null) return ColonyView.State.Running;
		if (b.Kind.Power > 0 && sim.PowerFactor < .5f) return ColonyView.State.NoPower;
		if (b.Output >= ColonySim.OutputCapacity) return ColonyView.State.Blocked;
		if (b.Kind.Role == ColonySim.Role.Extractor) return (ColonySim.IsSawmill(b.Kind) ? b.Trees : b.DepositTiles) > 0 ? ColonyView.State.Running : ColonyView.State.Waiting;
		if (!b.Working && b.Kind.Role == ColonySim.Role.Machine && b.Kind.Recipes != null && sim.Resting(b, b.Current ?? b.Kind.Recipes[0])) return ColonyView.State.Resting;
		return b.Working ? ColonyView.State.Running : ColonyView.State.Waiting;
	}

	static string RecipeText(ColonySim.Building b)
	{
		var rs = b.Kind.Recipes; if (rs == null) return "";
		var lines = new List<string>();
		foreach (var r in rs)
		{
			string ins = r.Inputs.Length == 0
				? (ColonySim.IsSawmill(b.Kind) ? $"{b.Trees} TREES IN REACH" : $"{ItemNames[b.Kind.Deposit].Replace(" ORE", "")} DEPOSIT".Replace("COAL DEPOSIT", "COAL SEAM"))
				: string.Join(" + ", Array.ConvertAll(r.Inputs, i => $"{i.Count} {ItemNames.GetValueOrDefault(i.Item, i.Item.ToUpperInvariant())}"));
			lines.Add($"{ins} → {r.OutputCount} {ItemNames.GetValueOrDefault(r.Output, r.Output.ToUpperInvariant())} / {r.Seconds:0.0} s");
		}
		return string.Join("\n", lines);
	}

	// ---------- commands ----------
	void Say(string text) { notice = text; noticeUntil = Time.GetTicksMsec() / 1000f + 3f; }

	static readonly Dictionary<string, string> DepositReadout = new() { ["ore"] = "Iron ore", ["copperOre"] = "Copper ore", ["coal"] = "Coal" };
	Deposits.Fit SimFit(string kind, float x, float z)
	{
		int cx = Deposits.Tile(x), cz = Deposits.Tile(z);
		if (!ColonySim.Kinds.TryGetValue(kind, out var k)) return null; // tools (repair, dismantle) have no footprint
		// A machine that draws from storage snaps onto the nearest spot within a tile whose back touches the lighthouse or a
		// warehouse (beta test 3 Dec 2026: the tower hides the tiles behind it, and "Back not on storage" one tile off took
		// several tries to fix; one tile into the tower said "Blocked by the lighthouse").
		if (BuildTools.DrawsFromStorage(k) && (sim.Blocker(kind, cx, cz) != null || !BuildTools.BackOnStorage(sim, k, cx, cz, placeDir)))
		{
			// Until the player turns it with R, the ghost also turns itself so its back meets the storage (hand play 3 Dec 2026:
			// up to three R presses beside the lighthouse).
			float best = float.MaxValue; int bx = cx, bz = cz, bd = placeDir;
			for (int turn = 0; turn < (dirByHand ? 1 : 4); turn++)
			{
				int dir = (placeDir + turn) % 4;
				for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
				{
					int tx = cx + dx, tz = cz + dz; float d = (tx - x) * (tx - x) + (tz - z) * (tz - z) + turn * .01f;
					if (d < best && sim.Blocker(kind, tx, tz) == null && BuildTools.BackOnStorage(sim, k, tx, tz, dir)) { best = d; bx = tx; bz = tz; bd = dir; }
				}
			}
			cx = bx; cz = bz; placeDir = bd;
		}
		// A building dropped onto a neighbour slides beside it, preferring the side where the neighbour feeds it (hand play
		// 3 Dec 2026: a smelter aimed next to a drill kept saying "Blocked by the iron drill" until the cursor was exact).
		else if (k.Role is not (ColonySim.Role.Belt or ColonySim.Role.Wall or ColonySim.Role.Extractor or ColonySim.Role.Hq) && sim.Blocker(kind, cx, cz) is string why && why.StartsWith("Blocked by the"))
		{
			float best = float.MaxValue; int bx = cx, bz = cz;
			for (int dx = -3; dx <= 3; dx++) for (int dz = -3; dz <= 3; dz++)
			{
				int tx = cx + dx, tz = cz + dz; if (sim.Blocker(kind, tx, tz) != null) continue;
				float d = (tx - x) * (tx - x) + (tz - z) * (tz - z);
				if (BuildTools.FeedNote(sim, kind, tx, tz, placeDir) is string note && note.Contains("Fed straight")) d -= 6;
				if (d < best) { best = d; bx = tx; bz = tz; }
			}
			cx = bx; cz = bz;
		}
		// A machine aimed up to two tiles short of a neighbour's outlet snaps onto it (hand play 3 Dec 2026: a smelter
		// dropped beside a drill stood off its arrow, so the drill said "Output blocked" and the smelter waited for ore).
		if (!BuildTools.BackOnStorage(sim, k, cx, cz, placeDir) && BuildTools.OutletSnap(sim, kind, cx, cz, x, z, placeDir) is var (sx, sz)) { cx = sx; cz = sz; }
		int ore = 0; if (k.Deposit != null) foreach (var (tx, tz) in ColonySim.Footprint(cx, cz, k.Size)) if (Deposits.ItemAt(tx, tz) == k.Deposit) ore++;
		string blocked = sim.Blocker(kind, cx, cz);
		if (blocked != null && blocked.StartsWith("No ") && blocked.EndsWith("under it")) blocked = null; // the readout says "no ore here" itself
		blocked ??= sim.Shortage(k.Cost);
		bool needsOre = k.Deposit != null;
		return new Deposits.Fit(cx, cz, k.Size, needsOre ? ore : 0, k.Size * k.Size, blocked, needsOre, needsOre ? DepositReadout[k.Deposit] : "Iron ore");
	}

	void TryBuild(string kind, int x, int z)
	{
		var error = sim.Build(kind, x, z, placeDir);
		if (error != null) { Say(error); Sfx("refuse"); return; }
		Sfx("build");
		if (sim.At(x, z) is { } built) undo.Record(new() { built.Id });
		// A bridge says whether it paired, so the player knows where its other end goes.
		if (kind == "bridge" && sim.At(x, z) is { } placed)
		{
			var partner = placed.Link != 0 ? placed : sim.Buildings.Find(o => o.Link == placed.Id);
			Say(partner != null ? $"Bridge paired: spans {partner.Span} tiles" : $"Bridge placed: build a second one facing the same way up to {ColonySim.BridgeReach(placed)} tiles ahead");
		}
	}

	// Belt routes (beta plan A2): the L from the tile where the drag began to the tile under the cursor, all or nothing.
	bool beltZFirst;
	readonly BuildTools.UndoLog undo = new();
	List<BuildTools.Piece> blueprint, pasting; // the copied selection, and the copy in hand while pasting (beta plan A3)
	List<(int Id, BuildTools.Piece P)> moving;   // the group being moved (beta plan A4)
	void BuildBeltRoute((int x, int z) from, (int x, int z) to)
	{
		var plan = colony.ActiveTool == "wall" ? BuildTools.PlanWall(sim, from, to, beltZFirst) : BuildTools.PlanBelt(sim, from, to, beltZFirst, placeDir);
		if (BuildTools.BuildBelt(sim, plan) is string why) { Say(why); Sfx("refuse"); }
		else { Sfx(plan.Kind == "wall" ? "build" : "belt"); undo.Record(BuildTools.Ids(sim, plan)); }
		beltZFirst = false;
	}

	// Straight belt rows, for the scripted captures.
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
		if (built == 0 && last != null) { Say(last); Sfx("refuse"); }
		else if (built > 0) Sfx("belt");
	}

	public void Act(string action)
	{
		if (action is not ("upgrade" or "repair" or "dismantle" or "sound" or "rotate" or "pause")) Sfx("click");
		switch (action)
		{
			case "callSwarm":
				if (autoSaves && sim.Hostiles.Count == 0 && sim.Countdown > ColonySim.CheckpointLead) slots.Checkpoint(sim.Wave, sim.Save()); // before the swarm, as the countdown would
				sim.CallSwarm(); return;
			case "copy":
			{
				var ids = colony.Group.Count > 0 ? new List<int>(colony.Group) : colony.SelectedId is int one ? new List<int> { one } : new List<int>();
				var bp = BuildTools.Copy(sim, ids);
				if (bp.Count == 0) { Say("Select buildings to copy (click, Shift-click or drag a box)"); Sfx("refuse"); return; }
				blueprint = bp; Say($"Copied {bp.Count} · Ctrl+V pastes them (at level 1)");
				return;
			}
			case "paste":
				if (blueprint == null) { Say("Nothing copied yet: select buildings and press Ctrl+C"); Sfx("refuse"); return; }
				Place(null); Select(null); colony.Group.Clear(); pasting = new List<BuildTools.Piece>(blueprint);
				return;
			case "move":
			{
				var ids = colony.Group.Count > 0 ? new List<int>(colony.Group) : colony.SelectedId is int one ? new List<int> { one } : new List<int>();
				var lifted = BuildTools.Lift(sim, ids);
				if (lifted.Count == 0) { Say(ids.Count > 0 ? "The lighthouse cannot be moved" : "Select buildings to move (click, Shift-click or drag a box)"); Sfx("refuse"); return; }
				Place(null); pasting = null; moving = lifted;
				return;
			}
			case "placeMove":
			case "placeMovePack":
			{
				var moves = BuildTools.Moves(sim, moving, Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ)); var unfit = new List<ColonySim.Building>();
				if (sim.Move(moves, action == "placeMovePack", false, unfit) is string why) { Say(why); Sfx("refuse"); return; }
				Sfx("build"); Say(unfit.Count == 0 ? (moves.Count == 1 ? $"Moved the {moves[0].B.Kind.Name.ToLowerInvariant()}" : $"Moved {moves.Count} buildings")
					: moves.Count == 1 ? $"Packed the {moves[0].B.Kind.Name.ToLowerInvariant()}: its build card places it free"
					: $"Moved {moves.Count - unfit.Count} · packed {unfit.Count}: their build cards place them free");
				moving = null; colony.Group.Clear(); Select(null);
				return;
			}			case "placePaste":
			{
				var plan = BuildTools.PlanPaste(sim, pasting, Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ));
				if (BuildTools.Paste(sim, plan, out var placed) is string why) { Say(why); Sfx("refuse"); return; }
				undo.Record(placed); Sfx("build"); Say($"Pasted {placed.Count} at level 1 · Ctrl+Z takes them back");
				return; // the blueprint stays in hand for another copy; Esc puts it away
			}			case "undo":
				if (undo.Undo(sim, out int back) is string cannot) { Say(cannot); Sfx("refuse"); }
				else { Say(back == 1 ? "Undone: refunded in full" : $"Undone: {back} pieces refunded in full"); Select(null); }
				return;
			// The swarm banner (Phase 0): the camera goes to the fight, or to the coast the next swarm will land on.
			case "report": colony.ReportOpen = !colony.ReportOpen; return;
			case "research": colony.ResearchOpen = !colony.ResearchOpen; colony.Techs.Clear(); return;
			case var r when r.StartsWith("research:"):
				if (sim.Research(r[9..]) is string notQueued) { Say(notQueued); Sfx("refuse"); } else Sfx("click");
				colony.Techs.Clear(); return;
			case "markers": colony.Markers = !colony.Markers; Say(colony.Markers ? "Bottleneck markers on: every building that is not working says why (B hides them)" : "Bottleneck markers off"); return;
			case "findTurret":
			{
				// The out-of-ammunition banner: show and select the first turret that is out (beta plan B6).
				var dry = sim.Buildings.Find(t => t.Kind.Weapon is { ShotsPerGear: > 0 } && t.Shots <= 0 && !t.Paused);
				if (dry == null) return;
				camera.Snap(new Vector3(dry.X, Height(dry.X, dry.Z), dry.Z), Mathf.Min(camera.TargetZoom, 26)); colony.Group.Clear(); Select(dry.Id);
				return;
			}
			case "findSwarm":
			{
				var (x, z) = MapMath.Centre(colony.Hostiles) ?? (colony.LandingX, colony.LandingZ);
				camera.Snap(new Vector3(x, Height(x, z), z), Mathf.Min(camera.TargetZoom, 26));
				return;
			}
			case "pauseGame": gamePaused = !gamePaused; return;
		case var p when p.StartsWith("settingsPage:"): colony.SettingsPage = p["settingsPage:".Length..]; return;
			case "speed": gameSpeed = gameSpeed >= 4 ? 1 : gameSpeed * 2; return;
			case "menu": colony.MenuOpen = !colony.MenuOpen; colony.SettingsOpen = false; colony.HelpOpen = false; return;
			case "resume": colony.MenuOpen = false; colony.SettingsOpen = false; colony.SlotsOpen = false; colony.ConfirmSlot = null; return;
			case "help": colony.HelpOpen = !colony.HelpOpen; return;
			case "settings": colony.SettingsOpen = !colony.SettingsOpen; colony.SettingsPage = "Display"; return;
		case "uiScale": colony.UiScale = colony.UiScale switch { 100 => 115, 115 => 130, 130 => 85, _ => 100 }; ApplySettings(true); return;
		case "fps": colony.ShowFps = !colony.ShowFps; ApplySettings(true); return;
		case "panSpeed": colony.PanSpeed = NextSpeed(colony.PanSpeed); ApplySettings(true); return;
		case "zoomSpeed": colony.ZoomSpeed = NextSpeed(colony.ZoomSpeed); ApplySettings(true); return;
		case "edgePan": colony.EdgePan = !colony.EdgePan; ApplySettings(true); return;
		case "autosave": colony.AutosaveMinutes = colony.AutosaveMinutes switch { 5 => 10, 10 => 0, 0 => 3, _ => 5 }; autosaveClock = 0; ApplySettings(true); return;
		case "pauseUnfocused": colony.PauseUnfocused = !colony.PauseUnfocused; ApplySettings(true); return;
			case "save": WriteSlot(slots.NewManualName(DateTime.Now), "Game saved"); return;
			case "load": RefreshSlots(); colony.SlotsOpen = true; colony.ConfirmSlot = null; return; // the Save & load page
			case "closeSlots": colony.SlotsOpen = false; colony.ConfirmSlot = null; return;
			case var s when s.StartsWith("load:"): LoadSlot(s[5..]); return;
			case var s when s.StartsWith("overwrite:") || s.StartsWith("delete:"):
			{
				// Two clicks: the first turns the button into a confirmation (beta plan B3: confirm before overwriting).
				if (colony.ConfirmSlot != s) { colony.ConfirmSlot = s; return; }
				colony.ConfirmSlot = null; string name = s[(s.IndexOf(':') + 1)..];
				if (s.StartsWith("delete:")) { slots.Delete(name); RefreshSlots(); Say("Save deleted"); } else WriteSlot(name, "Save overwritten");
				return;
			}
			case "retry": if (slots.LatestCheckpoint(sim.Colony) is { } cp) LoadSlot(cp.Name); return;
			case "endless":
				sim.ContinueEndless(); colony.CountdownSpan = sim.Rule.Interval;
				Say($"Endless: swarm {sim.Wave + 1} comes in {(int)sim.Countdown / 60}:{(int)sim.Countdown % 60:00} and they keep growing"); return;
			// Try again / Restart: a new game at the same difficulty. Main menu: back to the title.
			case "endlessToggle": colony.EndlessPick = !colony.EndlessPick; Sfx("click"); return;
			case "restart": if (!Confirmed(action)) return; pendingLoad = null; pendingNew = sim.Level; pendingEndless = sim.Endless && !sim.Victory; pendingTutorial = colony.TutorialPick; GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene); return;
			case "mainMenu": if (!Confirmed(action)) return; pendingLoad = null; pendingNew = null; GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene); return;
			case "newGame": colony.TitleStep = "difficulty"; colony.SettingsOpen = false; return;
			case "hideGoals": colony.ShowGoals = false; return;
			case "titleBack": colony.TitleStep = "main"; return;
			case "continue": if (colony.Slots.Find(x => !x.TooNew) is { } newest) LoadSlot(newest.Name); return; // the newest save
			case var s when s.StartsWith("start:"):
				pendingLoad = null; pendingNew = Enum.Parse<ColonySim.Difficulty>(s[6..]); pendingTutorial = colony.TutorialPick; pendingEndless = colony.EndlessPick;
				colony.TitleStep = "loading"; // the harbour takes seconds to load: say so first (hand test 2 Dec 2026: a click seemed lost)
				GetTree().CreateTimer(.15).Timeout += () => GetTree().ReloadCurrentScene(); return;
			case "quit": if (!Confirmed(action)) return; GetTree().Quit(); return;
			case "fullscreen": colony.Fullscreen = !colony.Fullscreen; ApplySettings(true); return;
			case "vsync": colony.VSync = !colony.VSync; ApplySettings(true); return;
			case "sound": colony.SoundVolume = NextVolume(colony.SoundVolume); ApplySettings(true); Sfx("click"); return;
			case "music": colony.MusicVolume = NextVolume(colony.MusicVolume); ApplySettings(true); Sfx("click"); return;
			case "ambience": colony.AmbienceVolume = NextVolume(colony.AmbienceVolume); ApplySettings(true); Sfx("click"); return;
			case "quality": colony.Quality = colony.Quality == "High" ? "Medium" : colony.Quality == "Medium" ? "Low" : "High"; ApplySettings(true); return;
			case "autoLight": sim.SetAutoBeam(!sim.BeamAuto); return;
			case "aimLight": sim.AimBeam(colony.HoverX, colony.HoverZ); Say("Beam aimed · Auto light turns it back to the swarm"); return;
		}
		if (GroupAct(action)) return;
		if (TutorialAct(action)) return; // a group selection takes U, P, Q and the group panel's buttons
		if (colony.SelectedId is not int id) return;
		string error = null;
		switch (action)
		{
			case "upgrade": error = sim.Upgrade(id); break;
			case "rotate": sim.Rotate(id); break;
			case "pause": sim.TogglePause(id); break;
			case "sort": if (sim.Find(id) is { Kind.Id: "sorter" }) sim.CycleFilter(id); else return; break;
			case "repair": error = sim.Repair(id); break;
			case "dismantle": if (!sim.Demolish(id)) error = "The lighthouse cannot be dismantled"; else Select(null); break;
		}
		if (error != null) { Say(error); Sfx("refuse"); }
		else if (action == "upgrade") Sfx("upgrade");
	}

	// Release what C# holds (static caches included) when the game closes, so Godot reports no leaked resources at exit.
	public override void _ExitTree()
	{
		FreeCombat(); FreeWalls(); FreeSound();
		foreach (var r in new Resource[] { ghostOk, ghostBad, smokeProcess, smokeQuad, drillSteel, dustProcess, beltRubber, beltRail, beltRoller, beltArrow, rubberMat, railMat, arrowMat, tracerMat, terrainMat, ironOre, oreTiles })
			r?.Dispose();
		ghostOk = ghostBad = drillSteel = railMat = arrowMat = tracerMat = null; smokeProcess = dustProcess = null; smokeQuad = null;
		beltRubber = beltRail = beltRoller = null; beltArrow = null; rubberMat = null; terrainMat = null; ironOre = null; oreTiles = null;
		if (oreLumps != null) foreach (var m in oreLumps) m.Dispose();
		oreLumps = null;
		foreach (var mm in cargo.Values) mm.Dispose();
		cargo.Clear(); clutter.Clear();
		cargoLumps.copper?.Dispose(); cargoLumps.coal?.Dispose(); cargoLumps = (null, null);
		SurfaceLibrary.Release();
		GC.Collect(); GC.WaitForPendingFinalizers();
	}
	// ---------- settings: display, vsync and graphics quality, kept in user://settings.cfg ----------
	void LoadSettings()
	{
		var cfg = new ConfigFile();
		if (cfg.Load(SettingsPath) == Error.Ok)
		{
			colony.Fullscreen = (bool)cfg.GetValue("display", "fullscreen", false);
			colony.VSync = (bool)cfg.GetValue("display", "vsync", true);
			colony.Quality = (string)cfg.GetValue("graphics", "quality", "High");
			colony.SoundVolume = (int)cfg.GetValue("audio", "effects", 66);
			colony.MusicVolume = (int)cfg.GetValue("audio", "music", 33);
			colony.AmbienceVolume = (int)cfg.GetValue("audio", "ambience", 66);
			colony.UiScale = (int)cfg.GetValue("display", "uiScale", 100); colony.ShowFps = (bool)cfg.GetValue("display", "fps", false);
			colony.PanSpeed = (string)cfg.GetValue("controls", "pan", "Normal"); colony.ZoomSpeed = (string)cfg.GetValue("controls", "zoom", "Normal"); colony.EdgePan = (bool)cfg.GetValue("controls", "edge", false);
			colony.AutosaveMinutes = (int)cfg.GetValue("game", "autosave", 5); colony.PauseUnfocused = (bool)cfg.GetValue("game", "pauseUnfocused", true);
		}
		cfg.Dispose();
		LoadTutorialPick();
		ApplySettings(false);
	}
	// The incoming swarm by species, or what is still ashore during an attack (beta plan B7).
	static readonly Dictionary<string, (string One, string Many)> SpeciesNames = new()
	{
		["runner"] = ("Shore Runner", "Shore Runners"), ["guard"] = ("Shell Guard", "Shell Guards"), ["walker"] = ("Abyss Walker", "Abyss Walkers"),
		["drowned"] = ("Drowned", "Drowned"), ["spitter"] = ("Fog Spitter", "Fog Spitters"),
	};
	string SwarmMixText()
	{
		var mix = new List<(string Species, int Count)>();
		if (sim.Hostiles.Count > 0)
		{
			foreach (var (sp, _) in SpeciesNames) { int n = sim.Hostiles.FindAll(h => h.Species == sp).Count; if (n > 0) mix.Add((sp, n)); }
		}
		else mix = sim.SwarmPreview((int)colony.Threat, sim.NextType).Mix;
		return string.Join("  ·  ", mix.ConvertAll(m => $"{m.Count} {(m.Count == 1 ? SpeciesNames[m.Species].One : SpeciesNames[m.Species].Many)}"));
	}
	static string NextSpeed(string s) => s == "Normal" ? "Fast" : s == "Fast" ? "Slow" : "Normal";
	static float SpeedFactor(string s) => s == "Slow" ? .6f : s == "Fast" ? 1.6f : 1f;
	void ApplyCameraSettings()
	{
		if (camera == null) return;
		camera.PanPreference = SpeedFactor(colony.PanSpeed); camera.ZoomPreference = SpeedFactor(colony.ZoomSpeed); camera.EdgePan = colony.EdgePan;
	}
	static int NextVolume(int v) => v >= 100 ? 0 : v >= 66 ? 100 : v >= 33 ? 66 : 33;
	void ApplySettings(bool store)
	{
		DisplayServer.WindowSetMode(colony.Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Maximized);
		DisplayServer.WindowSetVsyncMode(colony.VSync ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
		// Quality for weaker machines: Medium drops global illumination, Low also volumetric fog, ambient occlusion and soft shadows.
		var env = world.Environment;
		env.SdfgiEnabled = colony.Quality == "High";
		env.VolumetricFogEnabled = colony.Quality != "Low";
		env.SsaoEnabled = colony.Quality != "Low";
		sun.ShadowBlur = colony.Quality == "Low" ? 0 : .6f;
		GetViewport().Scaling3DScale = colony.Quality == "Low" ? .77f : 1f;
		ApplyVolume();
		GetTree().Root.ContentScaleFactor = colony.UiScale / 100f;
		ApplyCameraSettings();
		if (!store) return;
		var cfg = new ConfigFile();
		cfg.SetValue("display", "fullscreen", colony.Fullscreen); cfg.SetValue("display", "vsync", colony.VSync); cfg.SetValue("graphics", "quality", colony.Quality); cfg.SetValue("audio", "effects", colony.SoundVolume);
		cfg.SetValue("audio", "music", colony.MusicVolume); cfg.SetValue("audio", "ambience", colony.AmbienceVolume);
		cfg.SetValue("game", "tutorial", colony.TutorialPick);
		cfg.SetValue("display", "uiScale", colony.UiScale); cfg.SetValue("display", "fps", colony.ShowFps);
		cfg.SetValue("controls", "pan", colony.PanSpeed); cfg.SetValue("controls", "zoom", colony.ZoomSpeed); cfg.SetValue("controls", "edge", colony.EdgePan);
		cfg.SetValue("game", "autosave", colony.AutosaveMinutes); cfg.SetValue("game", "pauseUnfocused", colony.PauseUnfocused);
		cfg.Save(SettingsPath); cfg.Dispose();
	}

	// ---------- --uitest: every menu and HUD button clicked through the real GUI with mouse events ----------
	static int uitestStage; static long savedTick; static readonly List<string> uitestLog = new();
	async System.Threading.Tasks.Task UiTest()
	{
		try { await UiTestSteps(); }
		catch (Exception e) { GD.Print("UITEST FAIL the test itself threw: " + e); GetTree().Quit(1); }
	}
	async System.Threading.Tasks.Task UiTestSteps()
	{
		async System.Threading.Tasks.Task Frames(int n) { for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
		Button Find(string startsWith)
		{
			foreach (var n in hud.FindChildren("*", "Button", true, false))
				if (n is Button b && GodotObject.IsInstanceValid(b) && !b.IsQueuedForDeletion() && b.IsVisibleInTree() && b.Text.StartsWith(startsWith)) return b;
			return null;
		}
		async System.Threading.Tasks.Task<bool> Click(string label)
		{
			var b = Find(label);
			if (b == null) { uitestLog.Add($"FAIL button '{label}' not found"); GD.Print($"UITEST step FAIL button '{label}' not found"); return false; }
			var at = b.GetGlobalRect().GetCenter();
			// Delivered to the viewport in its own (canvas) coordinates, so the click lands on the button whatever the
			// window size or full-screen scaling (Input.ParseInputEvent takes window coordinates and missed in full screen).
			GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
			GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = at, GlobalPosition = at }, true);
			GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = false, Position = at, GlobalPosition = at }, true);
			await Frames(10); return true;
		}
		async System.Threading.Tasks.Task Key(Key k) { Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = true }); Input.ParseInputEvent(new InputEventKey { Keycode = k, Pressed = false }); await Frames(4); }
		void Check(bool ok, string what) { uitestLog.Add((ok ? "ok   " : "FAIL ") + what); GD.Print("UITEST step " + (ok ? "ok   " : "FAIL ") + what); }
		await Frames(30);
		if (uitestStage == 0)
		{
			uitestStage = 1;
			await Key(Godot.Key.Escape); Check(colony.MenuOpen, "Esc opens the menu");
			await Click("Settings"); Check(colony.SettingsOpen, "Settings opens the settings");
			// The full-screen switch is tested on its own (--uitest-display): after a window mode change Godot ignores
			// synthetic clicks until the real cursor enters the window, so it would spoil the clicks that follow.
			if (Array.Exists(OS.GetCmdlineUserArgs(), a => a == "--uitest-display"))
			{
				await Click("Window:"); await Frames(60);
				Check(colony.Fullscreen && DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen, "Display switches to full screen");
				Act("fullscreen"); await Frames(60);
				Check(!colony.Fullscreen && DisplayServer.WindowGetMode() != DisplayServer.WindowMode.Fullscreen, "and back to a window");
				foreach (var line in uitestLog) GD.Print("UITEST " + line);
				GetTree().Quit(); return;
			}
			Check(Find("VSync:") != null && Find("Effects:") == null, "Settings opens on the Display page");
			bool vs = colony.VSync; await Click("VSync:"); Check(colony.VSync != vs, "VSync toggles"); await Click("VSync:");
			await Click("Graphics:"); Check(colony.Quality == "Medium", "Graphics: High → Medium"); await Click("Graphics:"); Check(colony.Quality == "Low" && !world.Environment.SdfgiEnabled && !world.Environment.VolumetricFogEnabled, "Graphics: Medium → Low switches effects off");
			await Click("Graphics:"); Check(colony.Quality == "High" && world.Environment.SdfgiEnabled, "Graphics: Low → High");
			await Click("UI scale:"); Check(colony.UiScale == 115 && Mathf.IsEqualApprox(GetTree().Root.ContentScaleFactor, 1.15f), "UI scale: 100 % → 115 %"); await Click("UI scale:"); await Click("UI scale:"); await Click("UI scale:"); Check(colony.UiScale == 100, "UI scale cycles back to 100 %");
			await Click("Audio"); Check(colony.SettingsPage == "Audio" && Find("VSync:") == null, "the Audio page opens");
			await Click("Effects:"); Check(colony.SoundVolume == 100 && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Effects")), "Effects: 66 % → 100 %"); await Click("Effects:"); Check(colony.SoundVolume == 0 && AudioServer.IsBusMute(AudioServer.GetBusIndex("Effects")), "Effects: 100 % → Off mutes the effects"); await Click("Effects:"); await Click("Effects:"); Check(colony.SoundVolume == 66, "Effects cycle back to 66 %");
			await Click("Music:"); Check(colony.MusicVolume == 66 && !AudioServer.IsBusMute(AudioServer.GetBusIndex("Music")), "Music: 33 % → 66 % on its own bus"); await Click("Music:"); await Click("Music:"); await Click("Music:"); Check(colony.MusicVolume == 33, "Music cycles back to 33 %");
			await Click("Controls"); float pan0 = camera.PanPreference; await Click("Camera speed:"); Check(colony.PanSpeed == "Fast" && camera.PanPreference > pan0, "Camera speed: Normal → Fast"); await Click("Camera speed:"); await Click("Camera speed:"); Check(colony.PanSpeed == "Normal", "camera speed cycles back");
			await Click("Edge scrolling:"); Check(camera.EdgePan, "Edge scrolling switches on"); await Click("Edge scrolling:"); Check(!camera.EdgePan, "and off");
			await Click("Gameplay"); await Click("Autosave:"); Check(colony.AutosaveMinutes == 10, "Autosave: 5 → 10 minutes"); await Click("Autosave:"); await Click("Autosave:"); await Click("Autosave:"); Check(colony.AutosaveMinutes == 5, "autosave cycles back to 5 minutes");
			await Key(Godot.Key.Escape); Check(!colony.SettingsOpen && colony.MenuOpen, "Esc leaves the settings for the menu");
			Check(RecordedSounds >= 14, $"recorded CC0 effects loaded: {RecordedSounds}"); Check(music[musicNow]?.Playing == true, "calm music is playing"); Check(waves?.Playing == true, "the waves are playing");
			await Click("Help"); Check(colony.HelpOpen, "Help opens from the menu"); await Click("Close"); Check(!colony.HelpOpen, "Close shuts help");
			await Click("Resume"); Check(!colony.MenuOpen, "Resume closes the menu");
			await Click("?"); Check(colony.HelpOpen, "? opens help"); await Key(Godot.Key.Escape); Check(!colony.HelpOpen, "Esc closes help");
			await Key(Godot.Key.F1); Check(colony.HelpOpen, "F1 opens help"); await Key(Godot.Key.F1);
			await Click("☰"); Check(colony.MenuOpen, "☰ opens the menu"); await Click("Resume");
			await Click("Auto light: ON"); Check(!sim.BeamAuto, "Auto light switches off"); await Click("Auto light: OFF"); Check(sim.BeamAuto, "Auto light switches on");
			colony.HoverX = 20; colony.HoverZ = 20; await Click("Aim light"); Check(!sim.BeamAuto && Mathf.Abs(sim.BeamManual - Mathf.Pi / 4) < .01f, "Aim light points the beam at the cursor");
			sim.SetAutoBeam(true); await Key(Godot.Key.L); Check(!sim.BeamAuto, "L aims the beam");
			await Key(Godot.Key.T); Check(colony.ResearchOpen && colony.Techs.Count == ColonySim.Techs.Length, "T opens research with every research listed"); Act("research:steelmaking"); Check(sim.Researching == "steelmaking", "a research click queues Steelmaking"); await Key(Godot.Key.T); Check(!colony.ResearchOpen, "T closes research");
			await Click("Ⅱ"); Check(gamePaused, "Ⅱ pauses"); await Click("Ⅱ"); Check(!gamePaused, "Ⅱ resumes");
			await Click("1×"); Check(gameSpeed == 2, "1× → 2×"); await Click("2×"); await Click("4×"); Check(gameSpeed == 1, "speed cycles back to 1×");
			var stock = sim.Stock["plate"]; await Click("Call swarm"); await Frames(2); Check(sim.Wave == 1, "Call swarm brings the first swarm"); Check(voices.Exists(v => v.Playing && v.Stream == sounds["horn"]), "the lighthouse horn sounds when a swarm lands");
			for (int i = 0; i < 900 && sim.Hostiles.Count == 0; i++) await Frames(1); await Frames(2); Check(musicSwarm && music[musicNow].Playing && music[musicNow].Stream != null && swarm.Contains(music[musicNow].Stream), $"the swarm music takes over while hostiles are ashore ({sim.Hostiles.Count})");
			await Click("Z"); await Click("X"); Check(colony.ActiveTab == "defense", "build tabs switch"); await Click("Z");
			await Frames(60);
			Select(null); await Key(Godot.Key.Escape); Check(colony.MenuOpen, "Esc opens the menu again"); await Click("Save game"); Check(colony.Slots.Exists(x => x.Kind == SaveSlots.SlotKind.Manual), "Save game writes a save slot"); savedTick = sim.Tick;
			uitestLog.Add($"     saved at tick {savedTick}, swarm {sim.Wave}, {sim.Buildings.Count} buildings, {sim.Hostiles.Count} hostiles");
			await Click("Load game"); Check(colony.SlotsOpen, "Load game opens the save list"); await Frames(2);
			Act("load:" + colony.Slots[0].Name); // reloads the scene; the test continues in stage 1
			return;
		}
		Check(sim.Tick >= savedTick && sim.Tick < savedTick + 180 && sim.Wave == 1, $"Load game restores the colony (tick {sim.Tick}, swarm {sim.Wave}, {sim.Buildings.Count} buildings, {sim.Hostiles.Count} hostiles)");
		await Key(Godot.Key.Escape); Check(colony.MenuOpen && colony.HasSave, "the menu knows there is a save");
		foreach (var line in uitestLog) GD.Print("UITEST " + line);
		GD.Print($"UITEST done: {uitestLog.FindAll(l => l.StartsWith("ok")).Count} ok, {uitestLog.FindAll(l => l.StartsWith("FAIL")).Count} failed");
		await Click("Quit to desktop"); // the last button: the game must close
	}
	// ---------- --autoplay: the scripted player in real time ----------
	Playthrough autoplay; float autoplayLimit; string autoplayShots; int shotIndex;
	void StartAutoplay(float seconds, int speed, string shots, bool maxGoal)
	{
		autoplay = new Playthrough(sim) { MaxGoal = maxGoal, Survive = !maxGoal }; autoplayLimit = seconds; gameSpeed = speed; autoplayShots = shots;
		GD.Print($"AUTOPLAY start ({(maxGoal ? "max-level test" : "campaign")}): {autoplay.Steps.Count} steps, timber yard at {autoplay.Steps[0].X},{autoplay.Steps[0].Z}, speed {speed}×, limit {seconds:0} s real time");
		if (shots != null) DirAccess.MakeDirRecursiveAbsolute(shots);
		_ = RunAutoplay();
	}

	async System.Threading.Tasks.Task RunAutoplay()
	{
		camera.PlayerControl = false;
		var views = new (string name, Vector3 at, float zoom)[]
		{
			("factory", new Vector3(-16, 0, 2), 14), ("copper-street", new Vector3(52, 0, -16), 16), ("coal-yard", new Vector3(-6, 0, 36), 12),
			("defence", new Vector3(12, 0, 2), 10), ("timber-yard", new Vector3(autoplay.Steps[0].X + 3, 0, autoplay.Steps[0].Z), 10), ("overview", new Vector3(10, 0, 0), 48),
		};
		ulong start = Time.GetTicksMsec(); int logged = 0; int view = 0;
		while ((Time.GetTicksMsec() - start) / 1000f < autoplayLimit && !sim.Lost && !sim.Won)
		{
			await ToSignal(GetTree().CreateTimer(10f), SceneTreeTimer.SignalName.Timeout);
			for (; logged < autoplay.Log.Count; logged++) GD.Print("AUTOPLAY " + autoplay.Log[logged]);
			GD.Print($"AUTOPLAY t={sim.Time:0}s swarm {sim.Wave} hostiles {sim.Hostiles.Count} buildings {sim.Buildings.Count} power {sim.PowerSupply:0}/{sim.PowerLoad:0} fps {Engine.GetFramesPerSecond()}");
			// Follow the action: the swarm when one is on the island, otherwise the next part of the colony.
			var v = views[view++ % views.Length];
			// The fight itself: a hostile that is striking or being shot, else the one nearest the lighthouse.
			if (sim.Hostiles.Count > 0)
			{
				var h = sim.Hostiles.Find(o => o.Attacking) ?? sim.Hostiles.Find(o => o.Hp < o.MaxHp);
				if (h == null) foreach (var o in sim.Hostiles) if (h == null || o.X * o.X + o.Z * o.Z < h.X * h.X + h.Z * h.Z) h = o;
				v = ("swarm", new Vector3(h.X, 0, h.Z), 9);
			}
			camera.Snap(new Vector3(v.at.X, Height(v.at.X, v.at.Z), v.at.Z), v.zoom);
			if (autoplayShots != null)
			{
				for (int f = 0; f < 10; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
				GetViewport().GetTexture().GetImage().SavePng($"{autoplayShots}/{shotIndex++:000}-{v.name}.png");
			}
		}
		for (; logged < autoplay.Log.Count; logged++) GD.Print("AUTOPLAY " + autoplay.Log[logged]);
		GD.Print("AUTOPLAY report " + autoplay.Report());
		GD.Print($"AUTOPLAY end: won {sim.Won}, lost {sim.Lost}, swarm {sim.Wave}, simulated {sim.Time:0} s");
		GetTree().Quit();
	}
}
