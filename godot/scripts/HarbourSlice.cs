using Godot;
using System;
using System.Collections.Generic;

namespace Ironhaven;

// Vertical slice of the Nordic summer harbour: an island with blended CC0 ground, sea, a working
// drill → smelter → warehouse factory on 3×3/5×5 footprints, spruce groves, hostiles walking ashore,
// and the lighthouse beam in volumetric fog. Launch with `--capture=<dir>` to save review frames.
public partial class HarbourSlice : Node3D
{
	public const float IslandRadius = IslandShape.Radius;
	readonly List<Walker> walkers = new();
	readonly RandomNumberGenerator rng = new() { Seed = 417 };
	WorldEnvironment world; DirectionalLight3D sun; SpotLight3D beam; Node3D beamPivot; GameCamera camera;
	bool dusk; float titleDrift;

	public override void _Ready()
	{
		// English game text: decimal points whatever the system locale (set before any text is formatted).
		System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		var args = OS.GetCmdlineUserArgs();
		dusk =Array.Exists(args, a => a == "--dusk");
		BuildEnvironment();
		BuildIsland();
		BuildSea();
		BuildFactory();
		BuildGroves();
		BuildCamera();
		BuildHud();
		BuildSound();
		// --benchmark[=N]: frame time over 10 s at the default play view with the factory and N rigged Shore Runners
		// (default 200) walking in. Vsync off, so the number is what the GPU can do, not the monitor's refresh.
		// --perf-off=a,b: switch features off to find where frame time goes (trees, sdfgi, fog, ssao, glow, shadows).
		var off = Array.Find(args, a => a.StartsWith("--perf-off="))?.Substring(11).Split(',') ?? Array.Empty<string>();
		var env = world.Environment;
		if (Array.IndexOf(off, "sdfgi") >= 0) env.SdfgiEnabled = false;
		if (Array.IndexOf(off, "fog") >= 0) env.VolumetricFogEnabled = false;
		if (Array.IndexOf(off, "ssao") >= 0) env.SsaoEnabled = false;
		if (Array.IndexOf(off, "glow") >= 0) env.GlowEnabled = false;
		if (Array.IndexOf(off, "shadows") >= 0) sun.ShadowEnabled = false;
		if (Array.IndexOf(off, "trees") >= 0) foreach (var mm in FindChildren("*", "MultiMeshInstance3D", false, false)) ((Node3D)mm).Visible = false; // all scatter
		if (Array.IndexOf(off, "hud") >= 0) hud.Visible = false;
		// The player's settings (display, vsync, quality); review captures, benchmarks and autoplay keep their own.
		bool tooling = Array.Exists(args, a => a.StartsWith("--capture") || a.StartsWith("--model-sheet") || a.StartsWith("--model-shots") || a.StartsWith("--bridge-shot") || a.StartsWith("--title-shot") || a.StartsWith("--select-shot") || a.StartsWith("--start-shot") || a.StartsWith("--benchmark") || a.StartsWith("--autoplay") || a == "--showcase" || a.StartsWith("--uitest"));
		if (!tooling) LoadSettings();
		var bench = Array.Find(args, a => a.StartsWith("--benchmark"));
		if (bench != null)
		{
			int swarm = bench.Contains('=') ? int.Parse(bench[(bench.IndexOf('=') + 1)..]) : 200;
			for (int i = 0; i < swarm; i++)
			{
				float a = i * Mathf.Tau / swarm + rng.RandfRange(-.02f, .02f), r = rng.RandfRange(30, 70);
				var at = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
				var node = Model("creature-runner", at, 0, 1f);
				walkers.Add(new Walker { Node = node, Start = at, Speed = rng.RandfRange(1.3f, 1.9f), Phase = i, Rig = RigOf(node) });
			}
			DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
			var zoomArg = Array.Find(args, a => a.StartsWith("--bench-zoom="));
			if (zoomArg != null) { camera.Snap(camera.Focus, float.Parse(zoomArg[13..], System.Globalization.CultureInfo.InvariantCulture)); camera.PlayerControl = false; }
			benchmarkFrames = new List<double>(); benchmarkSwarm = swarm;
		}
		if (Array.Exists(args, a => a == "--showcase"))
		{
			BuildShowcase();
			// Frame the runner close up through the player camera, HUD on.
			camera.Snap(new Vector3(ShowcaseAt.X + .3f, Height(ShowcaseAt.X, ShowcaseAt.Z), ShowcaseAt.Z + 1.1f), 2.1f);
			camera.PlayerControl = false;
		}
		// --autoplay=SECONDS [--speed=N] [--autoplay-shots=DIR]: the scripted player builds every chain in real time, with
		// real swarms, and reports what it reached (the three real-time test runs).
		var auto = Array.Find(args, a => a.StartsWith("--autoplay"));
		if (auto != null)
		{
			float limit = auto.Contains('=') ? float.Parse(auto[(auto.IndexOf('=') + 1)..], System.Globalization.CultureInfo.InvariantCulture) : 900;
			int speed = int.Parse(Array.Find(args, a => a.StartsWith("--speed="))?.Substring(8) ?? "1");
			// --autoplay-goal=max: the max-level test; otherwise the scripted player plays the campaign to win.
			StartAutoplay(limit, speed, Array.Find(args, a => a.StartsWith("--autoplay-shots="))?.Substring(17), Array.Exists(args, a => a == "--autoplay-goal=max"));
		}
		if (Array.Exists(args, a => a is "--uitest" or "--uitest-display")) _ = UiTest();
		var capture = Array.Find(args, a => a.StartsWith("--capture="));
		if (capture != null) _ = Capture(capture.Substring("--capture=".Length));
		var sheet = Array.Find(args, a => a.StartsWith("--model-sheet="));
		if (sheet != null) _ = ModelSheet(sheet.Substring("--model-sheet=".Length));
		// --title-shot=DIR: the title page and the difficulty page as a player first sees them; --start-shot=DIR: the first
		// view of a new game (review of the new-game flow, owner 1 Dec 2026).
		var titleShot = Array.Find(args, a => a.StartsWith("--title-shot="));
		if (titleShot != null) _ = TitleShot(titleShot.Substring("--title-shot=".Length));
		var selectShot = Array.Find(args, a => a.StartsWith("--select-shot="));
		if (selectShot != null) _ = SelectShot(selectShot.Substring("--select-shot=".Length));
		var startShot = Array.Find(args, a => a.StartsWith("--start-shot="));
		if (startShot != null) _ = StartShot(startShot.Substring("--start-shot=".Length));
		var bridgeShot = Array.Find(args, a => a.StartsWith("--bridge-shot="));
		if (bridgeShot != null) _ = BridgeShot(bridgeShot.Substring("--bridge-shot=".Length));
		var shots = Array.Find(args, a => a.StartsWith("--model-shots="));
		if (shots != null) _ = ModelShots(shots.Substring("--model-shots=".Length));
	}

	// ---------- environment ----------
	void BuildEnvironment()
	{
		var env = new Godot.Environment
		{
			BackgroundMode = Godot.Environment.BGMode.Sky,
			Sky = new Sky { SkyMaterial = new PanoramaSkyMaterial { Panorama = GD.Load<Texture2D>("res://assets/sky/sky-summer/sky.hdr") } },
			AmbientLightSource = Godot.Environment.AmbientSource.Sky,
			ReflectedLightSource = Godot.Environment.ReflectionSource.Sky,
			// AgX rolls highlights off without ACES's saturated orange push, so painted timber, slate and
			// rust keep their own hues under a low sun.
			TonemapMode = Godot.Environment.ToneMapper.Agx,
			// Dusk pass 1 (0.8 exposure, sky at 0.35) hid the factory; silhouettes must still read at swarm time.
			TonemapExposure = dusk ? 1.2f : 1.15f,
			SsaoEnabled = true, SsaoRadius = 1.2f, SsaoIntensity = 1.6f,
			SdfgiEnabled = true, SdfgiUseOcclusion = true, SdfgiCascades = 4, SdfgiMinCellSize = 0.25f,
			GlowEnabled = true, GlowIntensity = dusk ? 1.1f : 0.2f, GlowBloom = 0.05f,
			VolumetricFogEnabled = true,
			// Dusk fog thinner than pass 1 (0.022 washed the scene out); dark blue-grey so lamps and furnaces stand out.
			VolumetricFogDensity = dusk ? 0.008f : 0.0015f, // day haze laid a milky film over the colony (owner: "everything looks blurry")
			VolumetricFogAlbedo = dusk ? new Color(0.42f, 0.47f, 0.55f) : new Color(0.88f, 0.92f, 0.96f),
			VolumetricFogAnisotropy = 0.6f,
			AdjustmentEnabled = true, AdjustmentSaturation = dusk ? 0.85f : 0.96f, AdjustmentContrast = 1.08f,
		};
		env.SkyRotation = new Vector3(0, Mathf.DegToRad(140), 0);
		if (dusk) env.BackgroundEnergyMultiplier = 0.75f;
		world = new WorldEnvironment { Environment = env };
		AddChild(world);
		sun = new DirectionalLight3D
		{
			// A lower, warmer late-morning sun: longer shadows model the rooflines and rock, and grazing
			// light picks out the wet iron ground. Noon-high light flattened everything into a diorama.
			LightColor = dusk ? new Color(1f, 0.62f, 0.42f) : new Color(1f, 0.9f, 0.76f),
			LightEnergy = dusk ? 1.0f : 2.3f,
			ShadowEnabled = true, DirectionalShadowMaxDistance = 160f, ShadowBlur = .6f,
			RotationDegrees = dusk ? new Vector3(-12, 120, 0) : new Vector3(-30, 128, 0),
		};
		AddChild(sun);
	}

	// ---------- terrain ----------
	public static float Height(float x, float z) => IslandShape.Height(x, z);
	public static float Noise(float x, float z) => IslandShape.Noise(x, z);

	void BuildIsland()
	{
		// One vertex per tile over the whole island (≈250k vertices), built as raw arrays: normals come straight from
		// the height field, so no SurfaceTool pass over a quarter-million vertices.
		float size = IslandShape.Radius * 2.5f; int n = Mathf.CeilToInt(size);
		int count = (n + 1) * (n + 1);
		var verts = new Vector3[count]; var normals = new Vector3[count]; var colors = new Color[count]; var uv = new Vector2[count]; var uv2 = new Vector2[count];
		for (int i = 0; i <= n; i++)
		for (int j = 0; j <= n; j++)
		{
			int v = i * (n + 1) + j;
			float x = -size / 2 + size * i / n, z = -size / 2 + size * j / n, y = Height(x, z), r = Mathf.Sqrt(x * x + z * z);
			float sand = Mathf.SmoothStep(0.55f, 0.05f, y);
			float granite = Mathf.SmoothStep(0.62f, 0.85f, Noise(x * 0.09f + 3, z * 0.09f)) * (1 - sand);
			float gravel = Mathf.SmoothStep(22f, 12f, r) * 0.7f * (1 - sand);
			float meadow = Mathf.SmoothStep(0.45f, 0.8f, Noise(x * 0.06f - 5, z * 0.06f + 2)) * 0.85f * (1 - sand - gravel);
			verts[v] = new Vector3(x, y, z);
			normals[v] = new Vector3(Height(x - .5f, z) - Height(x + .5f, z), 1, Height(x, z - .5f) - Height(x, z + .5f)).Normalized();
			colors[v] = new Color(meadow, sand, granite, gravel);
			uv[v] = new Vector2(x, z); uv2[v] = new Vector2(IslandShape.OreStain(x, z), IslandShape.CopperStain(x, z) - IslandShape.CoalStain(x, z));
		}
		var indices = new int[n * n * 6]; int k = 0;
		for (int i = 0; i < n; i++)
		for (int j = 0; j < n; j++)
		{
			int a = i * (n + 1) + j, b = a + n + 1;
			// Godot treats clockwise triangles (seen from above) as front faces.
			indices[k++] = a; indices[k++] = b; indices[k++] = a + 1;
			indices[k++] = b; indices[k++] = b + 1; indices[k++] = a + 1;
		}
		var arrays = new Godot.Collections.Array(); arrays.Resize((int)Mesh.ArrayType.Max);
		arrays[(int)Mesh.ArrayType.Vertex] = verts; arrays[(int)Mesh.ArrayType.Normal] = normals; arrays[(int)Mesh.ArrayType.Color] = colors;
		arrays[(int)Mesh.ArrayType.TexUV] = uv; arrays[(int)Mesh.ArrayType.TexUV2] = uv2; arrays[(int)Mesh.ArrayType.Index] = indices;
		var terrain = new ArrayMesh(); terrain.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
		var shader = GD.Load<Shader>("res://shaders/terrain.gdshader");
		var mat = new ShaderMaterial { Shader = shader };
		string T(string id, string f) => $"res://assets/textures/{id}/{f}";
		mat.SetShaderParameter("grass_albedo", GD.Load<Texture2D>(T("terrain-grass", "color.jpg")));
		mat.SetShaderParameter("meadow_albedo", GD.Load<Texture2D>(T("terrain-meadow", "color.jpg")));
		mat.SetShaderParameter("sand_albedo", GD.Load<Texture2D>(T("terrain-sand", "color.jpg")));
		mat.SetShaderParameter("granite_albedo", GD.Load<Texture2D>(T("terrain-granite", "color.jpg")));
		mat.SetShaderParameter("gravel_albedo", GD.Load<Texture2D>(T("terrain-gravel", "color.jpg")));
		mat.SetShaderParameter("grass_normal", GD.Load<Texture2D>(T("terrain-grass", "normal.jpg")));
		mat.SetShaderParameter("granite_normal", GD.Load<Texture2D>(T("terrain-granite", "normal.jpg")));
		mat.SetShaderParameter("grass_arm", GD.Load<Texture2D>(T("terrain-grass", "arm.jpg")));
		mat.SetShaderParameter("rust_albedo", GD.Load<Texture2D>(T("rust", "color.jpg")));
		// Ore tiles for the placement grid: one texel per tile, the same Deposits.IsOreTile rule the drill check uses.
		int origin = Mathf.FloorToInt(-size / 2);
		var tiles = Image.CreateEmpty(n + 2, n + 2, false, Image.Format.R8);
		// One value per deposit kind, so the boundary line also runs where two kinds meet: iron 1, copper .66, coal .33.
		for (int i = 0; i < n + 2; i++) for (int j = 0; j < n + 2; j++)
			if (Deposits.ItemAt(origin + i, origin + j) is string item) tiles.SetPixel(i, j, new Color(item == "ore" ? 1f : item == "copperOre" ? .66f : .33f, 0, 0));
		oreTiles = ImageTexture.CreateFromImage(tiles); tiles.Dispose();
		mat.SetShaderParameter("ore_tiles", oreTiles);
		mat.SetShaderParameter("ore_origin", new Vector2(origin, origin));
		terrainMat = mat;
		AddChild(new MeshInstance3D { Mesh = terrain, MaterialOverride = mat, Name = "Island" });
	}
	ShaderMaterial terrainMat; ImageTexture oreTiles;

	// ---------- placement preview (presentation: nothing is built until the simulation exists) ----------
	Node3D ghost; string ghostKind;
	static StandardMaterial3D ghostOk, ghostBad;
	void Place(string kind)
	{
		// A locked card says what to make first instead of handing over a tool that can never be paid for.
		if (kind != null && sim?.Locked(kind) is string locked) { Say(locked); Sfx("refuse"); return; }
		if (kind != colony.ActiveTool) dirByHand = false;
		colony.ActiveTool = kind;
		if (kind != "sawmill") ShowTreeMarks(null, null);
		if (kind is not ("belt" or "wall")) { beltFrom = null; beltZFirst = false; } // Esc mid-drag drops the route
		if (kind != null) { pasting = null; moving = null; boxStart = null; colony.BoxActive = false; } // a build card puts a blueprint, a move or a half-drawn box away (A9)
		if (kind != null) Select(null);
		colony.Placement = null; colony.Hovered = kind == null ? colony.Hovered : null;
		terrainMat.SetShaderParameter("placing", kind == null ? 0f : 1f);
		if (ghostKind != kind) { ghost?.QueueFree(); ghost = null; ghostKind = kind; }
		if (kind != null) UpdatePlacement(colony.HoverX, colony.HoverZ); // hand test: a hotkey showed no ghost until the mouse moved
	}

	// While a sawmill is in hand, a small green disc at the foot of every tree it would cut and a red one under each tree
	// in its way (beta test 3 Dec 2026: tall trees lean into the ring on screen, so "Trees in reach: 1" beside four trees
	// in the ring looked wrong; the trunk is what counts).
	readonly List<MeshInstance3D> treeMarks = new();
	static StandardMaterial3D treeMarkGood, treeMarkBad;
	void ShowTreeMarks(List<(int x, int z)> reach, List<(int x, int z)> blocking)
	{
		treeMarkGood ??= new StandardMaterial3D { AlbedoColor = new Color(.45f, .95f, .45f, .85f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true };
		treeMarkBad ??= new StandardMaterial3D { AlbedoColor = new Color(1f, .35f, .3f, .9f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true };
		int i = 0;
		void Mark((int x, int z) t, Material m)
		{
			if (i == treeMarks.Count) { var disc = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .28f, BottomRadius = .28f, Height = .04f, RadialSegments = 16 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(disc); treeMarks.Add(disc); }
			var d = treeMarks[i++]; d.MaterialOverride = m; d.Visible = true; d.Position = new Vector3(t.x, Height(t.x, t.z) + .08f, t.z);
		}
		if (reach != null) foreach (var t in reach) Mark(t, treeMarkGood);
		if (blocking != null) foreach (var t in blocking) Mark(t, treeMarkBad);
		for (; i < treeMarks.Count; i++) treeMarks[i].Visible = false;
	}

	void UpdatePlacement(float x, float z)
	{
		if (colony.ActiveTool is not string kind) { ShowTreeMarks(null, null); return; }
		var fit = SimFit(kind, x, z);
		if (kind == "sawmill" && sim != null) { int sx = Deposits.Tile(x), sz = Deposits.Tile(z); var under = sim.TreeTilesUnder("sawmill", fit?.X ?? sx, fit?.Z ?? sz); ShowTreeMarks(sim.TreeTilesNear(fit?.X ?? sx, fit?.Z ?? sz).FindAll(t => !under.Contains(t)), under); } else ShowTreeMarks(null, null);
		colony.Placement = fit;
		colony.PlaceNote = null;
		if (fit != null && kind == "sawmill" && sim != null)
		{
			// Hand test 2 Dec 2026: the sawmill preview said nothing about the trees it would reach.
			int n = sim.TreesNear(fit.X, fit.Z) - sim.TreesUnder(fit.X, fit.Z, fit.Size); // the ones under it are felled
			float perMinute = 60f / 3f * 3 * ColonySim.Speed(ColonySim.Kinds["sawmill"], 1) * Mathf.Sqrt(n / 6f);
			colony.PlaceNote = n == 0 ? "No trees within 5 tiles" : $"Trees in reach: {n}  ·  about {perMinute:0} wood / min";
		}
		// A machine says whether its back reaches storage (hand test 2 Dec 2026: the lighthouse's stone base is wider than its
		// 3×3 tower, and nothing said when the assembler's blue arrow really touched it).
		if (fit != null && sim != null && ColonySim.Kinds.TryGetValue(kind, out var mk) && BuildTools.DrawsFromStorage(mk))
		{
			var (ix, iz) = ColonySim.Edge(fit.X, fit.Z, mk.Size, (placeDir + 2) % 4);
			bool stores = mk.Recipes != null && System.Array.Exists(mk.Recipes, r => System.Array.IndexOf(ColonySim.Stored, r.Output) >= 0);
			// A turn that would put its back on storage is named (beta test 3 Dec 2026: the office faced the warehouse with its outlet).
			bool turnFixes = false; for (int d = 0; d < 4 && !turnFixes; d++) turnFixes = d != placeDir && sim.Blocker(kind, fit.X, fit.Z) == null && BuildTools.BackOnStorage(sim, mk, fit.X, fit.Z, d);
			colony.PlaceNote = sim.At(ix, iz)?.Kind.Role is ColonySim.Role.Hq or ColonySim.Role.Storage
				? (stores ? "Back on storage: takes its input from storage and stores what it makes" : "Back on storage: takes its input from storage")
				: turnFixes ? "Back not on storage: R turns its back to it" : "Back not on storage: feed it by belt";
		}
		// Overlays (beta plan A7): turret range, lamp light and bridge pairing in words beside their rings and lines.
		if (fit != null && sim != null && kind != "sawmill" && BuildTools.ReachOf(sim, kind, fit.X, fit.Z, placeDir) is { Note: string reachNote }) colony.PlaceNote = reachNote;
		if (fit != null && sim != null && fit.Blocked == null && sim.TreesUnder(fit.X, fit.Z, fit.Size) is int fell && fell > 0) colony.PlaceNote = (colony.PlaceNote == null ? "" : colony.PlaceNote + "  ·  ") + $"Fells {fell} tree{(fell == 1 ? "" : "s")}";
		if (fit != null && sim != null && BuildTools.FeedNote(sim, kind, fit.X, fit.Z, placeDir) is string feed) colony.PlaceNote = colony.PlaceNote == null ? feed : colony.PlaceNote + "  ·  " + feed;
		terrainMat.SetShaderParameter("placing", fit == null ? 0f : 1f);
		if (fit == null) return; // repair and dismantle: click a building, no footprint
		float r = fit.Size / 2f;
		terrainMat.SetShaderParameter("cursor", new Vector2(fit.X, fit.Z));
		terrainMat.SetShaderParameter("ghost", new Vector4(fit.X - r, fit.Z - r, fit.X + r, fit.Z + r));
		terrainMat.SetShaderParameter("ghost_ok", fit.Ok ? 1f : 0f);
		// A see-through model of the building at the snapped spot (level 1), green when it fits and red when it does not.
		if (ghost == null && ResourceLoader.Exists($"res://assets/models/{StandIn(kind)}-1.glb"))
		{
			// Lit (not flat), so the ghost keeps the building's shape; slightly emissive so it stands out of the tint.
			ghostOk ??= new StandardMaterial3D { AlbedoColor = new Color(.5f, 1f, .6f, .6f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, EmissionEnabled = true, Emission = new Color(.1f, .35f, .15f), Roughness = .6f };
			ghostBad ??= new StandardMaterial3D { AlbedoColor = new Color(1f, .4f, .3f, .6f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, EmissionEnabled = true, Emission = new Color(.4f, .08f, .05f), Roughness = .6f };
			ghost = Model($"{StandIn(kind)}-1", Vector3.Zero);
			foreach (var mi in ghost.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)mi).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
		}
		if (ghost != null)
		{
			ghost.Position = new Vector3(fit.X, Height(fit.X, fit.Z), fit.Z);
			ghost.RotationDegrees = new Vector3(0, YawFor(kind, placeDir), 0);
			foreach (var mi in ghost.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)mi).MaterialOverride = fit.Ok ? ghostOk : ghostBad;
		}
	}

	void BuildSea()
	{
		var plane = new PlaneMesh { Size = new Vector2(IslandRadius * 7, IslandRadius * 7), SubdivideWidth = 400, SubdivideDepth = 400 };
		var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/water.gdshader") };
		AddChild(new MeshInstance3D { Mesh = plane, MaterialOverride = mat, Name = "Sea", Position = new Vector3(0, -0.05f, 0) });
	}

	// ---------- models ----------
	Node3D Model(string name, Vector3 at, float yaw = 0, float scale = 1)
	{
		var scene = GD.Load<PackedScene>($"res://assets/models/{name}.glb");
		var node = scene.Instantiate<Node3D>();
		node.Position = new Vector3(at.X, Height(at.X, at.Z) + at.Y, at.Z);
		node.RotationDegrees = new Vector3(0, yaw, 0);
		node.Scale = Vector3.One * scale;
		if (!name.StartsWith("nature-") && !name.StartsWith("creature-")) SurfaceLibrary.Apply(node);
		AddChild(node);
		return node;
	}

	StandardMaterial3D Surface(string id, Color tint, float scale = 1f)
	{
		return new StandardMaterial3D
		{
			AlbedoTexture = GD.Load<Texture2D>($"res://assets/textures/{id}/color.jpg"), AlbedoColor = tint,
			NormalEnabled = true, NormalTexture = GD.Load<Texture2D>($"res://assets/textures/{id}/normal.jpg"),
			Uv1Triplanar = true, Uv1Scale = Vector3.One * scale, Uv1WorldTriplanar = true,
			Roughness = 0.8f,
		};
	}

	ShaderMaterial IronRock()
	{
		var mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/iron_rock.gdshader") };
		mat.SetShaderParameter("rock_albedo", GD.Load<Texture2D>("res://assets/textures/terrain-granite/color.jpg"));
		mat.SetShaderParameter("rock_normal", GD.Load<Texture2D>("res://assets/textures/terrain-granite/normal.jpg"));
		mat.SetShaderParameter("rust_albedo", GD.Load<Texture2D>("res://assets/textures/rust/color.jpg"));
		return mat;
	}

	ShaderMaterial ironOre;
	ShaderMaterial IronOre()
	{
		if (ironOre != null) return ironOre;
		ironOre = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/iron_ore.gdshader") };
		ironOre.SetShaderParameter("rock_albedo", GD.Load<Texture2D>("res://assets/textures/terrain-granite/color.jpg"));
		ironOre.SetShaderParameter("rock_normal", GD.Load<Texture2D>("res://assets/textures/terrain-granite/normal.jpg"));
		return ironOre;
	}

	static ArrayMesh[] oreLumps;
	static ArrayMesh OreLumpMesh(int v) { oreLumps ??= new[] { Bedrock.OreLump(0), Bedrock.OreLump(1), Bedrock.OreLump(2), Bedrock.OreLump(3) }; return oreLumps[v % oreLumps.Length]; }

	// Loose ore over the deposit: lumps lie in drifts (frost-shattered from the bedrock and pushed by the ice), dense
	// and coarse in the core, sparse and fine toward the rim, so the field reads as broken ore and not as red mud.
	void ScatterOreLumps()
	{
		ScatterLumps(IslandShape.OreX, IslandShape.OreZ, 12, 15, IslandShape.OreStain, "ore", IronOre(), 900);
		// Copper: dark schist lumps powdered malachite green; coal: black, glossy lumps (same broken-rock mesh).
		var copper = (ShaderMaterial)IronOre().Duplicate();
		copper.SetShaderParameter("ore_steel", new Color(.2f, .23f, .22f)); copper.SetShaderParameter("ore_powder", new Color(.24f, .52f, .4f));
		copper.SetShaderParameter("powder_amount", .45f); copper.SetShaderParameter("glitter", .3f);
		var coal = (ShaderMaterial)IronOre().Duplicate();
		coal.SetShaderParameter("ore_steel", new Color(.045f, .045f, .048f)); coal.SetShaderParameter("powder_amount", 0f); coal.SetShaderParameter("glitter", .7f);
		ScatterLumps(IslandShape.CopperX, IslandShape.CopperZ, 8, 9, IslandShape.CopperStain, "copperOre", copper, 500);
		ScatterLumps(IslandShape.CoalX, IslandShape.CoalZ, 8, 9, IslandShape.CoalStain, "coal", coal, 500);
		cargoLumps = (copper, coal);
	}
	(ShaderMaterial copper, ShaderMaterial coal) cargoLumps;

	void ScatterLumps(float ox, float oz, float hx, float hz, Func<float, float, float> stainAt, string item, Material material, int max)
	{
		var lumps = new List<Transform3D>();
		for (int k = 0; k < 400 && lumps.Count < max; k++)
		{
			float cx = ox + rng.RandfRange(-hx, hx), cz = oz + rng.RandfRange(-hz, hz), stain = stainAt(cx, cz);
			if (stain < .15f) continue;
			int count = 2 + (int)(stain * rng.RandfRange(3, 9));
			for (int i = 0; i < count; i++)
			{
				float x = cx + rng.RandfRange(-1.3f, 1.3f), z = cz + rng.RandfRange(-1.3f, 1.3f), s = stainAt(x, z);
				if (Deposits.ItemAt(Deposits.Tile(x), Deposits.Tile(z)) != item || FootprintTaken(x, z, .2f)) continue; // loose ore only on its deposit tiles
				float size = rng.RandfRange(.2f, .34f) + .4f * s * rng.Randf() * rng.Randf();
				var basis = new Basis(Vector3.Up, rng.Randf() * Mathf.Tau).Rotated(Vector3.Right, rng.RandfRange(-.25f, .25f)).Scaled(new Vector3(size, size * rng.RandfRange(.7f, 1.1f), size));
				lumps.Add(new Transform3D(basis, new Vector3(x, Height(x, z) - size * .12f, z)));
			}
		}
		for (int v = 0; v < 4; v++)
		{
			var mine = new List<Transform3D>(); for (int i = v; i < lumps.Count; i += 4) mine.Add(lumps[i]);
			var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = OreLumpMesh(v), InstanceCount = mine.Count };
			for (int i = 0; i < mine.Count; i++) mm.SetInstanceTransform(i, mine[i]);
			AddChild(new MultiMeshInstance3D { Name = "ore-lumps", Multimesh = mm, MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
			Clutter(mm);
		}
		oreLumpCount += lumps.Count;
	}
	int oreLumpCount;

	void BuildFactory()
	{
		// Square to the grid: at 20° its square base sat askew among the buildings (owner, 3 Dec 2026: "tårnets bund er skævt").
		Model("lighthouse", new Vector3(0, 0, 0), 0);
		var beamHost = new Node3D { Position = new Vector3(0, Height(0, 0) + 7.07f, 0) };
		AddChild(beamHost); beamPivot = beamHost;
		beam = new SpotLight3D { LightColor = new Color(1f, 0.92f, 0.72f), LightEnergy = dusk ? 40 : 6, SpotRange = 90, SpotAngle = 14, SpotAttenuation = 0.6f, ShadowEnabled = true, LightVolumetricFogEnergy = dusk ? 6 : 0.6f };
		beam.RotationDegrees = new Vector3(-8, 0, 0); beamHost.AddChild(beam);
		var lantern = new OmniLight3D { LightColor = new Color(1, 0.86f, 0.6f), LightEnergy = dusk ? 4 : 0.6f, OmniRange = 6, Position = Vector3.Zero };
		beamHost.AddChild(lantern);

		// Iron field west of the lighthouse: dark ironstone outcrops weeping rust (iron_rock shader) on
		// iron-stained ground (terrain UV2), so the deposit reads at a glance without flat orange paint.
		var ironStone = IronRock();
		var outcrops = new List<Transform3D>(); var pebbles = new List<Transform3D>();
		for (int k = 0; k < 900 && outcrops.Count < 26; k++)
		{
			float x = IslandShape.OreX + rng.RandfRange(-9, 9), z = IslandShape.OreZ + rng.RandfRange(-12, 12), stain = IslandShape.OreStain(x, z);
			// Ice-scoured whalebacks breaking through the turf, aligned with the ice flow (from the north-west), larger
			// in the core of the deposit and smaller at the rim. `size` is the radius in tiles; they stay clear of machines.
			float size = rng.RandfRange(.5f, 1.0f) + 1.4f * stain * rng.Randf(), heightScale = rng.RandfRange(.14f, .26f) * (.7f + .4f * stain);
			if (FootprintTaken(x, z, size * .7f) || rng.Randf() > stain + .15f) continue;
			var basis = new Basis(Vector3.Up, Mathf.DegToRad(-35 + rng.RandfRange(-15, 15))).Scaled(new Vector3(size, heightScale, size));
			outcrops.Add(new Transform3D(basis, new Vector3(x, Height(x, z) - .05f, z)));
		}
		for (int k = 0; k < 200 && pebbles.Count < 90; k++)
		{
			float x = IslandShape.OreX + rng.RandfRange(-11, 11), z = IslandShape.OreZ + rng.RandfRange(-14, 14), stain = IslandShape.OreStain(x, z);
			if (!FootprintTaken(x, z, .1f) && stain > 0.08f && rng.Randf() < 0.4f + stain) pebbles.Add(Placed(x, z, rng.RandfRange(0.1f, 0.2f), 0.04f));
		}
		// Six whaleback variants, instanced: no two neighbouring outcrops share a shape.
		for (int v = 0; v < 6; v++)
		{
			var mine = outcrops.FindAll(t => outcrops.IndexOf(t) % 6 == v);
			if (mine.Count == 0) continue;
			var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = Bedrock.Whaleback(v), InstanceCount = mine.Count };
			for (int i = 0; i < mine.Count; i++) mm.SetInstanceTransform(i, mine[i]);
			AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = ironStone, CastShadow = GeometryInstance3D.ShadowCastingSetting.On });
			Clutter(mm);
		}
		Scatter("nature-boulder_01", pebbles, null, ironStone);
		ScatterOreLumps();
		// Machines stand against the belts (FactoryLayout): drill chutes and smelter hoppers sit over the belt tile,
		// plates leave on the far side. Model yaw turns each model's authored outlet (drill +x) or hopper (smelter −x)
		// toward its belt.
		// The starting factory is built by the simulation from FactoryLayout; models, belt tiles and cargo follow its
		// events (SimView.cs). Yaw turns each model's outlet (drill, smelter +x) or intake (assembler +z) to its belt.
		BuildSim();
	}

	// ---------- machine effects (presentation only; they never feed the simulation) ----------
	readonly List<(OmniLight3D light, float phase)> furnaces = new();
	static ParticleProcessMaterial smokeProcess;
	static QuadMesh smokeQuad;

	// Blender exports named empties: smoke-* at each stack top, furnace-glow at the furnace mouth.
	readonly List<(Node3D steel, float phase)> bits = new();
	static StandardMaterial3D drillSteel;
	void AttachEffects(Node node)
	{
		foreach (var child in node.FindChildren("smoke-*", "", true, false)) if (child is Node3D at) at.AddChild(Smoke());
		// Drill steels: a hexagonal steel angled into the ore, turning and hammering (presentation only).
		drillSteel ??= new StandardMaterial3D { AlbedoColor = new Color(.42f, .43f, .44f), Metallic = .8f, Roughness = .35f };
		foreach (var child in node.FindChildren("bit-*", "", true, false))
			if (child is Node3D at)
			{
				var pivot = new Node3D { RotationDegrees = new Vector3(0, 0, -14) };
				var steel = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = .025f, BottomRadius = .025f, Height = .7f, RadialSegments = 6 }, MaterialOverride = drillSteel, Position = new Vector3(0, .2f, 0) };
				pivot.AddChild(steel); at.AddChild(pivot); bits.Add((steel, (float)rng.Randf() * 6));
			}
		foreach (var child in node.FindChildren("dust", "", true, false)) if (child is Node3D at) at.AddChild(Dust());
		foreach (var child in node.FindChildren("furnace-glow", "", true, false))
			if (child is Node3D at)
			{
				var light = new OmniLight3D { LightColor = new Color(1f, .45f, .12f), LightEnergy = dusk ? 3.5f : 1.4f, OmniRange = 3.2f, ShadowEnabled = false };
				at.AddChild(light); furnaces.Add((light, (float)rng.Randf() * 10));
			}
	}

	// Coal smoke: soft lit puffs that rise, widen, drift downwind and thin out. GPU particles, so many stacks stay cheap.
	GpuParticles3D Smoke()
	{
		if (smokeProcess == null)
		{
			var ramp = new Gradient(); ramp.SetColor(0, new Color(.16f, .15f, .14f, .0f)); ramp.SetColor(1, new Color(.55f, .55f, .56f, 0f));
			ramp.AddPoint(.08f, new Color(.2f, .19f, .18f, .55f)); ramp.AddPoint(.5f, new Color(.42f, .41f, .41f, .3f));
			var grow = new Curve(); grow.AddPoint(new Vector2(0, .25f)); grow.AddPoint(new Vector2(1, 1f));
			smokeProcess = new ParticleProcessMaterial
			{
				Direction = new Vector3(.25f, 1, .05f), Spread = 12, InitialVelocityMin = .7f, InitialVelocityMax = 1.1f,
				Gravity = new Vector3(.35f, .05f, .08f), DampingMin = .2f, DampingMax = .4f,
				ScaleMin = .9f, ScaleMax = 1.4f, ScaleCurve = new CurveTexture { Curve = grow },
				ColorRamp = new GradientTexture1D { Gradient = ramp },
				AngleMin = 0, AngleMax = 360, AngularVelocityMin = -12, AngularVelocityMax = 12,
			};
			var puff = new Gradient(); puff.SetColor(0, new Color(1, 1, 1, 1)); puff.SetColor(1, new Color(1, 1, 1, 0));
			var tex = new GradientTexture2D { Gradient = puff, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(.5f, .5f), FillTo = new Vector2(1, .5f), Width = 64, Height = 64 };
			smokeQuad = new QuadMesh
			{
				Size = new Vector2(1.2f, 1.2f),
				Material = new StandardMaterial3D
				{
					AlbedoTexture = tex, VertexColorUseAsAlbedo = true, Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
					BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, BillboardKeepScale = true, Roughness = 1,
					DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
				},
			};
		}
		return new GpuParticles3D { Amount = 18, Lifetime = 6, Preprocess = 6, ProcessMaterial = smokeProcess, DrawPass1 = smokeQuad, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new Aabb(new Vector3(-6, -1, -6), new Vector3(16, 14, 12)) };
	}

	// Fine rust-brown ore dust where the drill discharges onto the belt: low, short-lived, drifting.
	static ParticleProcessMaterial dustProcess;
	GpuParticles3D Dust()
	{
		dustProcess ??= new ParticleProcessMaterial
		{
			Direction = new Vector3(0, 1, 0), Spread = 60, InitialVelocityMin = .15f, InitialVelocityMax = .35f, Gravity = new Vector3(.1f, -.15f, 0),
			ScaleMin = .4f, ScaleMax = .8f, Color = new Color(.45f, .28f, .18f, .35f),
		};
		if (smokeQuad == null) Smoke().Free(); // builds the shared puff texture and material once
		var mesh = (QuadMesh)smokeQuad.Duplicate();
		mesh.Size = new Vector2(.5f, .5f);
		return new GpuParticles3D { Amount = 10, Lifetime = 1.6f, Preprocess = 2, ProcessMaterial = dustProcess, DrawPass1 = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
	}

	bool FootprintTaken(float x, float z, float margin)
	{
		foreach (var m in FactoryLayout.Machines) if (Mathf.Abs(x - m.X) <= m.Size / 2f + margin && Mathf.Abs(z - m.Z) <= m.Size / 2f + margin) return true;
		foreach (var b in FactoryLayout.Belts)
			if (x >= Mathf.Min(b.X0, b.X1) - .5f - margin && x <= Mathf.Max(b.X0, b.X1) + .5f + margin && z >= Mathf.Min(b.Z0, b.Z1) - .5f - margin && z <= Mathf.Max(b.Z0, b.Z1) + .5f + margin) return true;
		return false;
	}

	// Instanced CC0 scenery (Poly Haven, decimated in Blender): every mesh of a model becomes one MultiMesh.
	// `part` picks one variant out of a multi-variant scan (e.g. fir_tree_01 _b_) and re-centres it.
	const float CellSize = 32f, FarZoom = 30f;
	readonly List<(MultiMesh mm, Mesh near, Mesh far)> farSwaps = new();
	readonly List<MultiMeshInstance3D> farHidden = new();
	readonly List<Vector3> lampSpots = new();
	bool farTrees;

	// Keep every `keep`-th quad (two triangles) of the large card surfaces; small surfaces (trunk, bark) stay whole.
	static ArrayMesh ThinCards(Mesh mesh, int keep)
	{
		var thin = new ArrayMesh();
		for (int s = 0; s < mesh.GetSurfaceCount(); s++)
		{
			var arrays = mesh.SurfaceGetArrays(s);
			var index = (int[])arrays[(int)Mesh.ArrayType.Index];
			var verts = (Vector3[])arrays[(int)Mesh.ArrayType.Vertex];
			if (index != null && verts.Length > 8000)
			{
				var kept = new List<int>(index.Length / keep + 6);
				for (int q = 0; q + 5 < index.Length; q += 6) if ((q / 6) % keep == 0) for (int k = 0; k < 6; k++) kept.Add(index[q + k]);
				arrays[(int)Mesh.ArrayType.Index] = kept.ToArray();
			}
			thin.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
			thin.SurfaceSetMaterial(s, mesh.SurfaceGetMaterial(s));
		}
		return thin;
	}
	void Scatter(string model, List<Transform3D> where, string part = null, Material material = null, float visibleTo = 0, bool detail = false)
	{
		if (where.Count == 0) return;
		var scene = GD.Load<PackedScene>($"res://assets/models/{model}.glb").Instantiate<Node3D>();
		void Visit(Node node, Transform3D parent)
		{
			var local = node is Node3D n3 ? parent * n3.Transform : parent;
			if (part != null && node is MeshInstance3D) local.Origin = new Vector3(0, local.Origin.Y, 0);
			if (node is MeshInstance3D mi && mi.Mesh != null && (part == null || mi.Name.ToString().Contains(part)))
			{
				// One MultiMesh per 32×32-tile cell, not one across the island: Godot culls whole MultiMeshes, so only
				// cells in view (and in the shadow frustum) are drawn. One island-wide MultiMesh cost 44 ms a frame in
				// trees and their shadows on an RTX 5070 (benchmark, 28 Nov 2026).
				var cells = new Dictionary<(int, int), List<Transform3D>>();
				foreach (var t in where)
				{
					var key = (Mathf.FloorToInt(t.Origin.X / CellSize), Mathf.FloorToInt(t.Origin.Z / CellSize));
					if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<Transform3D>();
					list.Add(t);
				}
				// Needle-card meshes (tens of thousands of vertices) get a thinned far version: at overview zoom a card is
				// smaller than a pixel, so every fourth card keeps the crown's silhouette and colour for a quarter of the cost.
				// Trees, measured 29 Nov 2026: each spruce is ~20k faces of scanned trunk and branch meshes (LOD0_001..)
				// plus 5.2k faces of needle cards. From overview zoom the branch scans sit under the crown: they are
				// switched off there, the cards are halved, the main trunk mesh (LOD0) stays.
				string meshName = mi.Name.ToString();
				bool tree = part != null, cardsMesh = meshName.EndsWith("_cards"), hiddenFar = tree && !cardsMesh && meshName.Contains("LOD0_");
				Mesh far = tree && cardsMesh ? ThinCards(mi.Mesh, 2) : null;
				foreach (var list in cells.Values)
				{
					var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mi.Mesh, InstanceCount = list.Count };
					for (int i = 0; i < list.Count; i++) mm.SetInstanceTransform(i, list[i] * local);
					var instance = new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, MaterialOverride = material, VisibilityRangeEnd = visibleTo, VisibilityRangeEndMargin = 20 };
					AddChild(instance);
					if (far != null) farSwaps.Add((mm, mi.Mesh, far));
					if (hiddenFar || detail) farHidden.Add(instance);
					if (model is "nature-fir_tree_01" or "nature-fir_sapling") Clutter(mm); // felled under buildings (trees no longer block building)
				}
			}
			foreach (var child in node.GetChildren()) Visit(child, local);
		}
		Visit(scene, Transform3D.Identity);
		scene.Free();
	}

	Transform3D Placed(float x, float z, float scale, float sink = 0)
	{
		var basis = Basis.FromEuler(new Vector3(rng.RandfRange(-.04f, .04f), rng.RandfRange(0, Mathf.Tau), rng.RandfRange(-.04f, .04f))).Scaled(Vector3.One * scale);
		return new Transform3D(basis, new Vector3(x, Height(x, z) - sink, z));
	}

	// Ground kept free of trees for industry: the copper street and the coal yard (the scripted player builds there too).
	static bool Reserved(float x, float z) => (x > 26 && x < 82 && z > -28 && z < -8) || (x > -20 && x < 8 && z > 26 && z < 48);
	bool Clear(float x, float z) => !(x < -10 && x > -40 && z > -20 && z < 20) && Mathf.Sqrt(x * x + z * z) > 18;

	void BuildGroves()
	{
		var firs = new List<Transform3D>(); var pines = new List<Transform3D>(); var ferns = new List<Transform3D>();
		var shrubs = new List<Transform3D>(); var shrubs2 = new List<Transform3D>(); var saplings = new List<Transform3D>(); var rocks = new List<Transform3D>(); var boulders = new List<Transform3D>(); var stumps = new List<Transform3D>();
		// Scatter attempts scale with the island's area, so density matches the first slice island.
		int attempts = (int)(9000 * (IslandRadius / 62f) * (IslandRadius / 62f));
		for (int k = 0; k < attempts; k++)
		{
			float x = rng.RandfRange(-IslandRadius, IslandRadius), z = rng.RandfRange(-IslandRadius, IslandRadius), y = Height(x, z);
			if (y < 0.35f || !Clear(x, z) || Reserved(x, z)) continue;
			float forest = Noise(x * 0.05f + 11, z * 0.05f);
			if (forest > 0.56f && firs.Count + pines.Count < 1100)
			{
				if (rng.Randf() < 0.6f) firs.Add(Placed(x, z, rng.RandfRange(0.42f, 0.62f))); else pines.Add(Placed(x, z, rng.RandfRange(0.4f, 0.58f)));
				if (rng.Randf() < 0.4f) saplings.Add(Placed(x + rng.RandfRange(-2.5f, 2.5f), z + rng.RandfRange(-2.5f, 2.5f), rng.RandfRange(0.8f, 1.4f)));
				if (rng.Randf() < 0.5f) ferns.Add(Placed(x + rng.RandfRange(-1.5f, 1.5f), z + rng.RandfRange(-1.5f, 1.5f), rng.RandfRange(1.2f, 2f)));
			}
			else if (forest > 0.48f && rng.Randf() < 0.25f) (rng.Randf() < .5f ? shrubs : shrubs2).Add(Placed(x, z, rng.RandfRange(0.6f, 1.1f)));
			// Sparse rock: on the larger island dense clusters repeated as a visible pattern of brown blobs.
			else if (Noise(x * 0.09f + 3, z * 0.09f) > 0.74f && rng.Randf() < 0.07f) rocks.Add(Placed(x, z, rng.RandfRange(0.8f, 1.6f), 0.1f));
			else if (rng.Randf() < 0.004f) boulders.Add(Placed(x, z, rng.RandfRange(0.8f, 1.4f), 0.2f));
			else if (forest > 0.5f && rng.Randf() < 0.02f) stumps.Add(Placed(x, z, rng.RandfRange(1f, 1.4f)));
		}
		// The simulation knows where the trees stand, so sawmills cut what the player sees.
		var standing = new List<(float, float)>(); foreach (var tr in firs) standing.Add((tr.Origin.X, tr.Origin.Z)); foreach (var tr in pines) standing.Add((tr.Origin.X, tr.Origin.Z));
		var youngSpruce = new List<(float, float)>(); foreach (var tr in saplings) youngSpruce.Add((tr.Origin.X, tr.Origin.Z));
		sim.SetTrees(standing, youngSpruce);
		// Scanned spruce (1 unit ≈ 2 m) in three variants, needles baked to alpha cards in Blender; saplings as undergrowth.
		var variants = new[] { "_a_", "_b_", "_c_" };
		for (int v = 0; v < 3; v++)
		{
			Scatter("nature-fir_tree_01", firs.FindAll(t => firs.IndexOf(t) % 3 == v), variants[v]);
			Scatter("nature-fir_tree_01", pines.FindAll(t => pines.IndexOf(t) % 3 == v), variants[(v + 1) % 3]);
		}
		// Undergrowth is sub-pixel from overview zoom: it is switched off there (detail: true).
		Scatter("nature-fir_sapling", saplings, detail: true); Scatter("nature-fern_02", ferns, detail: true);
		foreach (var (cx, cz) in sim.Cleared) HideClutterAt(cx, cz, .5f); // felled in a loaded game
		Scatter("nature-shrub_04", shrubs, detail: true); Scatter("nature-shrub_02", shrubs2, detail: true); Scatter("nature-rock_moss_set_01", rocks, detail: true);
		Scatter("nature-boulder_01", boulders, detail: true); Scatter("nature-tree_stump_01", stumps, detail: true);
		// Harbour clutter around the warehouses.
		var crates = new List<Transform3D>(); var barrels = new List<Transform3D>();
		foreach (var (x, z) in new[] { (-3.2f, 12.2f), (-3.4f, 15.2f), (-3.1f, -0.6f), (-9.6f, -3.2f) })
		{
			crates.Add(Placed(x, z, 1.1f)); crates.Add(Placed(x + 0.9f, z + 0.3f, 1.0f));
			barrels.Add(Placed(x - 0.2f, z + 1.4f, 1.0f));
		}
		Scatter("nature-wooden_crate_01", crates, detail: true); Scatter("nature-wooden_barrels_01", barrels, detail: true);
		BuildHarbour();
	}

	// Pier, boats and a channel marker on the east shore; scanned coast rock around the island.
	void BuildHarbour()
	{
		float shore = 30; for (float x = 10; x < IslandRadius * 1.6f; x += 0.5f) if (Height(x, 18) < 0) { shore = x; break; }
		for (int i = 0; i < 2; i++) Model("nature-modular_wooden_pier", new Vector3(shore - 2 + i * 6f, -Height(shore - 2 + i * 6f, 18) + 0.4f, 18), 90, 0.5f);
		Model("nature-ship_pinnace", new Vector3(shore + 14, -Height(shore + 14, 27) - 1.2f, 27), 75, 0.45f);
		Model("nature-dutch_ship_medium", new Vector3(shore + 10, -Height(shore + 10, 9) - 0.8f, 9), 200, 0.42f);
		Model("nature-lateral_sea_marker", new Vector3(shore + 24, -Height(shore + 24, 14) - 1f, 14), 0, 0.5f);
		Model("nature-ocean_buoy", new Vector3(shore + 20, -Height(shore + 20, 32) - 0.4f, 32), 0, 0.6f);
		// Scanned coast rock at the waterline: find the shore along each bearing and set the rock half in the water.
		var coast = new List<Transform3D>();
		const int coastRocks = 140;
		for (int k = 0; k < coastRocks; k++)
		{
			float a = k * Mathf.Tau / coastRocks + rng.RandfRange(-.05f, .05f); if (Mathf.Abs(Mathf.Wrap(a - 0.25f, -Mathf.Pi, Mathf.Pi)) < 0.3f) continue;
			float r = IslandRadius * .6f; while (r < IslandRadius * 1.6f && Height(Mathf.Cos(a) * r, Mathf.Sin(a) * r) > 0.05f) r += 0.25f;
			var at = new Vector3(Mathf.Cos(a) * r, -0.25f, Mathf.Sin(a) * r);
			var basis = new Basis(Vector3.Up, -a + Mathf.Pi / 2 + rng.RandfRange(-.4f, .4f)).Scaled(Vector3.One * rng.RandfRange(0.06f, 0.1f));
			coast.Add(new Transform3D(basis, at));
		}
		Scatter("nature-coast_rocks_01", coast);
		// The yard lamps are buildings of the simulation now (ColonySim.SeedFromLayout): they use power and slow hostiles.
		// Work lamps over each drill's discharge, so the drill field reads during a swarm.
		if (dusk)
			foreach (var m in FactoryLayout.Machines.FindAll(m => m.Kind == "drill"))
				AddChild(new OmniLight3D { Position = new Vector3(m.X + m.OutX * 1.2f, Height(m.X, m.Z) + 2.4f, m.Z), LightColor = new Color(1f, .78f, .5f), LightEnergy = 1.6f, OmniRange = 5 });
	}

	void BuildHostiles()
	{
		var kinds = new[] { ("runner", 1.0f, 1.6f), ("guard", 1.0f, 1.1f), ("walker", 1.6f, 0.9f), ("drowned", 1.5f, 1.2f), ("runner", 1.0f, 1.7f) };
		for (int i = 0; i < 12; i++)
		{
			var (kind, scale, speed) = kinds[i % kinds.Length];
			float angle = Mathf.DegToRad(30 + i * 7), start = 58; // the slice shows them closing on the colony, not still on the far coast
			var at = new Vector3(Mathf.Cos(angle) * start, 0, Mathf.Sin(angle) * start);
			var node = Model($"creature-{kind}", at, 0, scale);
			walkers.Add(new Walker { Node = node, Start = at, Speed = speed, Phase = i * 0.7f, Heavy = kind is "walker" or "guard", Rig = RigOf(node) });
		}
	}

	void BuildCamera()
	{
		// The player's camera (no depth-of-field: far blur reads as the rejected tilt-shift miniature).
		camera = new GameCamera { Bounds = IslandRadius };
		AddChild(camera);
		camera.Snap(new Vector3(-16, Height(-16, 2), 2), CameraMath.DefaultZoom);
		if (sim?.View is { Length: 3 } v) camera.Snap(new Vector3(v[0], Height(v[0], v[1]), v[1]), v[2]);
		ApplyCameraSettings();
	}

	// ---------- colony state shown by the HUD (slice data, not the simulation) ----------
	readonly ColonyView colony = new();
	Hud hud;
	MeshInstance3D selectionRing;
	void BuildHud()
	{
		// Resources, storage and buildings come from the simulation (SimView.FillView). Power and swarms are not simulated
		// yet (next step): their numbers here are fixed placeholders.
		FillView();
		colony.PowerGenerated = 96; colony.PowerLoad = 71;
		colony.Wave = 0; colony.Day = 1; colony.Countdown = 110; colony.SwarmSide = "North";
		hud = new Hud { View = colony, Camera = camera, Minimap = MinimapTexture(), OnTool = Place, OnAction = Act };
		AddChild(hud);
		selectionRing = new MeshInstance3D
		{
			Mesh = new TorusMesh { InnerRadius = .66f, OuterRadius = .72f, Rings = 48, RingSegments = 4 },
			MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#e6bb74"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = false },
		};
		AddChild(selectionRing);
		Select(null);
	}

	void Select(int? id)
	{
		colony.SelectedId = id;
		var b = colony.Selected;
		selectionRing.Visible = b != null;
		if (b == null) return;
		// The ring hugs the footprint: radius about half its diagonal.
		float r = b.Footprint * .76f;
		selectionRing.Scale = new Vector3(r, .2f, r);
		selectionRing.Position = new Vector3(b.X, Height(b.X, b.Z) + .06f, b.Z);
	}

	// Space pauses and resumes (build orders still work while paused). Caught here, before the HUD: in _UnhandledInput a
	// HUD button that had keyboard focus (a clicked build tab) took the Space press instead (hand test 2 Dec 2026).
	public override void _Input(InputEvent e)
	{
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Space } && !colony.Blocking && sim != null)
		{
			Act("pauseGame"); GetViewport().SetInputAsHandled();
		}
	}

	public override void _UnhandledInput(InputEvent e)
	{
		// Build cards: number keys pick a card of the open tab (as the HUD numbers them); Esc or right click puts it away.
		if (e is InputEventKey { Pressed: true, Echo: false } key && (key.Keycode is >= Key.Key1 and <= Key.Key9 or Key.Key0) && !colony.Blocking)
		{
			var cards = BuildCatalog.Cards[colony.ActiveTab]; int i = key.Keycode == Key.Key0 ? 9 : (int)(key.Keycode - Key.Key1);
			if (i < cards.Length) Place(colony.ActiveTool == cards[i].Type ? null : cards[i].Type);
		}
		// Esc: cancel the tool, else clear the selection, else open or close the menu. F1: help.
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F1 }) { Act("help"); return; }
		if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
		{
			if (colony.TitleOpen) { if (colony.SettingsOpen) Act("settings"); else if (colony.TitleStep != "main") Act("titleBack"); }
			else if (colony.SettingsOpen) Act("settings"); // back to the Esc menu
			else if (colony.HelpOpen) Act("help"); else if (colony.SlotsOpen) Act("closeSlots"); else if (colony.MenuOpen) Act("resume");
			else if (colony.ResearchOpen) Act("research");
			else if (pasting != null || moving != null) { pasting = null; moving = null; } // Esc drops a blueprint or a move first
			else if (colony.ActiveTool != null) Place(null); else if (colony.Group.Count > 0) Act("clearGroup"); else if (colony.SelectedId != null) Select(null); else Act("menu");
			return;
		}
		if (colony.Blocking) return; // the world waits while the title, the menu or help is open
		// A group being moved (beta plan A4): a click sets it down, Shift+click packs what cannot stand there, R turns it.
		if (moving != null)
		{
			if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } put) { Act(put.ShiftPressed ? "placeMovePack" : "placeMove"); return; }
			if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) { moving = null; return; }
			if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.R, CtrlPressed: false }) { moving = BuildTools.Turn(moving); return; }
		}
		// A blueprint in hand (beta plan A3): it follows the cursor; a click places all of it, R turns it, right-click drops it.
		if (pasting != null)
		{
			if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) { Act("placePaste"); return; }
			if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true }) { pasting = null; return; }
			if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.R, CtrlPressed: false }) { pasting = BuildTools.Turn(pasting); return; }
		}
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true })
		{
			if (colony.ActiveTool != null) Place(null); else { Select(null); Act("clearGroup"); }
		}
		// Selecting (owner, 1 Dec 2026: "you cannot mark things or multitask"): a click picks one building, Shift-click adds
		// or removes it from a group, and a drag draws a box that takes everything inside it (belts too).
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb && colony.ActiveTool == null)
		{
			if (mb.Pressed) { boxStart = mb.Position; colony.BoxX0 = colony.BoxX1 = mb.Position.X; colony.BoxY0 = colony.BoxY1 = mb.Position.Y; }
			else if (boxStart is Vector2 from)
			{
				boxStart = null; colony.BoxActive = false;
				if (from.DistanceTo(mb.Position) > 10) BoxSelect(from, mb.Position, mb.ShiftPressed);
				else ClickSelect(mb.Position, mb.ShiftPressed);
			}
		}
		if (e is InputEventMouseMotion drag && boxStart is Vector2 start && colony.ActiveTool == null)
		{
			colony.BoxX1 = drag.Position.X; colony.BoxY1 = drag.Position.Y;
			colony.BoxActive = start.DistanceTo(drag.Position) > 10;
			colony.BoxCount = colony.BoxActive ? InBox(start, drag.Position).Count : 0;
		}
		// Building: a click places the active card; belts are dragged into rows (press, drag, release). Dismantle removes
		// what is clicked. The build card stays active, so a row of machines is click, click, click.
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } click && colony.ActiveTool is string tool && camera.TerrainAt(click.Position) is Vector3 at)
		{
			var tile = (Deposits.Tile(at.X), Deposits.Tile(at.Z));
			if (tool is "belt" or "wall") // belts and barricades are dragged (beta plan A2, A8)
			{
				// A belt pressed on a machine's model starts at its output arrow (the roof hides the tiles behind it).
				if (click.Pressed) beltFrom = tool == "belt" && PickAt(click.Position) is { Kind.Role: ColonySim.Role.Machine or ColonySim.Role.Extractor } m ? (m.X, m.Z) : tile;
				// The release builds the route the preview showed (the hover tile), not a re-projected tile that can differ by one.
				else if (beltFrom is { } from) { BuildBeltRoute(from, (Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ))); beltFrom = null; }
			}
			else if (click.Pressed && tool == "demolish")
			{
				if (sim.At(tile.Item1, tile.Item2) is { } target && !sim.Demolish(target.Id)) Say("The lighthouse cannot be dismantled");
			}
			else if (click.Pressed && tool == "repair")
			{
				if (sim.At(tile.Item1, tile.Item2) is { } target && sim.Repair(target.Id) is string why) Say(why);
			}
			else if (click.Pressed) { var spot = SimFit(tool, at.X, at.Z) is { } snapped ? (snapped.X, snapped.Z) : tile; TryBuild(tool, spot.Item1, spot.Item2); } // the snapped spot the ghost shows
			if (!click.Pressed || tool is not ("belt" or "wall")) UpdatePlacement(at.X, at.Z);
		}
		if (e is InputEventKey { Pressed: true, Echo: false } cmd)
		{
			// R turns the building being placed, or the selected one; U, P and Q act on the selection, as the inspector shows.
			if (cmd.Keycode == Key.R && beltFrom != null) beltZFirst = !beltZFirst; // mid-drag: the other leg first
			// With nothing selected, R and Q act on the belt under the mouse (beta test: a belt laid the wrong way could be neither
			// clicked nor dragged over, only boxed and dismantled).
			else if (cmd.Keycode == Key.R && colony.ActiveTool == null && HoveredBelt() is { } turn) { sim.Rotate(turn.Id); Sfx("belt"); }
			else if (cmd.Keycode == Key.R) { if (colony.ActiveTool != null) { placeDir = (placeDir + 1) % 4; dirByHand = true; UpdatePlacement(colony.HoverX, colony.HoverZ); } else Act("rotate"); }
			if (cmd.Keycode == Key.U) Act("upgrade");
			if (cmd.Keycode == Key.M) Act("move");
			if (cmd.Keycode == Key.I && !cmd.CtrlPressed) Act("report");   // production report (beta plan B6)
			if (cmd.Keycode == Key.T && !cmd.CtrlPressed) Act("research"); // research screen (owner-approved design, 2 Dec 2026)
			if (cmd.Keycode == Key.B && !cmd.CtrlPressed) Act("markers");  // bottleneck markers
			if (cmd.Keycode == Key.P) Act("pause");
			if (cmd.Keycode == Key.F) Act("sort");   // a sorter's item
			if (cmd.Keycode == Key.Q && colony.ActiveTool == null && HoveredBelt() is { } gone) { sim.Demolish(gone.Id); Sfx("belt"); }
			else if (cmd.Keycode == Key.Q) Act("dismantle");
			if (cmd.Keycode == Key.L) Act("aimLight");
			// Z X C V open the build tabs, as their labels show (hand test 2 Dec 2026: the letters did nothing).
			// Ctrl+Z takes back the last build (beta plan A6); Ctrl+C/V are kept free for copy and paste (A3).
			if (cmd.Keycode == Key.Z && cmd.CtrlPressed) Act("undo");
			else if (cmd.Keycode == Key.C && cmd.CtrlPressed) Act("copy");
			else if (cmd.Keycode == Key.V && cmd.CtrlPressed) Act("paste");
			else if (cmd.CtrlPressed) { }
			else if (cmd.Keycode is Key.Z or Key.X or Key.C or Key.V or Key.J)
				colony.ActiveTab = cmd.Keycode switch { Key.Z => "production", Key.J => "fabrication", Key.X => "defense", Key.C => "power", _ => "logistics" };
		}
		if (e is InputEventMouseMotion over) worldMouse = over.Position;
		if (e is InputEventMouseMotion motion && camera.PlayerControl && camera.TerrainAt(motion.Position) is Vector3 g) Hover(g.X, g.Z, colony.ActiveTool == null && PickAt(motion.Position) is { Kind.Role: not ColonySim.Role.Belt });
	}

	// The deposit readout: what lies under the cursor, unless a building stands there (or its model hides the ground). While placing, the grid and the
	// placement readout take over.
	void Hover(float x, float z, bool overModel = false)
	{
		colony.HoverX = x; colony.HoverZ = z;
		if (colony.ActiveTool != null) { colony.Hovered = null; UpdatePlacement(x, z); return; }
		bool building = overModel || colony.Buildings.Exists(b => Mathf.Abs(x - b.X) <= b.Footprint / 2f && Mathf.Abs(z - b.Z) <= b.Footprint / 2f);
		colony.Hovered = building ? null : Deposits.At(x, z);
	}

	// Minimap land texture: land and sea from the island maths and the deposits. Buildings, the swarm, its landing and
	// the camera's view are drawn live over it by the HUD (Hud.MapOverlay).
	ImageTexture MinimapTexture()
	{
		const int w = MapMath.Width, h = MapMath.Height;
		var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		for (int i = 0; i < w; i++)
		for (int j = 0; j < h; j++)
		{
			var (x, z) = MapMath.ToWorld(i / (float)w, j / (float)h);
			float y = Height(x, z), ore = IslandShape.OreStain(x, z);
			var c = y < 0 ? new Color("#17323d") : new Color("#35443d").Lerp(Hud.OreMap, Mathf.Clamp(ore * 1.4f, 0, 1));
			if (y >= 0) c = c.Lerp(Hud.CopperMap, Mathf.Clamp(IslandShape.CopperStain(x, z) * 1.4f, 0, 1)).Lerp(Hud.CoalMap, Mathf.Clamp(IslandShape.CoalStain(x, z) * 1.4f, 0, 1));
			img.SetPixel(i, j, c);
		}
		var texture = ImageTexture.CreateFromImage(img); img.Dispose();
		return texture;
	}

	// ---------- animation ----------
	// Settings › Gameplay: the game pauses when its window loses focus (players only: tooling runs keep going).
	public override void _Notification(int what)
	{
		if (what == NotificationApplicationFocusOut && autoSaves && colony != null && colony.PauseUnfocused && !colony.TitleOpen && !gamePaused)
		{ gamePaused = true; Say("Paused while the game was in the background (Settings › Gameplay)."); }
	}
	Vector2 worldMouse = new(-1, -1); Vector3 hoverFocus; float hoverZoom; // the last mouse position over the world, and the camera it was hovered with
	public override void _Process(double delta)
	{
		float dt = (float)delta, t = (float)Time.GetTicksMsec() / 1000f;
		// The simulation advances in fixed steps; cargo is drawn between them (SimView).
		StepSim(dt); UpdateMusic(delta);
		// The ghost, the ore readout and a belt route follow the ground under a still mouse while the camera moves (hand play
		// 3 Dec 2026: panning with the keys left the readout of the tile the mouse had been over).
		if (camera != null && camera.PlayerControl && (camera.Focus != hoverFocus || camera.Zoom != hoverZoom))
		{
			hoverFocus = camera.Focus; hoverZoom = camera.Zoom;
			if (GetViewport().GetMousePosition() == worldMouse && camera.TerrainAt(worldMouse) is Vector3 g) Hover(g.X, g.Z, colony.ActiveTool == null && PickAt(worldMouse) is { Kind.Role: not ColonySim.Role.Belt });
		}
		// Light slows enemies (owner, 29 Nov 2026): the beam's cone (it turns with beamPivot) and every street lamp.
		float heading = Mathf.DegToRad(beamPivot?.RotationDegrees.Y ?? 0);
		float bx = -Mathf.Sin(heading), bz = -Mathf.Cos(heading), reach = beam?.SpotRange ?? 0, half = Mathf.DegToRad(beam?.SpotAngle ?? 0);
		bool Lit(float x, float z)
		{
			if (LightRules.InBeam(x, z, 0, 0, bx, bz, reach, half)) return true;
			foreach (var l in lampSpots) if (LightRules.InLamp(x, z, l.X, l.Z)) return true;
			return false;
		}
		foreach (var w in walkers) w.Step(dt, Lit);
		StepShowcase(dt);
		// Far trees past FarZoom (with a little hysteresis so it does not flicker at the threshold).
		bool wantFar = farTrees ? camera.Zoom > FarZoom * .9f : camera.Zoom > FarZoom;
		if (wantFar != farTrees)
		{
			farTrees = wantFar;
			foreach (var (mm, near, far) in farSwaps) mm.Mesh = wantFar ? far : near;
			foreach (var hidden in farHidden) hidden.Visible = !wantFar;
		}
		if (benchmarkFrames != null && ++benchmarkTick > 120)
		{
			benchmarkFrames.Add(delta * 1000);
			if (benchmarkFrames.Count == 1) benchmarkStart = Time.GetTicksMsec();
			if (Time.GetTicksMsec() - benchmarkStart > 10000)
			{
				benchmarkFrames.Sort();
				double mean = 0; foreach (var f in benchmarkFrames) mean += f; mean /= benchmarkFrames.Count;
				double low = benchmarkFrames[(int)(benchmarkFrames.Count * .99)];
				GD.Print($"BENCHMARK {DisplayServer.WindowGetSize().X}x{DisplayServer.WindowGetSize().Y} zoom {camera.Zoom:0} swarm {benchmarkSwarm} frames {benchmarkFrames.Count} " +
					$"mean {mean:0.00} ms ({1000 / mean:0} fps) 1%-low {low:0.00} ms ({1000 / low:0} fps) adapter {RenderingServer.GetVideoAdapterName()}");
				GetTree().Quit();
			}
		}
		// Drill steels turn and hammer: a fast percussion stroke riding on steady rotation.
		foreach (var (steel, phase) in bits)
		{
			steel.Position = new Vector3(0, .2f - .05f * Mathf.Abs(Mathf.Sin(t * 14f + phase)), 0);
			steel.RotateY(dt * 9f);
		}
		// Furnace mouths breathe: a slow swell with a quick flicker on top.
		foreach (var (light, phase) in furnaces)
			light.LightEnergy = (dusk ? 3.5f : 1.4f) * (.8f + .15f * Mathf.Sin(t * 1.3f + phase) + .08f * Mathf.Sin(t * 9.7f + phase * 3));
	}

	// --model-sheet=DIR: each defence type at levels 1, 5 and 9 (one per era) side by side on open ground, then a close-up
	// of each, through the game camera with the HUD (owner, 30 Nov 2026: "send a picture of the models, e.g. the turrets,
	// so I can explain the details I want"). Review only: the models are placed free and the swarm is held back.
	async System.Threading.Tasks.Task ModelSheet(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		camera.PlayerControl = false; sim.Countdown = float.MaxValue;
		// Trees, rocks and undergrowth out of the way, so nothing stands in front of the models.
		foreach (var n in FindChildren("*", "MultiMeshInstance3D", true, false)) ((Node3D)n).Visible = false;
		var kinds = new[] { "turret", "gunTurret", "mortar", "pulseTurret", "wall", "lamp" };
		int row = 0;
		foreach (var kind in kinds)
		{
			// Open grass south-east of the lighthouse, well apart so each shot shows one type.
			int z0 = 22 + row * 14, x0 = 24; row++;
			var placed = new List<(int x, int z)>();
			foreach (int level in new[] { 1, 5, 9 })
				for (int x = x0 + placed.Count * 3; x < x0 + 40; x++)
					if (sim.Blocker(kind, x, z0) == null && sim.Build(kind, x, z0, 0, level, free: true) == null) { placed.Add((x, z0)); break; }
			if (placed.Count == 0) { GD.Print($"model sheet: no room for {kind}"); continue; }
			float cx = (placed[0].x + placed[^1].x) / 2f;
			camera.Snap(new Vector3(cx, Height(cx, z0), z0), 4.2f);
			for (int f = 0; f < 20; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{kind}-levels-1-5-9.png");
			camera.Snap(new Vector3(placed[0].x, Height(placed[0].x, z0), z0), 2.4f);
			for (int f = 0; f < 20; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{kind}-close.png");
			GD.Print($"captured {kind} at {string.Join(" ", placed)}");
		}
		GetTree().Quit();
	}

	// --model-shots=DIR: one high-resolution image per model, alone on open grass in the game's light: every building
	// type at levels 1, 5 and 9 (one per era), the lighthouse and the four hostile species (owner, 30 Nov 2026: "I need a
	// high-res image of each model separately", to describe the details he wants). The HUD is hidden for these, as it
	// would cover the model; run with --resolution 3840x2160.
	async System.Threading.Tasks.Task ModelShots(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		camera.PlayerControl = false; sim.Countdown = float.MaxValue; hud.Visible = false;
		// Transparent background (owner: "transparent, only turrets"): everything but the lights is hidden, the sky
		// becomes a clear colour and the window keeps its alpha. Fog and glow would tint the empty pixels, so they are off.
		var env = world.Environment;
		env.BackgroundMode = Godot.Environment.BGMode.ClearColor; env.VolumetricFogEnabled = false; env.GlowEnabled = false; env.SsaoEnabled = false;
		// With the sky gone the sky's ambient light goes too (first try: near-black models); a daylight ambient replaces it.
		env.SdfgiEnabled = false; env.AmbientLightSource = Godot.Environment.AmbientSource.Color;
		env.AmbientLightColor = new Color(.78f, .82f, .9f); env.AmbientLightEnergy = .85f; env.ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled;
		// The game camera's angle, through a long lens: the player's view of the model, filling the frame.
		camera.Fov = CameraMath.FovDegrees / 4f;
		RenderingServer.SetDefaultClearColor(new Color(0, 0, 0, 0));
		GetViewport().TransparentBg = true;
		foreach (var n in GetChildren()) if (n is Node3D n3 && n3 is not Light3D && n3 is not Camera3D && n3 != camera) n3.Visible = false;
		// A free tile (no tree, rock or building) for every turret type, searched outward from open grass.
		int X = 26, Z = 40;
		for (int r = 0, found = 0; r < 30 && found == 0; r++)
			for (int dx = -r; dx <= r && found == 0; dx++)
				for (int dz = -r; dz <= r && found == 0; dz++)
					if (Array.TrueForAll(new[] { "turret", "gunTurret", "mortar", "pulseTurret" }, k => sim.Blocker(k, 26 + dx, 40 + dz) == null)) { X = 26 + dx; Z = 40 + dz; found = 1; }
		async System.Threading.Tasks.Task Shoot(string name, float x, float z, float zoom)
		{
			camera.Snap(new Vector3(x, Height(x, z), z), zoom);
			for (int f = 0; f < 24; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			var image = GetViewport().GetTexture().GetImage();
			image.SavePng($"{dir}/{name}.png");
			GD.Print($"captured {name} {image.GetWidth()}x{image.GetHeight()}");
		}
		foreach (var (id, kind) in ColonySim.Kinds)
		{
			if (kind.Role != ColonySim.Role.Turret) continue;
			foreach (int level in new[] { 1, 5, 9 })
			{
				if (level > kind.MaxLevel) continue;
				string error = sim.Build(id, X, Z, 0, level, free: true);
				if (error != null) { GD.Print($"model shot: {id} not placed ({error})"); continue; }
				var b = sim.Buildings[^1];
				if (simNodes.TryGetValue(b.Id, out var model)) model.Visible = true;
				await Shoot($"{id}-level-{level}", X, Z, 1.15f); // close-up: the turret fills the frame
				sim.Demolish(b.Id);
			}
		}
		GetTree().Quit();
	}

	// --bridge-shot=DIR: a belt line that bridges a barricade and a crossing belt, with plates riding it, through the game
	// camera with the HUD at default and close zoom (review of the belt bridge, owner 30 Nov 2026).
	async System.Threading.Tasks.Task Frames(int n) { for (int f = 0; f < n; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
	void Shoot(string path) { GetViewport().GetTexture().GetImage().SavePng(path); GD.Print("captured " + path); }
	async System.Threading.Tasks.Task TitleShot(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		colony.TitleOpen = true; colony.TitleStep = "main"; await Frames(90); Shoot($"{dir}/title.png");
		Act("newGame"); await Frames(20); Shoot($"{dir}/difficulty.png");
		GetTree().Quit();
	}
	// --select-shot=DIR: a row of machines box-selected, with the group panel (review of multi-selection).
	async System.Threading.Tasks.Task SelectShot(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		foreach (var s in ColonySim.Stored) sim.Stock[s] = 2000;
		for (int i = 0; i < 4; i++) sim.Build("smelter", -20 + i * 4, 8, 0);
		for (int x = -22; x <= -6; x++) sim.Build("belt", x, 11, 0);
		sim.Build("turret", -8, 5, 0); sim.Build("turret", -4, 5, 0);
		camera.Snap(new Vector3(-12, Height(-12, 8), 8), 12); await Frames(30);
		var a = camera.UnprojectPosition(new Vector3(-23, Height(-23, 4), 4)); var b = camera.UnprojectPosition(new Vector3(-3, Height(-3, 12), 12));
		colony.BoxActive = true; colony.BoxX0 = a.X; colony.BoxY0 = a.Y; colony.BoxX1 = b.X; colony.BoxY1 = b.Y; await Frames(5);
		Shoot($"{dir}/box.png");
		colony.BoxActive = false; BoxSelect(a, b, false); await Frames(10); Shoot($"{dir}/group.png");
		Act("upgrade"); await Frames(10); Shoot($"{dir}/group-upgraded.png");
		GetTree().Quit();
	}

	async System.Threading.Tasks.Task StartShot(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		colony.ShowGoals = true; await Frames(90); Shoot($"{dir}/new-game.png");
		GetTree().Quit();
	}

	async System.Threading.Tasks.Task BridgeShot(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		camera.PlayerControl = false; sim.Countdown = float.MaxValue;
		int X = 22, Z = 40;
		for (int tries = 0; tries < 400; tries++)
		{
			bool free = true;
			for (int dx = -1; dx <= 12 && free; dx++) for (int dz = -3; dz <= 3 && free; dz++) if (sim.Blocker("belt", X + dx, Z + dz) != null) free = false;
			if (free) break;
			X += 3; if (X > 70) { X = 22; Z += 4; }
		}
		void B(string kind, int x, int z, int d) { var e = sim.Build(kind, x, z, d, 1, free: true); if (e != null) GD.Print($"bridge shot: {kind} at {x},{z}: {e}"); }
		B("belt", X, Z, 0); B("belt", X + 1, Z, 0); B("bridge", X + 2, Z, 0);
		B("wall", X + 3, Z, 0); B("wall", X + 3, Z - 1, 0); B("wall", X + 3, Z + 1, 0);
		for (int z = Z - 3; z <= Z + 3; z++) B("belt", X + 4, z, 1);
		B("bridge", X + 6, Z, 0); for (int x = X + 7; x <= X + 10; x++) B("belt", x, Z, 0);
		var first = sim.At(X, Z); var crossing = sim.At(X + 4, Z - 3);
		for (int f = 0; f < 600; f++)
		{
			if (f % 20 == 0) { first.Cargo.Insert(0, new ColonySim.Cargo { Item = "plate", Pos = 0, PrevX = X - .5f, PrevZ = Z, X = X - .5f, Z = Z }); crossing.Cargo.Insert(0, new ColonySim.Cargo { Item = "coal", Pos = 0, PrevX = X + 4, PrevZ = Z - 3.5f, X = X + 4, Z = Z - 3.5f }); }
			await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
		}
		foreach (var (name, zoom) in new[] { ("default", CameraMath.DefaultZoom), ("close", 4.5f) })
		{
			camera.Snap(new Vector3(X + 5, Height(X + 5, Z), Z), zoom);
			for (int f = 0; f < 20; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/bridge-{name}.png");
			GD.Print($"captured bridge-{name}");
		}
		GetTree().Quit();
	}

	async System.Threading.Tasks.Task Capture(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		// Every shot goes through the player's camera with the HUD on: what the player sees, nothing staged.
		camera.PlayerControl = false;
		// The factory has run for 45 s of simulation, so belts carry cargo and storage has filled (real production).
		sim.Advance(900);
		GD.Print($"simulated 45 s: plate {sim.Stock["plate"]}, gear {sim.Stock["gear"]}, wood {sim.Stock["wood"]}");
		var shots = new (string name, Vector3 focus, float zoom)[]
		{
			("island", new Vector3(0, 0, 0), CameraMath.MaxZoom),
			("overview", new Vector3(-8, 0, 0), 48),
			("factory", new Vector3(-16, 0, 2), CameraMath.DefaultZoom),
			("close", new Vector3(-13.8f, 0, 4.5f), 5.5f),
			("drills", new Vector3(-26, 0, -10), 8f),
			("warehouses", new Vector3(-2, 0, 7), 8f),
			("assemblers", new Vector3(-16, 0, 11), 8f),
			("lighthouse", new Vector3(1.5f, 0, 0), 6f),
			// Content wave 1: the workshop row (kiln, rivet press, sorter, shell works, accumulator) and the gate line with its traps.
			("workshop", new Vector3(18, 0, 24), 14f),
			("gate-traps", new Vector3(15, 0, 3), 9f),
			("iron-line", new Vector3(-18, 0, -18), 10f),
		};
		// Review shots of the inspector: a running smelter, a drill, and the shortage state (stock lowered for this shot only).
		var inspectorShots = new (string name, string kind, int level, bool shortage)[] { ("inspector-smelter", "smelter", 5, false), ("inspector-drill", "drill", 8, false), ("inspector-shortage", "smelter", 9, true) };
		foreach (var s in shots)
		{
			camera.Snap(new Vector3(s.focus.X, Height(s.focus.X, s.focus.Z), s.focus.Z), s.zoom);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			var image = GetViewport().GetTexture().GetImage();
			image.SavePng($"{dir}/{(dusk ? "dusk-" : "")}{s.name}.png");
			GD.Print($"captured {s.name}");
		}
		// The deposit readout as the player sees it with the cursor on open ore ground beside the drills.
		{
			var (hx, hz) = (IslandShape.OreX - 6.5f, IslandShape.OreZ + 2f);
			camera.Snap(new Vector3(-26, Height(-26, -10), -10), CameraMath.DefaultZoom);
			Hover(hx, hz);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{(dusk ? "dusk-" : "")}deposit-hover.png");
			GD.Print($"captured deposit-hover ({colony.Hovered?.Name ?? "nothing"} at {hx:0.0},{hz:0.0}, {oreLumpCount} ore lumps)");
			colony.Hovered = null;
		}
		// Placing an iron drill at the edge of the deposit: the grid, the amber deposit edge and the ghost, as the player sees it.
		{
			var spot = (x: IslandShape.OreX, z: IslandShape.OreZ);
			for (float a = 0; a < Mathf.Tau && spot.x == IslandShape.OreX; a += .05f)
				for (float d = 4; d < 20; d += .5f)
				{
					float x = IslandShape.OreX + Mathf.Cos(a + 2.4f) * d, z = IslandShape.OreZ + Mathf.Sin(a + 2.4f) * d;
					var f = Deposits.Check("drill", x, z);
					if (f.Ok && f.OreTiles >= 3 && f.OreTiles <= 6) { spot = (x, z); break; }
				}
			Select(null); Place("drill");
			camera.Snap(new Vector3(spot.x + 2, Height(spot.x, spot.z), spot.z - 1), CameraMath.DefaultZoom);
			Hover(spot.x, spot.z);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{(dusk ? "dusk-" : "")}place-drill-edge.png");
			var fit = colony.Placement;
			GD.Print($"captured place-drill-edge (drill at {fit.X},{fit.Z}: {fit.OreTiles}/{fit.Tiles} ore tiles, {(fit.Ok ? "fits" : fit.Blocked)})");
			// Then build it, with a belt row from its outlet east into the ore collector, and let it run: ore flows in.
			placeDir = 0;
			TryBuild("drill", fit.X, fit.Z);
			var (ox, oz) = ColonySim.Edge(fit.X, fit.Z, 3, 0);
			BuildBeltRow((ox, oz), (-27, oz));
			Place(null);
			for (int f = 0; f < 400; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			camera.Snap(new Vector3(fit.X + 4, Height(fit.X, fit.Z), fit.Z), 8f);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{(dusk ? "dusk-" : "")}play-built.png");
			var built = sim.Buildings.FindLast(b => b.Kind.Id == "drill");
			GD.Print($"captured play-built (drill {built.X},{built.Z} level {built.Level}, {sim.Buildings.FindAll(b => b.Kind.Id == "belt").Count} belt tiles, notice {notice ?? "none"}, wood {sim.Stock["wood"]})");
		}
		// The live input path, as a player uses it: real mouse events through Godot's input system pick the smelter card's
		// tool, click a spot to build, then drag a belt row. The log says what the simulation got.
		{
			var spot = new Vector3(-30, 0, 22);
			camera.Snap(new Vector3(spot.X, Height(spot.X, spot.Z), spot.Z), CameraMath.DefaultZoom);
			for (int f = 0; f < 8; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			Vector2 Screen(float x, float z) => camera.UnprojectPosition(new Vector3(x, Height(x, z), z));
			void Mouse(Vector2 at, bool? press)
			{
				Input.ParseInputEvent(new InputEventMouseMotion { Position = at, GlobalPosition = at });
				if (press is bool p) Input.ParseInputEvent(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = p, Position = at, GlobalPosition = at });
			}
			int before = sim.Buildings.Count;
			Place("smelter"); Mouse(Screen(spot.X, spot.Z), true); Mouse(Screen(spot.X, spot.Z), false);
			for (int f = 0; f < 4; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			Place("belt"); Mouse(Screen(spot.X + 3, spot.Z), true); Mouse(Screen(spot.X + 9, spot.Z), null); Mouse(Screen(spot.X + 9, spot.Z), false);
			for (int f = 0; f < 4; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			Place(null);
			for (int f = 0; f < 12; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/play-click.png");
			bool smelter = sim.At((int)spot.X, (int)spot.Z) is { Kind.Id: "smelter" };
			int row = 0; for (int x = (int)spot.X + 3; x <= (int)spot.X + 9; x++) if (sim.At(x, (int)spot.Z) is { Kind.Id: "belt", Dir: 0 }) row++;
			GD.Print($"captured play-click (mouse built: smelter {(smelter ? "yes" : "no")}, belt row {row}/7 facing east, {sim.Buildings.Count - before} new, notice {notice ?? "none"})");
		}
		// Wood: a sawmill at the edge of the nearest grove, then 30 s of play; the log says what it cut.
		{
			(int x, int z) best = (0, 0); int most = 0;
			for (int r = 20; r < 70 && most < 12; r += 2)
				for (int a = 0; a < 48; a++)
				{
					int x = Mathf.RoundToInt(Mathf.Cos(a * Mathf.Tau / 48) * r), z = Mathf.RoundToInt(Mathf.Sin(a * Mathf.Tau / 48) * r);
					if (sim.Blocker("sawmill", x, z) == null && sim.TreesNear(x, z) > most) { most = sim.TreesNear(x, z); best = (x, z); }
				}
			int wood = sim.Stock["wood"];
			placeDir = 0; TryBuild("sawmill", best.x, best.z);
			sim.Advance(20 * 30);
			camera.Snap(new Vector3(best.x, Height(best.x, best.z), best.z), 8f);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/play-sawmill.png");
			GD.Print($"captured play-sawmill ({best.x},{best.z}, {most} trees in reach, wood {wood} → {sim.Stock["wood"]} after 30 s, notice {notice ?? "none"})");
		}
		// Content wave 1 for review: every new building on open ground near the lighthouse, with a Fog Spitter, an elite and the Boss walker.
		{
			foreach (var tech in ColonySim.Techs) sim.Researched.Add(tech.Id);
			foreach (var item in ColonySim.Stored) sim.Stock[item] = Math.Max(sim.Stock[item], 2000);
			int cx = 26, cz = -22; var placed = new List<string>();
			void Put(string kind, int x, int z, int dir = 0)
			{
				for (int r = 0; r < 6; r++) for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++)
					if (sim.Blocker(kind, x + dx, z + dz) == null && sim.Build(kind, x + dx, z + dz, dir) == null) { placed.Add(kind); return; }
			}
			Put("kiln", cx - 10, cz - 6); Put("crusher", cx - 5, cz - 6); Put("rivetPress", cx, cz - 6); Put("shellWorks", cx + 5, cz - 6); Put("accumulator", cx + 11, cz - 6);
			Put("sorter", cx - 8, cz); Put("overflow", cx - 6, cz); Put("gate", cx - 2, cz, 1); Put("searchlight", cx + 2, cz); Put("spikeTrap", cx + 5, cz); Put("tarTrap", cx + 7, cz);
			ColonySim.Hostile Foe(string species, float x, float z, string elite = null, float scale = 1) => new() { Id = 9000 + sim.Hostiles.Count, Species = species, Elite = elite, X = x, Z = z, PrevX = x, PrevZ = z, Hp = 100 * scale, MaxHp = 100 * scale, Speed = 0, Damage = 0, Light = 1 };
			sim.Hostiles.Add(Foe("spitter", cx + 2, cz + 5)); sim.Hostiles.Add(Foe("runner", cx - 2, cz + 5, "armoured")); sim.Hostiles.Add(Foe("walker", cx + 8, cz + 7, "boss", 15));
			for (int f = 0; f < 30; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			camera.Snap(new Vector3(cx, Height(cx, cz), cz), 12f);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{(dusk ? "dusk-" : "")}content-wave1.png");
			GD.Print($"captured content-wave1 (placed {placed.Count}/11: {string.Join(",", placed)})");
			sim.Hostiles.Clear();
		}
		foreach (var s in inspectorShots)
		{
			var target = colony.Buildings.Find(b => b.Type == s.kind && b.Level == s.level);
			if (target == null) continue;
			var saved = new Dictionary<string, int>(sim.Stock);
			if (s.shortage) { sim.Stock["plate"] = 31; sim.Stock["steel"] = 2; }
			Select(target.Id);
			camera.Snap(new Vector3(target.X - 3, Height(target.X, target.Z), target.Z + 1), 9f);
			for (int f = 0; f < 20; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			GetViewport().GetTexture().GetImage().SavePng($"{dir}/{s.name}.png");
			GD.Print($"captured {s.name}");
			foreach (var (item, n) in saved) sim.Stock[item] = n;
		}
		GetTree().Quit();
	}

	class Walker
	{
		public Node3D Node; public Vector3 Start; public float Speed, Phase, Travel; public bool Heavy;
		public AnimationPlayer Rig;      // rigged species (Shore Runner): skeletal walk, attack, hit, death
		public float StrideLength = .9f; // tiles per walk cycle: playback follows distance covered, so feet do not slide
		public float LightFactor = 1f;   // owner rule: light slows enemies (LightRules)
		public void Step(float dt, Func<float, float, bool> lit = null)
		{
			var here = Node.Position;
			LightFactor = LightRules.Ease(LightFactor, lit?.Invoke(here.X, here.Z) ?? false, dt);
			float speed = Speed * LightFactor;
			Travel += speed * dt;
			var dir = (-Start).Normalized();
			var at = Start + dir * Mathf.PosMod(Travel, Start.Length() - 24f);
			if (Rig != null)
			{
				Node.Position = new Vector3(at.X, Height(at.X, at.Z), at.Z);
				Node.Rotation = new Vector3(0, Mathf.Atan2(dir.X, dir.Z), 0);
				if (Rig.CurrentAnimation != "walk") Rig.Play("walk");
				Rig.SpeedScale = speed / StrideLength * (float)Rig.GetAnimation("walk").Length;
				return;
			}
			float gait = Mathf.Sin(Travel * (Heavy ? 2.2f : 4.5f) + Phase);
			Node.Position = new Vector3(at.X, Height(at.X, at.Z) + Mathf.Abs(gait) * (Heavy ? 0.12f : 0.06f), at.Z);
			Node.Rotation = new Vector3(Mathf.Abs(gait) * 0.04f, Mathf.Atan2(dir.X, dir.Z), gait * (Heavy ? 0.06f : 0.04f));
		}
	}

	// The rigged model's AnimationPlayer, with the walk set to loop.
	static AnimationPlayer RigOf(Node node)
	{
		var player = node.FindChildren("*", "AnimationPlayer", true, false) is { Count: > 0 } found ? (AnimationPlayer)found[0] : null;
		if (player != null && player.HasAnimation("walk")) player.GetAnimation("walk").LoopMode = Animation.LoopModeEnum.Linear;
		return player;
	}

	// --showcase: one Shore Runner close to the camera runs through its actions for review (stills and the movie
	// writer). Presentation only. Sequence (seconds): walk 0–3, attack 3–4, walk 4–5.5, hit 5.5–6.2, walk 6.2–8, death 8–10.
	List<double> benchmarkFrames; int benchmarkTick, benchmarkSwarm; ulong benchmarkStart;
	Node3D showcaseRunner; AnimationPlayer showcaseRig; float showcaseTime = -1; string showcaseState = "";
	static readonly Vector3 ShowcaseAt = new(-6, 0, 17);
	const float ShowcaseYaw = 20f; // walking toward the camera at a slight angle, so legs and body both read
	void BuildShowcase()
	{
		showcaseRunner = Model("creature-runner", ShowcaseAt, ShowcaseYaw, 1.0f);
		showcaseRig = RigOf(showcaseRunner);
		showcaseTime = 0;
	}

	void StepShowcase(float dt)
	{
		if (showcaseRig == null || showcaseTime < 0) return;
		showcaseTime += dt;
		float t = showcaseTime % 11f;
		string want = t < 3 ? "walk" : t < 4 ? "attack" : t < 5.5f ? "walk" : t < 6.2f ? "hit" : t < 8 ? "walk" : "death";
		bool walking = want == "walk";
		float yaw = Mathf.DegToRad(ShowcaseYaw);
		if (walking) showcaseRunner.Position += new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * .35f * dt;
		if (t < .05f) showcaseRunner.Position = new Vector3(ShowcaseAt.X, Height(ShowcaseAt.X, ShowcaseAt.Z), ShowcaseAt.Z);
		if (want != showcaseState)
		{
			showcaseState = want;
			showcaseRig.Play(want, .15f);
			showcaseRig.SpeedScale = walking ? .35f / .9f * (float)showcaseRig.GetAnimation("walk").Length : 1f;
		}
	}
}
