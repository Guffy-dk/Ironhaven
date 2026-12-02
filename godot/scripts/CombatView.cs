using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Combat you can read (owner, 29 Nov 2026: "no attack animations from any of the monsters, no damage numbers shown or
// anything combat related"). Presentation only, from ColonySim's combat events:
//   - damage numbers float up from hostiles (pale gold) and from buildings (red), summed per target over a quarter second;
//   - health bars over wounded hostiles and damaged buildings;
//   - a hostile that is hit flinches (its "hit" action), one that dies plays "death", lies a moment and sinks away.
// The simulation never reads any of it.
public partial class HarbourSlice
{
	// Height of each species' model above its feet at its game scale (for bars and numbers).
	static readonly Dictionary<string, float> SpeciesTop = new() { ["runner"] = .45f, ["guard"] = .7f, ["walker"] = 3.2f, ["drowned"] = 1.5f, ["spitter"] = .65f };

	readonly Dictionary<int, (float sum, Vector3 at, bool building, float since)> damageSums = new();
	readonly List<(Label3D label, float age)> numbers = new();
	readonly Dictionary<int, float> flinchUntil = new();
	readonly Dictionary<int, (float t, int n)> stacks = new();
	readonly HashSet<int> dying = new();
	readonly List<(Node3D node, AnimationPlayer rig, float age)> corpses = new();
	readonly Dictionary<int, MeshInstance3D> hostileBars = new(), buildingBars = new();
	static ShaderMaterial barMaterial; static QuadMesh barMesh;
	const float NumberLife = .9f, SumWindow = .25f, CorpseLife = 2.6f;
	const int MaxNumbers = 120, MaxCorpses = 40;

	// After every simulation step: take the step's combat events.
	void TakeCombatEvents()
	{
		CombatSounds(sim.Events);
		foreach (var e in sim.Events)
		{
			switch (e.Kind)
			{
				case ColonySim.Combat.HostileHit:
				case ColonySim.Combat.BuildingHit:
					bool building = e.Kind == ColonySim.Combat.BuildingHit;
					var at = new Vector3(e.X, Height(e.X, e.Z), e.Z);
					int key = building ? -e.Id : e.Id; // buildings and hostiles have separate id counters
					damageSums[key] = damageSums.TryGetValue(key, out var d) ? (d.sum + e.Amount, at, building, d.since) : (e.Amount, at, building, 0f);
					if (!building) flinchUntil[e.Id] = simTime + .25f;
					break;
				case ColonySim.Combat.HostileDied: dying.Add(e.Id); break;
			}
		}
		sim.Events.Clear();
	}

	// Every frame, after the hostiles are drawn.
	void DrawCombat(float dt)
	{
		// Damage numbers: a sum per target every quarter second, above the target, rising and fading.
		var ready = new List<int>();
		foreach (var (key, d) in damageSums) if (d.since + dt >= SumWindow) ready.Add(key);
		foreach (var key in ready)
		{
			var d = damageSums[key]; damageSums.Remove(key);
			float top = d.building ? 2.4f : 1f;
			if (!d.building && hostileNodes.TryGetValue(key, out var hv)) { top = hv.top + .25f; d.at = hv.node.Position; }
			// Numbers from one target in quick succession step up and sideways instead of covering each other.
			int n = stacks.TryGetValue(key, out var s) && simTime - s.t < NumberLife * .7f ? s.n + 1 : 0;
			stacks[key] = (simTime, n);
			Number(d.at + new Vector3(((n % 3) - 1) * .45f, top + (n % 3) * .35f, 0), d.sum, d.building);
		}
		foreach (var key in new List<int>(damageSums.Keys)) { var d = damageSums[key]; damageSums[key] = (d.sum, d.at, d.building, d.since + dt); }
		for (int i = numbers.Count - 1; i >= 0; i--)
		{
			var (label, age) = numbers[i]; age += dt;
			if (age >= NumberLife) { label.Visible = false; numbers[i] = (label, NumberLife); continue; }
			numbers[i] = (label, age);
			label.Position += new Vector3(0, dt * 1.1f, 0);
			float fade = age < NumberLife * .55f ? 1 : 1 - (age - NumberLife * .55f) / (NumberLife * .45f);
			label.Modulate = label.Modulate with { A = fade }; label.OutlineModulate = label.OutlineModulate with { A = fade };
		}
		// The fallen: play out the death, lie still, sink, go.
		for (int i = corpses.Count - 1; i >= 0; i--)
		{
			var (node, rig, age) = corpses[i]; age += dt;
			if (age >= CorpseLife) { node.QueueFree(); corpses.RemoveAt(i); continue; }
			if (rig == null) node.Rotation = node.Rotation with { X = Mathf.Min(age * 4, 1.5f) };
			if (age > 1.5f) node.Position -= new Vector3(0, dt * .5f, 0);
			corpses[i] = (node, rig, age);
		}
		// Building health bars, only while damaged.
		foreach (var b in sim.Buildings)
		{
			float max = ColonySim.MaxHp(b);
			bool hurt = b.Hp < max - .5f && b.Kind.Role != ColonySim.Role.Belt;
			if (!hurt) { if (buildingBars.Remove(b.Id, out var gone)) gone.QueueFree(); continue; }
			if (!buildingBars.TryGetValue(b.Id, out var bar))
			{
				bar = Bar(b.Kind.Size * .55f + .3f); AddChild(bar); buildingBars[b.Id] = bar;
				bar.Position = new Vector3(b.X, Height(b.X, b.Z) + (b.Kind.Role == ColonySim.Role.Hq ? 9f : 1.2f + b.Kind.Size * .55f), b.Z);
			}
			bar.SetInstanceShaderParameter("fill", b.Hp / max);
		}
		foreach (var id in new List<int>(buildingBars.Keys)) if (sim.Find(id) == null) { buildingBars[id].QueueFree(); buildingBars.Remove(id); }
		if (stacks.Count > 400) { var old = new List<int>(); foreach (var (k, s) in stacks) if (simTime - s.t > 2) old.Add(k); foreach (var k in old) stacks.Remove(k); }
	}

	// A hostile's bar, shown once it is wounded.
	void HostileBar(ColonySim.Hostile h, Node3D node, float top)
	{
		bool hurt = h.Hp < h.MaxHp - .01f;
		if (!hostileBars.TryGetValue(h.Id, out var bar))
		{
			if (!hurt) return;
			bar = Bar(.7f); AddChild(bar); hostileBars[h.Id] = bar;
		}
		bar.Position = node.Position + new Vector3(0, top + .12f, 0);
		bar.SetInstanceShaderParameter("fill", Mathf.Max(0, h.Hp / h.MaxHp));
		bar.SetInstanceShaderParameter("hostile", 1f);
	}

	// A hostile that left the island: dying ones become corpses, others (save load, restart) just go.
	void HostileGone(int id, Node3D node, AnimationPlayer rig)
	{
		if (hostileBars.Remove(id, out var bar)) bar.QueueFree();
		flinchUntil.Remove(id);
		if (dying.Remove(id) && corpses.Count < MaxCorpses)
		{
			if (rig != null && rig.HasAnimation("death")) { rig.SpeedScale = 1; rig.Play("death", .08f); }
			corpses.Add((node, rig, 0));
			return;
		}
		node.QueueFree();
	}

	void Number(Vector3 at, float amount, bool building)
	{
		Label3D label = null; int oldest = -1; float oldestAge = -1;
		for (int i = 0; i < numbers.Count; i++)
		{
			if (numbers[i].age >= NumberLife) { label = numbers[i].label; numbers[i] = (label, 0); break; }
			if (numbers[i].age > oldestAge) { oldestAge = numbers[i].age; oldest = i; }
		}
		if (label == null && numbers.Count < MaxNumbers)
		{
			label = new Label3D
			{
				Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, PixelSize = .0005f, FontSize = 24, OutlineSize = 7,
				NoDepthTest = true, Shaded = false, DoubleSided = true, RenderPriority = 10, OutlineRenderPriority = 9,
			};
			AddChild(label); numbers.Add((label, 0));
		}
		else if (label == null) { label = numbers[oldest].label; numbers[oldest] = (label, 0); }
		label.Text = amount >= 10 ? $"{amount:0}" : $"{amount:0.#}";
		label.Modulate = building ? new Color(1f, .36f, .3f) : new Color(1f, .9f, .55f);
		label.OutlineModulate = new Color(.06f, .05f, .05f);
		// Small and quiet (owner, 29 Nov 2026: "the damage text is far too big"); a big hit is only slightly larger.
		label.FontSize = amount >= 40 ? 26 : 22;
		label.Position = at; label.Visible = true;
	}

	static MeshInstance3D Bar(float width)
	{
		barMesh ??= new QuadMesh { Size = new Vector2(1, .1f) };
		barMaterial ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/healthbar.gdshader") };
		return new MeshInstance3D { Mesh = barMesh, MaterialOverride = barMaterial, Scale = new Vector3(width, width, 1), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
	}

	void FreeCombat()
	{
		foreach (var (label, _) in numbers) label.QueueFree(); numbers.Clear();
		foreach (var c in corpses) c.node.QueueFree(); corpses.Clear();
		foreach (var b in hostileBars.Values) b.QueueFree(); hostileBars.Clear();
		foreach (var b in buildingBars.Values) b.QueueFree(); buildingBars.Clear();
		barMaterial = null; barMesh = null;
	}
}
