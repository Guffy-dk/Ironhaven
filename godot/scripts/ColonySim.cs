using System;
using System.Collections.Generic;
using System.Linq;

namespace Ironhaven;

// The game simulation, written from scratch for Godot (owner, 28 Nov 2026: content and decisions carry over from 0.22,
// the code does not). Pure C#, no Godot types, deterministic, driven by commands. Presentation reads it and never
// writes back, so it is tested headless.
//
// Owner, 29 Nov 2026: 60 ticks per second; every building type can be built and upgraded; every material runs on
// belts; every resource can be obtained and used; stock never goes below zero; nothing over-complicated. So:
// - Mining: iron drill (iron ore), copper drill (copper ore), coal mine (coal), sawmill (wood from nearby trees).
// - Crafting: smelter (ore → plate, copper ore → copper), assembler (gear), steel foundry (steel), circuit assembler
//   (circuit), component factory (module). Machines take input from a belt passing their back or any belt pointing in,
//   and hand output to the tile outside the middle of their front.
// - Logistics: belts (21 levels), splitter (round-robin to its front, left and right), warehouses (shared storage).
// - Power: the lighthouse and generators (wood or coal from storage); a shortfall slows everything that uses power.
// - Defence: sentry (free ammo), gun turret (gears), mortar (gears, splash), pulse turret (splash), barricade, lamp.
// - Swarms: 25 waves land from the sea, walk to the nearest industry and attack what stands in their way; light from
//   the lighthouse beam and lamps slows them. Research the tree and light the Great Beacon to win; lose the lighthouse and the colony falls.
public class ColonySim
{
	public const int TicksPerSecond = 60;
	public const float Step = 1f / TicksPerSecond;
	public const int OutputCapacity = 5, BeltCapacity = 4, FinalWave = 25, FeedReserve = 200; // 200 (hand test 2 Dec 2026): at 100 the gears assembler held plates below a warehouse's 180
	public static readonly (int dx, int dz)[] Dirs = { (1, 0), (0, 1), (-1, 0), (0, -1) }; // east, south, west, north

	// ---------- content (0.22 values; 3×3 costs ×3 and 5×5 ×6, as the prototype) ----------
	public enum Role { Hq, Belt, Extractor, Machine, Storage, Generator, Splitter, Turret, Wall, Lamp, Project, Trap }
	public record Recipe((string Item, int Count)[] Inputs, string Output, int OutputCount, float Seconds);
	public record Weapon(float Damage, float Range, float Interval, float Splash = 0, int ShotsPerGear = 0);
	public record Kind(string Id, string Name, string Icon, Role Role, int Size, int Hp, (string Item, int Count)[] Cost,
		Recipe[] Recipes = null, float LevelBoost = .1f, int MaxLevel = 11, float Power = 0, string Deposit = null,
		Weapon Weapon = null, string Fuel = null, float FuelSeconds = 0, float Supply = 0);

	static (string, int)[] C(params (string, int)[] c) => c;
	static Recipe[] R(params Recipe[] r) => r;
	static Recipe Mine(string item, float seconds, int count = 1) => new(Array.Empty<(string, int)>(), item, count, seconds);
	public static readonly Dictionary<string, Kind> Kinds = new()
	{
		// The lighthouse is the core (first real-time run, 29 Nov 2026: at 18 power and 2400 HP the colony fell to swarm 2):
		// 60 power carries a starting 3×3 factory, 5000 HP holds while the sentries work.
		["lighthouse"] = new("lighthouse", "Lighthouse", "hq", Role.Hq, 3, 5000, C(), Supply: 60),
		["belt"] = new("belt", "Conveyor", "belt", Role.Belt, 1, 65, C(("wood", 1)), MaxLevel: 21),
		["drill"] = new("drill", "Iron drill", "drill", Role.Extractor, 3, 200, C(("wood", 45), ("plate", 30)), R(Mine("ore", 1.6f)), .25f, Power: 3, Deposit: "ore"),
		["copperDrill"] = new("copperDrill", "Copper drill", "drill", Role.Extractor, 3, 220, C(("wood", 45), ("plate", 54)), R(Mine("copperOre", 2f)), .25f, Power: 3, Deposit: "copperOre"),
		["coalMine"] = new("coalMine", "Coal mine", "coal", Role.Extractor, 3, 240, C(("plate", 108), ("steel", 18), ("gear", 18)), R(Mine("coal", 2f)), .25f, Power: 4, Deposit: "coal"),
		// Sawmill: 3 wood per 3 s × sqrt(trees within 5 tiles / 6); with nothing at its outlet the wood goes to storage.
		["sawmill"] = new("sawmill", "Sawmill", "sawmill", Role.Extractor, 3, 180, C(("plate", 36)), R(Mine("wood", 3f, 3))),
		// One smelter does both ores, in arrival order (0.22).
		["smelter"] = new("smelter", "Smelter", "smelter", Role.Machine, 3, 250, C(("wood", 36), ("plate", 36)), R(new Recipe(new[] { ("ore", 1) }, "plate", 1, 1.6f), new Recipe(new[] { ("copperOre", 1) }, "copper", 1, 2f), new Recipe(new[] { ("crushedOre", 2) }, "plate", 3, 2.4f)), .25f, Power: 3),
		["assembler"] = new("assembler", "Assembler", "assembler", Role.Machine, 3, 220, C(("wood", 45), ("plate", 75)), R(new Recipe(new[] { ("plate", 2) }, "gear", 1, 2.4f)), Power: 4),
		["foundry"] = new("foundry", "Steel foundry", "steel", Role.Machine, 3, 300, C(("plate", 90), ("gear", 15)), R(new Recipe(new[] { ("plate", 3) }, "steel", 1, 3.5f)), Power: 4),
		["circuitLab"] = new("circuitLab", "Circuit assembler", "circuit", Role.Machine, 3, 240, C(("plate", 75), ("gear", 15)), R(new Recipe(new[] { ("copper", 2), ("plate", 1) }, "circuit", 1, 4f)), .2f, Power: 4),
		["componentFactory"] = new("componentFactory", "Component factory", "module", Role.Machine, 5, 320, C(("plate", 210), ("steel", 60), ("circuit", 48)), R(new Recipe(new[] { ("steel", 2), ("circuit", 2), ("gear", 1) }, "module", 1, 5f)), .2f, Power: 6),
		["warehouse"] = new("warehouse", "Warehouse", "storage", Role.Storage, 5, 600, C(("wood", 150), ("plate", 180))),
		// Belt bridge (owner, 29-30 Nov 2026: "very hard to make large builds"; overground is a new concept, underground is best
		// for gameplay): an on-ramp pairs with the next bridge ahead facing the same way within its reach, and carries the belt
		// over whatever stands between them. Overground in look, underground in rules. Unpaired it is an ordinary belt tile.
		["bridge"] = new("bridge", "Belt bridge", "bridge", Role.Belt, 1, 140, C(("wood", 4), ("plate", 6), ("gear", 2)), MaxLevel: 21),
		["splitter"] = new("splitter", "Splitter", "splitter", Role.Splitter, 1, 160, C(("wood", 2), ("plate", 6), ("gear", 2))),
		// Generators burn from shared storage: wood 1 per 12 s → 18 power, coal 1 per 16 s → 36 power (×4 for 3×3).
		["generator"] = new("generator", "Generator", "generator", Role.Generator, 3, 300, C(("wood", 75), ("plate", 60)), Fuel: "wood", FuelSeconds: 12, Supply: 72),
		["coalGenerator"] = new("coalGenerator", "Coal generator", "generator", Role.Generator, 3, 340, C(("plate", 165), ("steel", 36), ("gear", 24)), Fuel: "coal", FuelSeconds: 16, Supply: 144),
		["lamp"] = new("lamp", "Harbor lamp", "lamp", Role.Lamp, 1, 75, C(("wood", 12), ("plate", 35), ("gear", 3)), Power: 3),
		["turret"] = new("turret", "Sentry turret", "turret", Role.Turret, 1, 350, C(("wood", 12), ("plate", 16)), Weapon: new(14, 7.5f, .64f)),
		["gunTurret"] = new("gunTurret", "Gun turret", "turret", Role.Turret, 1, 350, C(("wood", 15), ("plate", 22), ("gear", 3)), Power: 2, Weapon: new(28, 10, .38f, 0, 16)),
		["mortar"] = new("mortar", "Mortar turret", "mortar", Role.Turret, 1, 315, C(("plate", 40), ("steel", 18), ("circuit", 6), ("gear", 8)), Power: 6, Weapon: new(45, 12, 1.14f, 2.25f, 4)),
		["pulseTurret"] = new("pulseTurret", "Pulse turret", "pulseTurret", Role.Turret, 1, 360, C(("plate", 45), ("steel", 20), ("circuit", 15), ("module", 4)), Power: 9, Weapon: new(31, 7, .4f, 1.6f)),
		["wall"] = new("wall", "Barricade", "wall", Role.Wall, 1, 700, C(("wood", 5), ("plate", 2))),
		// Content wave 1 (owner-approved order, 2 Dec 2026: docs/plans/CONTENT_IDEAS.md 16, 17, 28, 29, 30, 1, 2, 10, 15, 22).
		// Each is optional for winning; each has its research. Models are stand-ins until the art gate (known issue).
		// Sorter: the chosen item goes straight on, everything else to the sides (it learns the first item it sees).
		["sorter"] = new("sorter", "Sorter", "sorter", Role.Splitter, 1, 160, C(("wood", 2), ("plate", 8), ("gear", 3))),
		// Overflow gate: straight on first; to the sides only when the way ahead is full.
		["overflow"] = new("overflow", "Overflow gate", "overflow", Role.Splitter, 1, 160, C(("wood", 2), ("plate", 8), ("gear", 2))),
		// Gate: a belt tile in a barricade line. Items ride through it; hostiles must break it like a barricade.
		["gate"] = new("gate", "Gate", "gate", Role.Belt, 1, 900, C(("wood", 8), ("plate", 6), ("rivet", 6))),
		// Searchlight: a powered cone 22 tiles long that turns to follow the nearest hostile; light slows and reveals.
		["searchlight"] = new("searchlight", "Searchlight", "searchlight", Role.Lamp, 1, 160, C(("plate", 30), ("rivet", 10), ("circuit", 4)), Power: 5),
		// Floor traps, walked over and used up: spikes hurt each hostile that steps in, tar slows it for a while.
		["spikeTrap"] = new("spikeTrap", "Spike pit", "spikes", Role.Trap, 1, 60, C(("wood", 6), ("plate", 6), ("rivet", 4)), MaxLevel: 5),
		["tarTrap"] = new("tarTrap", "Tar trap", "tar", Role.Trap, 1, 60, C(("wood", 10), ("charcoal", 4)), MaxLevel: 5),
		// Charcoal kiln: wood → charcoal, which wood generators burn first (one charcoal lasts as long as 3.75 wood).
		["kiln"] = new("kiln", "Charcoal kiln", "kiln", Role.Machine, 3, 240, C(("wood", 60), ("plate", 30)), R(new Recipe(new[] { ("wood", 3) }, "charcoal", 1, 6f))),
		// Ore crusher: iron ore → crushed ore; a smelter makes 3 plates from 2 crushed ore (1.5×).
		["crusher"] = new("crusher", "Ore crusher", "crusher", Role.Machine, 3, 260, C(("wood", 30), ("plate", 75), ("gear", 10)), R(new Recipe(new[] { ("ore", 1) }, "crushedOre", 1, 1.2f)), Power: 4),
		// Rivet press: 1 plate → 3 rivets, fast; the new buildings are priced in rivets.
		["rivetPress"] = new("rivetPress", "Rivet press", "rivet", Role.Machine, 3, 220, C(("wood", 30), ("plate", 60)), R(new Recipe(new[] { ("plate", 1) }, "rivet", 3, 1.6f)), Power: 3),
		// Shell works: steel + charcoal → shells; a mortar loads 10 shots from a shell (4 from a gear) and prefers shells.
		["shellWorks"] = new("shellWorks", "Shell works", "shell", Role.Machine, 3, 280, C(("plate", 90), ("steel", 24), ("rivet", 20)), R(new Recipe(new[] { ("steel", 1), ("charcoal", 2) }, "shell", 2, 4f)), Power: 4),
		// Accumulator: charges from spare power in the calm and gives up to 60 power when the load is more than the supply.
		["accumulator"] = new("accumulator", "Accumulator", "accumulator", Role.Generator, 3, 300, C(("plate", 90), ("copper", 60), ("rivet", 30), ("circuit", 12)), Supply: 60),
		// The Great Beacon (owner-approved design §4.1, 2 Dec 2026): the campaign's goal. Built once research allows it, then
		// raised stage by stage (its levels); the last stage wins the campaign. Swarms make for it before the lighthouse.
		["beacon"] = new("beacon", "Great Beacon", "hq", Role.Project, 5, 9000, C(("plate", 400), ("steel", 200), ("circuit", 120), ("module", 60)), MaxLevel: BeaconStages),
		// Research office (owner-approved design, 2 Dec 2026: docs/plans/RESEARCH_AND_LONG_GAME.md): makes research points
		// for the current research from goods the factory already makes, one recipe per tier. 3×3 speed is 4×, so a
		// level-1 office makes a tier I point every 8 s, tier II every 12 s, tier III every 18 s.
		["researchOffice"] = new("researchOffice", "Research office", "research", Role.Machine, 3, 260, C(("wood", 40), ("plate", 60)),
			R(new Recipe(new[] { ("plate", 2), ("gear", 1) }, Research1, 1, 32f), new Recipe(new[] { ("steel", 1), ("circuit", 1) }, Research2, 1, 48f), new Recipe(new[] { ("module", 1), ("steel", 2) }, Research3, 1, 72f)), .2f, Power: 4),
	};
	// Items that count in shared storage; ore and copper ore travel on belts only (0.22).
	public static readonly string[] Stored = { "wood", "plate", "gear", "copper", "steel", "circuit", "module", "coal", "charcoal", "rivet", "shell" };
	public static readonly string[] AllItems = { "wood", "ore", "copperOre", "coal", "plate", "copper", "gear", "steel", "circuit", "module", "crushedOre", "charcoal", "rivet", "shell" };

	// ---------- state ----------
	public class Cargo { public string Item; public float Pos, PrevX, PrevZ, X, Z; }
	public class Building
	{
		public bool Unpacked; // placed free from the packed inventory (A4): undo returns it there, not as materials
		public int Id, X, Z, Level = 1, Dir;
		public Kind Kind;
		public int InDir = -1;              // the side a machine also pulls input from a passing belt (-1: only belts pointing in)
		public float Progress;              // 0..1 through the current cycle
		public bool Working, Paused;
		public Recipe Current;              // the recipe being made (smelters switch by what arrives)
		public int Output; public string OutputItem;
		public readonly Dictionary<string, int> Held = new();
		public readonly List<Cargo> Cargo = new();  // belts: items on this tile, from entry (0) to exit (1)
		public int DepositTiles, Trees, Turn;       // Turn: the splitter's next port
		public float Hp, Cooldown, Fuel, Recoil;    // Fuel: generator seconds left; Recoil: turret shot flash (presentation)
		public int Shots;                           // gun and mortar shots left from the last gear
		public int Link; public int Span = 1;       // bridge on-ramp: its off-ramp's id and the distance to it in tiles
		public bool OffRamp;                        // bridge: the far end of a pair
		public int CurveFrom = -1;                  // belt: the side (a direction from it) of its only feeder when nothing feeds its back
		public float LastHit = float.NegativeInfinity; // simulated time of the last blow it took (repair waits RepairCalm after it)
		public int TargetId;                        // turret's current target (presentation)
		public string Filter;                       // sorter: the item that goes straight on (null: the first item it sees)
		public float Aim;                           // searchlight: where its cone points (radians, x = cos, z = sin)
		public int Size => Kind.Size;
	}
	public class Hostile
	{
		public int Id; public string Species; public float X, Z, PrevX, PrevZ, Hp, MaxHp, Speed, Damage, Cooldown, Light = 1;
		public int TargetId; public bool Attacking, CoreHunter, Hit, IsLit;
		public string Elite;                        // null, or a mutator: armoured, swift, regenerating, splitting, boss
		public int TrapId; public float Slow, Revealed; // the last trap it stepped in; seconds of tar left; seconds a spitter stays seen after spitting
	}

	public readonly Dictionary<string, int> Stock = new();
	public readonly List<Building> Buildings = new();
	public readonly List<Hostile> Hostiles = new();
	readonly Dictionary<(int, int), Building> cells = new();
	public readonly Dictionary<string, float> Produced = new(); // delivered into storage, for rates
	public readonly Dictionary<string, int> Consumed = new();   // spent from storage: building, upgrades, fuel, ammunition, recipe feed
	void Spend(string item, int n) { Stock[item] -= n; Consumed[item] = Consumed.GetValueOrDefault(item) + n; }
	public long Tick;
	// Where the player was looking (camera x, z and zoom), kept in the save for the scene; the simulation never reads it.
	public float[] View;
	public float Time => Tick * Step;
	int nextId = 1, nextHostile = 1;
	public event Action<Building> Added, Removed, Changed;

	// Swarms (0.22 standard difficulty): 120 s to prepare, then a swarm every 110 s, each from another side.
	public const float PrepSeconds = 120, IntervalSeconds = 110;
	public int Wave; public float Countdown = PrepSeconds; public bool Won, Lost; public int SwarmSide = 1;
	// Field training (beta plan B5): with the tutorial on Relaxed, the first swarm waits until an iron drill and a smelter stand.
	public bool TrainingWait;
	public bool FirstSwarmWaits => TrainingWait && Wave == 0 && Level == Difficulty.Easy && !(Buildings.Exists(b => b.Kind.Id == "drill") && Buildings.Exists(b => b.Kind.Id == "smelter"));
	public readonly HashSet<int> GoalsMet = new(); // goals once met stay met (Objectives.Progress); saved
	public static readonly string[] Sides = { "West", "North", "East", "South", "North-east", "South-east", "South-west", "North-west" };
	public static readonly float[] SideBearing = { MathF.PI, -MathF.PI / 2, 0, MathF.PI / 2, -MathF.PI / 4, MathF.PI / 4, 3 * MathF.PI / 4, -3 * MathF.PI / 4 };
	public float PowerSupply, PowerLoad, PowerFactor = 1;
	public float BeamHeading; // radians, x = cos, z = sin: the lighthouse beam turns toward the swarm side
	public bool BeamAuto = true; public float BeamManual;
	// Aim light (L): point the beam at a spot and hold it there; Auto light hands it back to the swarm side.
	public void AimBeam(float x, float z) { BeamAuto = false; BeamManual = MathF.Atan2(z, x); }
	public void SetAutoBeam(bool on) { BeamAuto = on; if (!on) BeamManual = BeamHeading; }
	public const float BeamReach = 90, BeamHalfAngle = 14 * MathF.PI / 180;
	readonly Random rng = new(417);

	public ColonySim()
	{
		// Standard difficulty start (0.22): 165 wood, 180 plate, 20 gear.
		foreach (var s in Stored) Stock[s] = 0;
		Stock["wood"] = 165; Stock["plate"] = 180; Stock["gear"] = 20;
	}

	public Building At(int x, int z) => cells.GetValueOrDefault((x, z));
	public Building Find(int id) => byId.GetValueOrDefault(id); // every hostile looks its target up every step
	readonly Dictionary<int, Building> byId = new();
	public int StoredTotal { get { int n = 0; foreach (var s in Stored) n += Stock[s]; return n; } }
	// Capacity per resource (0.22 numbers: 500 + 30·(lighthouse level − 1) + Σ warehouse 200 + 30·(level − 1)). Per resource,
	// not shared (the first playthrough: plates and gears filled one shared total and locked copper and steel out).
	public int Capacity
	{
		get
		{
			int c = 500;
			foreach (var b in Buildings)
				if (b.Kind.Role == Role.Hq) c += 30 * (b.Level - 1);
				else if (b.Kind.Role == Role.Storage) c += 200 + 30 * (b.Level - 1);
			return ResearchRules && Researched.Contains("storage") ? c * 3 / 2 : c;
		}
	}

	// Production speed: a 3×3 machine does the work of four 1×1 machines, a 5×5 of nine (0.22 prototype), plus the level.
	public static float Speed(Kind k, int level) => (1 + (level - 1) * k.LevelBoost) * (k.Size >= 5 ? 9 : k.Size >= 3 ? 4 : 1);
	// Belts: 5 tiles a second at level 1, doubling every ten levels (0.22: 0.20 s to 0.05 s per tile). Items keep 1/4 tile apart.
	public static float BeltTilesPerSecond(int level) => 5f * MathF.Pow(2, (level - 1) / 10f);
	public static float BeltItemsPerSecond(int level) => BeltTilesPerSecond(level) * BeltCapacity;
	public static float MaxHp(Building b) => b.Kind.Hp * (1 + .25f * (b.Level - 1));
	public static float PowerUse(Building b) => b.Paused ? 0 : b.Kind.Power * (1 + .1f * (b.Level - 1));
	public static float LampRadius(Building b) => LightRules.LampRadius + .5f * (b.Level - 1);
	public static Weapon WeaponAt(Building b)
	{
		var w = b.Kind.Weapon; float n = b.Level - 1;
		return w with { Damage = w.Damage * (1 + .1f * n), Range = w.Range + .1f * n, Interval = w.Interval / (1 + .025f * n) };
	}

	// ---------- placement ----------
	public static IEnumerable<(int x, int z)> Footprint(int x, int z, int size)
	{
		int r = (size - 1) / 2;
		for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) yield return (x + dx, z + dz);
	}
	public static (int x, int z) Edge(int x, int z, int size, int dir) { int r = (size - 1) / 2; var (dx, dz) = Dirs[dir]; return (x + dx * (r + 1), z + dz * (r + 1)); }
	public static int DirOf(int dx, int dz) => dx > 0 ? 0 : dz > 0 ? 1 : dx < 0 ? 2 : 3;

	// Standing trees by tile, from the scene's groves (the simulation decides what a sawmill can cut).
	readonly Dictionary<(int, int), int> trees = new();
	// Young spruce among the grown ones: on screen they read as trees (beta test 3 Dec 2026: a sawmill in a dense grove
	// counted 3 of the eight trees in its ring), so a sawmill cuts them too, but they never block building.
	readonly Dictionary<(int, int), int> young = new();
	public void SetTrees(IEnumerable<(float x, float z)> positions, IEnumerable<(float x, float z)> saplings = null) { trees.Clear(); young.Clear(); foreach (var (x, z) in positions) { var t = (Deposits.Tile(x), Deposits.Tile(z)); trees[t] = trees.GetValueOrDefault(t) + 1; } if (saplings != null) foreach (var (x, z) in saplings) { var t = (Deposits.Tile(x), Deposits.Tile(z)); young[t] = young.GetValueOrDefault(t) + 1; } foreach (var t in Cleared) { trees.Remove(t); young.Remove(t); } foreach (var b in Buildings) b.Trees = TreesNear(b.X, b.Z); }
	public int TreesNear(int x, int z, int radius = 5)
	{
		int n = 0;
		for (int dx = -radius; dx <= radius; dx++) for (int dz = -radius; dz <= radius; dz++) if (dx * dx + dz * dz <= radius * radius) n += trees.GetValueOrDefault((x + dx, z + dz)) + young.GetValueOrDefault((x + dx, z + dz));
		return n;
	}
	public List<(int x, int z)> TreeTilesNear(int x, int z, int radius = 5)
	{
		var tiles = new List<(int x, int z)>();
		for (int dx = -radius; dx <= radius; dx++) for (int dz = -radius; dz <= radius; dz++) if (dx * dx + dz * dz <= radius * radius && (trees.ContainsKey((x + dx, z + dz)) || young.ContainsKey((x + dx, z + dz)))) tiles.Add((x + dx, z + dz));
		return tiles;
	}
	public List<(int x, int z)> TreeTilesUnder(string kind, int x, int z) { var tiles = new List<(int x, int z)>(); if (Kinds.TryGetValue(kind, out var k)) foreach (var t in Footprint(x, z, k.Size)) if (trees.ContainsKey(t) || young.ContainsKey(t)) tiles.Add(t); return tiles; }
	// Building over trees fells them (beta test 3 Dec 2026: in a grove nearly every spot said "Trees in the way"): each
	// grown tree gives 2 wood, the tiles stay cleared (saved), and nearby sawmills recount what they reach.
	public readonly HashSet<(int x, int z)> Cleared = new();
	public int TreesUnder(int x, int z, int size) { int n = 0; foreach (var t in Footprint(x, z, size)) n += trees.GetValueOrDefault(t) + young.GetValueOrDefault(t); return n; }
	void CutTrees(int x, int z, int size)
	{
		int felled = 0; bool any = false;
		foreach (var t in Footprint(x, z, size))
		{
			if (!trees.ContainsKey(t) && !young.ContainsKey(t)) continue;
			any = true; felled += trees.GetValueOrDefault(t); trees.Remove(t); young.Remove(t); Cleared.Add(t);
		}
		if (!any) return;
		if (felled > 0) { Stock["wood"] = Math.Min(Capacity, Stock["wood"] + 2 * felled); Produced["wood"] = Produced.GetValueOrDefault("wood") + 2 * felled; }
		foreach (var s in Buildings) if (IsSawmill(s.Kind)) s.Trees = TreesNear(s.X, s.Z);
	}
	bool FootprintFree(string kind, int x, int z) { foreach (var t in Footprint(x, z, Kinds[kind].Size)) if (cells.ContainsKey(t)) return false; return true; }
	public static bool IsSawmill(Kind k) => k.Id == "sawmill";

	// The nearest free iron drill spot with ore under all of it (the tutorial's second step).
	public (int x, int z)? DrillSpot(int cx, int cz, int radius = 45)
	{
		(int x, int z)? best = null; float bestD = float.MaxValue;
		var k = Kinds["drill"];
		for (int x = cx - radius; x <= cx + radius; x++)
			for (int z = cz - radius; z <= cz + radius; z++)
			{
				float d = (x - cx) * (x - cx) + (z - cz) * (z - cz);
				if (d >= bestD || d > radius * radius || Blocker("drill", x, z) != null) continue;
				bool full = true; foreach (var t in Footprint(x, z, k.Size)) if (Deposits.ItemAt(t.x, t.z) != k.Deposit) { full = false; break; }
				if (full) { bestD = d; best = (x, z); }
			}
		return best;
	}

	// A free spot where `kind` stands with its back (input) on the lighthouse, so it draws from storage, and which way it
	// faces there (the tutorial's gears step: the lighthouse is 3×3 on a wider stone base, and by hand the assembler took
	// five tries to touch it, hand test 2 Dec 2026). Facing east (no turning) is preferred.
	public (int x, int z, int dir)? StorageSpot(string kind)
	{
		var hq = Buildings.Find(b => b.Kind.Role == Role.Hq); if (hq == null || !Kinds.TryGetValue(kind, out var k)) return null;
		int reach = (hq.Size - 1) / 2 + (k.Size - 1) / 2 + 1;
		for (int dir = 0; dir < 4; dir++)
		{
			var (dx, dz) = Dirs[dir];
			int x = hq.X + dx * reach, z = hq.Z + dz * reach;
			if (Blocker(kind, x, z) == null) return (x, z, dir);
		}
		return null;
	}

	// A free gun spot between the lighthouse and where the next swarm lands, `reach` tiles out (the tutorial's guns step).
	public (int x, int z)? GunSpot(string kind = "gunTurret", int reach = 9)
	{
		float a = SideBearing[SwarmSide]; float ux = MathF.Cos(a), uz = MathF.Sin(a);
		for (int d = reach; d >= 4; d--)
			for (int side = 0; side <= 6; side++)
			{
				int off = side % 2 == 0 ? side / 2 : -(side + 1) / 2; // 0, -1, 1, -2, 2, ...
				int x = (int)MathF.Round(ux * d - uz * off), z = (int)MathF.Round(uz * d + ux * off);
				if (Blocker(kind, x, z) == null) return (x, z);
			}
		return null;
	}

	// The nearest free sawmill spot with a fair stand of trees (the tutorial points the camera there: the start view
	// shows no trees in a sawmill's reach, hand test 2 Dec 2026). Prefers 4+ trees, then the most trees, then the nearest.
	public (int x, int z)? SawmillSpot(int cx, int cz, int radius = 45)
	{
		(int x, int z)? best = null; float bestScore = float.MinValue;
		for (int x = cx - radius; x <= cx + radius; x++)
			for (int z = cz - radius; z <= cz + radius; z++)
			{
				float d = MathF.Sqrt((x - cx) * (x - cx) + (z - cz) * (z - cz));
				if (d > radius) continue;
				int n = TreesNear(x, z);
				if (n == 0 || Blocker("sawmill", x, z) != null) continue;
				float score = MathF.Min(n, 4) * 100 + n - d;
				if (score > bestScore) { bestScore = score; best = (x, z); }
			}
		return best;
	}
	static readonly Dictionary<string, string> DepositNames = new() { ["ore"] = "iron ore", ["copperOre"] = "copper ore", ["coal"] = "coal" };

	// Why `kind` cannot stand at (x, z), or null when it can. Uses the same per-tile deposit rule as the placement grid.
	public string Blocker(string kind, int x, int z)
	{
		if (!Kinds.TryGetValue(kind, out var k) || k.Role == Role.Hq) return "Not in this build yet";
		int deposit = 0;
		foreach (var (tx, tz) in Footprint(x, z, k.Size))
		{
			if (cells.TryGetValue((tx, tz), out var there)) return there.Kind.Role == Role.Belt ? "Blocked by a belt" : $"Blocked by the {there.Kind.Name.ToLowerInvariant()}";
			if (IslandShape.Height(tx, tz) < 0) return "Not on land";
			if (k.Deposit != null && Deposits.ItemAt(tx, tz) == k.Deposit) deposit++;
		}
		if (IsSawmill(k) && TreesNear(x, z) == 0) return "No trees within 5 tiles";
		if (k.Deposit != null && deposit == 0) return $"No {DepositNames[k.Deposit]} under it";
		return null;
	}
	// Build cards for materials the colony has never had are locked (beta plan Phase 0, 2 Dec 2026: nine production
	// cards at minute one, five priced in steel, circuits and components nobody had seen, overwhelmed a new player). A card
	// unlocks once every material in its price has been in storage; the reason names what makes the missing one. This is
	// a hint, not a rule: Build itself still only checks the price.
	public static readonly Dictionary<string, string> MadeBy = new()
	{
		["gear"] = "Assembler, Z → 5", ["copper"] = "a smelter fed by a copper drill, Z → 2", ["steel"] = "Steel foundry, Z → 7",
		["circuit"] = "Circuit assembler, Z → 8", ["module"] = "Component factory, Z → 9", ["coal"] = "Coal mine, Z → 3",
		["charcoal"] = "Charcoal kiln, Z", ["rivet"] = "Rivet press, Z", ["shell"] = "Shell works, Z",
	};
	public static string ItemPlural(string item) => item switch { "module" => "components", "circuit" => "circuits", "gear" => "gears", "plate" => "plates", "rivet" => "rivets", "shell" => "shells", _ => item };
	readonly HashSet<string> seen = new(); // once seen, a material stays seen (a card does not lock again when it is spent)
	public bool Seen(string item) { if (seen.Contains(item)) return true; if (Stock.GetValueOrDefault(item) > 0 || Produced.GetValueOrDefault(item) > 0 || Consumed.GetValueOrDefault(item) > 0) { seen.Add(item); return true; } return false; }
	public string Locked(string kind)
	{
		if (!Kinds.TryGetValue(kind, out var k)) return null;
		if (ResearchLock(kind) is string research) return research;
		foreach (var (item, _) in k.Cost) if (!Seen(item)) return $"Make {ItemPlural(item)} first ({MadeBy.GetValueOrDefault(item, item)})";
		return null;
	}
	public string Shortage(IEnumerable<(string Item, int Count)> cost)
	{
		// A price above what storage can hold says so, instead of a shortfall that can never be met.
		foreach (var (item, n) in cost) if (n > Capacity && Stock.GetValueOrDefault(item) < n) return $"Needs {n} {Words(item)}, more than storage holds ({Capacity}): build a warehouse";
		foreach (var (item, n) in cost) if (Stock.GetValueOrDefault(item) < n) return $"Need {n - Stock.GetValueOrDefault(item)} more {item}";
		return null;
	}
	// Spending always checks first, so stock never goes below zero.
	bool Pay(IEnumerable<(string Item, int Count)> cost)
	{
		if (Shortage(cost) != null) return false;
		foreach (var (item, n) in cost) Spend(item, n);
		return true;
	}

	// Build: validates, pays and places. `free` is for the starting colony.
	public string Build(string kind, int x, int z, int dir, int level = 1, bool free = false, bool restore = false)
	{
		// A loaded save restores what stood, needing only free tiles (beta test 3 Dec 2026: a saved sawmill was checked for
		// trees before the island's trees were known, failed "No trees within 5 tiles" and vanished on load).
		var blocked = restore ? (Kinds.ContainsKey(kind) && FootprintFree(kind, x, z) ? null : "Blocked") : Blocker(kind, x, z);
		if (blocked != null && !(free && kind == "lighthouse" && blocked == "Not in this build yet")) return blocked;
		var k = Kinds[kind];
		bool unpack = !free && Packed.GetValueOrDefault(kind) > 0; // a packed building of this kind is placed first, free
		if (!free && !unpack && ResearchLock(kind) is string research) return research;
		if (!free && !unpack && !Pay(k.Cost)) return Shortage(k.Cost);
		if (unpack && --Packed[kind] == 0) Packed.Remove(kind);
		var b = new Building { Id = nextId++, Kind = k, X = x, Z = z, Dir = ((dir % 4) + 4) % 4, Level = level, Unpacked = unpack };
		b.Hp = MaxHp(b);
		if (k.Role == Role.Trap) b.Shots = TrapCharges(b);
		if (k.Id == "searchlight") b.Aim = MathF.Atan2(Dirs[b.Dir].dz, Dirs[b.Dir].dx);
		if (k.Role == Role.Machine) b.InDir = (b.Dir + 2) % 4; // input behind, output ahead
		foreach (var t in Footprint(x, z, k.Size)) { cells[t] = b; if (k.Deposit != null && Deposits.ItemAt(t.x, t.z) == k.Deposit) b.DepositTiles++; }
		if (!restore) CutTrees(x, z, k.Size);
		b.Trees = TreesNear(x, z);
		Buildings.Add(b); byId[b.Id] = b;
		if (k.Id == "bridge") LinkBridges();
		if (k.Role == Role.Belt) Recurve(x, z, b);
		Added?.Invoke(b);
		if (k.Role == Role.Belt) RecurveAround(x, z);
		return null;
	}

	// Beta plan A4, moving buildings: the group's own old tiles count as free; buildings keep their id, level, health,
	// pause and contents. What cannot stand at the new place (off its deposit, in the way) refuses the move, unless `pack`:
	// then it goes into the packed inventory, and building that kind later takes one from there free of charge.
	public readonly Dictionary<string, int> Packed = new();
	public string Move(List<(Building B, int X, int Z, int Dir)> moves, bool pack, bool dryRun, List<Building> unfit)
	{
		unfit.Clear();
		foreach (var m in moves)
		{
			if (m.B.Kind.Role == Role.Hq) return "The lighthouse cannot be moved";
			if (UnderAttack(m.B)) return $"The {m.B.Kind.Name.ToLowerInvariant()} is under attack: wait a moment";
		}
		foreach (var m in moves) foreach (var t in Footprint(m.B.X, m.B.Z, m.B.Size)) cells.Remove(t);
		var placed = new List<(Building B, int X, int Z, int Dir)>(); string first = null;
		foreach (var m in moves)
		{
			if (Blocker(m.B.Kind.Id, m.X, m.Z) is string no) { unfit.Add(m.B); first ??= no; continue; }
			foreach (var t in Footprint(m.X, m.Z, m.B.Size)) cells[t] = m.B; // later pieces see this one
			placed.Add(m);
		}
		bool commit = !dryRun && (unfit.Count == 0 || pack);
		foreach (var m in placed) foreach (var t in Footprint(m.X, m.Z, m.B.Size)) cells.Remove(t);
		if (!commit)
		{
			foreach (var m in moves) foreach (var t in Footprint(m.B.X, m.B.Z, m.B.Size)) cells[t] = m.B;
			return unfit.Count == 0 ? null : moves.Count == 1 ? $"{first} · Shift+click packs it" : $"{unfit.Count} of {moves.Count} cannot stand there · Shift+click packs them";
		}
		foreach (var m in placed)
		{
			var b = m.B; b.X = m.X; b.Z = m.Z; b.Dir = m.Dir; if (b.InDir >= 0) b.InDir = (b.Dir + 2) % 4;
			b.DepositTiles = 0;
			foreach (var t in Footprint(b.X, b.Z, b.Size)) { cells[t] = b; if (b.Kind.Deposit != null && Deposits.ItemAt(t.x, t.z) == b.Kind.Deposit) b.DepositTiles++; }
			CutTrees(b.X, b.Z, b.Size);
			b.Trees = TreesNear(b.X, b.Z);
		}
		foreach (var b in unfit) { Packed[b.Kind.Id] = Packed.GetValueOrDefault(b.Kind.Id) + 1; Buildings.Remove(b); byId.Remove(b.Id); Removed?.Invoke(b); }
		LinkBridges();
		foreach (var m in placed) Changed?.Invoke(m.B);
		RecurveAll(true);
		return null;
	}

	public bool Demolish(int id, bool undo = false)
	{
		var b = Find(id);
		if (b == null || b.Kind.Role == Role.Hq || undo && b.Level > 1) return false;
		// Refund 80 % of construction (0.22), whole items; cargo on a belt is lost with it. Undo (beta plan A6) refunds all.
		// Undo of a building taken from the packed inventory puts it back there: it was never paid for (A4).
		if (undo && b.Unpacked) Packed[b.Kind.Id] = Packed.GetValueOrDefault(b.Kind.Id) + 1;
		else foreach (var (item, n) in b.Kind.Cost) Stock[item] += undo ? n : n * 4 / 5;
		Remove(b);
		return true;
	}
	void Remove(Building b)
	{
		foreach (var t in Footprint(b.X, b.Z, b.Size)) cells.Remove(t);
		Buildings.Remove(b); byId.Remove(b.Id);
		if (b.Kind.Id == "bridge") LinkBridges();
		Removed?.Invoke(b);
		if (b.Kind.Role == Role.Belt) RecurveAround(b.X, b.Z);
	}

	public void Rotate(int id)
	{
		var b = Find(id); if (b == null || b.Kind.Role is Role.Hq or Role.Storage or Role.Turret or Role.Wall or Role.Lamp) return;
		b.Dir = (b.Dir + 1) % 4; if (b.InDir >= 0) b.InDir = (b.Dir + 2) % 4;
		if (b.Kind.Id == "bridge") { b.Cargo.Clear(); LinkBridges(); }
		if (b.Kind.Role == Role.Belt) Recurve(b.X, b.Z, b);
		Changed?.Invoke(b);
		if (b.Kind.Role == Role.Belt) RecurveAround(b.X, b.Z);
	}
	public void TogglePause(int id) { var b = Find(id); if (b != null) { b.Paused = !b.Paused; Changed?.Invoke(b); } }
	// The sorter's item: the next item in the list after the current one (the inspector's Sort button).
	public void CycleFilter(int id)
	{
		var b = Find(id); if (b == null || b.Kind.Id != "sorter") return;
		int i = b.Filter == null ? -1 : Array.IndexOf(AllItems, b.Filter);
		b.Filter = AllItems[(i + 1) % AllItems.Length]; Changed?.Invoke(b);
	}

	// Repair (0.22): 4 wood + 2 plate restore 300 HP. Not under attack (owner, 29 Nov 2026: "buildings should not be
	// repaired while being damaged; no damage taken within 3 seconds").
	public static readonly (string, int)[] RepairCost = { ("wood", 4), ("plate", 2) };
	public const float RepairCalm = 3f;
	public bool UnderAttack(Building b) => Time - b.LastHit < RepairCalm;
	public string Repair(int id)
	{
		var b = Find(id); if (b == null) return "Nothing to repair";
		if (b.Hp >= MaxHp(b)) return "Not damaged";
		if (UnderAttack(b)) return "Under attack: repair 3 s after the last hit";
		if (!Pay(RepairCost)) return Shortage(RepairCost);
		b.Hp = MathF.Min(MaxHp(b), b.Hp + 300); return null;
	}

	// The 0.22 upgrade price for an ordinary building (public/shared/sim.js upgradeCost), from its footprint-scaled cost.
	public const int BeaconStages = 5;
	public static Dictionary<string, int> UpgradeCost(Building b)
	{
		// Each stage of the Great Beacon asks for more of the late goods (stage n → n+1).
		if (b.Kind.Role == Role.Project) return new() { ["plate"] = 300 * b.Level, ["steel"] = 160 * b.Level, ["circuit"] = 100 * b.Level, ["module"] = 50 * b.Level };
		var cost = new Dictionary<string, int>(); int level = b.Level;
		if (b.Kind.Role == Role.Hq)
		{
			cost["plate"] = (int)MathF.Ceiling(35 * .65f * MathF.Pow(1.45f, level)) + (int)MathF.Ceiling(5 * MathF.Pow(level, 1.35f));
			cost["gear"] = (int)MathF.Ceiling(5 * .65f * MathF.Pow(1.45f, level)) + (int)MathF.Ceiling(MathF.Pow(level, 1.25f));
			if (level >= 3) { cost["steel"] = (level - 2) * 3; cost["circuit"] = (level - 2) * 2; }
			return cost;
		}
		if (b.Kind.Role == Role.Belt)
		{
			cost["wood"] = (int)MathF.Ceiling(1.25f * level); cost["plate"] = (int)MathF.Ceiling(.8f * level);
			if (level >= 5) cost["gear"] = (int)MathF.Ceiling(level / 3f);
			if (level >= 11) { cost["steel"] = level - 9; cost["circuit"] = level - 10; }
			return cost;
		}
		foreach (var (item, n) in b.Kind.Cost) cost[item] = Math.Max(1, (int)MathF.Round(n * .7f * MathF.Pow(1.45f, level - 1)));
		if (level > 1) cost["plate"] = cost.GetValueOrDefault("plate") + level - 1;
		if (level >= 2) cost["gear"] = cost.GetValueOrDefault("gear") + (int)MathF.Ceiling(MathF.Pow(level, 1.4f));
		if (level >= 3) cost["steel"] = cost.GetValueOrDefault("steel") + (int)MathF.Ceiling(MathF.Pow(level - 2, 1.7f));
		if (level >= 4) cost["circuit"] = cost.GetValueOrDefault("circuit") + (int)MathF.Ceiling(MathF.Pow(level - 3, 1.6f));
		if (level >= 6) cost["module"] = cost.GetValueOrDefault("module") + (int)MathF.Ceiling(MathF.Pow(level - 5, 1.5f));
		return cost;
	}
	public string Upgrade(int id)
	{
		var b = Find(id); if (b == null) return "Nothing selected";
		if (b.Level >= b.Kind.MaxLevel) return "Fully upgraded";
		if (EraLock(b) is string era) return era;
		var cost = new List<(string, int)>(); foreach (var (item, n) in UpgradeCost(b)) cost.Add((item, n));
		if (!Pay(cost)) return Shortage(cost);
		float hpShare = b.Hp / MaxHp(b);
		b.Level++; b.Hp = MaxHp(b) * hpShare;
		if (b.Kind.Role == Role.Trap) b.Shots = TrapCharges(b); // an upgrade also re-arms a trap
		if (b.Kind.Role == Role.Project && b.Level >= b.Kind.MaxLevel && !Endless) { Won = true; Victory = true; }
		if (b.Kind.Id == "bridge") LinkBridges(); // a higher level reaches further
		Changed?.Invoke(b);
		return null;
	}

	public void CallSwarm() { if (!Won && !Lost) Countdown = MathF.Min(Countdown, 0); }

	// Campaign end (beta plan B4): the 25th swarm beaten is a victory, kept in the save. Continue endlessly takes the same
	// colony on with no final swarm; the swarms keep growing by the same formulas.
	public bool Endless, Victory;
	public void ContinueEndless() { if (!Won) return; Won = false; Endless = true; Countdown = Rule.Interval; }

	// Checkpoints (beta plan B3): the view saves one when the next swarm is this close and the field is clear, so
	// "Retry from before this swarm" leaves a little time to change the defence.
	public const float CheckpointLead = 30;
	public bool CheckpointWanted;
	// Which colony this is, kept in its saves: a retry only ever offers this colony's own checkpoints.
	public string Colony = "";

	// ---------- research (owner-approved design, 2 Dec 2026: docs/plans/RESEARCH_AND_LONG_GAME.md) ----------
	// Research offices turn goods into points for the research at the head of the queue; a finished research unlocks build
	// cards, the next era of upgrade levels, or a colony bonus. A new game plays by these rules; the hero-test colony and
	// bare simulations do not (everything open), so tests and captures of the full factory are unchanged.
	public const string Research1 = "research1", Research2 = "research2", Research3 = "research3";
	public static bool IsResearch(string item) => item != null && item.StartsWith("research");
	public record Tech(string Id, string Name, int Tier, int Cost, string[] Needs, string[] Unlocks, string Gives);
	static readonly string[] None = Array.Empty<string>();
	public static readonly Tech[] Techs =
	{
		new("steelmaking", "Steelmaking", 1, 20, None, new[] { "foundry" }, "Steel foundry"),
		new("electrics", "Electrics", 1, 20, None, new[] { "circuitLab", "lamp" }, "Circuit assembler and harbor lamp"),
		new("bridges", "Belt bridges", 1, 15, None, new[] { "bridge" }, "Belt bridge"),
		new("sorting", "Sorting", 1, 15, None, new[] { "sorter", "overflow" }, "Sorter and overflow gate"),
		new("fieldworks", "Field works", 1, 15, None, new[] { "spikeTrap", "tarTrap", "gate" }, "Spike pit, tar trap and gate"),
		new("charcoal", "Charcoal burning", 1, 15, None, new[] { "kiln" }, "Charcoal kiln: charcoal fuels wood generators"),
		new("rivets", "Rivets", 1, 20, None, new[] { "rivetPress" }, "Rivet press"),
		new("crushing", "Ore crushing", 1, 20, new[] { "steelmaking" }, new[] { "crusher" }, "Ore crusher: 1.5× plates from crushed ore"),
		new("searchlights", "Searchlights", 1, 25, new[] { "electrics", "rivets" }, new[] { "searchlight" }, "Searchlight"),
		new("coalPower", "Coal power", 2, 40, new[] { "steelmaking", "electrics" }, new[] { "coalMine", "coalGenerator" }, "Coal mine and coal generator"),
		new("storage", "Storage", 2, 30, new[] { "steelmaking", "electrics" }, None, "Storage holds 50 % more of every item"),
		new("artillery", "Artillery", 2, 50, new[] { "coalPower" }, new[] { "mortar" }, "Mortar turret"),
		new("components", "Components", 2, 60, new[] { "coalPower" }, new[] { "componentFactory" }, "Component factory"),
		new("shells", "Shells", 2, 45, new[] { "artillery", "charcoal", "rivets" }, new[] { "shellWorks" }, "Shell works: mortar ammunition"),
		new("accumulators", "Accumulators", 2, 45, new[] { "coalPower", "rivets" }, new[] { "accumulator" }, "Accumulator"),
		new("era2", "Era II: Brick and riveted iron", 2, 200, new[] { "steelmaking", "electrics" }, None, "Upgrade levels 5–8 (belts 8–14)"),
		new("pulse", "Pulse weapons", 3, 80, new[] { "components" }, new[] { "pulseTurret" }, "Pulse turret"),
		new("era3", "Era III: Concrete and steel", 3, 400, new[] { "era2", "components" }, None, "Upgrade levels 9–11 (belts 15–21)"),
		new("beacon", "The Great Beacon", 3, 300, new[] { "era3", "pulse" }, new[] { "beacon" }, "The campaign's goal: build it, then raise its five stages"),
	};
	public static readonly Dictionary<string, Tech> TechById = Techs.ToDictionary(t => t.Id);
	public static readonly string[] TierNames = { "", "Survey notes", "Engineering drawings", "Harbour charts" };
	public const int QueueSize = 5;
	public bool ResearchRules;
	public readonly HashSet<string> Researched = new();
	public readonly List<string> ResearchQueue = new();
	public float ResearchPoints;                  // points toward the head of the queue
	public float ResearchMade;                    // every point ever made (the report's rate)
	public event Action<Tech> Discovered;
	public string Researching => ResearchQueue.Count > 0 ? ResearchQueue[0] : null;
	public bool Has(string tech) => !ResearchRules || Researched.Contains(tech);
	public static Tech TechFor(string kind) => Array.Find(Techs, t => Array.IndexOf(t.Unlocks, kind) >= 0);
	public string ResearchLock(string kind) =>
		ResearchRules && TechFor(kind) is { } t && !Researched.Contains(t.Id) ? $"Research {t.Name} first (Research office, T)" : null;
	public bool CanResearch(Tech t) { foreach (var n in t.Needs) if (!Has(n)) return false; return true; }
	// Queue a research (its needs must be done or queued ahead of it); again on a queued one takes it off.
	public string Research(string id)
	{
		if (!TechById.TryGetValue(id, out var t)) return "No such research";
		if (Has(id)) return $"{t.Name} is already researched";
		int at = ResearchQueue.IndexOf(id);
		if (at >= 0)
		{
			// Taking it off also takes off what needed it; the head's points are dropped only if the head changes.
			string head = Researching;
			ResearchQueue.RemoveAt(at);
			for (int i = ResearchQueue.Count - 1; i >= at; i--) if (!Reachable(TechById[ResearchQueue[i]], i)) ResearchQueue.RemoveAt(i);
			if (Researching != head) ResearchPoints = 0;
			return null;
		}
		if (ResearchQueue.Count >= QueueSize) return $"The queue holds {QueueSize}";
		if (!Reachable(t, ResearchQueue.Count)) return $"Needs {string.Join(" and ", Array.FindAll(t.Needs, n => !Has(n) && !ResearchQueue.Contains(n)).Select(n => TechById[n].Name))} first";
		ResearchQueue.Add(id);
		return null;
	}
	bool Reachable(Tech t, int position) { foreach (var n in t.Needs) { if (Has(n)) continue; int i = ResearchQueue.IndexOf(n); if (i < 0 || i >= position) return false; } return true; }
	void AddResearch(int points)
	{
		ResearchMade += points;
		if (Researching is not string id) return;
		var t = TechById[id];
		ResearchPoints += points;
		if (ResearchPoints < t.Cost) return;
		ResearchPoints = 0; ResearchQueue.RemoveAt(0); Researched.Add(id);
		Discovered?.Invoke(t);
	}
	// The office makes points of the current research's tier only; with nothing to research it stands idle.
	static readonly Recipe[] NoRecipes = Array.Empty<Recipe>();
	static Recipe[][] officeTier;
	public Recipe[] RecipesOf(Building b)
	{
		if (b.Kind.Id != "researchOffice") return b.Kind.Recipes;
		if (Researching is not string id) return NoRecipes;
		officeTier ??= Array.ConvertAll(b.Kind.Recipes, r => new[] { r });
		return officeTier[TechById[id].Tier - 1];
	}
	// Eras (owner, 2 Dec 2026: "hver ny 'era' skal være låst bag en Research som skal have en højere pris"): levels 1–4
	// (belts 1–7) are free, Era II opens 5–8 (8–14), Era III the rest.
	public int LevelCap(Kind k)
	{
		if (!ResearchRules) return k.MaxLevel;
		bool belt = k.MaxLevel > 11;
		return !Researched.Contains("era2") ? (belt ? 7 : 4) : !Researched.Contains("era3") ? (belt ? 14 : 8) : k.MaxLevel;
	}
	public string EraLock(Building b)
	{
		if (b.Level < LevelCap(b.Kind) || b.Level >= b.Kind.MaxLevel) return null;
		bool two = Researched.Contains("era2");
		return $"Level {b.Level} is the top of the {(two ? "brick" : "timber")} era: research {(two ? "Era III" : "Era II")} (Research office, T)";
	}
	// An old save (before research) keeps everything it has: what it built and the eras its levels reached count as researched.
	void GrantBuilt()
	{
		void Grant(string id) { if (!Researched.Add(id)) return; foreach (var n in TechById[id].Needs) Grant(n); }
		foreach (var b in Buildings)
		{
			if (TechFor(b.Kind.Id) is { } t) Grant(t.Id);
			bool belt = b.Kind.MaxLevel > 11;
			if (b.Level > (belt ? 7 : 4)) Grant("era2");
			if (b.Level > (belt ? 14 : 8)) Grant("era3");
		}
		foreach (var k in Packed.Keys) if (TechFor(k) is { } t) Grant(t.Id);
	}

	// ---------- the step ----------
	public void Advance(int steps = 1) { for (int i = 0; i < steps; i++) StepOnce(); }

	// Combat events for the presentation (damage numbers, hit flashes, deaths). The view takes them after each step;
	// nothing in the simulation reads them, and with nobody taking them (headless) the list stops growing at its cap.
	public enum Combat { HostileHit, BuildingHit, HostileDied, BuildingFell }
	public record struct CombatEvent(Combat Kind, int Id, float X, float Z, float Amount, int From);
	public readonly List<CombatEvent> Events = new();
	void Emit(Combat kind, int id, float x, float z, float amount, int from) { if (Events.Count < 2000) Events.Add(new(kind, id, x, z, amount, from)); }

	void StepOnce()
	{
		if (Lost || Won) return;
		Tick++;
		UpdatePower();
		foreach (var b in Buildings)
			switch (b.Kind.Role)
			{
				case Role.Extractor: Extract(b); break;
				case Role.Machine: Craft(b); break;
			}
		foreach (var b in Buildings) if (b.Kind.Role == Role.Belt) foreach (var c in b.Cargo) { c.PrevX = c.X; c.PrevZ = c.Z; }
		foreach (var b in Buildings) if (b.Kind.Role == Role.Belt) MoveBelt(b);
		foreach (var b in Buildings) if (b.Output > 0) HandOver(b);
		foreach (var b in Buildings) if (b.Kind.Role == Role.Splitter && b.Held.Count > 0) Split(b);
		if (Tick % (TicksPerSecond * SalvageSeconds) == 0) Salvage();
		Swarms();
	}

	// A colony can always climb back out of an empty store (owner, 3 Dec 2026: "You should always be able to recover
	// from resource-situations in the game"): while wood or plates are below what one sawmill, drill and smelter cost,
	// the lighthouse keepers salvage driftwood and scrap, one of each every two seconds.
	public const int SalvageFloor = 45, SalvageSeconds = 2;
	// Generators leave the salvage floor of wood alone, so salvaged driftwood rebuilds the colony instead of burning.
	static int FuelFloor(string fuel) => fuel == "wood" ? SalvageFloor : 0;
	public bool Salvaging => Stock.GetValueOrDefault("wood") < SalvageFloor || Stock.GetValueOrDefault("plate") < SalvageFloor;
	void Salvage()
	{
		foreach (var item in new[] { "wood", "plate" })
			if (Stock.GetValueOrDefault(item) < SalvageFloor) { Stock[item] = Stock.GetValueOrDefault(item) + 1; Produced[item] = Produced.GetValueOrDefault(item) + 1; }
	}

	void UpdatePower()
	{
		PowerSupply = 0; PowerLoad = 0; lamps.Clear(); accumulators.Clear();
		foreach (var b in Buildings)
		{
			if (b.Kind.Role == Role.Lamp) lamps.Add(b);
			if (b.Kind.Id == "accumulator") { accumulators.Add(b); continue; }
			if (b.Kind.Role == Role.Hq) PowerSupply += b.Kind.Supply + 10 * (b.Level - 1);
			else if (b.Kind.Role == Role.Generator)
			{
				// Burn fuel from shared storage; a generator without fuel (or paused) gives nothing. Wood generators burn
				// charcoal first (one charcoal lasts as long as 3.75 wood).
				if (!b.Paused && b.Fuel <= 0 && b.Kind.Fuel == "wood" && Stock["charcoal"] > 0) { Spend("charcoal", 1); b.Fuel += 3.75f * b.Kind.FuelSeconds / (1 + .12f * (b.Level - 1)); }
				if (!b.Paused && b.Fuel <= 0 && Stock[b.Kind.Fuel] > FuelFloor(b.Kind.Fuel)) { Spend(b.Kind.Fuel, 1); b.Fuel += b.Kind.FuelSeconds / (1 + .12f * (b.Level - 1)); }
				b.Working = !b.Paused && b.Fuel > 0;
				if (b.Working) { b.Fuel -= Step; PowerSupply += b.Kind.Supply * (1 + .3f * (b.Level - 1)); }
			}
			else PowerLoad += PowerUse(b);
		}
		// Accumulators: spare power charges them; a shortfall draws them down, each up to its rate.
		float spare = PowerSupply - PowerLoad;
		foreach (var a in accumulators)
		{
			float rate = AccumulatorRate(a), room = AccumulatorCapacity(a) - a.Fuel;
			if (a.Paused) { a.Working = false; continue; }
			if (spare > 0 && room > 0) { float take = MathF.Min(MathF.Min(spare, rate), room / Step); a.Fuel += take * Step; spare -= take; a.Working = false; }
			else if (spare < 0 && a.Fuel > 0) { float give = MathF.Min(MathF.Min(-spare, rate), a.Fuel / Step); a.Fuel -= give * Step; spare += give; PowerSupply += give; a.Working = give > 0; }
			else a.Working = false;
		}
		PowerFactor = PowerLoad <= 0 ? 1 : MathF.Min(1, PowerSupply / PowerLoad);
	}
	readonly List<Building> accumulators = new(); // accumulators, gathered with the power each step
	public static float AccumulatorRate(Building b) => b.Kind.Supply * (1 + .3f * (b.Level - 1));
	public static float AccumulatorCapacity(Building b) => 9000 * (1 + .25f * (b.Level - 1)); // 60 power for 150 s at level 1
	public static int TrapCharges(Building b) => b.Kind.Id == "tarTrap" ? 20 + 5 * (b.Level - 1) : 8 + 2 * (b.Level - 1);
	float PowerOf(Building b) => b.Kind.Power > 0 ? PowerFactor : 1;

	void Extract(Building b)
	{
		bool saw = IsSawmill(b.Kind);
		var r = b.Kind.Recipes[0];
		b.Current = r; b.OutputItem = r.Output;
		if (b.Paused || b.Output >= OutputCapacity || (saw ? b.Trees == 0 : b.DepositTiles == 0)) { b.Working = false; return; }
		b.Working = true;
		float yield = saw ? MathF.Sqrt(b.Trees / 6f) : 1;
		b.Progress += Step * Speed(b.Kind, b.Level) * yield * PowerOf(b) / r.Seconds;
		while (b.Progress >= 1 && b.Output < OutputCapacity) { b.Progress -= 1; b.Output += r.OutputCount; }
	}

	public static bool Uses(Kind k, string item)
	{
		if (k.Recipes == null || k.Role != Role.Machine) return false;
		foreach (var r in k.Recipes) foreach (var (need, _) in r.Inputs) if (need == item) return true;
		return false;
	}
	// Diagnostics (beta plan B6): one plain sentence on why a building is not doing its job, or null when it is.
	public static readonly Dictionary<string, string> ItemWords = new()
	{
		["ore"] = "iron ore", ["copperOre"] = "copper ore", ["coal"] = "coal", ["wood"] = "wood", ["plate"] = "iron plates", ["copper"] = "copper",
		["gear"] = "gears", ["steel"] = "steel", ["circuit"] = "circuits", ["module"] = "components",
		["crushedOre"] = "crushed ore", ["charcoal"] = "charcoal", ["rivet"] = "rivets", ["shell"] = "shells",
	};
	public static string Words(string item) => ItemWords.GetValueOrDefault(item, item);
	public string Diagnose(Building b)
	{
		var k = b.Kind;
		if (b.Paused) return "Paused: P resumes it.";
		if (k.Role == Role.Hq) return Salvaging ? $"Storage is nearly empty: the keepers salvage driftwood and scrap until there are {SalvageFloor} wood and {SalvageFloor} plates, enough to rebuild a sawmill, an iron drill and a smelter." : null;
		if (k.Weapon is { ShotsPerGear: > 0 } && b.Shots <= 0 && Stock.GetValueOrDefault("gear") <= 0 && !(k.Id == "mortar" && Stock.GetValueOrDefault("shell") > 0))
			return k.Id == "mortar" ? "Out of ammunition: it loads shells or gears from storage and storage has none." : "Out of ammunition: it loads gears from storage and storage has none. An assembler makes gears.";
		if (k.Id == "accumulator") return b.Fuel <= 0 ? "Empty: it charges when the colony makes more power than it uses." : null;
		if (k.Role == Role.Trap) return null;
		if (k.Role == Role.Generator && !b.Working && Stock.GetValueOrDefault(k.Fuel) <= FuelFloor(k.Fuel) && !(k.Fuel == "wood" && Stock["charcoal"] > 0))
			return FuelFloor(k.Fuel) > 0 && Stock.GetValueOrDefault(k.Fuel) > 0 ? $"Only {Stock[k.Fuel]} {Words(k.Fuel)} in storage: generators leave the last {SalvageFloor} for rebuilding." : $"No {Words(k.Fuel)} in storage to burn.";
		if ((k.Power > 0 || k.Role == Role.Lamp) && PowerFactor < 1)
			return $"Power short: {PowerSupply:0} made for {PowerLoad:0} used, so it runs at {PowerFactor:P0}. Build or upgrade a generator.";
		if (k.Role == Role.Extractor && IsSawmill(k) && b.Trees == 0) return "No trees within 5 tiles: move it (M) next to a grove.";
		if (k.Role == Role.Extractor && k.Deposit != null && b.DepositTiles == 0) return $"No {DepositNames[k.Deposit]} under it: move it (M) onto the deposit.";
		if (k.Role is Role.Machine or Role.Extractor && b.Output >= OutputCapacity)
		{
			var (ex, ez) = Edge(b.X, b.Z, b.Size, b.Dir);
			// A full belt is the usual case (beta test: a belt ending in empty ground read as "does not take it").
			if (At(ex, ez) is { Kind.Role: Role.Belt })
				return "Output full: the belt at its front is full. Follow it: its last tile must point into a machine, a warehouse or the lighthouse.";
			string front = At(ex, ez) is { } f ? $"the {f.Kind.Name.ToLowerInvariant()} at its front does not take it" : "nothing takes it at its front";
			return $"Output full: {front}. Lay a belt away from its output arrow.";
		}
		if (k.Id == "researchOffice" && ResearchRules && Researching == null) return "No research chosen: T opens research.";
		if (k.Role == Role.Machine && !b.Working && k.Recipes != null && RecipesOf(b).Length > 0)
		{
			var r = k.Id == "researchOffice" ? RecipesOf(b)[0] : b.Current ?? k.Recipes[0];
			var missing = new List<string>(); foreach (var (item, n) in r.Inputs) if (b.Held.GetValueOrDefault(item) < n) missing.Add(item);
			if (missing.Count == 0) return null;
			if (PaidFromStock(b)) { var low = missing.Find(item => Stock.GetValueOrDefault(item) <= ResearchReserve); if (low == null) return null; return $"Waiting for {Words(low)}: research takes them from storage while it holds more than {ResearchReserve} (now {Stock.GetValueOrDefault(low)})."; }
			var (ix, iz) = Edge(b.X, b.Z, b.Size, b.InDir);
			string want = string.Join(" and ", missing.ConvertAll(Words));
			if (At(ix, iz) is { Kind.Role: Role.Storage or Role.Hq })
			{
				if (Resting(b, r)) return $"Resting: storage holds plenty of {Words(r.Output)} ({Stock.GetValueOrDefault(r.Output)} of {Capacity}). It starts again below {Capacity / 2}.";
				var low = missing.Find(item => Stock.GetValueOrDefault(item) <= FeedReserve);
				return low == null ? null : $"Waiting for {Words(low)}: storage has {Stock.GetValueOrDefault(low)}, and machines leave {FeedReserve} for building.";
			}
			return $"Waiting for {want}: belt them into it from any side, run a belt along its back, or set its back against a warehouse or the lighthouse.";
		}
		return null;
	}
	public bool Needs(Building b, string item)
	{
		if (b.Kind.Role != Role.Machine) return false;
		foreach (var r in RecipesOf(b)) foreach (var (need, n) in r.Inputs) if (need == item) return b.Held.GetValueOrDefault(item) < n * 4;
		return false;
	}

	// Research is paid from the shared stock (owner, 3 Dec 2026: "items skal ikke køre ind i research office ... man får en menu
	// frem og bruger globale resources"): an office takes its tier's goods from storage wherever it stands, while storage
	// holds more than ResearchReserve of them; belts never feed it.
	public const int ResearchReserve = 50;
	public static bool PaidFromStock(Building b) => b.Kind.Id == "researchOffice";
	void Craft(Building b)
	{
		if (PaidFromStock(b))
			foreach (var r in RecipesOf(b)) foreach (var (item, _) in r.Inputs)
				if (Needs(b, item) && Stock.GetValueOrDefault(item) > ResearchReserve) { Spend(item, 1); b.Held[item] = b.Held.GetValueOrDefault(item) + 1; }
		// Pull from a belt passing the input side: any item a recipe needs, while the input holds under 4 cycles.
		if (b.InDir >= 0 && !PaidFromStock(b))
		{
			var (ix, iz) = Edge(b.X, b.Z, b.Size, b.InDir);
			var back = At(ix, iz);
			// Any belt running along the whole back side feeds it (not only the middle tile).
			var (px, pz) = Dirs[(b.InDir + 1) % 4];
			for (int o = -(b.Size - 1) / 2; o <= (b.Size - 1) / 2; o++)
				if (At(ix + px * o, iz + pz * o) is { Kind.Role: Role.Belt } feed)
					for (int i = feed.Cargo.Count - 1; i >= 0; i--)
						if (Needs(b, feed.Cargo[i].Item)) { b.Held[feed.Cargo[i].Item] = b.Held.GetValueOrDefault(feed.Cargo[i].Item) + 1; feed.Cargo.RemoveAt(i); break; }
			// Back against a warehouse or the lighthouse: draw what the recipe needs from shared storage (0.22 recipe feed),
			// leaving a reserve for building (the first playthrough: a component factory ate every gear and steel).
			if (back is { Kind.Role: Role.Storage or Role.Hq })
				foreach (var r in RecipesOf(b)) if (!Resting(b, r)) foreach (var (item, _) in r.Inputs)
					if (Needs(b, item) && Stock.GetValueOrDefault(item) > FeedReserve) { Spend(item, 1); b.Held[item] = b.Held.GetValueOrDefault(item) + 1; }
		}
		if (b.Paused) { b.Working = false; return; }
		if (!b.Working)
		{
			Recipe ready = null;
			foreach (var r in RecipesOf(b))
			{
				if (b.Output > 0 && b.OutputItem != r.Output) continue; // one product at a time in the outlet
				if (b.Output + r.OutputCount > OutputCapacity) continue;
				bool all = true; foreach (var (item, n) in r.Inputs) if (b.Held.GetValueOrDefault(item) < n) all = false;
				if (all) { ready = r; break; }
			}
			if (ready == null) return;
			foreach (var (item, n) in ready.Inputs) b.Held[item] -= n;
			b.Working = true; b.Progress = 0; b.Current = ready;
		}
		b.Progress += Step * Speed(b.Kind, b.Level) * PowerOf(b) / b.Current.Seconds;
		if (b.Progress >= 1)
		{
			b.Progress = 0; b.Working = false;
			if (IsResearch(b.Current.Output)) AddResearch(b.Current.OutputCount); // points go to the research, not the outlet
			else { b.Output += b.Current.OutputCount; b.OutputItem = b.Current.Output; }
		}
	}

	// A machine that draws from storage and stores what it makes rests while storage holds half its capacity of that
	// product (beta test 3 Dec 2026: a gears assembler pinned plates at the 200 reserve and stacked gears to the cap, so
	// nothing above 200 plates could ever be afforded while it ran).
	public bool Resting(Building b, Recipe r)
	{
		if (Array.IndexOf(Stored, r.Output) < 0 || Stock.GetValueOrDefault(r.Output) < Capacity / 2) return false;
		var (ex, ez) = Edge(b.X, b.Z, b.Size, b.Dir);
		return At(ex, ez) == null;
	}

	public bool Accepts(Building b, string item)
	{
		switch (b.Kind.Role)
		{
			case Role.Hq:
			case Role.Storage: return Array.IndexOf(Stored, item) >= 0 && Stock[item] < Capacity;
			case Role.Machine: return !PaidFromStock(b) && Needs(b, item);
			case Role.Splitter: { int n = 0; foreach (var v in b.Held.Values) n += v; return n < 2; }
			default: return false;
		}
	}

	void Deliver(Building b, string item)
	{
		if (b.Kind.Role is Role.Hq or Role.Storage) { Stock[item] = Stock.GetValueOrDefault(item) + 1; Produced[item] = Produced.GetValueOrDefault(item) + 1; }
		else b.Held[item] = b.Held.GetValueOrDefault(item) + 1;
	}

	// A bridge on-ramp's belt runs from its own tile to its off-ramp: `pos` 0..1 covers Span tiles.
	public static float Length(Building belt) => belt.Link != 0 ? belt.Span : 1;
	public static (float x, float z) Along(Building belt, float pos)
	{
		var (dx, dz) = Dirs[belt.Dir];
		if (belt.CurveFrom >= 0)
		{
			// A curve: a quarter circle from the middle of the feeder's side to the middle of the front edge.
			var (sx, sz) = Dirs[belt.CurveFrom]; float a = pos * MathF.PI / 2, kx = belt.X + (sx + dx) * .5f, kz = belt.Z + (sz + dz) * .5f;
			return (kx + (-dx * MathF.Cos(a) - sx * MathF.Sin(a)) * .5f, kz + (-dz * MathF.Cos(a) - sz * MathF.Sin(a)) * .5f);
		}
		float l = Length(belt); return (belt.X + dx * (pos * l - .5f), belt.Z + dz * (pos * l - .5f));
	}
	static bool EntryFree(Building belt) => belt.Cargo.Count < BeltCapacity * Length(belt) && (belt.Cargo.Count == 0 || belt.Cargo[0].Pos >= 1f / (BeltCapacity * Length(belt)));
	// Factorio-style belts (owner, 3 Dec 2026: "Implementer factorio logic på båndene"): an item moving in direction `moving`
	// onto a belt enters at its start when it comes from behind or round the belt's curve, and joins the middle of the
	// tile when it comes in from the side (side-loading), if there is a gap there.
	static float EntryPos(Building belt, int moving) =>
		moving == belt.Dir || belt.CurveFrom >= 0 && moving == (belt.CurveFrom + 2) % 4 || belt.Link != 0 ? 0f : .5f;
	static bool FreeAt(Building belt, float pos)
	{
		if (pos <= 0) return EntryFree(belt);
		float gap = 1f / (BeltCapacity * Length(belt));
		if (belt.Cargo.Count >= BeltCapacity * Length(belt)) return false;
		foreach (var c in belt.Cargo) if (MathF.Abs(c.Pos - pos) < gap) return false;
		return true;
	}
	static void EnterAt(Building belt, Cargo c, float pos)
	{
		c.Pos = pos; (c.X, c.Z) = Along(belt, pos);
		int i = 0; while (i < belt.Cargo.Count && belt.Cargo[i].Pos < pos) i++;
		belt.Cargo.Insert(i, c);
	}
	// Curves: a plain belt with nothing feeding its back and exactly one belt feeding one of its sides turns that way.
	int CurveOf(Building b)
	{
		if (b.Kind.Id != "belt") return -1;
		bool Feeds(int side) { var (sx, sz) = Dirs[side]; return At(b.X + sx, b.Z + sz) is { Kind.Role: Role.Belt } f && f != b && f.Link == 0 && f.Dir == (side + 2) % 4; }
		if (Feeds((b.Dir + 2) % 4)) return -1;
		int l = (b.Dir + 1) % 4, r = (b.Dir + 3) % 4; bool fl = Feeds(l), fr = Feeds(r);
		return fl == fr ? -1 : fl ? l : r;
	}
	void Recurve(int x, int z, Building only = null)
	{
		if ((only ?? At(x, z)) is not { Kind.Role: Role.Belt } b) return;
		int c = CurveOf(b); if (c == b.CurveFrom) return;
		b.CurveFrom = c; foreach (var cargo in b.Cargo) (cargo.X, cargo.Z) = Along(b, MathF.Min(cargo.Pos, 1f));
		if (only == null) Changed?.Invoke(b);
	}
	void RecurveAround(int x, int z) { foreach (var (dx, dz) in Dirs) Recurve(x + dx, z + dz); }
	public void RecurveAll(bool announce = false)
	{
		foreach (var b in Buildings) if (b.Kind.Role == Role.Belt) { int c = CurveOf(b); if (c != b.CurveFrom) { b.CurveFrom = c; if (announce) Changed?.Invoke(b); } }
	}

	// ---------- belt bridges ----------
	public static int BridgeReach(Building b) => 4 + (b.Level - 1) / 4; // 4 tiles at level 1, 9 at 21
	// Pair every bridge with the first bridge ahead facing the same way within its reach (Factorio's underground rule).
	// An off-ramp is not also an on-ramp, so pairs never chain into each other.
	void LinkBridges()
	{
		var bridges = Buildings.FindAll(o => o.Kind.Id == "bridge");
		foreach (var o in bridges) { o.Link = 0; o.Span = 1; o.OffRamp = false; }
		foreach (var o in bridges)
		{
			if (o.OffRamp) continue;
			var (dx, dz) = Dirs[o.Dir];
			for (int d = 2; d <= BridgeReach(o); d++)
				if (At(o.X + dx * d, o.Z + dz * d) is { } there && there.Kind.Id == "bridge" && there.X == o.X + dx * d && there.Z == o.Z + dz * d)
				{
					if (there.Dir == o.Dir && there.Link == 0 && !there.OffRamp) { o.Link = there.Id; o.Span = d; there.OffRamp = true; }
					break; // the first bridge in line decides, as with underground belts
				}
			// Cargo keeps its place along the belt when the span changes.
			if (o.Link == 0) o.Cargo.RemoveAll(c => c.Pos > 1.0001f);
		}
	}
	static void Enter(Building belt, Cargo c, float pos) { c.Pos = pos; (c.X, c.Z) = Along(belt, pos); belt.Cargo.Insert(0, c); }

	void MoveBelt(Building b)
	{
		float len = Length(b), advance = BeltTilesPerSecond(b.Level) * Step / len, gap = 1f / (BeltCapacity * len);
		var (dx, dz) = Dirs[b.Dir];
		// A paired bridge hands its cargo to its off-ramp, over whatever stands between them.
		var ahead = b.Link != 0 ? Find(b.Link) : At(b.X + dx, b.Z + dz);
		for (int i = b.Cargo.Count - 1; i >= 0; i--)
		{
			var c = b.Cargo[i];
			float limit = i == b.Cargo.Count - 1 ? 1f : b.Cargo[i + 1].Pos - gap;
			c.Pos = MathF.Min(c.Pos + advance, MathF.Max(c.Pos, limit));
			if (i == b.Cargo.Count - 1 && c.Pos >= 1f && ahead != null && ahead != b)
			{
				if (ahead.Kind.Role == Role.Belt && ahead.Dir != (b.Dir + 2) % 4 && EntryPos(ahead, b.Link != 0 ? ahead.Dir : b.Dir) is var at && FreeAt(ahead, at))
				{
					b.Cargo.RemoveAt(i);
					if (at <= 0) Enter(ahead, c, MathF.Min((c.Pos - 1f) * len / Length(ahead), .2f)); else EnterAt(ahead, c, at);
					continue;
				}
				if (ahead.Kind.Role != Role.Belt && Accepts(ahead, c.Item)) { b.Cargo.RemoveAt(i); Deliver(ahead, c.Item); continue; }
			}
			(c.X, c.Z) = Along(b, MathF.Min(c.Pos, 1f));
		}
	}

	// Put one item onto the tile (x, z): a belt's entry, or a receiver that takes it. True when it went.
	bool Offer(Building from, int x, int z, string item)
	{
		var target = At(x, z);
		if (target == null || target == from) return false;
		if (target.Kind.Role == Role.Belt)
		{
			int ox = x - from.X, oz = z - from.Z, moving = Math.Abs(ox) >= Math.Abs(oz) ? (ox >= 0 ? 0 : 2) : (oz >= 0 ? 1 : 3);
			float at = EntryPos(target, moving);
			if (!FreeAt(target, at)) return false;
			var (cx, cz) = Along(target, at); var cargo = new Cargo { Item = item, PrevX = cx, PrevZ = cz };
			if (at <= 0) Enter(target, cargo, 0); else EnterAt(target, cargo, at);
			return true;
		}
		if (!Accepts(target, item)) return false;
		Deliver(target, item); return true;
	}

	// Finished items leave by the tile just outside the middle of the front; one item per step.
	void HandOver(Building b)
	{
		var (ex, ez) = Edge(b.X, b.Z, b.Size, b.Dir);
		// A sawmill with nothing at its outlet stacks its wood in shared storage (0.22).
		if (At(ex, ez) == null && IsSawmill(b.Kind))
		{
			if (Stock["wood"] < Capacity) { Stock["wood"]++; Produced["wood"] = Produced.GetValueOrDefault("wood") + 1; b.Output--; }
			return;
		}
		// A machine with its back on storage and nothing at its outlet puts its product back into storage (hand test 2 Dec
		// 2026: the tutorial's gears assembler drew plates from the lighthouse, then stood "output blocked" with no gears).
		if (At(ex, ez) == null && b.Kind.Role == Role.Machine && Array.IndexOf(Stored, b.OutputItem) >= 0)
		{
			var (ix, iz) = Edge(b.X, b.Z, b.Size, b.InDir);
			if (At(ix, iz) is { Kind.Role: Role.Storage or Role.Hq })
			{
				if (Stock[b.OutputItem] < Capacity) { Stock[b.OutputItem]++; Produced[b.OutputItem] = Produced.GetValueOrDefault(b.OutputItem) + 1; b.Output--; }
				return;
			}
		}
		if (Offer(b, ex, ez, b.OutputItem)) b.Output--;
	}

	// Splitter: items in from any belt pointing at it, out to its front, left and right in turn.
	void Split(Building b)
	{
		string item = null; foreach (var (k, v) in b.Held) if (v > 0) { item = k; break; }
		if (item == null) { b.Held.Clear(); return; }
		if (b.Kind.Id is "sorter" or "overflow")
		{
			// Sorter: its item straight on, the rest left and right in turn. Overflow: straight on, else a side.
			if (b.Kind.Id == "sorter" && b.Filter == null) b.Filter = item;
			bool straight = b.Kind.Id == "overflow" || item == b.Filter;
			var (fx, fz) = Dirs[b.Dir];
			if (straight && Offer(b, b.X + fx, b.Z + fz, item)) { if (--b.Held[item] == 0) b.Held.Remove(item); return; }
			if (b.Kind.Id == "sorter" && straight) return; // its item waits for the way ahead
			for (int t = 0; t < 2; t++)
			{
				int dir = (b.Dir + (b.Turn % 2 == 0 ? 3 : 1)) % 4; b.Turn = (b.Turn + 1) % 2;
				var (dx, dz) = Dirs[dir];
				if (Offer(b, b.X + dx, b.Z + dz, item)) { if (--b.Held[item] == 0) b.Held.Remove(item); return; }
			}
			return;
		}
		for (int t = 0; t < 3; t++)
		{
			int dir = (b.Dir + (b.Turn == 0 ? 0 : b.Turn == 1 ? 3 : 1)) % 4; b.Turn = (b.Turn + 1) % 3;
			var (dx, dz) = Dirs[dir];
			if (Offer(b, b.X + dx, b.Z + dz, item)) { if (--b.Held[item] == 0) b.Held.Remove(item); return; }
		}
	}

	// ---------- swarms ----------
	public static int SwarmSize(int wave) => (int)MathF.Round(10 + 2.8f * wave + MathF.Pow(wave, 1.45f));
	public static float SwarmHealth(int wave) => 35 + 5 * wave + .09f * wave * wave;
	public static readonly (string Species, float Health, float Speed, float Damage)[] Species =
	{
		("runner", 1f, 1.6f, 10), ("guard", 2.2f, 1.0f, 12), ("walker", 3.2f, .8f, 24), ("drowned", 1.4f, 1.2f, 28),
		// Fog Spitter (beta plan B7): spits at turrets from 8 tiles, outside most guns' reach unless light finds it.
		("spitter", 1.3f, 1.1f, 16),
	};
	public const float SpitRange = 8, MistSight = 5;
	// Swarm types (content wave, CONTENT_IDEAS "swarm ideas"): each swarm has a purpose, announced while the next one
	// is coming. Raid: fast runners at the industry. Siege: guards and walkers, tougher. Flood: many and weak. Night: the
	// light reaches half as far. Boss: every fifth swarm from threat 4, one huge walker with a smaller escort.
	public static readonly string[] SwarmTypes = { "Mixed", "Raid", "Siege", "Flood", "Night", "Boss" };
	public string SwarmType = "Mixed", NextType = "Mixed";
	public bool NightSwarm => SwarmType == "Night" && Hostiles.Count > 0;
	string PickType(int wave, float threat)
	{
		if (threat < 3) return "Mixed";
		if (wave % 5 == 0 && threat >= 4) return "Boss";
		return SwarmTypes[rng.Next(5)];
	}
	// Elites (from threat 6): one in twelve carries a mutator. Armoured takes half damage unless lit; swift is half again
	// as fast; regenerating heals; splitting bursts into three runners when it dies.
	public static readonly string[] Mutators = { "armoured", "swift", "regenerating", "splitting" };

	void Swarms()
	{
		// Auto light: the beam turns toward the side of the current or next swarm and sweeps across it. Otherwise it holds
		// where the player aimed it.
		BeamHeading = BeamAuto ? SideBearing[SwarmSide] + .45f * MathF.Sin(Time * .5f) : BeamManual;
		if (!Won)
		{
			// The next swarm's clock runs once the last one is beaten (owner backlog: the old Standard counted 110 s from the
			// end of a fight), so a long fight never eats the time to rebuild.
			float before = Countdown;
			if ((Hostiles.Count == 0 || Wave == 0) && !FirstSwarmWaits) Countdown -= Step;
			if (before > CheckpointLead && Countdown <= CheckpointLead && Hostiles.Count == 0) CheckpointWanted = true;
			if (Countdown <= 0) Spawn();
		}
		AimSearchlights();
		foreach (var h in Hostiles) MoveHostile(h);
		foreach (var b in Buildings) if (b.Kind.Role == Role.Turret) Fire(b);
		List<Hostile> burst = null;
		foreach (var h in Hostiles)
			if (h.Hp <= 0)
			{
				Emit(Combat.HostileDied, h.Id, h.X, h.Z, 0, 0);
				if (h.Elite == "splitting") for (int i = 0; i < 3; i++)
						(burst ??= new()).Add(new Hostile { Id = nextHostile++, Species = "runner", X = h.X + (i - 1) * .4f, Z = h.Z + .3f * i, PrevX = h.X, PrevZ = h.Z, Hp = h.MaxHp * .2f, MaxHp = h.MaxHp * .2f, Speed = Species[0].Speed * 1.1f, Damage = h.Damage * .4f, Cooldown = .3f * i });
			}
		Hostiles.RemoveAll(h => h.Hp <= 0);
		if (burst != null) Hostiles.AddRange(burst);
		// Spent traps are gone.
		foreach (var b in Buildings) if (b.Kind.Role == Role.Trap && b.Shots <= 0) b.Hp = 0;
		// Destroyed buildings fall; the lighthouse falling loses the colony.
		for (int i = Buildings.Count - 1; i >= 0; i--)
			if (Buildings[i].Hp <= 0)
			{
				Emit(Combat.BuildingFell, Buildings[i].Id, Buildings[i].X, Buildings[i].Z, 0, 0);
				if (Buildings[i].Kind.Role == Role.Hq) { Lost = true; return; }
				Remove(Buildings[i]);
			}
	}

	// Threat (owner-approved design §4.3, 2 Dec 2026): a swarm's strength follows the time played and the research done,
	// not its number, so a long campaign is not a fixed count to survive and racing up the tree has a price. A threat of n
	// is as strong as the old swarm n (the 25-swarm campaign's tuning).
	public const float ThreatMinutes = 25; // one threat level per 25 minutes played (about threat 26 after 8 hours with the tree done)
	public float ResearchThreat
	{
		get { float t = 0; foreach (var id in Researched) if (TechById.TryGetValue(id, out var k)) t += id.StartsWith("era") ? 2 : k.Tier >= 2 ? .5f : 0; return t; }
	}
	public float Threat => 1 + Time / 60f / ThreatMinutes + ResearchThreat;
	public int SwarmLevel; // the threat the last swarm landed with
	public int WaveSide; // the side the current swarm came from
	void Spawn()
	{
		Wave++;
		Countdown = Rule.Interval;
		WaveSide = SwarmSide;
		float bearing = SideBearing[SwarmSide];
		int lv = SwarmLevel = Math.Max(1, (int)MathF.Floor(Threat));
		SwarmType = NextType;
		float countBy = SwarmType switch { "Raid" => .9f, "Siege" => .7f, "Flood" => 1.6f, "Boss" => .6f, _ => 1f };
		float healthBy = SwarmType switch { "Siege" => 1.3f, "Flood" => .6f, _ => 1f };
		int count = Math.Max(1, (int)MathF.Round(SwarmSize(lv) * Rule.Count * countBy));
		float health = SwarmHealth(lv) * (1 + .03f * (lv - 1)) * Rule.Health * healthBy, damage = (1 + .018f * (lv - 1)) * Rule.Damage;
		int start = Hostiles.Count;
		for (int i = 0; i < count; i++)
		{
			// Landings around the attack bearing, on the shore (0.22: ±0.18 rad).
			float a = bearing + ((float)rng.NextDouble() - .5f) * .36f, r = 40;
			while (r < IslandShape.Radius * 1.3f && IslandShape.Height(MathF.Cos(a) * r, MathF.Sin(a) * r) > 0) r += 2;
			r -= 3;
			// The mix grows with the waves: runners first, then guards, walkers and lighthouse-hunting drowned.
			var sp = Species[SpeciesIndex(i, lv, SwarmType)];
			float x = MathF.Cos(a) * r, z = MathF.Sin(a) * r;
			Hostiles.Add(new Hostile
			{
				Id = nextHostile++, Species = sp.Species, X = x, Z = z, PrevX = x, PrevZ = z, Hp = health * sp.Health * WalkerEase(sp.Species), MaxHp = health * sp.Health * WalkerEase(sp.Species),
				Speed = sp.Speed * (1 + .03f * (i % 4) + .015f * lv) * (SwarmType == "Raid" ? 1.15f : 1f), Damage = sp.Damage * damage, CoreHunter = sp.Species == "drowned", Cooldown = (i % 5) * .15f,
			});
			var made = Hostiles[^1];
			if (lv >= 6 && i % 12 == 11)
			{
				made.Elite = Mutators[(i / 12 + Wave) % Mutators.Length];
				made.Hp = made.MaxHp *= 1.8f;
				if (made.Elite == "swift") made.Speed *= 1.5f;
			}
		}
		if (SwarmType == "Boss")
		{
			// One huge Abyss Walker leads the escort.
			var lead = Hostiles[start];
			Hostiles.Add(new Hostile { Id = nextHostile++, Species = "walker", Elite = "boss", X = lead.X, Z = lead.Z, PrevX = lead.X, PrevZ = lead.Z, Hp = health * Species[2].Health * 15, MaxHp = health * Species[2].Health * 15, Speed = Species[2].Speed * .85f, Damage = Species[2].Damage * damage * 3, Cooldown = 1 });
		}
		SwarmSide = (SwarmSide + 3) % 8; // the next swarm comes from elsewhere
		NextType = PickType(Wave + 1, Threat + Rule.Interval / 60f / ThreatMinutes);
	}
	// The mix grows with the waves: runners first, then guards, walkers, lighthouse-hunting drowned and spitters.
	static int SpeciesIndex(int i, int lv, string type)
	{
		int s = lv < 3 ? 0 : (i % 7 == 6 && lv >= 6) ? 2 : (i % 5 == 4) ? 1 : (i % 11 == 10 && lv >= 4) ? 3 : (i % 9 == 8 && lv >= 5) ? 4 : 0;
		if (type == "Raid") s = s == 4 ? 4 : 0;
		else if (type == "Siege") s = i % 3 == 2 && lv >= 4 ? 2 : 1;
		return s;
	}
	// What a swarm of this threat and type brings, by species (beta plan B7: the incoming-swarm panel), the way Spawn makes it.
	public (List<(string Species, int Count)> Mix, int Elites) SwarmPreview(int lv, string type)
	{
		lv = Math.Max(1, lv);
		float countBy = type switch { "Raid" => .9f, "Siege" => .7f, "Flood" => 1.6f, "Boss" => .6f, _ => 1f };
		int count = Math.Max(1, (int)MathF.Round(SwarmSize(lv) * Rule.Count * countBy)), elites = 0;
		var by = new int[Species.Length];
		for (int i = 0; i < count; i++) { by[SpeciesIndex(i, lv, type)]++; if (lv >= 6 && i % 12 == 11) elites++; }
		if (type == "Boss") { by[2]++; elites++; }
		var mix = new List<(string, int)>();
		for (int s = 0; s < by.Length; s++) if (by[s] > 0) mix.Add((Species[s].Species, by[s]));
		return (mix, elites);
	}
	// Damage to a hostile: armoured elites take half unless they are lit.
	void Hurt(Hostile h, float amount, int from)
	{
		if (h.Elite == "armoured" && !h.IsLit) amount *= .5f;
		h.Hp -= amount; h.Hit = true; Emit(Combat.HostileHit, h.Id, h.X, h.Z, amount, from);
	}
	// Searchlights turn toward the nearest hostile in their reach (a little each step), and hold where they point otherwise.
	public static float SearchReach(Building b) => 22 + b.Level - 1;
	public const float SearchHalfAngle = 12 * MathF.PI / 180;
	void AimSearchlights()
	{
		foreach (var b in lamps)
		{
			if (b.Kind.Id != "searchlight" || Hostiles.Count == 0) continue;
			Hostile near = null; float best = SearchReach(b) * SearchReach(b);
			foreach (var h in Hostiles) { float d = (h.X - b.X) * (h.X - b.X) + (h.Z - b.Z) * (h.Z - b.Z); if (d < best) { best = d; near = h; } }
			if (near == null) continue;
			float want = MathF.Atan2(near.Z - b.Z, near.X - b.X), diff = MathF.IEEERemainder(want - b.Aim, MathF.Tau);
			b.Aim += Math.Clamp(diff, -1.5f * Step, 1.5f * Step);
		}
	}

	// The first Abyss Walkers are milder (0.22: ×0.6 before swarm 10), so the first giant teaches rather than ends a game.
	float WalkerEase(string species) => species == "walker" && SwarmLevel < 10 ? .6f : 1f;

	public bool Lit(float x, float z)
	{
		if (LightRules.InBeam(x, z, 0, 0, MathF.Cos(BeamHeading), MathF.Sin(BeamHeading), NightSwarm ? BeamReach / 2 : BeamReach, BeamHalfAngle)) return true;
		// Lamps only (this ran over every building for every hostile and every turret's target search: at swarm 12+ the
		// game fell to 1-4 fps at 4× speed).
		if (PowerFactor > .5f)
			foreach (var b in lamps)
				if (b.Kind.Id == "searchlight" ? LightRules.InBeam(x, z, b.X, b.Z, MathF.Cos(b.Aim), MathF.Sin(b.Aim), SearchReach(b), SearchHalfAngle) : LightRules.InLamp(x, z, b.X, b.Z, LampRadius(b))) return true;
		return false;
	}
	readonly List<Building> lamps = new(); // rebuilt every step with the power

	Building TargetFor(Hostile h)
	{
		// 0.22: the nearest industry within 14 tiles, else the lighthouse; core hunters only go for lamps or the lighthouse.
		Building best = null, hq = null; float bestD = h.Species == "spitter" ? 30 * 30 : 14 * 14;
		foreach (var b in Buildings)
		{
			if (b.Kind.Role == Role.Hq) { hq ??= b; continue; }
			if (b.Kind.Role == Role.Project) { hq = b; continue; } // the Great Beacon draws the swarm before the lighthouse
			bool wanted = h.CoreHunter ? b.Kind.Role == Role.Lamp : h.Species == "spitter" ? b.Kind.Role == Role.Turret : b.Kind.Role is Role.Extractor or Role.Machine or Role.Generator or Role.Lamp or Role.Turret;
			if (!wanted) continue;
			float d = (b.X - h.X) * (b.X - h.X) + (b.Z - h.Z) * (b.Z - h.Z);
			if (d < bestD) { bestD = d; best = b; }
		}
		return best ?? hq;
	}

	void MoveHostile(Hostile h)
	{
		h.PrevX = h.X; h.PrevZ = h.Z; h.Hit = false;
		h.IsLit = Lit(h.X, h.Z); // once per step; the turrets read it
		h.Light = LightRules.Ease(h.Light, h.IsLit, Step);
		if (h.Elite == "regenerating" && h.Hp < h.MaxHp) h.Hp = MathF.Min(h.MaxHp, h.Hp + h.MaxHp * .02f * Step);
		// Floor traps under it: each hostile is caught once per trap it steps in.
		if (At(Deposits.Tile(h.X), Deposits.Tile(h.Z)) is { Kind.Role: Role.Trap } trap && trap.Shots > 0 && h.TrapId != trap.Id)
		{
			h.TrapId = trap.Id; trap.Shots--;
			if (trap.Kind.Id == "spikeTrap") Hurt(h, 60 * (1 + .25f * (trap.Level - 1)), trap.Id);
			else h.Slow = 3 + .5f * (trap.Level - 1);
		}
		if (h.Slow > 0) h.Slow -= Step;
		if (h.Revealed > 0) h.Revealed -= Step;
		var target = Find(h.TargetId);
		if (target == null || Tick % 30 == h.Id % 30) { target = TargetFor(h); h.TargetId = target?.Id ?? 0; }
		if (target == null) return;
		float dx = target.X - h.X, dz = target.Z - h.Z, d = MathF.Sqrt(dx * dx + dz * dz);
		float reach = target.Size / 2f + (h.Species == "spitter" ? SpitRange : .6f);
		// Whatever building stands in the way is attacked first (barricades and gates work); belts and traps are walked over.
		var inWay = d > .01f ? At(Deposits.Tile(h.X + dx / d * .6f), Deposits.Tile(h.Z + dz / d * .6f)) : null;
		if (inWay != null && (inWay.Kind.Role == Role.Trap || inWay.Kind.Role == Role.Belt && inWay.Kind.Id != "gate")) inWay = null;
		var victim = d <= reach ? target : inWay;
		h.Cooldown -= Step;
		if (victim != null)
		{
			h.Attacking = true;
			if (h.Cooldown <= 0) { victim.Hp -= h.Damage; victim.LastHit = Time; h.Cooldown = .8f; if (h.Species == "spitter") h.Revealed = 2f; Emit(Combat.BuildingHit, victim.Id, victim.X, victim.Z, h.Damage, h.Id); }
			return;
		}
		h.Attacking = false;
		// Far from anything (more than 42 tiles), hostiles hurry inland (0.22 moves them ×1.85; the larger island ×3).
		float speed = h.Speed * h.Light * (d > 42 ? 3f : 1f) * (h.Slow > 0 ? .4f : 1f);
		h.X += dx / d * speed * Step; h.Z += dz / d * speed * Step;
	}

	void Fire(Building t)
	{
		t.Recoil = MathF.Max(0, t.Recoil - Step);
		var w = WeaponAt(t);
		t.Cooldown -= Step * PowerOf(t);
		if (t.Cooldown > 0) return;
		Hostile best = null; float bestD = float.MaxValue;
		foreach (var h in Hostiles)
		{
			if (h.Hp <= 0) continue;
			float d = (h.X - t.X) * (h.X - t.X) + (h.Z - t.Z) * (h.Z - t.Z);
			if (d > w.Range * w.Range * 1.44f) continue;
			bool seen = h.IsLit || h.Revealed > 0; // a spitter gives itself away for a moment each time it spits
			float range = w.Range * (seen ? 1.2f : 1f); // lit enemies are seen further (0.22)
			if (h.Species == "spitter" && !seen) range = MathF.Min(range, MistSight); // a Fog Spitter in its mist is seen only close by
			if (d <= range * range && d < bestD) { bestD = d; best = h; }
		}
		if (best == null) { t.TargetId = 0; return; }
		// Ammunition: gun and mortar turrets turn a gear from storage into shots; sentries and pulse turrets need none.
		if (w.ShotsPerGear > 0 && t.Shots <= 0)
		{
			// Mortars load shells first (10 shots each), then gears.
			if (t.Kind.Id == "mortar" && Stock["shell"] > 0) { Spend("shell", 1); t.Shots = 10; }
			else if (Stock["gear"] <= 0) { t.TargetId = 0; return; }
			else { Spend("gear", 1); t.Shots = w.ShotsPerGear; }
		}
		if (w.ShotsPerGear > 0) t.Shots--;
		t.Cooldown = w.Interval; t.Recoil = .08f; t.TargetId = best.Id;
		Hurt(best, w.Damage, t.Id);
		if (w.Splash > 0)
			foreach (var h in Hostiles)
				if (h != best && (h.X - best.X) * (h.X - best.X) + (h.Z - best.Z) * (h.Z - best.Z) <= w.Splash * w.Splash) Hurt(h, w.Damage * .65f, t.Id);
	}

	// ---------- a new game (owner, 1 Dec 2026: "why do you start with a whole area built and upgraded? why is there no
	// difficulty selector?") ----------
	// A new colony is the lighthouse, a little stock and (below Hard) a couple of sentries; the player builds everything
	// else. Difficulty sets the stock, the time before the first swarm, the time between swarms and the swarms' strength.
	public enum Difficulty { Easy, Normal, Hard }
	public record Rules(string Name, string Blurb, int Wood, int Plate, int Gear, float Prep, float Interval, float Health, float Count, float Damage, int Sentries);
	public static readonly Dictionary<Difficulty, Rules> Difficulties = new()
	{
		[Difficulty.Easy] = new("Relaxed", "More materials, 5 minutes before the first swarm, 7 minutes between swarms, smaller and weaker swarms.", 320, 300, 40, 300, 420, .7f, .75f, .7f, 4),
		[Difficulty.Normal] = new("Standard", "The intended challenge: 4 minutes to prepare; after each fight, 5 minutes until the next swarm.", 250, 220, 30, 240, 300, 1f, 1f, 1f, 2),
		// Veteran keeps Standard's preparation time (owner backlog, 1 Dec 2026); the pressure comes from scarcer stock,
		// tougher swarms and less time between fights.
		[Difficulty.Hard] = new("Veteran", "Scarce materials, tougher and larger swarms, 4 minutes between fights; the same 4 minutes to prepare.", 210, 190, 25, 240, 240, 1.2f, 1.1f, 1.15f, 1),
	};
	public Difficulty Level = Difficulty.Normal;
	public Rules Rule => Difficulties[Level];

	public void StartNew(Difficulty level, bool endless = false)
	{
		Endless = endless; Victory = false; Won = false;
		Level = level; var r = Rule; Colony = Guid.NewGuid().ToString("N")[..12]; Cleared.Clear();
		ResearchRules = true; Researched.Clear(); ResearchQueue.Clear(); ResearchPoints = 0;
		foreach (var s in Stored) Stock[s] = 0;
		Stock["wood"] = r.Wood; Stock["plate"] = r.Plate; Stock["gear"] = r.Gear;
		Countdown = r.Prep; SwarmType = NextType = "Mixed";
		Build("lighthouse", 0, 0, 0, 1, free: true);
		var posts = new[] { (-3, -4), (6, -6), (-4, 5), (6, 6) };
		for (int i = 0; i < r.Sentries && i < posts.Length; i++) Build("turret", posts[i].Item1, posts[i].Item2, 0, free: true);
	}

	// ---------- the hero-test colony (tests and review captures only) ----------
	// The starting belts are level 11 (40 items/s): the collector serves all six drills (about 35 ore/s), and a belt must
	// never be the visible bottleneck (owner, 28 Nov 2026). At level 1 (20/s) the smelters starved in the first run.
	public const int StartBeltLevel = 11;
	public void SeedFromLayout()
	{
		foreach (var m in FactoryLayout.Machines)
		{
			if (!Kinds.ContainsKey(m.Kind)) continue;
			int dir = m.OutX != 0 || m.OutZ != 0 ? DirOf(m.OutX, m.OutZ) : m.InX != 0 || m.InZ != 0 ? (DirOf(m.InX, m.InZ) + 2) % 4 : 0;
			Build(m.Kind, m.X, m.Z, dir, m.Level, free: true);
			var b = Buildings[^1];
			if (m.InX != 0 || m.InZ != 0) b.InDir = DirOf(m.InX, m.InZ);
		}
		foreach (var run in FactoryLayout.Belts)
		{
			int dir = DirOf(Math.Sign(run.X1 - run.X0), Math.Sign(run.Z1 - run.Z0));
			foreach (var (x, z) in FactoryLayout.Tiles(run))
			{
				if (At(x, z) is { Kind.Role: Role.Belt } existing) { existing.Dir = dir; continue; }
				Build("belt", x, z, dir, StartBeltLevel, free: true);
			}
		}
		// As 0.22's start: a wood generator beside the lighthouse, sentries on the approaches and harbour lamps in the yard.
		Build("generator", 6, -5, 0, free: true);
		foreach (var (x, z) in new[] { (-34, 6), (-34, -18), (6, -10), (10, 18), (0, -6), (9, 0), (0, 6), (-3, -4) }) Build("turret", x, z, 0, free: true);
		foreach (var (x, z) in new[] { (-19, 0), (-11, 0), (-18, 13), (-13, 13), (6, 14) }) Build("lamp", x, z, 0, free: true);
	}

	// ---------- save and load (one slot; owner, 29 Nov 2026: every menu button must work) ----------
	public class SavedCargo { public string Item; public float Pos; }
	public class SavedBuilding
	{
		public string Kind, OutputItem, Current, Filter; public int X, Z, Dir, InDir, Level, Output, Turn, Shots; public float Hp, Progress, Fuel, Aim; public bool Working, Paused;
		public Dictionary<string, int> Held = new(); public List<SavedCargo> Cargo = new();
	}
	public class SavedHostile { public int Id, TargetId, TrapId; public string Species, Elite; public float X, Z, Hp, MaxHp, Speed, Damage, Cooldown, Light, Slow; public bool CoreHunter; }
	public class SaveData
	{
		public int Version = SaveVersion; public bool Endless, Victory; public string Colony; public long Tick; public int Wave, SwarmSide, WaveSide; public Difficulty Level = Difficulty.Normal; public float Countdown, BeamManual; public bool Won, Lost, BeamAuto; public List<int> GoalsMet = new(); public Dictionary<string, int> Packed = new();
		public Dictionary<string, int> Stock = new(), Consumed = new(); public Dictionary<string, float> Produced = new();
		public List<SavedBuilding> Buildings = new(); public List<SavedHostile> Hostiles = new();
		public bool ResearchRules; public List<string> Researched = new(), ResearchQueue = new(); public float ResearchPoints, ResearchMade;
		public string SwarmType = "Mixed", NextType = "Mixed";
		public List<int> Cleared = new(); // felled tree tiles as x, z pairs
		public float[] View; // camera x, z, zoom
	}
	static readonly System.Text.Json.JsonSerializerOptions Json = new() { IncludeFields = true };
	// Save schema version (beta plan B3). 1: the first Godot saves. 2: endless mode and the kept victory. Older saves load
	// with the new fields at their defaults; a newer save is refused by Load (and shown as such in the slot list).
	// 3: research (Researched, ResearchQueue, ResearchPoints, ResearchRules); older game saves get research rules with
	// everything they had already built or upgraded counted as researched.
	// 4: the Great Beacon is the campaign goal; a pre-4 colony that had won the old 25 swarms continues endlessly.
	public const int SaveVersion = 4;

	public string Save()
	{
		var d = new SaveData { Colony = Colony, Endless = Endless, Victory = Victory, GoalsMet = new(GoalsMet), Packed = new(Packed), Level = Level, Tick = Tick, Wave = Wave, SwarmSide = SwarmSide, WaveSide = WaveSide, Countdown = Countdown, BeamManual = BeamManual, Won = Won, Lost = Lost, BeamAuto = BeamAuto,
			Stock = new(Stock), Consumed = new(Consumed), Produced = new(Produced),
			ResearchRules = ResearchRules, Researched = new(Researched), ResearchQueue = new(ResearchQueue), ResearchPoints = ResearchPoints, ResearchMade = ResearchMade, SwarmType = SwarmType, NextType = NextType, View = View };
		foreach (var (cx, cz) in Cleared) { d.Cleared.Add(cx); d.Cleared.Add(cz); }
		foreach (var b in Buildings)
		{
			var s = new SavedBuilding { Kind = b.Kind.Id, X = b.X, Z = b.Z, Dir = b.Dir, InDir = b.InDir, Level = b.Level, Output = b.Output, OutputItem = b.OutputItem, Current = b.Current?.Output,
				Turn = b.Turn, Shots = b.Shots, Hp = b.Hp, Progress = b.Progress, Fuel = b.Fuel, Working = b.Working, Paused = b.Paused, Held = new(b.Held), Filter = b.Filter, Aim = b.Aim };
			foreach (var c in b.Cargo) s.Cargo.Add(new SavedCargo { Item = c.Item, Pos = c.Pos });
			d.Buildings.Add(s);
		}
		foreach (var h in Hostiles)
			d.Hostiles.Add(new SavedHostile { Id = h.Id, TargetId = h.TargetId, Species = h.Species, X = h.X, Z = h.Z, Hp = h.Hp, MaxHp = h.MaxHp, Speed = h.Speed, Damage = h.Damage, Cooldown = h.Cooldown, Light = h.Light, CoreHunter = h.CoreHunter, Elite = h.Elite, TrapId = h.TrapId, Slow = h.Slow });
		return System.Text.Json.JsonSerializer.Serialize(d, Json);
	}

	// Load into a fresh simulation (subscribe to its events first, so the scene builds as it loads).
	public void Load(string json)
	{
		var d = System.Text.Json.JsonSerializer.Deserialize<SaveData>(json, Json);
		if (d.Version > SaveVersion) throw new InvalidOperationException($"This save is from a newer version of Ironhaven (save format {d.Version})");
		Endless = d.Endless; Victory = d.Victory || d.Won; Colony = d.Colony ?? "";
		SwarmType = d.SwarmType ?? "Mixed"; NextType = d.NextType ?? "Mixed";
		GoalsMet.Clear(); if (d.GoalsMet != null) GoalsMet.UnionWith(d.GoalsMet); Level = d.Level; Tick = d.Tick; Wave = d.Wave; SwarmSide = d.SwarmSide; WaveSide = d.WaveSide; View = d.View; Countdown = d.Countdown; BeamManual = d.BeamManual; Won = d.Won; Lost = d.Lost; BeamAuto = d.BeamAuto;
		Cleared.Clear(); if (d.Cleared != null) for (int i = 0; i + 1 < d.Cleared.Count; i += 2) { var t = (d.Cleared[i], d.Cleared[i + 1]); Cleared.Add(t); trees.Remove(t); young.Remove(t); }
		foreach (var (k, v) in d.Stock) Stock[k] = v;
		foreach (var (k, v) in d.Consumed) Consumed[k] = v;
		foreach (var (k, v) in d.Produced) Produced[k] = v;
		foreach (var s in d.Buildings)
		{
			if (!Kinds.ContainsKey(s.Kind) || Build(s.Kind, s.X, s.Z, s.Dir, s.Level, free: true, restore: true) != null) continue;
			var b = Buildings[^1];
			b.InDir = s.InDir; b.Output = s.Output; b.OutputItem = s.OutputItem; b.Turn = s.Turn; b.Shots = s.Shots; b.Hp = s.Hp; b.Progress = s.Progress; b.Fuel = s.Fuel; b.Working = s.Working; b.Paused = s.Paused; b.Filter = s.Filter;
			if (b.Kind.Id == "searchlight") b.Aim = s.Aim;
			if (b.Kind.Recipes != null) b.Current = Array.Find(b.Kind.Recipes, r => r.Output == s.Current);
			foreach (var (k, v) in s.Held) b.Held[k] = v;
			foreach (var c in s.Cargo) { var cargo = new Cargo { Item = c.Item, Pos = c.Pos }; (cargo.X, cargo.Z) = Along(b, MathF.Min(c.Pos, 1)); cargo.PrevX = cargo.X; cargo.PrevZ = cargo.Z; b.Cargo.Add(cargo); }
		}
		Packed.Clear(); if (d.Packed != null) foreach (var (k, v) in d.Packed) if (Kinds.ContainsKey(k)) Packed[k] = v;
		Researched.Clear(); ResearchQueue.Clear(); ResearchPoints = 0; ResearchMade = 0;
		if (d.Version >= 3)
		{
			ResearchRules = d.ResearchRules; ResearchPoints = d.ResearchPoints; ResearchMade = d.ResearchMade;
			foreach (var t in d.Researched ?? new()) if (TechById.ContainsKey(t)) Researched.Add(t);
			foreach (var t in d.ResearchQueue ?? new()) if (TechById.ContainsKey(t) && !Researched.Contains(t)) ResearchQueue.Add(t);
		}
		else
		{
			ResearchRules = true; GrantBuilt();
			// The research goal was inserted as goal 9: older saves' later goals move up one.
			var met = new List<int>(GoalsMet); GoalsMet.Clear(); foreach (var g in met) GoalsMet.Add(g >= 9 ? g + 1 : g);
		}
		if (d.Version < 4 && (Victory || Won)) { Endless = true; Won = false; if (Countdown <= 0) Countdown = Rule.Interval; }
		foreach (var h in d.Hostiles)
		{
			Hostiles.Add(new Hostile { Id = h.Id, TargetId = h.TargetId, Species = h.Species, X = h.X, Z = h.Z, PrevX = h.X, PrevZ = h.Z, Hp = h.Hp, MaxHp = h.MaxHp, Speed = h.Speed, Damage = h.Damage, Cooldown = h.Cooldown, Light = h.Light, CoreHunter = h.CoreHunter, Elite = h.Elite, TrapId = h.TrapId, Slow = h.Slow });
			nextHostile = Math.Max(nextHostile, h.Id + 1);
		}
	}
}
