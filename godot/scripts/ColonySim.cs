using System;
using System.Collections.Generic;

namespace Ironhaven;

// The game simulation, written from scratch for Godot (owner, 28 Nov 2026: content and decisions carry over from 0.22,
// the code does not). Pure C#, no Godot types: deterministic fixed steps of 0.05 s (20 per second, as 0.22), driven by
// commands (Build, Demolish, Rotate, Upgrade, TogglePause). Presentation reads it and never writes back, so it can be
// tested headless and later run by a host for co-op and saved to disk.
//
// Step 1 of "make it playable in Windows" (owner, 29 Nov 2026): the factory loop. Extractors mine their deposit,
// machines run recipes, belts carry items tile by tile, warehouses and the lighthouse take finished goods into shared
// storage, and building costs come out of it. Swarms, defence, power and saves are the next steps.
public class ColonySim
{
	public const float Step = .05f;
	public const int OutputCapacity = 5, BeltCapacity = 4;
	public static readonly (int dx, int dz)[] Dirs = { (1, 0), (0, 1), (-1, 0), (0, -1) }; // east, south, west, north (as 0.22)

	// ---------- content (0.22 values; 3×3 and 5×5 costs already scaled by the footprint factor) ----------
	public enum Role { Hq, Belt, Extractor, Machine, Storage }
	public record Recipe((string Item, int Count)[] Inputs, string Output, int OutputCount, float Seconds);
	public record Kind(string Id, string Name, string Icon, Role Role, int Size, int Hp, (string Item, int Count)[] Cost, Recipe Recipe = null, float LevelBoost = .1f, int MaxLevel = 11);

	static (string, int)[] C(params (string, int)[] c) => c;
	public static readonly Dictionary<string, Kind> Kinds = new()
	{
		["lighthouse"] = new("lighthouse", "Lighthouse", "hq", Role.Hq, 3, 2400, C()),
		["belt"] = new("belt", "Conveyor", "belt", Role.Belt, 1, 65, C(("wood", 1)), MaxLevel: 21),
		["drill"] = new("drill", "Iron drill", "drill", Role.Extractor, 3, 200, C(("wood", 45), ("plate", 30)), new(Array.Empty<(string, int)>(), "ore", 1, 1.6f), .25f),
		["smelter"] = new("smelter", "Smelter", "smelter", Role.Machine, 3, 250, C(("wood", 36), ("plate", 36)), new(new[] { ("ore", 1) }, "plate", 1, 1.6f), .25f),
		["assembler"] = new("assembler", "Assembler", "assembler", Role.Machine, 3, 220, C(("wood", 45), ("plate", 75)), new(new[] { ("plate", 2) }, "gear", 1, 2.4f)),
		["warehouse"] = new("warehouse", "Warehouse", "storage", Role.Storage, 5, 600, C(("wood", 150), ("plate", 180))),
		// Sawmill (0.22): 3 wood per 3 s × sqrt(trees within 5 tiles / 6) × speed; with no receiver at its outlet the wood
		// goes straight to shared storage, so a colony always has a wood source.
		["sawmill"] = new("sawmill", "Sawmill", "sawmill", Role.Extractor, 3, 180, C(("plate", 36)), new(Array.Empty<(string, int)>(), "wood", 3, 3f)),
	};
	// Items that count in shared storage (ore travels on belts only, as in 0.22).
	public static readonly string[] Stored = { "wood", "plate", "gear", "copper", "steel", "circuit", "module", "coal" };

	// ---------- state ----------
	public class Cargo { public string Item; public float Pos, PrevX, PrevZ, X, Z; }
	public class Building
	{
		public int Id, X, Z, Level = 1, Dir;
		public Kind Kind;
		public int InDir = -1;              // the side a machine also pulls input from a passing belt (-1: only belts pointing in)
		public float Progress;              // 0..1 through the current cycle
		public bool Working, Paused;
		public int Output;                  // finished items waiting to leave by the output side
		public readonly Dictionary<string, int> Held = new();
		public readonly List<Cargo> Cargo = new(); // belts: items on this tile, ordered from entry (0) to exit (1)
		public int OreTiles;
		public int Trees;                   // sawmills: trees within 5 tiles
		public int Hp;
		public string Item => Kind.Recipe?.Output;
		public int Size => Kind.Size;
	}

	public readonly Dictionary<string, int> Stock = new();
	public readonly List<Building> Buildings = new();
	readonly Dictionary<(int, int), Building> cells = new();
	public readonly Dictionary<string, float> Produced = new(); // delivered into storage, for rates
	public long Tick;
	int nextId = 1;
	public event Action<Building> Added, Removed, Changed;

	public ColonySim()
	{
		// Standard difficulty start (0.22): 165 wood, 180 plate, 20 gear.
		foreach (var s in Stored) Stock[s] = 0;
		Stock["wood"] = 165; Stock["plate"] = 180; Stock["gear"] = 20;
	}

	public Building At(int x, int z) => cells.GetValueOrDefault((x, z));

	// Standing trees by tile, from the scene's groves (the simulation decides what a sawmill can cut).
	readonly Dictionary<(int, int), int> trees = new();
	public void SetTrees(IEnumerable<(float x, float z)> positions) { trees.Clear(); foreach (var (x, z) in positions) { var t = (Deposits.Tile(x), Deposits.Tile(z)); trees[t] = trees.GetValueOrDefault(t) + 1; } foreach (var b in Buildings) b.Trees = TreesNear(b.X, b.Z); }
	public int TreesNear(int x, int z, int radius = 5)
	{
		int n = 0;
		for (int dx = -radius; dx <= radius; dx++) for (int dz = -radius; dz <= radius; dz++) if (dx * dx + dz * dz <= radius * radius) n += trees.GetValueOrDefault((x + dx, z + dz));
		return n;
	}
	public static bool IsSawmill(Kind k) => k.Recipe?.Output == "wood";
	public int StoredTotal { get { int n = 0; foreach (var s in Stored) n += Stock[s]; return n; } }
	// Shared capacity (0.22): 500 + 30·(lighthouse level − 1) + Σ warehouse 200 + 30·(level − 1).
	public int Capacity
	{
		get
		{
			int c = 500;
			foreach (var b in Buildings)
				if (b.Kind.Role == Role.Hq) c += 30 * (b.Level - 1);
				else if (b.Kind.Role == Role.Storage) c += 200 + 30 * (b.Level - 1);
			return c;
		}
	}

	// Production speed: a 3×3 machine does the work of four 1×1 machines (0.22 prototype), plus the per-level boost.
	public static float Speed(Kind k, int level) => (1 + (level - 1) * k.LevelBoost) * (k.Size >= 5 ? 9 : k.Size >= 3 ? 4 : 1);
	// Belt travel: 0.20 s per tile at level 1 down to 0.05 s at 21 (0.22: 4·2^(−(L−1)/10) ticks).
	public static float BeltTiles(int level) => 1f / (4 * MathF.Pow(2, -(level - 1) / 10f));

	// ---------- placement ----------
	public static IEnumerable<(int x, int z)> Footprint(int x, int z, int size)
	{
		int r = (size - 1) / 2;
		for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) yield return (x + dx, z + dz);
	}
	public static (int x, int z) Edge(int x, int z, int size, int dir) { int r = (size - 1) / 2; var (dx, dz) = Dirs[dir]; return (x + dx * (r + 1), z + dz * (r + 1)); }

	// Why `kind` cannot stand at (x, z), or null when it can. Uses the same per-tile ore rule as the placement grid.
	public string Blocker(string kind, int x, int z)
	{
		if (!Kinds.TryGetValue(kind, out var k)) return "Not in this build yet";
		int ore = 0;
		foreach (var (tx, tz) in Footprint(x, z, k.Size))
		{
			if (cells.ContainsKey((tx, tz))) return cells[(tx, tz)].Kind.Role == Role.Belt ? "Blocked by a belt" : "Blocked by a building";
			if (IslandShape.Height(tx, tz) < 0) return "Not on land";
			if (trees.ContainsKey((tx, tz))) return "Trees in the way"; // as 0.22: build beside the trees, not on them
			if (Deposits.IsOreTile(tx, tz)) ore++;
		}
		if (IsSawmill(k)) { if (TreesNear(x, z) == 0) return "No trees within 5 tiles"; }
		else if (k.Role == Role.Extractor && ore == 0) return "No iron ore under it";
		return null;
	}
	public string Shortage(Kind k)
	{
		foreach (var (item, n) in k.Cost) if (Stock.GetValueOrDefault(item) < n) return $"Need {n - Stock.GetValueOrDefault(item)} more {item}";
		return null;
	}

	// Build: validates, pays and places. `free` is for the starting colony.
	public string Build(string kind, int x, int z, int dir, int level = 1, bool free = false)
	{
		var blocked = Blocker(kind, x, z); if (blocked != null) return blocked;
		var k = Kinds[kind];
		if (!free) { var shortage = Shortage(k); if (shortage != null) return shortage; foreach (var (item, n) in k.Cost) Stock[item] -= n; }
		var b = new Building { Id = nextId++, Kind = k, X = x, Z = z, Dir = ((dir % 4) + 4) % 4, Level = level };
		b.Hp = MaxHp(b);
		if (k.Role == Role.Machine) b.InDir = (b.Dir + 2) % 4; // input behind, output ahead
		foreach (var t in Footprint(x, z, k.Size)) { cells[t] = b; if (Deposits.IsOreTile(t.x, t.z)) b.OreTiles++; }
		b.Trees = TreesNear(x, z);
		Buildings.Add(b); Added?.Invoke(b);
		return null;
	}
	public static int MaxHp(Building b) => (int)(b.Kind.Hp * (1 + .25f * (b.Level - 1)));

	public bool Demolish(int id)
	{
		var b = Buildings.Find(o => o.Id == id);
		if (b == null || b.Kind.Role == Role.Hq) return false;
		// Refund 80 % of construction (0.22), whole items; cargo on a belt is lost with it.
		foreach (var (item, n) in b.Kind.Cost) Stock[item] += n * 4 / 5;
		foreach (var t in Footprint(b.X, b.Z, b.Size)) cells.Remove(t);
		Buildings.Remove(b); Removed?.Invoke(b);
		return true;
	}

	public void Rotate(int id)
	{
		var b = Buildings.Find(o => o.Id == id); if (b == null || b.Kind.Role is Role.Hq or Role.Storage) return;
		b.Dir = (b.Dir + 1) % 4; if (b.InDir >= 0) b.InDir = (b.Dir + 2) % 4; Changed?.Invoke(b);
	}
	public void TogglePause(int id) { var b = Buildings.Find(o => o.Id == id); if (b != null) { b.Paused = !b.Paused; Changed?.Invoke(b); } }

	// The 0.22 upgrade price for an ordinary building (public/shared/sim.js upgradeCost), from its footprint-scaled cost.
	public static Dictionary<string, int> UpgradeCost(Building b)
	{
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
		if (level >= 2) cost["gear"] = (int)MathF.Ceiling(MathF.Pow(level, 1.4f));
		if (level >= 3) cost["steel"] = (int)MathF.Ceiling(MathF.Pow(level - 2, 1.7f));
		if (level >= 4) cost["circuit"] = (int)MathF.Ceiling(MathF.Pow(level - 3, 1.6f));
		if (level >= 6) cost["module"] = (int)MathF.Ceiling(MathF.Pow(level - 5, 1.5f));
		return cost;
	}
	public string Upgrade(int id)
	{
		var b = Buildings.Find(o => o.Id == id); if (b == null) return "Nothing selected";
		if (b.Level >= b.Kind.MaxLevel) return "Fully upgraded";
		var cost = UpgradeCost(b);
		foreach (var (item, n) in cost) if (Stock.GetValueOrDefault(item) < n) return $"Need {n - Stock.GetValueOrDefault(item)} more {item}";
		foreach (var (item, n) in cost) Stock[item] -= n;
		b.Level++; b.Hp = MaxHp(b); Changed?.Invoke(b);
		return null;
	}

	// ---------- the step ----------
	public void Advance(int steps = 1) { for (int i = 0; i < steps; i++) StepOnce(); }

	void StepOnce()
	{
		Tick++;
		foreach (var b in Buildings)
			switch (b.Kind.Role)
			{
				case Role.Extractor: Extract(b); break;
				case Role.Machine: Craft(b); break;
			}
		// Belts move cargo; each item remembers where it was, so presentation can glide between steps.
		foreach (var b in Buildings) if (b.Kind.Role == Role.Belt) foreach (var c in b.Cargo) { c.PrevX = c.X; c.PrevZ = c.Z; }
		foreach (var b in Buildings) if (b.Kind.Role == Role.Belt) MoveBelt(b);
		foreach (var b in Buildings) if (b.Output > 0) HandOver(b);
	}

	void Extract(Building b)
	{
		bool saw = IsSawmill(b.Kind);
		if (b.Paused || b.Output >= OutputCapacity || (saw ? b.Trees == 0 : b.OreTiles == 0)) { b.Working = false; return; }
		b.Working = true;
		float yield = saw ? MathF.Sqrt(b.Trees / 6f) : 1;
		b.Progress += Step * Speed(b.Kind, b.Level) * yield / b.Kind.Recipe.Seconds;
		while (b.Progress >= 1 && b.Output < OutputCapacity) { b.Progress -= 1; b.Output += b.Kind.Recipe.OutputCount; }
	}

	void Craft(Building b)
	{
		var r = b.Kind.Recipe;
		// Pull from a belt passing the input side: any item the recipe needs, while the input holds under 4 cycles.
		if (b.InDir >= 0 && At(Edge(b.X, b.Z, b.Size, b.InDir).x, Edge(b.X, b.Z, b.Size, b.InDir).z) is { Kind.Role: Role.Belt } feed)
			for (int i = feed.Cargo.Count - 1; i >= 0; i--)
				if (Accepts(b, feed.Cargo[i].Item)) { b.Held[feed.Cargo[i].Item] = b.Held.GetValueOrDefault(feed.Cargo[i].Item) + 1; feed.Cargo.RemoveAt(i); break; }
		if (b.Paused) { b.Working = false; return; }
		if (!b.Working)
		{
			if (b.Output + r.OutputCount > OutputCapacity) return;
			foreach (var (item, n) in r.Inputs) if (b.Held.GetValueOrDefault(item) < n) return;
			foreach (var (item, n) in r.Inputs) b.Held[item] -= n;
			b.Working = true; b.Progress = 0;
		}
		b.Progress += Step * Speed(b.Kind, b.Level) / r.Seconds;
		if (b.Progress >= 1) { b.Progress = 0; b.Working = false; b.Output += r.OutputCount; }
	}

	public bool Accepts(Building b, string item)
	{
		switch (b.Kind.Role)
		{
			case Role.Hq:
			case Role.Storage: return Array.IndexOf(Stored, item) >= 0 && StoredTotal < Capacity;
			case Role.Machine:
				foreach (var (need, n) in b.Kind.Recipe.Inputs) if (need == item) return b.Held.GetValueOrDefault(item) < n * 4;
				return false;
			default: return false;
		}
	}

	void Deliver(Building b, string item)
	{
		if (b.Kind.Role is Role.Hq or Role.Storage) { Stock[item] = Stock.GetValueOrDefault(item) + 1; Produced[item] = Produced.GetValueOrDefault(item) + 1; }
		else b.Held[item] = b.Held.GetValueOrDefault(item) + 1;
	}

	static (float x, float z) Along(Building belt, float pos) { var (dx, dz) = Dirs[belt.Dir]; return (belt.X + dx * (pos - .5f), belt.Z + dz * (pos - .5f)); }

	// A belt takes a new item at its entry when the first slot is free (items keep 1/4 tile apart).
	bool EntryFree(Building belt) => belt.Cargo.Count < BeltCapacity && (belt.Cargo.Count == 0 || belt.Cargo[0].Pos >= 1f / BeltCapacity);
	void Enter(Building belt, Cargo c, float pos)
	{
		c.Pos = pos; (c.X, c.Z) = Along(belt, pos);
		belt.Cargo.Insert(0, c);
	}

	void MoveBelt(Building b)
	{
		float advance = BeltTiles(b.Level);
		var (dx, dz) = Dirs[b.Dir];
		var ahead = At(b.X + dx, b.Z + dz);
		for (int i = b.Cargo.Count - 1; i >= 0; i--)
		{
			var c = b.Cargo[i];
			float limit = i == b.Cargo.Count - 1 ? 1f : b.Cargo[i + 1].Pos - 1f / BeltCapacity;
			c.Pos = MathF.Min(c.Pos + advance, MathF.Max(c.Pos, limit));
			if (i == b.Cargo.Count - 1 && c.Pos >= 1f && ahead != null && ahead != b)
			{
				if (ahead.Kind.Role == Role.Belt && ahead.Dir != (b.Dir + 2) % 4 && EntryFree(ahead))
				{
					b.Cargo.RemoveAt(i); Enter(ahead, c, MathF.Min(c.Pos - 1f, .2f)); continue;
				}
				if (ahead.Kind.Role != Role.Belt && Accepts(ahead, c.Item)) { b.Cargo.RemoveAt(i); Deliver(ahead, c.Item); continue; }
			}
			(c.X, c.Z) = Along(b, MathF.Min(c.Pos, 1f));
		}
	}

	// Finished items leave by the tile just outside the middle of the output side: onto a belt, or straight into a
	// receiver (warehouse, lighthouse, a machine that uses it). One item per step, as 0.22.
	void HandOver(Building b)
	{
		var (ex, ez) = Edge(b.X, b.Z, b.Size, b.Dir);
		var target = At(ex, ez);
		// A sawmill with nothing at its outlet stacks its wood in shared storage (0.22).
		if (target == null && IsSawmill(b.Kind) && StoredTotal < Capacity) { Stock["wood"]++; Produced["wood"] = Produced.GetValueOrDefault("wood") + 1; b.Output--; return; }
		if (target == null || target == b) return;
		if (target.Kind.Role == Role.Belt)
		{
			if (!EntryFree(target)) return;
			var (cx, cz) = Along(target, 0); Enter(target, new Cargo { Item = b.Item, PrevX = cx, PrevZ = cz }, 0);
		}
		else if (Accepts(target, b.Item)) Deliver(target, b.Item);
		else return;
		b.Output--;
	}

	// Starting colony: the slice factory from FactoryLayout, built for free and facing its belts.
	public static int DirOf(int dx, int dz) => dx > 0 ? 0 : dz > 0 ? 1 : dx < 0 ? 2 : 3;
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
		// Belts tile by tile; where two runs share a corner the later run's direction wins, so the corner turns.
		foreach (var run in FactoryLayout.Belts)
		{
			int dir = DirOf(Math.Sign(run.X1 - run.X0), Math.Sign(run.Z1 - run.Z0));
			foreach (var (x, z) in FactoryLayout.Tiles(run))
			{
				if (At(x, z) is { Kind.Role: Role.Belt } existing) { existing.Dir = dir; continue; }
				Build("belt", x, z, dir, StartBeltLevel, free: true);
			}
		}
	}
}
