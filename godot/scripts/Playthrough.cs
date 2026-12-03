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
	// The opening from a new game (owner, 1 Dec 2026: a new game is the lighthouse and a little stock, no prebuilt
	// factory). Iron first, delivered straight into the lighthouse (a warehouse costs more than the starting stock):
	// a drill on the ore field → belt → smelter → belt east and south into the lighthouse; a second drill joins the line;
	// then an assembler with its back to the lighthouse (it draws plates from storage) sends gears round a short belt home.
	public static List<Step> Opening()
	{
		var s = new List<Step> { new("drill", -24, -5, 0) };
		s.AddRange(Belt(-22, -5, -20, -5));                // into the smelter's back (west side)
		s.Add(new("smelter", -18, -5, 0));
		s.AddRange(Belt(-16, -5, -1, -5)); s.AddRange(Belt(0, -5, 0, -2)); // plates east, then south into the lighthouse
		// A second drill with its own smelter; its plates join the plate belt from the north.
		s.Add(new("drill", -24, -10, 0)); s.AddRange(Belt(-22, -10, -20, -10)); s.Add(new("smelter", -18, -10, 0)); s.AddRange(Belt(-16, -10, -16, -6));
		s.Add(new("assembler", 3, 0, 0));
		s.AddRange(Belt(5, 0, 5, 2)); s.AddRange(Belt(5, 3, 2, 3)); s.AddRange(Belt(1, 3, 1, 2)); // gears round into the lighthouse
		return s;
	}

	public static List<Step> Plan(int sawX, int sawZ, bool fresh)
	{
		var plan = Plan(sawX, sawZ);
		if (!fresh) return plan;
		// The sawmill first (wood is the scarcest start), then the iron and gears opening, then the rest of the plan.
		plan.InsertRange(1, Opening());
		return plan;
	}

	public static List<Step> Plan(int sawX, int sawZ)
	{
		// The timber yard: a sawmill at a grove, its wood on a short belt into a warehouse (until that stands, the
		// sawmill stacks wood straight into storage).
		// Each new area gets a sentry as soon as work starts there (first real-time run: undefended outposts were eaten).
		var plan = new List<Step> { new("sawmill", sawX, sawZ, 0), new("turret", sawX + 1, sawZ + 3, 0) };
		// The wood crosses to the warehouse on a belt bridge (every type is used; bridges carry belts over things).
		plan.Add(new("warehouse", sawX + 7, sawZ, 0)); plan.Add(new("bridge", sawX + 2, sawZ, 0)); plan.Add(new("bridge", sawX + 4, sawZ, 0)); // warehouse first: wood on a bridge with no end would wait
		plan.Add(new("copperDrill", 34, -18, 0)); plan.Add(new("turret", 40, -14, 0)); plan.Add(new("turret", 56, -14, 0)); plan.AddRange(Belt(36, -18, 38, -18));
		plan.Add(new("smelter", 40, -18, 0)); plan.AddRange(Belt(42, -18, 42, -18)); plan.Add(new("splitter", 43, -18, 0));
		plan.Add(new("warehouse", 46, -18, 0));
		plan.Add(new("circuitLab", 50, -18, 0)); plan.AddRange(Belt(52, -18, 52, -18)); plan.Add(new("warehouse", 55, -18, 0));
		plan.Add(new("foundry", 59, -18, 0)); plan.AddRange(Belt(61, -18, 61, -18)); plan.Add(new("warehouse", 64, -18, 0));
		plan.Add(new("researchOffice", 64, -14, 1)); // its back (north) on the steel warehouse
		plan.Add(new("componentFactory", 69, -18, 0)); plan.AddRange(Belt(72, -18, 72, -18)); plan.Add(new("warehouse", 75, -18, 0));
		plan.Add(new("coalMine", (int)IslandShape.CoalX, (int)IslandShape.CoalZ, 0)); plan.Add(new("turret", (int)IslandShape.CoalX, (int)IslandShape.CoalZ - 5, 0));
		plan.AddRange(Belt((int)IslandShape.CoalX + 2, (int)IslandShape.CoalZ, (int)IslandShape.CoalX + 3, (int)IslandShape.CoalZ));
		plan.Add(new("warehouse", (int)IslandShape.CoalX + 6, (int)IslandShape.CoalZ, 0));
		plan.Add(new("coalGenerator", (int)IslandShape.CoalX + 6, (int)IslandShape.CoalZ + 5, 0));
		// Defence east of the lighthouse: one of each turret, a barricade line and a lamp.
		plan.Add(new("gunTurret", 12, -2, 0)); plan.Add(new("mortar", 12, 2, 0)); plan.Add(new("lamp", 12, 6, 0));
		for (int z = -3; z <= 3; z++) plan.Add(new("wall", 16, z, 0));
		plan.Add(new("pulseTurret", 14, 0, 0));
		// Content wave 1 (2 Dec 2026). The workshop row south of the lighthouse (z 24, free in the game's and the tests'
		// ground): kiln → belt → warehouse → rivet press → belt → sorter → warehouse → shell works → belt → warehouse,
		// each machine's back on the warehouse before it, then an accumulator.
		plan.Add(new("warehouse", 2, 24, 0)); plan.Add(new("kiln", 6, 24, 0)); plan.AddRange(Belt(8, 24, 8, 24)); plan.Add(new("warehouse", 11, 24, 0));
		plan.Add(new("rivetPress", 15, 24, 0)); plan.AddRange(Belt(17, 24, 17, 24)); plan.Add(new("sorter", 18, 24, 0)); plan.Add(new("warehouse", 21, 24, 0));
		plan.Add(new("shellWorks", 25, 24, 0)); plan.AddRange(Belt(27, 24, 27, 24)); plan.Add(new("warehouse", 30, 24, 0));
		plan.Add(new("accumulator", 35, 24, 0));
		// A third iron line through an ore crusher (1.5× plates), with an overflow gate on the crushed ore; its plates join
		// the opening's plate belt from the north.
		plan.Add(new("drill", -24, -20, 0)); plan.AddRange(Belt(-22, -20, -20, -20)); plan.Add(new("crusher", -18, -20, 0));
		plan.AddRange(Belt(-16, -20, -16, -20)); plan.Add(new("overflow", -15, -20, 0)); plan.AddRange(Belt(-14, -20, -14, -20));
		plan.Add(new("smelter", -12, -20, 0)); plan.AddRange(Belt(-10, -20, -10, -6));
		// The east defence gets a searchlight, a gate in its line and traps in front.
		plan.Add(new("searchlight", 12, 9, 0)); plan.Add(new("gate", 16, 4, 1));
		plan.Add(new("spikeTrap", 18, -2, 0)); plan.Add(new("tarTrap", 18, 0, 0)); plan.Add(new("spikeTrap", 18, 2, 0));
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

	// A new game (no smelter yet) gets the opening; the hero-test colony goes straight to the plan.
	public Playthrough(ColonySim sim, int sawX, int sawZ) { Sim = sim; Steps = Plan(sawX, sawZ, !sim.Buildings.Exists(b => b.Kind.Id == "smelter")); }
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
				if (sim.Blocker("bridge", x + 2, z) != null || sim.Blocker("bridge", x + 4, z) != null || sim.Blocker("warehouse", x + 7, z) != null) continue;
				best = (x, z); most = trees;
			}
		return best;
	}

	// The Great Beacon (Role.Project) is the campaign goal, raised by RaiseBeacon, not one of the types to build and max.
	static readonly int Ordinary = CountOrdinary();
	static int CountOrdinary() { int n = 0; foreach (var k in ColonySim.Kinds.Values) if (k.Role != ColonySim.Role.Project) n++; return n; }
	public bool Done => Next >= Steps.Count && Upgraded.Count >= Ordinary;

	// One check per simulated second: build the next step when affordable, then upgrade one of each kind.
	public void Tick()
	{
		foreach (var s in ColonySim.Stored) LowestStock = Math.Min(LowestStock, Sim.Stock[s]);
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Belt) foreach (var c in b.Cargo) OnBelts.Add(c.Item);
		// A player does not turn every plate into gears: a machine whose product piles up waits (third max test, and the
		// first new-game run, where gears reached 500 while the plan starved for plates).
		PauseOverstock();
		Study();
		// Repair what the swarms damaged, as a player would.
		foreach (var b in Sim.Buildings.ToArray()) if (b.Hp < ColonySim.MaxHp(b) * .6f) Sim.Repair(b.Id);
		// Playing to win, the defence comes first whenever a swarm is close or on the island.
		if (Survive && Next >= 8 && Power()) return;
		if (Survive && Next >= 8 && Core()) return;
		if (Survive && Sim.Hostiles.Count > 0 && Hotspot()) return;
		if (Survive && (Sim.Hostiles.Count > 0 || Sim.Countdown < 45) && Guard()) return;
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
			if (error == null) { Log.Add($"{Sim.Time,7:0}s built {s.Kind} at {s.X},{s.Z}"); Next++; waitingSince = -1; continue; }
			if (error.StartsWith("Research")) Want(ColonySim.TechFor(s.Kind).Id);
			else if (!error.StartsWith("Need")) { Stuck = $"{s.Kind} at {s.X},{s.Z}: {error}"; Log.Add($"{Sim.Time,7:0}s cannot build {Stuck}"); Next++; continue; }
			// Waiting for materials. A player who waits long grows production meanwhile (new-game run: the plan sat on a
			// foundry for twenty minutes while the guns ate every gear).
			if (waitingSince < 0) waitingSince = Sim.Time;
			if (Survive && Sim.Time - waitingSince > 60) Economy();
			return;
		}
		if (Survive) { if (!Guard() && !Economy()) Reinforce(); return; }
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
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Turret && b.Level < Sim.LevelCap(b.Kind) && (weakest == null || b.Level < weakest.Level)) weakest = b;
		if (weakest != null && SparesBeacon(ColonySim.UpgradeCost(weakest))) Sim.Upgrade(weakest.Id);
	}
	// The max goal (owner, 29 Nov 2026: "reach max level on at least one building of each type, since that takes the
	// late-game components" - as a test). After the plan, the player takes one building of every type to its top level:
	// production first so the economy grows, the highest-level building of each type, and an extra warehouse whenever
	// an upgrade costs more of a resource than storage can hold.
	public bool MaxGoal;
	public readonly HashSet<string> Maxed = new();
	public bool MaxDone => Maxed.Count >= Ordinary;
	static readonly string[] MaxOrder =
	{
		"sawmill", "drill", "smelter", "assembler", "foundry", "copperDrill", "circuitLab", "componentFactory", "coalMine", "generator",
		"coalGenerator", "warehouse", "lighthouse", "belt", "bridge", "splitter", "lamp", "researchOffice", "turret", "gunTurret", "mortar", "pulseTurret", "wall",
		"kiln", "rivetPress", "crusher", "shellWorks", "accumulator", "sorter", "overflow", "gate", "searchlight", "spikeTrap", "tarTrap",
	};
	// Expansion (owner, 29 Nov 2026: "build more factories and production lines in the scripted gameplay if it takes
	// 12 hours"): before the climb, extra lines laid out as simple rows, each part touching the next, no belts needed.
	//   Mine line:  drill → smelter → warehouse (the drill's front feeds the smelter, the smelter's front the warehouse)
	//   Shop line:  warehouse → machine → warehouse (the machine draws from the warehouse at its back)
	public record Line(string Name, (string Kind, int Dx, int Dz)[] Parts, string Deposit);
	static readonly (string, int, int)[] MineParts = { ("DRILL", 0, 0), ("smelter", 3, 0), ("warehouse", 7, 0) };
	// Timber line: a sawmill at a grove; with nothing at its outlet its wood goes straight to storage.
	static readonly (string, int, int)[] TimberParts = { ("sawmill", 0, 0) };
	static (string, int, int)[] Shop(string machine) => new[] { ("warehouse", 0, 0), (machine, 4, 0), ("warehouse", 8, 0) };
	public static readonly Line[] Expansion =
	{
		new("iron line", MineParts, "ore"), new("iron line", MineParts, "ore"), new("iron line", MineParts, "ore"),
		new("copper line", MineParts, "copperOre"), new("copper line", MineParts, "copperOre"),
		new("steel line", Shop("foundry"), null), new("steel line", Shop("foundry"), null), new("steel line", Shop("foundry"), null), new("steel line", Shop("foundry"), null),
		new("circuit line", Shop("circuitLab"), null), new("circuit line", Shop("circuitLab"), null),
		new("gear line", Shop("assembler"), null),
		new("iron line", MineParts, "ore"), new("iron line", MineParts, "ore"), new("steel line", Shop("foundry"), null), new("steel line", Shop("foundry"), null),
	};
	// Playing to win, gears (ammunition) and plates (turrets) come first, then steel and circuits for mortars.
	public static readonly Line[] SurviveExpansion =
	{
		new("timber line", TimberParts, "trees"), new("gear line", Shop("assembler"), null), new("timber line", TimberParts, "trees"),
		new("iron line", MineParts, "ore"), new("iron line", MineParts, "ore"), new("timber line", TimberParts, "trees"),
		new("gear line", Shop("assembler"), null), new("iron line", MineParts, "ore"), new("steel line", Shop("foundry"), null), new("timber line", TimberParts, "trees"),
		new("copper line", MineParts, "copperOre"), new("circuit line", Shop("circuitLab"), null), new("gear line", Shop("assembler"), null),
		new("iron line", MineParts, "ore"), new("steel line", Shop("foundry"), null), new("iron line", MineParts, "ore"), new("gear line", Shop("assembler"), null),
		// Late swarms spend plates on upgrades faster than five iron lines make them (headless run: plates at 0 by swarm 21).
		new("iron line", MineParts, "ore"), new("iron line", MineParts, "ore"), new("copper line", MineParts, "copperOre"), new("iron line", MineParts, "ore"),
	};
	Line[] Lines => Survive ? SurviveExpansion : Expansion;
	int expansion; readonly List<Step> pending = new(); readonly List<int> lineMachines = new();
	public const int Stockpile = 1500; // the player pauses a machine whose product has more than this in storage
	public const int LineLevel = 6; // lines are upgraded to 6 (2.25× speed for mines and smelters) before components are needed
	public int LinesBuilt;

	// Find room for a line: mine lines on their deposit (the drill on at least 5 deposit tiles), shop lines on free
	// ground south of the colony. Every part must pass the same placement rules a player has.
	List<Step> Place(Line line)
	{
		string drill = line.Deposit == "ore" ? "drill" : "copperDrill";
		IEnumerable<(int x, int z)> Anchors()
		{
			if (line.Deposit == "trees")
			{
				// The best free grove spot, ring by ring, as TimberYard picks the first.
				var spots = new List<(int x, int z, int n)>();
				for (int r = 22; r < 150; r += 3)
					for (int a = 0; a < 96; a++)
					{
						int x = (int)MathF.Round(MathF.Cos(a * MathF.Tau / 96) * r), z = (int)MathF.Round(MathF.Sin(a * MathF.Tau / 96) * r);
						int n = Sim.TreesNear(x, z);
						if (n < 6) continue;
						bool taken = false; foreach (var b in Sim.Buildings) if (b.Kind.Id == "sawmill" && Math.Abs(b.X - x) < 10 && Math.Abs(b.Z - z) < 10) taken = true;
						if (!taken) spots.Add((x, z, n));
					}
				spots.Sort((p, q) => q.n.CompareTo(p.n));
				foreach (var (x, z, _) in spots) yield return (x, z);
				yield break;
			}
			if (line.Deposit != null)
			{
				float cx = line.Deposit == "ore" ? IslandShape.OreX : IslandShape.CopperX, cz = line.Deposit == "ore" ? IslandShape.OreZ : IslandShape.CopperZ;
				for (int r = 0; r < 18; r++) for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == r) yield return ((int)cx + dx, (int)cz + dz);
			}
			// From z = 30: the row at z = 24 is kept for the workshop (kiln, rivet press, shell works, accumulator).
			else for (int row = 0; row < 12; row++) for (int col = 0; col < 8; col++) yield return (-60 + col * 13, 30 + row * 6);
		}
		foreach (var (x, z) in Anchors())
		{
			var steps = new List<Step>(); bool ok = true;
			foreach (var (kind, dx, dz) in line.Parts)
			{
				string k = kind == "DRILL" ? drill : kind;
				if (Sim.Blocker(k, x + dx, z + dz) != null || Overlaps(k, x + dx, z + dz)) { ok = false; break; }
				if (kind == "DRILL") { int n = 0; foreach (var (tx, tz) in ColonySim.Footprint(x, z, 3)) if (Deposits.ItemAt(tx, tz) == line.Deposit) n++; if (n < 5) { ok = false; break; } }
				steps.Add(new Step(k, x + dx, z + dz, 0));
			}
			if (ok) return steps;
		}
		return null;
	}
	// Parts already planned but not yet built hold their ground.
	bool Overlaps(string kind, int x, int z)
	{
		int r = (ColonySim.Kinds[kind].Size - 1) / 2;
		foreach (var s in pending)
		{
			int q = (ColonySim.Kinds[s.Kind].Size - 1) / 2;
			if (Math.Abs(s.X - x) <= r + q && Math.Abs(s.Z - z) <= r + q) return true;
		}
		return false;
	}

	// One step per check: plan the next line when the last is built, then build its parts as they become affordable.
	bool Expand()
	{
		if (pending.Count == 0)
		{
			if (expansion >= Lines.Length) return false;
			var steps = Place(Lines[expansion]);
			if (steps == null) { Log.Add($"{Sim.Time,7:0}s no room for {Lines[expansion].Name}"); expansion++; return true; }
			pending.AddRange(steps); expansion++;
			Log.Add($"{Sim.Time,7:0}s planning {Lines[expansion - 1].Name} at {steps[0].X},{steps[0].Z}");
		}
		var next = pending[0];
		var error = Sim.Build(next.Kind, next.X, next.Z, next.Dir);
		if (error == null) { if (next.Kind != "warehouse") lineMachines.Add(Sim.Buildings[^1].Id); pending.RemoveAt(0); if (pending.Count == 0) { LinesBuilt++; Log.Add($"{Sim.Time,7:0}s line {LinesBuilt} running"); } }
		else if (error.StartsWith("Research")) Want(ColonySim.TechFor(next.Kind).Id);
		else if (!error.StartsWith("Need")) { Log.Add($"{Sim.Time,7:0}s line part {next.Kind} at {next.X},{next.Z}: {error}"); pending.Clear(); }
		return true;
	}

	int storeRing;
	void PauseOverstock()
	{
		// Enough of a product to build and fight with; beyond it the machine waits and its plates go elsewhere.
		// (The max-level test climbs to prices beyond that, so it keeps the old Stockpile.)
		int cap = MaxGoal ? Stockpile : Math.Min(600, Math.Max(100, Sim.Capacity / 5));
		var bc = Sim.Has("beacon") ? Sim.Buildings.Find(o => o.Kind.Id == "beacon") : null;
		var beaconNeed = !Sim.Has("beacon") ? null : bc == null ? CostTable(ColonySim.Kinds["beacon"].Cost) : bc.Level < bc.Kind.MaxLevel ? ColonySim.UpgradeCost(bc) : null;
		foreach (var b in Sim.Buildings)
			if (b.Kind.Role == ColonySim.Role.Machine && b.Kind.Id is not ("smelter" or "researchOffice"))
			{
				string output = b.Kind.Recipes[0].Output;
				if (!Sim.Stock.ContainsKey(output)) continue; // belt-only products (crushed ore) are never stocked
				// Once the Great Beacon is researched, each late good may pile up to what its next stage asks for.
				int keep = beaconNeed != null && beaconNeed.TryGetValue(output, out int need) ? Math.Max(cap, need + 100) : cap;
				// Shells cost steel, which the Beacon needs too: a small store of them is enough for the mortars.
				if (output == "shell") keep = Math.Min(keep, 120);
				bool full = Sim.Stock[output] > keep;
				if (full != b.Paused) Sim.TogglePause(b.Id);
			}
	}

	// The economy a player grows: pause what is overstocked, build the expansion lines, then speed the lines up.
	// True while there is still economy work to do.
	bool Economy()
	{
		// Overstocked machines are paused every check by PauseOverstock (a second, looser rule here undid it each second).
		if (Expand()) return true;
		// Then speed the lines up: every line machine to level 6, cheapest first (second max test: plates were the limit).
		ColonySim.Building slow = null;
		// Playing to win, the lines go on to 9: the iron field fills up after five lines, and late swarms eat plates.
		int top = Survive ? 9 : LineLevel;
		foreach (var id in lineMachines) if (Sim.Find(id) is { } m && m.Level < Math.Min(top, Sim.LevelCap(m.Kind)) && (slow == null || m.Level < slow.Level)) slow = m;
		if (slow != null && SparesBeacon(ColonySim.UpgradeCost(slow))) { foreach (var (item, n) in ColonySim.UpgradeCost(slow)) if (n > Sim.Capacity) { MoreStorage(); return true; } Sim.Upgrade(slow.Id); return true; }
		return false;
	}

	// ---------- playing to win (owner, 29 Nov 2026, watching the bot lose at swarm 14: "why is no proper production built
	// to get more defence") ----------
	// Before each swarm the player reads where it will land (the swarm side is shown in the game) and fortifies that
	// approach: a battery of turrets just outside the outermost buildings on that side, so the hostiles meet the guns
	// before the factories, with a barricade line in front and a lamp so the guns get more time. The battery grows with the
	// swarm's total health; gears (gun and mortar ammunition) are the first thing the economy makes.
	public bool Survive;
	float waitingSince = -1;
	public int TurretsBuilt, WallsBuilt;
	public static float SwarmHitPoints(int wave)
	{
		float health = ColonySim.SwarmHealth(wave) * (1 + .03f * (wave - 1));
		return ColonySim.SwarmSize(wave) * health * 1.45f; // the mix averages about 1.45× a runner's health
	}
	static float Dps(ColonySim.Building t)
	{
		var w = ColonySim.WeaponAt(t);
		return w.Damage / w.Interval * (w.Splash > 0 ? 2.2f : 1f); // splash hits the crowd
	}
	// Where the swarm from a side meets the colony: the point on its bearing just outside the outermost building that
	// a landing hostile would pass within reach of.
	public (int x, int z, float r) Front(int side)
	{
		float a = ColonySim.SideBearing[side], ux = MathF.Cos(a), uz = MathF.Sin(a), outer = 12;
		foreach (var b in Sim.Buildings)
		{
			if (b.Kind.Role is ColonySim.Role.Belt or ColonySim.Role.Wall or ColonySim.Role.Turret) continue;
			float along = b.X * ux + b.Z * uz, across = MathF.Abs(-b.X * uz + b.Z * ux);
			if (along > 0 && across < 14 + along * .2f) outer = MathF.Max(outer, along);
		}
		float r = MathF.Min(outer + 9, ShoreAt(a) - 8);
		return ((int)MathF.Round(ux * r), (int)MathF.Round(uz * r), r);
	}
	static float ShoreAt(float a)
	{
		float r = 40;
		while (r < IslandShape.Radius * 1.3f && IslandShape.Height(MathF.Cos(a) * r, MathF.Sin(a) * r) > 0) r += 2;
		return r;
	}
	// One action per check. True when the defence took this check (built, upgraded, or is saving up for it).
	bool Guard()
	{
		int side = Sim.Hostiles.Count > 0 ? Sim.WaveSide : Sim.SwarmSide;
		int wave = Sim.Hostiles.Count > 0 ? Sim.SwarmLevel : NextLevel(0);
		return GuardSide(side, wave);
	}
	// With the economy built and stock piling up (headless runs: 6600 wood and plates idle while turrets fell), the
	// player fortifies the approach after this one and makes the existing guns stronger.
	bool Reinforce()
	{
		int next = Sim.Hostiles.Count > 0 ? Sim.SwarmSide : (Sim.SwarmSide + 3) % 8, wave = NextLevel(Sim.Hostiles.Count > 0 ? 0 : 1);
		if (GuardSide(next, wave)) return true;
		if (Sim.Stock["wood"] < Sim.Capacity / 3 || Sim.Stock["plate"] < Sim.Capacity / 3) return false;
		ColonySim.Building weakest = null;
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Turret && b.Level < Sim.LevelCap(b.Kind) && (weakest == null || b.Level < weakest.Level)) weakest = b;
		if (weakest == null) return false;
		foreach (var (item, n) in ColonySim.UpgradeCost(weakest)) if (n > Sim.Capacity) { MoreStorage(); return true; }
		if (!SparesBeacon(ColonySim.UpgradeCost(weakest))) return false;
		if (Sim.Upgrade(weakest.Id) == null) Log.Add($"{Sim.Time,7:0}s reinforce: {weakest.Kind.Id} at {weakest.X},{weakest.Z} → level {weakest.Level}");
		return true;
	}
	bool GuardSide(int side, int wave)
	{
		var (fx, fz, fr) = Front(side);
		float a = ColonySim.SideBearing[side], ux = MathF.Cos(a), uz = MathF.Sin(a);
		// Firepower already covering the front.
		float have = 0; int count = 0; ColonySim.Building weakest = null;
		foreach (var b in Sim.Buildings)
		{
			if (b.Kind.Role != ColonySim.Role.Turret) continue;
			float dx = b.X - fx, dz = b.Z - fz;
			if (dx * dx + dz * dz > 16 * 16) continue;
			have += Dps(b); count++;
			if (b.Level < Sim.LevelCap(b.Kind) && (weakest == null || b.Level < weakest.Level)) weakest = b;
		}
		// The guns must deal the swarm's health in about 40 s of fighting (the beam and the lamp slow it meanwhile).
		// (40 s held to swarm 25 before repairs waited for calm; with turrets falling mid-fight, 28 s.)
		float need = SwarmHitPoints(wave) / 28f;
		if (have >= need) return false;
		// Gun turrets while gears last, mortars once steel and circuits allow, a sentry if gears are short.
		string kind = count % 4 == 3 && Affordable("mortar") ? "mortar" : Sim.Stock["gear"] >= 40 ? "gunTurret" : "turret";
		// Turrets in rows across the approach, two tiles apart, the width of the swarm's spread at that radius.
		float half = MathF.Max(6, fr * .2f);
		for (int row = 0; row < 4; row++)
			for (int k = 0; k <= (int)(half / 2) * 2; k++)
			{
				float across = (k % 2 == 0 ? 1 : -1) * ((k + 1) / 2) * 2f, back = -row * 2.5f;
				int x = (int)MathF.Round(fx + ux * back - uz * across), z = (int)MathF.Round(fz + uz * back + ux * across);
				if (Sim.Blocker(kind, x, z) != null) continue;
				var error = Sim.Build(kind, x, z, 0);
				if (error == null) { TurretsBuilt++; Log.Add($"{Sim.Time,7:0}s front {side}: {kind} at {x},{z} ({have:0}/{need:0} dps)"); Fortify(side, fx, fz, ux, uz, half); return true; }
				// Saving up. With no gears coming in yet, upgrade a gun instead when that is affordable.
				if (weakest != null && Sim.Upgrade(weakest.Id) == null) Log.Add($"{Sim.Time,7:0}s front {side}: {weakest.Kind.Id} → level {weakest.Level}");
				return true;
			}
		// No room left on the front: make the guns there stronger.
		if (weakest != null && Sim.Upgrade(weakest.Id) == null) Log.Add($"{Sim.Time,7:0}s front {side}: {weakest.Kind.Id} → level {weakest.Level}");
		return true;
	}
	// A building under attack that no gun reaches gets one beside it (real-time run, 29 Nov 2026: two runners chewed on
	// the copper street's far warehouse from swarm 6 to 11 while the player kept repairing it).
	bool Hotspot()
	{
		foreach (var b in Sim.Buildings)
		{
			if (!Sim.UnderAttack(b) || b.Kind.Role is ColonySim.Role.Turret or ColonySim.Role.Wall) continue;
			bool covered = false;
			foreach (var t in Sim.Buildings)
				if (t.Kind.Role == ColonySim.Role.Turret) { float r = ColonySim.WeaponAt(t).Range - 1, dx = t.X - b.X, dz = t.Z - b.Z; if (dx * dx + dz * dz <= r * r) { covered = true; break; } }
			if (covered) continue;
			string kind = Sim.Stock["gear"] >= 40 ? "gunTurret" : "turret";
			int reach = (b.Kind.Size - 1) / 2 + 1;
			for (int r = reach; r <= reach + 3; r++)
				for (int dx = -r; dx <= r; dx++)
					for (int dz = -r; dz <= r; dz++)
					{
						if (Math.Max(Math.Abs(dx), Math.Abs(dz)) != r || Sim.Blocker(kind, b.X + dx, b.Z + dz) != null) continue;
						if (Sim.Build(kind, b.X + dx, b.Z + dz, 0) == null) { TurretsBuilt++; Log.Add($"{Sim.Time,7:0}s cover: {kind} beside {b.Kind.Id} at {b.X},{b.Z}"); }
						return true;
					}
		}
		return false;
	}
	// The last line: a ring of guns around the lighthouse, growing with the swarms and rebuilt when guns fall (headless
	// run: the starting sentries were gone by swarm 23 and what slipped past the front walked into an undefended core).
	int coreRing;
	bool Core()
	{
		int wave = Math.Max(1, Math.Max(Sim.SwarmLevel, Sim.Wave > 0 ? (int)Sim.Threat : 0));
		int want = Math.Min(20, 4 + wave * 2 / 3), have = 0;
		foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Turret && b.X * b.X + b.Z * b.Z <= 12 * 12) have++;
		if (have >= want) return false;
		string kind = Sim.Stock["gear"] >= 40 ? "gunTurret" : "turret";
		for (int tries = 0; tries < 64; tries++, coreRing++)
		{
			float r = 5 + 2.5f * ((coreRing / 12) % 3), a = (coreRing % 12) * MathF.Tau / 12 + (coreRing / 12) * .26f;
			int x = (int)MathF.Round(MathF.Cos(a) * r), z = (int)MathF.Round(MathF.Sin(a) * r);
			if (Sim.Blocker(kind, x, z) != null) continue;
			if (Sim.Build(kind, x, z, 0) == null) { TurretsBuilt++; Log.Add($"{Sim.Time,7:0}s core: {kind} at {x},{z} ({have + 1}/{want})"); coreRing++; }
			return true;
		}
		return false;
	}
	// Power keeps the guns firing at full rate (real-time run, swarm 22: 276 supply for 581 load, every turret at half
	// rate). Wood generators, which burn the plentiful wood, in rows inside the colony west of the lighthouse.
	int powerRow;
	bool Power()
	{
		if (Sim.PowerLoad <= Sim.PowerSupply * .85f) return false;
		for (int tries = 0; tries < 80; tries++, powerRow++)
		{
			int x = -14 - (powerRow % 5) * 4, z = -26 - (powerRow / 5) * 4;
			if (Sim.Blocker("generator", x, z) != null) continue;
			var error = Sim.Build("generator", x, z, 0);
			if (error == null) { Log.Add($"{Sim.Time,7:0}s power: generator at {x},{z} ({Sim.PowerSupply:0}/{Sim.PowerLoad:0})"); powerRow++; }
			return true;
		}
		return false;
	}
	// The threat level a coming swarm will land with: `later` swarms after the next one.
	int NextLevel(int later) => Math.Max(1, (int)MathF.Floor(Sim.Threat + (MathF.Max(0, Sim.Countdown) + later * Sim.Rule.Interval) / 60f / ColonySim.ThreatMinutes));
	bool Affordable(string kind) { if (Sim.ResearchLock(kind) != null || !SparesBeacon(CostTable(ColonySim.Kinds[kind].Cost))) return false; foreach (var (item, n) in ColonySim.Kinds[kind].Cost) if (Sim.Stock[item] < n + (item == "gear" ? 40 : 0)) return false; return true; }
	// A barricade line three tiles in front of the guns and a lamp behind them, once.
	void Fortify(int side, int fx, int fz, float ux, float uz, float half)
	{
		for (float across = -half; across <= half; across += 1)
		{
			int x = (int)MathF.Round(fx + ux * 3 - uz * across), z = (int)MathF.Round(fz + uz * 3 + ux * across);
			if (Sim.Stock["wood"] < 60) break; // wood goes to the guns first
			if (Sim.At(x, z) != null || Sim.Blocker("wall", x, z) != null) continue;
			if (Sim.Build("wall", x, z, 0) == null) WallsBuilt++;
		}
		int lx = (int)MathF.Round(fx - ux * 8), lz = (int)MathF.Round(fz - uz * 8);
		bool lit = false; foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Lamp && (b.X - lx) * (b.X - lx) + (b.Z - lz) * (b.Z - lz) < 64) lit = true;
		if (!lit) for (int r = 0; r < 3 && Sim.Build("lamp", lx + r, lz, 0) != null; r++) { }
	}

	// ---------- research (owner-approved design, 2 Dec 2026) ----------
	// Once gears are made, a Research office goes up with its back on the lighthouse (it draws from storage), and the
	// player keeps one research queued: what a blocked step needs first, otherwise the next in a fixed order.
	public static readonly string[] ResearchOrder = { "steelmaking", "electrics", "bridges", "coalPower", "components", "artillery", "storage", "era2", "pulse", "era3", "beacon" };
	// Office spots with their back on the lighthouse or a copper-street warehouse (an office is built only where its back
	// touches storage, so it draws its goods without belts).
	public static readonly (int X, int Z, int Dir)[] OfficeSpots = { (-3, 0, 2), (46, -14, 1), (75, -14, 1), (46, -22, 3), (64, -22, 3), (75, -22, 3), (55, -22, 3) };
	public readonly List<string> Milestones = new(); // research done and Beacon stages, with the time (the pacing check reads them)
	public int Discoveries => Sim.Researched.Count;
	int heardResearch;
	void Study()
	{
		if (!Sim.ResearchRules) return;
		if (Sim.Researched.Count != heardResearch) { heardResearch = Sim.Researched.Count; Milestones.Add($"{Sim.Time / 60,5:0} min: research {heardResearch} done (threat {Sim.Threat:0.0}, swarm {Sim.Wave})"); }
		// More offices as the tree deepens: one at first, up to four once tier II is under way; upgraded in the calm.
		var offices = Sim.Buildings.FindAll(b => b.Kind.Id == "researchOffice");
		int want = Sim.Has("coalPower") ? 4 : Sim.Has("steelmaking") ? 2 : 1;
		if (offices.Count < want && Sim.Buildings.Exists(b => b.Kind.Id == "assembler"))
			foreach (var (x, z, dir) in OfficeSpots)
			{
				if (Sim.Blocker("researchOffice", x, z) != null) continue;
				var (bx, bz) = ColonySim.Edge(x, z, 3, (dir + 2) % 4);
				if (Sim.At(bx, bz) is not { Kind.Role: ColonySim.Role.Storage or ColonySim.Role.Hq }) continue;
				if (Sim.Build("researchOffice", x, z, dir) == null) Log.Add($"{Sim.Time,7:0}s built researchOffice at {x},{z}");
				break;
			}
		if (Sim.Hostiles.Count == 0 && Sim.Has("era2") && offices.Count > 0)
		{
			var slow = offices[0]; foreach (var o in offices) if (o.Level < slow.Level) slow = o;
			bool spare = true; foreach (var (item, n) in ColonySim.UpgradeCost(slow)) if (Sim.Stock[item] < n + Sim.Capacity / 3) spare = false;
			if (spare && slow.Level < Sim.LevelCap(slow.Kind) && SparesBeacon(ColonySim.UpgradeCost(slow))) Sim.Upgrade(slow.Id);
		}
		if (Sim.ResearchQueue.Count == 0) foreach (var id in ResearchOrder) if (!Sim.Has(id)) { Want(id); break; }
		RaiseBeacon(); Status();
	}
	// The campaign goal: once researched, the Great Beacon goes up inside the defence and is raised stage by stage in the
	// calm, with more storage whenever a stage costs more than storage holds.
	static readonly (int X, int Z)[] BeaconSpots = { (-12, 12), (12, 12), (-12, -14), (14, -12), (-18, 0), (20, 4), (0, 18), (0, -20) };
	static Dictionary<string, int> CostTable((string Item, int Count)[] cost) { var d = new Dictionary<string, int>(); foreach (var (i, n) in cost) d[i] = n; return d; }
	// What the next Beacon stage asks for, once it is researched (null before, and after the last stage).
	Dictionary<string, int> BeaconNeed()
	{
		if (!Sim.ResearchRules || !Sim.Has("beacon")) return null;
		var bc = Sim.Buildings.Find(o => o.Kind.Id == "beacon");
		return bc == null ? CostTable(ColonySim.Kinds["beacon"].Cost) : bc.Level < bc.Kind.MaxLevel ? ColonySim.UpgradeCost(bc) : null;
	}
	// Spending in the calm leaves what the next Beacon stage needs (Normal bot, 3 Dec 2026: it reached stage 4 at 91 min,
	// then turret and line upgrades ate the steel for five more hours while stage 5 waited for 640).
	bool SparesBeacon(IEnumerable<KeyValuePair<string, int>> cost)
	{
		if (Sim.Hostiles.Count > 0 || BeaconNeed() is not { } need) return true;
		foreach (var (item, n) in cost) if (need.TryGetValue(item, out int keep) && Sim.Stock.GetValueOrDefault(item) - n < keep) return false;
		return true;
	}
	int heardStage; string beaconNote = ""; float nextStatus = 1800;
	// Every half hour of play a status line for the pacing report: threat, stock of the late goods, the Beacon.
	void Status()
	{
		if (Sim.Time < nextStatus) return; nextStatus += 1800;
		var bc = Sim.Buildings.Find(b => b.Kind.Id == "beacon");
		Milestones.Add($"{Sim.Time / 60,5:0} min: status threat {Sim.Threat:0.0}, swarm {Sim.Wave}, {Sim.Hostiles.Count} ashore{(Sim.Hostiles.Count is > 0 and < 5 ? " (" + string.Join(", ", Sim.Hostiles.ConvertAll(h => $"{h.Species}{(h.Elite != null ? "/" + h.Elite : "")} at {h.X:0},{h.Z:0} {h.Hp:0} HP")) + ")" : "")}, plate {Sim.Stock["plate"]} steel {Sim.Stock["steel"]} circuit {Sim.Stock["circuit"]} module {Sim.Stock["module"]} of {Sim.Capacity}, offices {Sim.Buildings.FindAll(b => b.Kind.Id == "researchOffice").Count}, beacon {(bc == null ? "none" : $"stage {bc.Level} {bc.Hp:0} HP")} {beaconNote}");
	}
	void RaiseBeacon()
	{
		if (!Sim.Has("beacon") || !Sim.ResearchRules) return;
		var beacon = Sim.Buildings.Find(b => b.Kind.Id == "beacon");
		if (beacon == null)
		{
			foreach (var (x, z) in BeaconSpots)
			{
				if (Sim.Blocker("beacon", x, z) != null) continue;
				foreach (var (item, n) in ColonySim.Kinds["beacon"].Cost) if (n > Sim.Capacity) { MoreStorage(); return; }
				if (Sim.Build("beacon", x, z, 0) == null) { Log.Add($"{Sim.Time,7:0}s built the Great Beacon at {x},{z}"); Milestones.Add($"{Sim.Time / 60,5:0} min: Great Beacon stage 1 (threat {Sim.Threat:0.0}, swarm {Sim.Wave})"); heardStage = 1; }
				return;
			}
			return;
		}
		if (beacon.Hp < ColonySim.MaxHp(beacon) * .8f) Sim.Repair(beacon.Id);
		if (Sim.Hostiles.Count > 0) return;
		foreach (var (item, n) in ColonySim.UpgradeCost(beacon)) if (n > Sim.Capacity) { MoreStorage(); return; }
		var refused = Sim.Upgrade(beacon.Id); if (refused != null) beaconNote = refused;
		if (refused == null && beacon.Level != heardStage) { heardStage = beacon.Level; Milestones.Add($"{Sim.Time / 60,5:0} min: Great Beacon stage {beacon.Level} (threat {Sim.Threat:0.0}, swarm {Sim.Wave})"); }
	}
	void Want(string id)
	{
		if (Sim.Has(id) || Sim.ResearchQueue.Contains(id)) return;
		foreach (var n in ColonySim.TechById[id].Needs) Want(n);
		if (Sim.Research(id) == null) Log.Add($"{Sim.Time,7:0}s research queued: {id}");
	}

	void ClimbToMax()
	{
		if (!MaxGoal || Next < Steps.Count) return;
		if (Economy()) return;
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
		// Belts are watched every tick here: a component on a one-tile belt rides it for a fifth of a second, and a once-a-second
		// look missed it depending on timing (3 Dec 2026).
		for (int s = 0; s < seconds && !Done && !Sim.Lost; s++)
		{
			for (int t = 0; t < ColonySim.TicksPerSecond; t++) { Sim.Advance(1); foreach (var b in Sim.Buildings) if (b.Kind.Role == ColonySim.Role.Belt && b.Cargo.Count > 0) foreach (var c in b.Cargo) OnBelts.Add(c.Item); }
			Tick();
		}
	}

	// Keep playing after the plan is done (swarms keep coming), until the time runs out or the game ends.
	public void Play(float seconds)
	{
		for (int s = 0; s < seconds && !Sim.Lost && !Sim.Won; s++) { Sim.Advance(ColonySim.TicksPerSecond); Tick(); }
	}

	public string Report()
	{
		var missingBelt = new List<string>(); foreach (var i in ColonySim.AllItems) if (!OnBelts.Contains(i)) missingBelt.Add(i);
		var notUpgraded = new List<string>(); foreach (var k in ColonySim.Kinds.Keys) if (!Upgraded.Contains(k) && ColonySim.Kinds[k].Role != ColonySim.Role.Project) notUpgraded.Add(k);
		var unspent = new List<string>(); foreach (var s in ColonySim.Stored) if (Sim.Consumed.GetValueOrDefault(s) == 0) unspent.Add(s);
		var unmade = new List<string>(); foreach (var s in ColonySim.Stored) if (Sim.Produced.GetValueOrDefault(s) == 0) unmade.Add(s);
		return $"after {Sim.Time:0} s: built {Next}/{Steps.Count}, upgraded {Upgraded.Count}/{Ordinary}" +
			$" (missing {string.Join(",", notUpgraded)}); items not seen on belts: {string.Join(",", missingBelt)}; never produced: {string.Join(",", unmade)};" +
			$" never spent: {string.Join(",", unspent)}; lowest stock {LowestStock}; stuck: {Stuck ?? "none"}; swarm {Sim.Wave}, lost {Sim.Lost}";
	}
}
