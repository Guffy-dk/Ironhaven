using System;
using System.Collections.Generic;

namespace Ironhaven;

// A scripted player (owner, 29 Nov 2026: "gameplay must test that every part of the game is possible"). From the
// starting colony it builds every building type and every production chain with ordinary commands, waiting until each
// step is affordable, then upgrades one building of every type once. It records which items rode a belt, which
// resources were obtained and spent, and the lowest stock seen. Pure C#: the headless tests run it, and the game runs it
// in real time with --autoplay. Nothing here bypasses the rules a player has.
public class Playthrough
{
	public record Step(string Kind, int X, int Z, int Dir);

	// Belt runs are written from → to; the last tile can be turned with `endDir`.
	static IEnumerable<Step> Belt(int x0, int z0, int x1, int z1)
	{
		int dx = Math.Sign(x1 - x0), dz = Math.Sign(z1 - z0), n = Math.Abs(x1 - x0) + Math.Abs(z1 - z0), dir = n == 0 ? 0 : ColonySim.DirOf(dx, dz); // a one-tile run faces east
		for (int i = 0; i <= n; i++) yield return new Step("belt", x0 + dx * i, z0 + dz * i, dir);
	}

	// The copper street (north-east, kept free of trees) and the coal yard (south): every chain, each machine's back against
	// a warehouse that feeds it, its front onto a belt into the next warehouse.
	public static List<Step> Plan(int sawX, int sawZ)
	{
		// The timber yard: a sawmill at a grove, its wood on a short belt into a warehouse (until that stands, the
		// sawmill stacks wood straight into storage).
		// Each new area gets a sentry as soon as work starts there (first real-time run: undefended outposts were eaten).
		var plan = new List<Step> { new("sawmill", sawX, sawZ, 0), new("turret", sawX + 1, sawZ + 3, 0) };
		plan.AddRange(Belt(sawX + 2, sawZ, sawX + 3, sawZ)); plan.Add(new("warehouse", sawX + 6, sawZ, 0));
		plan.Add(new("copperDrill", 34, -18, 0)); plan.Add(new("turret", 40, -14, 0)); plan.Add(new("turret", 56, -14, 0)); plan.AddRange(Belt(36, -18, 38, -18));
		plan.Add(new("smelter", 40, -18, 0)); plan.AddRange(Belt(42, -18, 42, -18)); plan.Add(new("splitter", 43, -18, 0));
		plan.Add(new("warehouse", 46, -18, 0));
		plan.Add(new("circuitLab", 50, -18, 0)); plan.AddRange(Belt(52, -18, 52, -18)); plan.Add(new("warehouse", 55, -18, 0));
		plan.Add(new("foundry", 59, -18, 0)); plan.AddRange(Belt(61, -18, 61, -18)); plan.Add(new("warehouse", 64, -18, 0));
		plan.Add(new("componentFactory", 69, -18, 0)); plan.AddRange(Belt(72, -18, 72, -18)); plan.Add(new("warehouse", 75, -18, 0));
		plan.Add(new("coalMine", (int)IslandShape.CoalX, (int)IslandShape.CoalZ, 0)); plan.Add(new("turret", (int)IslandShape.CoalX, (int)IslandShape.CoalZ - 5, 0));
		plan.AddRange(Belt((int)IslandShape.CoalX + 2, (int)IslandShape.CoalZ, (int)IslandShape.CoalX + 3, (int)IslandShape.CoalZ));
		plan.Add(new("warehouse", (int)IslandShape.CoalX + 6, (int)IslandShape.CoalZ, 0));
		plan.Add(new("coalGenerator", (int)IslandShape.CoalX + 6, (int)IslandShape.CoalZ + 5, 0));
		// Defence east of the lighthouse: one of each turret, a barricade line and a lamp.
		plan.Add(new("gunTurret", 12, -2, 0)); plan.Add(new("mortar", 12, 2, 0)); plan.Add(new("lamp", 12, 6, 0));
		for (int z = -3; z <= 3; z++) plan.Add(new("wall", 16, z, 0));
		plan.Add(new("pulseTurret", 14, 0, 0));
		return plan;
	}

	public readonly ColonySim Sim;
	public readonly List<Step> Steps;
	public int Next;                                   // the next step to build
	public readonly HashSet<string> OnBelts = new();   // items seen riding a belt
	public readonly HashSet<string> Upgraded = new();  // building kinds upgraded at least once
	public int LowestStock = int.MaxValue;
	public readonly List<string> Log = new();
	public string Stuck;                               // a step that could not be built for a reason other than cost

	public Playthrough(ColonySim sim, int sawX, int sawZ) { Sim = sim; Steps = Plan(sawX, sawZ); }
	public Playthrough(ColonySim sim) : this(sim, TimberYard(sim).x, TimberYard(sim).z) { }

	// A sawmill spot beside a grove (at least six trees in reach) with room east of it for the belt and a warehouse.
	public static (int x, int z) TimberYard(ColonySim sim)
	{
		(int x, int z) best = (0, 0); int most = 0;
		for (int r = 22; r < 90; r += 2)
			for (int a = 0; a < 64; a++)
			{
				int x = (int)MathF.Round(MathF.Cos(a * MathF.Tau / 64) * r), z = (int)MathF.Round(MathF.Sin(a * MathF.Tau / 64) * r);
				int trees = sim.TreesNear(x, z);
				if (trees <= most || trees < 6 || sim.Blocker("sawmill", x, z) != null) continue;
				if (sim.Blocker("belt", x + 2, z) != null || sim.Blocker("belt", x + 3, z) != null || sim.Blocker("warehouse", x + 6, z) != null) continue;
				best = (x, z); most = trees;
			}
		return best;
	}

	public bool Done => Next >= Steps.Count && Upgraded.Count >= ColonySim.Kinds.Count;

	// One check per simulated second: build the next step when affordable, then upgrade one of each kind.
	public void Tick()
	{
		foreach (var s in ColonySim.Stored) LowestStock = Math.Min(LowestStock, Sim.Stock[s]);
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Belt) foreach (var c in b.Cargo) OnBelts.Add(c.Item);
		// Repair what the swarms damaged, as a player would.
		foreach (var b in Sim.Buildings.ToArray()) if (b.Hp < ColonySim.MaxHp(b) * .6f) Sim.Repair(b.Id);
		while (Next < Steps.Count)
		{
			var s = Steps[Next];
			var error = Sim.Build(s.Kind, s.X, s.Z, s.Dir);
			// A turret or barricade whose tile is taken (a tree, a rock) goes on the nearest free tile instead.
			if (error != null && !error.StartsWith("Need") && s.Kind is "turret" or "wall")
				for (int r = 1; r <= 3 && error != null; r++)
					for (int dx = -r; dx <= r && error != null; dx++)
						for (int dz = -r; dz <= r && error != null; dz++)
							if (Sim.Blocker(s.Kind, s.X + dx, s.Z + dz) == null) { error = Sim.Build(s.Kind, s.X + dx, s.Z + dz, s.Dir); }
			if (error == null) { Log.Add($"{Sim.Time,7:0}s built {s.Kind} at {s.X},{s.Z}"); Next++; continue; }
			if (!error.StartsWith("Need")) { Stuck = $"{s.Kind} at {s.X},{s.Z}: {error}"; Log.Add($"{Sim.Time,7:0}s cannot build {Stuck}"); Next++; continue; }
			return; // wait for materials
		}
		Defend();
		ClimbToMax();
		foreach (var kind in ColonySim.Kinds.Keys)
		{
			if (Upgraded.Contains(kind)) continue;
			var b = Sim.Buildings.Find(o => o.Kind.Id == kind);
			if (b == null) continue;
			if (Sim.Upgrade(b.Id) == null) { Upgraded.Add(kind); Log.Add($"{Sim.Time,7:0}s upgraded {kind} to level {b.Level}"); }
		}
	}

	// After the plan, keep strengthening the defence as the swarms grow: every 30 s a gun turret on rings around the
	// lighthouse (16 places per ring), and the weakest turret upgraded whenever it is affordable.
	int ring; float nextTurret;
	void Defend()
	{
		if (Next < Steps.Count || Sim.Time < nextTurret) return;
		nextTurret = Sim.Time + 30;
		for (int tries = 0; tries < 48; tries++, ring++)
		{
			float r = 7 + 3 * (ring / 16), a = (ring % 16) * MathF.Tau / 16 + (ring / 16) * .2f;
			int x = (int)MathF.Round(MathF.Cos(a) * r), z = (int)MathF.Round(MathF.Sin(a) * r);
			if (Sim.Blocker("gunTurret", x, z) != null) continue;
			if (Sim.Build("gunTurret", x, z, 0) == null) { Log.Add($"{Sim.Time,7:0}s defence: gun turret at {x},{z}"); ring++; }
			break;
		}
		ColonySim.Building weakest = null;
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Turret && b.Level < b.Kind.MaxLevel && (weakest == null || b.Level < weakest.Level)) weakest = b;
		if (weakest != null) Sim.Upgrade(weakest.Id);
	}
	// The max goal (owner, 29 Nov 2026: "reach max level on at least one building of each type, since that takes the
	// late-game components" - as a test). After the plan, the player takes one building of every type to its top level:
	// production first so the economy grows, the highest-level building of each type, and an extra warehouse whenever
	// an upgrade costs more of a resource than storage can hold.
	public bool MaxGoal;
	public readonly HashSet<string> Maxed = new();
	public bool MaxDone => Maxed.Count >= ColonySim.Kinds.Count;
	static readonly string[] MaxOrder =
	{
		"sawmill", "drill", "smelter", "assembler", "foundry", "copperDrill", "circuitLab", "componentFactory", "coalMine", "generator",
		"coalGenerator", "warehouse", "lighthouse", "belt", "splitter", "lamp", "turret", "gunTurret", "mortar", "pulseTurret", "wall",
	};
	int storeRing;
	void ClimbToMax()
	{
		if (!MaxGoal || Next < Steps.Count) return;
		// Economy first: the copper street's smelter is the circuits' bottleneck (first max test: copper held at 2/s, the
		// component factory took nine simulated hours), so it climbs to max before the types do.
		if (Sim.At(40, -18) is { Kind.Id: "smelter" } copper && copper.Level < copper.Kind.MaxLevel)
		{
			foreach (var (item, n) in ColonySim.UpgradeCost(copper)) if (n > Sim.Capacity) { MoreStorage(); return; }
			if (Sim.Upgrade(copper.Id) == null) Log.Add($"{Sim.Time,7:0}s copper smelter → level {copper.Level}");
			return;
		}		foreach (var kind in MaxOrder)
		{
			if (Maxed.Contains(kind)) continue;
			ColonySim.Building top = null;
			foreach (var b in Sim.Buildings) if (b.Kind.Id == kind && (top == null || b.Level > top.Level)) top = b;
			if (top == null) continue;
			if (top.Level >= top.Kind.MaxLevel) { Maxed.Add(kind); Log.Add($"{Sim.Time,7:0}s {kind} at max level {top.Level}"); continue; }
			var cost = ColonySim.UpgradeCost(top);
			foreach (var (item, n) in cost)
				if (n > Sim.Capacity) { MoreStorage(); return; }    // storage cannot hold the price yet: build a warehouse first
			if (Sim.Upgrade(top.Id) == null) Log.Add($"{Sim.Time,7:0}s {kind} → level {top.Level}");
			return;                                                 // one type at a time, in order: save up for it
		}
	}
	void MoreStorage()
	{
		for (int tries = 0; tries < 200; tries++, storeRing++)
		{
			// Warehouses in rows south of the harbour yard, 6 tiles apart.
			int x = -40 + (storeRing % 14) * 6, z = 60 + (storeRing / 14) * 6;
			if (Sim.Blocker("warehouse", x, z) != null) continue;
			if (Sim.Build("warehouse", x, z, 0) == null) { Log.Add($"{Sim.Time,7:0}s extra warehouse at {x},{z} (capacity {Sim.Capacity})"); storeRing++; }
			return;
		}
	}
	// Headless: run until done or the time runs out (simulated seconds).
	public void Run(float seconds)
	{
		for (int s = 0; s < seconds && !Done && !Sim.Lost; s++) { Sim.Advance(ColonySim.TicksPerSecond); Tick(); }
	}

	// Keep playing after the plan is done (swarms keep coming), until the time runs out or the game ends.
	public void Play(float seconds)
	{
		for (int s = 0; s < seconds && !Sim.Lost && !Sim.Won; s++) { Sim.Advance(ColonySim.TicksPerSecond); Tick(); }
	}

	public string Report()
	{
		var missingBelt = new List<string>(); foreach (var i in ColonySim.AllItems) if (!OnBelts.Contains(i)) missingBelt.Add(i);
		var notUpgraded = new List<string>(); foreach (var k in ColonySim.Kinds.Keys) if (!Upgraded.Contains(k)) notUpgraded.Add(k);
		var unspent = new List<string>(); foreach (var s in ColonySim.Stored) if (Sim.Consumed.GetValueOrDefault(s) == 0) unspent.Add(s);
		var unmade = new List<string>(); foreach (var s in ColonySim.Stored) if (Sim.Produced.GetValueOrDefault(s) == 0) unmade.Add(s);
		return $"after {Sim.Time:0} s: built {Next}/{Steps.Count}, upgraded {Upgraded.Count}/{ColonySim.Kinds.Count}" +
			$" (missing {string.Join(",", notUpgraded)}); items not seen on belts: {string.Join(",", missingBelt)}; never produced: {string.Join(",", unmade)};" +
			$" never spent: {string.Join(",", unspent)}; lowest stock {LowestStock}; stuck: {Stuck ?? "none"}; swarm {Sim.Wave}, lost {Sim.Lost}";
	}
}
