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
	readonly List<Belt> belts = new();
	readonly List<Walker> walkers = new();
	readonly RandomNumberGenerator rng = new() { Seed = 417 };
	WorldEnvironment world; DirectionalLight3D sun; SpotLight3D beam; Node3D beamPivot; GameCamera camera;
	bool dusk;

	public override void _Ready()
	{
		var args = OS.GetCmdlineUserArgs();
		dusk = Array.Exists(args, a => a == "--dusk");
		BuildEnvironment();
		BuildIsland();
		BuildSea();
		BuildFactory();
		BuildGroves();
		BuildHostiles();
		BuildCamera();
		BuildHud();
		var capture = Array.Find(args, a => a.StartsWith("--capture="));
		if (capture != null) _ = Capture(capture.Substring("--capture=".Length));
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
			TonemapExposure = dusk ? 0.8f : 1.15f,
			SsaoEnabled = true, SsaoRadius = 1.2f, SsaoIntensity = 1.6f,
			SdfgiEnabled = true, SdfgiUseOcclusion = true, SdfgiCascades = 4, SdfgiMinCellSize = 0.25f,
			GlowEnabled = true, GlowIntensity = dusk ? 1.1f : 0.35f, GlowBloom = 0.05f,
			VolumetricFogEnabled = true,
			VolumetricFogDensity = dusk ? 0.022f : 0.004f,
			VolumetricFogAlbedo = dusk ? new Color(0.62f, 0.66f, 0.72f) : new Color(0.88f, 0.92f, 0.96f),
			VolumetricFogAnisotropy = 0.6f,
			AdjustmentEnabled = true, AdjustmentSaturation = dusk ? 0.85f : 0.96f, AdjustmentContrast = 1.04f,
		};
		env.SkyRotation = new Vector3(0, Mathf.DegToRad(140), 0);
		if (dusk) env.BackgroundEnergyMultiplier = 0.35f;
		world = new WorldEnvironment { Environment = env };
		AddChild(world);
		sun = new DirectionalLight3D
		{
			// A lower, warmer late-morning sun: longer shadows model the rooflines and rock, and grazing
			// light picks out the wet iron ground. Noon-high light flattened everything into a diorama.
			LightColor = dusk ? new Color(1f, 0.62f, 0.42f) : new Color(1f, 0.9f, 0.76f),
			LightEnergy = dusk ? 0.55f : 2.3f,
			ShadowEnabled = true, DirectionalShadowMaxDistance = 160f, ShadowBlur = 1.2f,
			RotationDegrees = dusk ? new Vector3(-12, 120, 0) : new Vector3(-30, 128, 0),
		};
		AddChild(sun);
	}

	// ---------- terrain ----------
	public static float Height(float x, float z) => IslandShape.Height(x, z);
	public static float Noise(float x, float z) => IslandShape.Noise(x, z);

	void BuildIsland()
	{
		const int n = 220; const float size = 170f;
		var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
		for (int i = 0; i <= n; i++)
		for (int j = 0; j <= n; j++)
		{
			float x = -size / 2 + size * i / n, z = -size / 2 + size * j / n, y = Height(x, z), r = Mathf.Sqrt(x * x + z * z);
			float sand = Mathf.SmoothStep(0.55f, 0.05f, y);
			float granite = Mathf.SmoothStep(0.62f, 0.85f, Noise(x * 0.09f + 3, z * 0.09f)) * (1 - sand);
			float gravel = Mathf.SmoothStep(22f, 12f, r) * 0.7f * (1 - sand);
			float meadow = Mathf.SmoothStep(0.45f, 0.8f, Noise(x * 0.06f - 5, z * 0.06f + 2)) * 0.85f * (1 - sand - gravel);
			st.SetColor(new Color(meadow, sand, granite, gravel));
			st.SetUV(new Vector2(x, z));
			st.SetUV2(new Vector2(IslandShape.OreStain(x, z), 0));
			st.AddVertex(new Vector3(x, y, z));
		}
		for (int i = 0; i < n; i++)
		for (int j = 0; j < n; j++)
		{
			int a = i * (n + 1) + j, b = a + n + 1;
			// Godot treats clockwise triangles (seen from above) as front faces.
			st.AddIndex(a); st.AddIndex(b); st.AddIndex(a + 1);
			st.AddIndex(b); st.AddIndex(b + 1); st.AddIndex(a + 1);
		}
		st.GenerateNormals();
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
		AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat, Name = "Island" });
	}

	void BuildSea()
	{
		var plane = new PlaneMesh { Size = new Vector2(900, 900), SubdivideWidth = 220, SubdivideDepth = 220 };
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

	void BuildFactory()
	{
		Model("lighthouse", new Vector3(0, 0, 0), 20); Register("lighthouse", 1, 0, 0);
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
		for (int k = 0; k < 160 && outcrops.Count < 60; k++)
		{
			float x = IslandShape.OreX + rng.RandfRange(-9, 9), z = IslandShape.OreZ + rng.RandfRange(-12, 12), stain = IslandShape.OreStain(x, z);
			if (Mathf.Abs(x + 26) < 1.6f || rng.Randf() > stain) continue;
			// Big half-buried slabs in the core, smaller broken pieces towards the rim.
			outcrops.Add(Placed(x, z, rng.RandfRange(0.4f, 0.6f) + 0.45f * stain, 0.1f + 0.08f * stain));
		}
		for (int k = 0; k < 200 && pebbles.Count < 90; k++)
		{
			float x = IslandShape.OreX + rng.RandfRange(-11, 11), z = IslandShape.OreZ + rng.RandfRange(-14, 14), stain = IslandShape.OreStain(x, z);
			if (Mathf.Abs(x + 26) > 1.2f && stain > 0.08f && rng.Randf() < 0.4f + stain) pebbles.Add(Placed(x, z, rng.RandfRange(0.1f, 0.2f), 0.04f));
		}
		Scatter("nature-boulder_01", outcrops, null, ironStone);
		Scatter("nature-boulder_01", pebbles, null, ironStone);
		// Levels 1-3 side by side: type reads from silhouette and roof colour, level from painted roof bands and growth.
		int lv = 0;
		foreach (var z in new[] { -13f, -6f, 1f })
		{
			Model($"drill-{1 + lv % 3}", new Vector3(-30, 0, z), 0); Register("drill", 1 + lv % 3, -30, z);
			Model($"drill-{1 + (lv + 1) % 3}", new Vector3(-22, 0, z), 180); Register("drill", 1 + (lv + 1) % 3, -22, z);
			lv++;
		}
		AddBelt(new Vector3(-26, 0, -15), new Vector3(-26, 0, 6), 3.4f, new Color(0.75f, 0.45f, 0.33f));
		// Smelter column fed from the collector, plates to two warehouses.
		AddBelt(new Vector3(-26, 0, 6), new Vector3(-12, 0, 6), 3.4f, new Color(0.75f, 0.45f, 0.33f));
		for (int i = 0; i < 3; i++)
		{
			float x = -18 + i * 4.2f;
			Model($"smelter-{1 + i}", new Vector3(x, 0, 2.2f), 0); Register("smelter", 1 + i, x, 2.2f);
			Model($"smelter-{3 - i}", new Vector3(x, 0, 9.8f), 180); Register("smelter", 3 - i, x, 9.8f);
		}
		AddBelt(new Vector3(-12, 0, 6), new Vector3(-6, 0, 6), 2.6f, new Color(0.7f, 0.72f, 0.74f), true);
		Model("warehouse-3", new Vector3(-6.5f, 0, 13.5f), 180); Register("warehouse", 3, -6.5f, 13.5f);
		Model("warehouse-1", new Vector3(-6.5f, 0, -1.8f), 0); Register("warehouse", 1, -6.5f, -1.8f);
		AddBelt(new Vector3(-6, 0, 6), new Vector3(-6, 0, 10.8f), 2.6f, new Color(0.7f, 0.72f, 0.74f), true);
	}

	void AddBelt(Vector3 from, Vector3 to, float speed, Color cargo, bool plates = false)
	{
		var dir = (to - from); float length = dir.Length(); var mid = (from + to) / 2;
		float yaw = Mathf.Atan2(dir.X, dir.Z);
		var frame = new Node3D { Position = new Vector3(mid.X, Height(mid.X, mid.Z) + 0.2f, mid.Z), Rotation = new Vector3(0, yaw, 0) };
		AddChild(frame);
		var rubber = new StandardMaterial3D { AlbedoColor = new Color(0.08f, 0.08f, 0.09f), Roughness = 0.9f };
		var steel = Surface("steel-plate", new Color(0.45f, 0.5f, 0.52f), 1.5f);
		frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.62f, 0.06f, length) }, MaterialOverride = rubber });
		foreach (var s in new[] { -0.36f, 0.36f })
			frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.08f, 0.18f, length) }, MaterialOverride = steel, Position = new Vector3(s, 0.02f, 0) });
		for (float d = -length / 2 + 0.5f; d < length / 2; d += 1.2f)
			frame.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.9f, 0.1f, 0.1f) }, MaterialOverride = steel, Position = new Vector3(0, -0.18f, d) });
		var cargoMat = plates ? Surface("steel-plate", cargo, 3f) : Surface("rust", cargo, 3f);
		var belt = new Belt { Frame = frame, Length = length, Speed = speed };
		for (float d = 0; d < length; d += 0.55f)
		{
			var item = new MeshInstance3D { Mesh = plates ? new BoxMesh { Size = new Vector3(0.36f, 0.05f, 0.36f) } : new SphereMesh { Radius = 0.14f, Height = 0.2f, RadialSegments = 7, Rings = 4 }, MaterialOverride = cargoMat };
			if (!plates) item.Scale = new Vector3(rng.RandfRange(.8f, 1.3f), 1, rng.RandfRange(.8f, 1.3f));
			frame.AddChild(item); belt.Items.Add(item); belt.Offsets.Add(d);
		}
		belts.Add(belt);
	}

	// Instanced CC0 scenery (Poly Haven, decimated in Blender): every mesh of a model becomes one MultiMesh.
	// `part` picks one variant out of a multi-variant scan (e.g. fir_tree_01 _b_) and re-centres it.
	void Scatter(string model, List<Transform3D> where, string part = null, Material material = null)
	{
		if (where.Count == 0) return;
		var scene = GD.Load<PackedScene>($"res://assets/models/{model}.glb").Instantiate<Node3D>();
		void Visit(Node node, Transform3D parent)
		{
			var local = node is Node3D n3 ? parent * n3.Transform : parent;
			if (part != null && node is MeshInstance3D) local.Origin = new Vector3(0, local.Origin.Y, 0);
			if (node is MeshInstance3D mi && mi.Mesh != null && (part == null || mi.Name.ToString().Contains(part)))
			{
				var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mi.Mesh, InstanceCount = where.Count };
				for (int i = 0; i < where.Count; i++) mm.SetInstanceTransform(i, where[i] * local);
				AddChild(new MultiMeshInstance3D { Multimesh = mm, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, MaterialOverride = material });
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

	bool Clear(float x, float z) => !(x < -10 && x > -40 && z > -20 && z < 20) && Mathf.Sqrt(x * x + z * z) > 18;

	void BuildGroves()
	{
		var firs = new List<Transform3D>(); var pines = new List<Transform3D>(); var ferns = new List<Transform3D>();
		var shrubs = new List<Transform3D>(); var shrubs2 = new List<Transform3D>(); var saplings = new List<Transform3D>(); var rocks = new List<Transform3D>(); var boulders = new List<Transform3D>(); var stumps = new List<Transform3D>();
		for (int k = 0; k < 9000; k++)
		{
			float x = rng.RandfRange(-62, 62), z = rng.RandfRange(-62, 62), y = Height(x, z);
			if (y < 0.35f || !Clear(x, z)) continue;
			float forest = Noise(x * 0.05f + 11, z * 0.05f);
			if (forest > 0.56f && firs.Count + pines.Count < 520)
			{
				if (rng.Randf() < 0.6f) firs.Add(Placed(x, z, rng.RandfRange(0.42f, 0.62f))); else pines.Add(Placed(x, z, rng.RandfRange(0.4f, 0.58f)));
				if (rng.Randf() < 0.4f) saplings.Add(Placed(x + rng.RandfRange(-2.5f, 2.5f), z + rng.RandfRange(-2.5f, 2.5f), rng.RandfRange(0.8f, 1.4f)));
				if (rng.Randf() < 0.5f) ferns.Add(Placed(x + rng.RandfRange(-1.5f, 1.5f), z + rng.RandfRange(-1.5f, 1.5f), rng.RandfRange(1.2f, 2f)));
			}
			else if (forest > 0.48f && rng.Randf() < 0.25f) (rng.Randf() < .5f ? shrubs : shrubs2).Add(Placed(x, z, rng.RandfRange(0.6f, 1.1f)));
			else if (Noise(x * 0.09f + 3, z * 0.09f) > 0.7f && rng.Randf() < 0.3f) rocks.Add(Placed(x, z, rng.RandfRange(0.8f, 1.6f), 0.1f));
			else if (rng.Randf() < 0.004f) boulders.Add(Placed(x, z, rng.RandfRange(0.8f, 1.4f), 0.2f));
			else if (forest > 0.5f && rng.Randf() < 0.02f) stumps.Add(Placed(x, z, rng.RandfRange(1f, 1.4f)));
		}
		// Scanned spruce (1 unit ≈ 2 m) in three variants, needles baked to alpha cards in Blender; saplings as undergrowth.
		var variants = new[] { "_a_", "_b_", "_c_" };
		for (int v = 0; v < 3; v++)
		{
			Scatter("nature-fir_tree_01", firs.FindAll(t => firs.IndexOf(t) % 3 == v), variants[v]);
			Scatter("nature-fir_tree_01", pines.FindAll(t => pines.IndexOf(t) % 3 == v), variants[(v + 1) % 3]);
		}
		Scatter("nature-fir_sapling", saplings); Scatter("nature-fern_02", ferns);
		Scatter("nature-shrub_04", shrubs); Scatter("nature-shrub_02", shrubs2); Scatter("nature-rock_moss_set_01", rocks); Scatter("nature-boulder_01", boulders); Scatter("nature-tree_stump_01", stumps);
		// Harbour clutter around the warehouses.
		var crates = new List<Transform3D>(); var barrels = new List<Transform3D>();
		foreach (var (x, z) in new[] { (-3.2f, 12.2f), (-3.4f, 15.2f), (-3.1f, -0.6f), (-9.6f, -3.2f) })
		{
			crates.Add(Placed(x, z, 1.1f)); crates.Add(Placed(x + 0.9f, z + 0.3f, 1.0f));
			barrels.Add(Placed(x - 0.2f, z + 1.4f, 1.0f));
		}
		Scatter("nature-wooden_crate_01", crates); Scatter("nature-wooden_barrels_01", barrels);
		BuildHarbour();
	}

	// Pier, boats and a channel marker on the east shore; scanned coast rock around the island.
	void BuildHarbour()
	{
		float shore = 30; for (float x = 10; x < 80; x += 0.5f) if (Height(x, 18) < 0) { shore = x; break; }
		for (int i = 0; i < 2; i++) Model("nature-modular_wooden_pier", new Vector3(shore - 2 + i * 6f, -Height(shore - 2 + i * 6f, 18) + 0.4f, 18), 90, 0.5f);
		Model("nature-ship_pinnace", new Vector3(shore + 14, -Height(shore + 14, 27) - 1.2f, 27), 75, 0.45f);
		Model("nature-dutch_ship_medium", new Vector3(shore + 10, -Height(shore + 10, 9) - 0.8f, 9), 200, 0.42f);
		Model("nature-lateral_sea_marker", new Vector3(shore + 24, -Height(shore + 24, 14) - 1f, 14), 0, 0.5f);
		Model("nature-ocean_buoy", new Vector3(shore + 20, -Height(shore + 20, 32) - 0.4f, 32), 0, 0.6f);
		// Scanned coast rock at the waterline: find the shore along each bearing and set the rock half in the water.
		var coast = new List<Transform3D>();
		for (int k = 0; k < 40; k++)
		{
			float a = k * Mathf.Tau / 40 + rng.RandfRange(-.05f, .05f); if (Mathf.Abs(Mathf.Wrap(a - 0.25f, -Mathf.Pi, Mathf.Pi)) < 0.3f) continue;
			float r = 30; while (r < 90 && Height(Mathf.Cos(a) * r, Mathf.Sin(a) * r) > 0.05f) r += 0.25f;
			var at = new Vector3(Mathf.Cos(a) * r, -0.25f, Mathf.Sin(a) * r);
			var basis = new Basis(Vector3.Up, -a + Mathf.Pi / 2 + rng.RandfRange(-.4f, .4f)).Scaled(Vector3.One * rng.RandfRange(0.06f, 0.1f));
			coast.Add(new Transform3D(basis, at));
		}
		Scatter("nature-coast_rocks_01", coast);
		var lamps = new List<Transform3D>();
		foreach (var (x, z) in new[] { (-12f, 4f), (-12f, 8f), (-3f, 6f), (6f, 14f), (12f, 16f) }) lamps.Add(new Transform3D(Basis.Identity.Scaled(Vector3.One * 0.55f), new Vector3(x, Height(x, z), z)));
		Scatter("nature-street_lamp_01", lamps);
	}

	void BuildHostiles()
	{
		var kinds = new[] { ("runner", 1.0f, 1.6f), ("guard", 1.0f, 1.1f), ("walker", 1.6f, 0.9f), ("drowned", 4.5f, 1.2f), ("runner", 1.0f, 1.7f) };
		for (int i = 0; i < 12; i++)
		{
			var (kind, scale, speed) = kinds[i % kinds.Length];
			float angle = Mathf.DegToRad(30 + i * 7), start = IslandRadius + 4;
			var at = new Vector3(Mathf.Cos(angle) * start, 0, Mathf.Sin(angle) * start);
			var node = Model($"creature-{kind}", at, 0, scale);
			walkers.Add(new Walker { Node = node, Start = at, Speed = speed, Phase = i * 0.7f, Heavy = kind is "walker" or "guard" });
		}
	}

	void BuildCamera()
	{
		// The player's camera (no depth-of-field: far blur reads as the rejected tilt-shift miniature).
		camera = new GameCamera { Bounds = 70 };
		AddChild(camera);
		camera.Snap(new Vector3(-16, Height(-16, 2), 2), CameraMath.DefaultZoom);
	}

	// ---------- colony state shown by the HUD (slice data, not the simulation) ----------
	readonly ColonyView colony = new();
	Hud hud;
	MeshInstance3D selectionRing;
	int nextId = 1;
	static readonly Dictionary<string, (string name, string icon, int footprint, string recipe, string status)> Kinds = new()
	{
		["smelter"] = ("Smelter", "smelter", 3, "1 IRON ORE → 1 IRON PLATE / 1.6 s\n1 COPPER ORE → 1 COPPER / 2 s", "Running"),
		["drill"] = ("Iron drill", "drill", 3, "IRON DEPOSIT → IRON ORE / 1.6 s", "Running"),
		["warehouse"] = ("Warehouse", "storage", 5, "SHARED STORAGE · OPTIONAL OUTPUT TO MACHINES", "Operational"),
		["lighthouse"] = ("Lighthouse", "hq", 3, "MAIN STORE AND POWER · BEAM FOLLOWS THE ATTACK", "Operational"),
	};

	void Register(string kind, int level, float x, float z)
	{
		var k = Kinds[kind];
		var cost = new Dictionary<string, int> { ["wood"] = 8 + level * 6, ["plate"] = 9 + level * 7, ["gear"] = level * 2 };
		if (level >= 2) cost["steel"] = level;
		colony.Buildings.Add(new ColonyView.Building(nextId++, kind, k.name, k.icon, x, z, k.footprint, level, 11, k.status, k.recipe, 250, 250, cost));
	}

	void BuildHud()
	{
		// Plausible mid-game numbers for the slice; the HUD reads ColonyView only and is wired to the new simulation later.
		colony.Resources.AddRange(new ColonyView.Resource[]
		{
			new("wood", "WOOD", 412, 38), new("plate", "IRON PLATES", 286, 64), new("gear", "GEARS", 74, 12), new("copper", "COPPER", 96, 9),
			new("steel", "STEEL", 41, 4), new("circuit", "CIRCUITS", 18, 2), new("module", "COMPONENTS", 6, 0), new("coal", "COAL", 133, -6),
		});
		colony.PowerGenerated = 96; colony.PowerLoad = 71; colony.StorageUsed = 1066; colony.StorageCapacity = 1560;
		colony.Wave = 4; colony.Day = 3; colony.Countdown = 74; colony.SwarmSide = "North";
		colony.SelectedId = colony.Buildings.Find(b => b.Type == "smelter" && b.Level == 2)?.Id;
		hud = new Hud { View = colony, Camera = camera, Minimap = MinimapTexture() };
		AddChild(hud);
		selectionRing = new MeshInstance3D
		{
			Mesh = new TorusMesh { InnerRadius = .66f, OuterRadius = .72f, Rings = 48, RingSegments = 4 },
			MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#e6bb74"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = false },
		};
		AddChild(selectionRing);
		Select(colony.SelectedId);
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

	public override void _UnhandledInput(InputEvent e)
	{
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } mb && camera.GroundAt(mb.Position) is Vector3 p)
		{
			var hit = colony.Buildings.Find(b => Mathf.Abs(p.X - b.X) <= b.Footprint / 2f && Mathf.Abs(p.Z - b.Z) <= b.Footprint / 2f);
			Select(hit?.Id);
		}
		if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) Select(null);
	}

	// Minimap: land and sea from the island maths, deposits, buildings and the lighthouse.
	ImageTexture MinimapTexture()
	{
		const int w = 212, h = 150; const float span = 150f;
		var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
		for (int i = 0; i < w; i++)
		for (int j = 0; j < h; j++)
		{
			float x = (i / (float)w - .5f) * span, z = (j / (float)h - .5f) * span * h / w;
			float y = Height(x, z), ore = IslandShape.OreStain(x, z);
			var c = y < 0 ? new Color("#17323d") : new Color("#35443d").Lerp(new Color("#5a4a3a"), ore * .8f);
			img.SetPixel(i, j, c);
		}
		foreach (var b in colony.Buildings)
		{
			int px = (int)((b.X / span + .5f) * w), pz = (int)((b.Z / (span * h / w) + .5f) * h);
			for (int a = -1; a <= 1; a++) for (int c = -1; c <= 1; c++) if (px + a >= 0 && px + a < w && pz + c >= 0 && pz + c < h) img.SetPixel(px + a, pz + c, b.Type == "lighthouse" ? new Color("#eeb96e") : new Color("#abd3ae"));
		}
		return ImageTexture.CreateFromImage(img);
	}

	// ---------- animation ----------
	public override void _Process(double delta)
	{
		float dt = (float)delta, t = (float)Time.GetTicksMsec() / 1000f;
		foreach (var b in belts)
			for (int i = 0; i < b.Items.Count; i++)
			{
				b.Offsets[i] = (b.Offsets[i] + b.Speed * dt * 0.25f) % b.Length;
				b.Items[i].Position = new Vector3(0, 0.15f, b.Offsets[i] - b.Length / 2);
			}
		if (beamPivot != null) beamPivot.RotationDegrees = new Vector3(0, t * 12f, 0);
		foreach (var w in walkers) w.Step(dt);
		colony.Countdown = Mathf.PosMod(colony.Countdown - dt, colony.CountdownSpan);
	}

	async System.Threading.Tasks.Task Capture(string dir)
	{
		DirAccess.MakeDirRecursiveAbsolute(dir);
		// Every shot goes through the player's camera with the HUD on: what the player sees, nothing staged.
		camera.PlayerControl = false;
		var shots = new (string name, Vector3 focus, float zoom)[]
		{
			("overview", new Vector3(-8, 0, 0), 48),
			("factory", new Vector3(-16, 0, 2), CameraMath.DefaultZoom),
			("close", new Vector3(-13.8f, 0, 4.5f), 5.5f),
		};
		foreach (var s in shots)
		{
			camera.Snap(new Vector3(s.focus.X, Height(s.focus.X, s.focus.Z), s.focus.Z), s.zoom);
			for (int f = 0; f < 16; f++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
			var image = GetViewport().GetTexture().GetImage();
			image.SavePng($"{dir}/{(dusk ? "dusk-" : "")}{s.name}.png");
			GD.Print($"captured {s.name}");
		}
		GetTree().Quit();
	}

	class Belt { public Node3D Frame; public float Length, Speed; public List<MeshInstance3D> Items = new(); public List<float> Offsets = new(); }

	class Walker
	{
		public Node3D Node; public Vector3 Start; public float Speed, Phase, Travel; public bool Heavy;
		public void Step(float dt)
		{
			Travel += Speed * dt;
			var dir = (-Start).Normalized();
			var at = Start + dir * Mathf.PosMod(Travel, Start.Length() - 24f);
			float gait = Mathf.Sin(Travel * (Heavy ? 2.2f : 4.5f) + Phase);
			Node.Position = new Vector3(at.X, Height(at.X, at.Z) + Mathf.Abs(gait) * (Heavy ? 0.12f : 0.06f), at.Z);
			Node.Rotation = new Vector3(Mathf.Abs(gait) * 0.04f, Mathf.Atan2(dir.X, dir.Z), gait * (Heavy ? 0.06f : 0.04f));
		}
	}
}
