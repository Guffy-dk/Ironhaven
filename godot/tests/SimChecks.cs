using System;
using System.Collections.Generic;
using Ironhaven;

// Checks of the game simulation (ColonySim), headless. Owner, 29 Nov 2026: "make it playable in Windows"; step 1 is the
// factory loop: build, mine, smelt, assemble, carry on belts, store, upgrade and dismantle.
static class SimChecks
{
	public static void Run(Action<bool, string> check)
	{
		// The starting factory runs: ore is mined, smelted, carried and stored; gears come off the assemblers.
		var sim = new ColonySim(); sim.SeedFromLayout();
		int plates0 = sim.Stock["plate"], gears0 = sim.Stock["gear"];
		sim.Advance(20 * 60);
		check(sim.Stock["plate"] > plates0 + 100, $"the slice factory stores plates by itself ({plates0} → {sim.Stock["plate"]} in 60 s)");
		check(sim.Stock["gear"] > gears0 + 10, $"the assemblers' gears reach the warehouse ({gears0} → {sim.Stock["gear"]} in 60 s)");
		check(sim.Buildings.Exists(b => b.Kind.Id == "belt" && b.Cargo.Count > 0), "belts carry cargo");
		check(sim.StoredTotal <= sim.Capacity, $"storage stays within capacity ({sim.StoredTotal} / {sim.Capacity})");

		// Determinism: the same commands give the same colony (needed for co-op and replays).
		var twin = new ColonySim(); twin.SeedFromLayout(); twin.Advance(20 * 60);
		bool same = true; foreach (var s in ColonySim.Stored) if (twin.Stock[s] != sim.Stock[s]) same = false;
		check(same, "the simulation is deterministic");

		// Placement rules, the same per-tile ore rule as the grid.
		var empty = new ColonySim();
		check(empty.Build("drill", 40, 40, 0) == "No iron ore under it", "an iron drill needs ore under it");
		check(empty.Build("smelter", 40, 40, 0) == null, "a smelter builds on plain ground");
		check(empty.Build("smelter", 41, 41, 0) == "Blocked by a building", "buildings cannot overlap");
		check(empty.Build("turret", 30, 30, 0) == "Not in this build yet" && empty.Build("foundry", 30, 30, 0) == "Not in this build yet", "kinds outside this step say so");
		check(empty.Stock["wood"] == 165 - 36 && empty.Stock["plate"] == 180 - 36, "building pays its cost from shared storage");
		var poor = new ColonySim(); poor.Stock["wood"] = 10;
		check(poor.Build("smelter", 40, 40, 0) == "Need 26 more wood", "a building you cannot afford says what is missing");

		// A chain built by commands, as a player would: drill → belt row → smelter → warehouse.
		var chain = new ColonySim(); chain.Stock["wood"] = chain.Stock["plate"] = 400;
		int ox = (int)IslandShape.OreX, oz = (int)IslandShape.OreZ;
		check(chain.Build("drill", ox, oz, 0) == null, "a drill builds on the deposit");
		var (ex, ez) = ColonySim.Edge(ox, oz, 3, 0);
		for (int i = 0; i < 4; i++) chain.Build("belt", ex + i, ez, 0);
		check(chain.Build("smelter", ex + 5, ez, 0) == null, "a smelter takes the belt's end at its back");
		check(chain.Build("warehouse", ex + 9, ez, 0) == null, "a warehouse stands at the smelter's outlet");
		chain.Advance(20 * 30);
		check(chain.Produced.GetValueOrDefault("plate") > 20, $"the player-built chain delivers plates ({chain.Produced.GetValueOrDefault("plate")} in 30 s)");

		// A drill added beside the field, with a belt row into the ore collector, joins the factory (the capture's play shot).
		var join = new ColonySim(); join.SeedFromLayout();
		check(join.Build("drill", -35, -1, 0) == null, "a new drill builds at the west edge of the field");
		for (int x = -33; x <= -27; x++) join.Build("belt", x, -1, 0);
		var fresh = join.Buildings.Find(b => b.Kind.Id == "drill" && b.X == -35);
		join.Advance(20 * 5);
		int onRow = 0; for (int x = -33; x <= -27; x++) onRow += join.At(x, -1).Cargo.Count;
		check(onRow > 0, $"its ore travels the new belt row ({onRow} items on it, {fresh.OreTiles} ore tiles, output {fresh.Output})");

		// Wood: a sawmill cuts the trees within 5 tiles and, with nothing at its outlet, stacks wood in shared storage.
		var mill = new ColonySim();
		check(mill.Build("sawmill", 60, 60, 0) == "No trees within 5 tiles", "a sawmill needs trees in reach");
		var grove = new List<(float, float)>(); for (int i = 0; i < 12; i++) grove.Add((56 + i % 4, 64 + i / 4));
		mill.SetTrees(grove);
		check(mill.Build("smelter", 57, 65, 0) == "Trees in the way", "nothing is built on top of trees");
		check(mill.Build("sawmill", 60, 60, 0) == null, "a sawmill builds beside a grove");
		int wood0 = mill.Stock["wood"]; mill.Advance(20 * 30);
		check(mill.Stock["wood"] > wood0 + 30, $"the sawmill stocks wood by itself ({wood0} → {mill.Stock["wood"]} in 30 s)");
		// Belts out-carry their machines (owner, 28 Nov 2026: belts must never be the visible bottleneck).
		float beltPerSecond = ColonySim.BeltTiles(1) * ColonySim.BeltCapacity / ColonySim.Step;
		var drill = ColonySim.Kinds["drill"];
		float drillPerSecond = ColonySim.Speed(drill, 11) / drill.Recipe.Seconds;
		check(beltPerSecond > drillPerSecond * 1.5f, $"a level 1 belt ({beltPerSecond:0} items/s) out-carries a level 11 drill ({drillPerSecond:0.0}/s)");

		// The starting collector carries the whole drill field, so no smelter starves for want of belt.
		float field = 0; foreach (var b in new ColonySimProbe().Drills()) field += ColonySim.Speed(drill, b) / drill.Recipe.Seconds;
		float collector = ColonySim.BeltTiles(ColonySim.StartBeltLevel) * ColonySim.BeltCapacity / ColonySim.Step;
		check(collector > field, $"the starting collector ({collector:0}/s) carries all six drills ({field:0}/s)");
		// Upgrades cost the 0.22 price and raise level and health; dismantling refunds 80 %.
		var shop = new ColonySim(); shop.Stock["wood"] = shop.Stock["plate"] = shop.Stock["gear"] = 500;
		shop.Build("smelter", 40, 40, 0); var smelter = shop.Buildings[^1];
		var price = ColonySim.UpgradeCost(smelter);
		int plateBefore = shop.Stock["plate"];
		check(shop.Upgrade(smelter.Id) == null && smelter.Level == 2 && shop.Stock["plate"] == plateBefore - price["plate"], "an upgrade pays its price and raises the level");
		check(smelter.Hp == (int)(250 * 1.25f), "an upgrade raises health by a quarter of the base per level");
		int woodBefore = shop.Stock["wood"];
		check(shop.Demolish(smelter.Id) && shop.Stock["wood"] == woodBefore + 36 * 4 / 5 && shop.At(40, 40) == null, "dismantling refunds 80 % and frees the tiles");
		var hq = new ColonySim(); hq.SeedFromLayout();
		check(!hq.Demolish(hq.Buildings.Find(b => b.Kind.Id == "lighthouse").Id), "the lighthouse cannot be dismantled");

		// Rotation turns output and input together; a paused machine stops.
		var turn = new ColonySim(); turn.Build("smelter", 40, 40, 0); var t = turn.Buildings[^1];
		turn.Rotate(t.Id); check(t.Dir == 1 && t.InDir == 3, "rotating turns the outlet and the intake together");
		turn.TogglePause(t.Id); t.Held["ore"] = 4; turn.Advance(40); check(t.Output == 0, "a paused machine makes nothing");
	}
}

// The drill levels of the starting factory, read from the layout.
class ColonySimProbe { public IEnumerable<int> Drills() { foreach (var m in FactoryLayout.Machines) if (m.Kind == "drill") yield return m.Level; } }