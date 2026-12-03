using System;
using System.Collections.Generic;
using System.Linq;
using Ironhaven;

// Checks of the game simulation (ColonySim), headless. Owner, 29 Nov 2026: 60 ticks per second; every building type can
// be built and upgraded; every material runs on belts; every resource can be obtained and used; stock never goes below
// zero; the game is playable from start to swarm; nothing over-complicated.
static class SimChecks
{
	// Beta plan A2: belt routes.
	static void BeltRouteChecks(Action<bool, string> check)
	{
		var l = BuildTools.Route((0, 0), (3, 2), false, 0);
		check(l.Count == 6 && l[0].Dir == 0 && l[2].Dir == 0 && l[3] == new BuildTools.Step(3, 0, 1) && l[5] == new BuildTools.Step(3, 2, 1), "a belt route runs along x, turns at the corner and carries on");
		var z = BuildTools.Route((0, 0), (3, 2), true, 0);
		check(z.Count == 6 && z[0].Dir == 1 && z[2] == new BuildTools.Step(0, 2, 0) && z[5].Dir == 0, "R puts the other leg first");
		check(BuildTools.Route((4, 4), (4, 4), false, 3) is [{ Dir: 3 }], "a single tile faces the way the player turned it");

		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal);
		var hq = s.Buildings.Find(b => b.Kind.Role == ColonySim.Role.Hq);
		// Dragged onto the lighthouse itself: the route stops beside it, its last tile pointing in.
		var into = BuildTools.PlanBelt(s, (hq.X - 7, hq.Z - 2), (hq.X, hq.Z), false, 0);
		var last = into.Tiles.Count > 0 ? into.Tiles[^1] : default; var (ldx, ldz) = ColonySim.Dirs[last.Dir];
		check(into.Error == null && s.At(last.X + ldx, last.Z + ldz) == hq, $"a belt dragged onto the lighthouse ends beside it, pointing in ({into.Error}, {into.Tiles.Count} tiles)");
		int before = s.Buildings.Count;
		check(BuildTools.BuildBelt(s, into) == null && s.Buildings.Count == before + into.Tiles.Count, "the whole route is built");
		// It joins a belt it meets, and never turns it.
		var crossing = into.Tiles[2]; int crossDir = s.At(crossing.X, crossing.Z).Dir;
		var join = BuildTools.PlanBelt(s, (crossing.X, crossing.Z + 2), (crossing.X, crossing.Z - 3), false, 0);
		check(join.Error == null && join.Tiles.Count == 2 && s.At(crossing.X, crossing.Z).Dir == crossDir, "a route ends where it meets a belt, which keeps its direction");
		var hit = BuildTools.PlanBelt(s, (-7, -4), (0, -4), false, 0);
		check(hit.Error == "Blocked by the sentry turret" && hit.Bad == (-3, -4), $"a route through a turret is refused and marks the tile ({hit.Error})");
		// All or nothing: into the sea, or with too little wood, nothing is built.
		before = s.Buildings.Count;
		var sea = BuildTools.PlanBelt(s, (hq.X, hq.Z + 6), (hq.X, hq.Z + 400), false, 0);
		check(sea.Error != null && sea.Bad != null && BuildTools.BuildBelt(s, sea) != null && s.Buildings.Count == before, $"a route with a tile in the way builds nothing ({sea.Error})");
		s.Stock["wood"] = 3;
		var poor = BuildTools.PlanBelt(s, (hq.X + 6, hq.Z + 8), (hq.X + 12, hq.Z + 8), false, 0);
		check(poor.Error == "Need 4 more wood for 7 belts" && BuildTools.BuildBelt(s, poor) != null && s.Buildings.Count == before && s.Stock["wood"] == 3, $"a route the player cannot pay for builds nothing and says what is missing ({poor.Error})");
	}

	// Beta plan A5: a group upgrade is one transaction.
	static void GroupUpgradeChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal);
		var turrets = s.Buildings.FindAll(b => b.Kind.Role == ColonySim.Role.Turret);
		var total = BuildTools.GroupUpgradeCost(turrets, out int count);
		// Enough for all but one: nothing changes, and the message names the exact shortfall.
		foreach (var item in ColonySim.Stored) s.Stock[item] = total.GetValueOrDefault(item);
		var firstItem = new List<string>(total.Keys)[0]; s.Stock[firstItem] -= 1;
		var err = BuildTools.UpgradeGroup(s, turrets, out int up);
		check(count == turrets.Count && count >= 2 && err == $"Need 1 more {firstItem} to upgrade all {count}" && up == 0 && turrets.TrueForAll(t => t.Level == 1), $"a group upgrade short of one item upgrades none and names the shortfall ({err})");
		s.Stock[firstItem] += 1;
		err = BuildTools.UpgradeGroup(s, turrets, out up);
		check(err == null && up == count && turrets.TrueForAll(t => t.Level == 2) && s.Stock[firstItem] == 0, "with exactly enough, every member is upgraded at the shown price");
	}

	// Beta plan A6: undo the last build action with a full refund while it is at level 1.
	static void UndoChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal); var log = new BuildTools.UndoLog();
		int wood = s.Stock["wood"], count = s.Buildings.Count;
		var plan = BuildTools.PlanBelt(s, (8, 10), (14, 12), false, 0);
		BuildTools.BuildBelt(s, plan); log.Record(BuildTools.Ids(s, plan));
		s.Build("turret", 10, 15, 0); var turret = s.At(10, 15); log.Record(new() { turret.Id });
		check(log.Undo(s, out int back) == null && back == 1 && s.At(10, 15) == null, "Ctrl+Z takes back the last building");
		check(log.Undo(s, out back) == null && back == plan.Tiles.Count && s.Buildings.Count == count && s.Stock["wood"] == wood, "then the whole belt route, refunded in full");
		check(log.Undo(s, out _) == "Nothing to undo", "with nothing left, undo says so");
		s.Build("turret", 10, 15, 0); turret = s.At(10, 15); log.Record(new() { turret.Id }); s.Stock["plate"] += 500; s.Stock["gear"] += 500; s.Upgrade(turret.Id);
		check(log.Undo(s, out _) == "Upgraded since: dismantle it instead" && s.At(10, 15) == turret, "an upgraded building is not undone");
	}

	// Beta plan A3: copy and paste blueprints.
	static void BlueprintChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal);
		foreach (var item in ColonySim.Stored) s.Stock[item] = 450;
		s.Build("assembler", 12, 12, 0); s.Build("turret", 16, 12, 0); var plan = BuildTools.PlanBelt(s, (8, 12), (10, 12), false, 0); BuildTools.BuildBelt(s, plan);
		var asm = s.At(12, 12); s.TogglePause(asm.Id); s.Stock["plate"] -= 1; // stock and levels are never copied
		s.Upgrade(s.At(16, 12).Id);
		var ids = new List<int> { asm.Id, s.At(16, 12).Id, s.At(8, 12).Id, s.At(9, 12).Id, s.At(10, 12).Id, s.Buildings.Find(b => b.Kind.Role == ColonySim.Role.Hq).Id };
		var bp = BuildTools.Copy(s, ids);
		check(bp.Count == 5 && bp.Exists(p => p.Kind == "assembler" && p.Paused) && !bp.Exists(p => p.Kind == "lighthouse"), "a copy takes kinds, places and pause state, never the lighthouse");
		var turned = BuildTools.Turn(bp);
		var a0 = bp.Find(p => p.Kind == "turret"); var a1 = turned.Find(p => p.Kind == "turret");
		check(a1.Dx == -a0.Dz && a1.Dz == a0.Dx && turned.TrueForAll(p => p.Dir == (bp[turned.IndexOf(p)].Dir + 1) % 4), "R turns the blueprint a quarter, places and facings together");
		int count = s.Buildings.Count;
		var over = BuildTools.PlanPaste(s, bp, 12, 12);
		check(over.Error != null && over.Bad.Count == 5 && BuildTools.Paste(s, over, out _) != null && s.Buildings.Count == count, $"a paste over the original is refused whole ({over.Error})");
		var good = BuildTools.PlanPaste(s, bp, 12, 20); var pasteErr = BuildTools.Paste(s, good, out var placed);
		check(good.Error == null && pasteErr == null && placed.Count == 5 && s.Buildings.Count == count + 5, $"a legal paste places every piece ({good.Summary})");
		check(placed.ConvertAll(id => s.Find(id)).TrueForAll(b => b.Level == 1) && s.Find(placed.Find(id => s.Find(id).Kind.Id == "assembler")).Paused, "pasted at level 1, pause state kept");
		foreach (var item in ColonySim.Stored) s.Stock[item] = 0;
		var poor = BuildTools.PlanPaste(s, bp, 12, 28);
		check(poor.Error != null && poor.Error.EndsWith("for all 5") && BuildTools.Paste(s, poor, out _) != null && s.Buildings.Count == count + 5, $"too few materials: nothing is placed and the shortfall is named ({poor.Error})");
	}

	// Beta plan B6: the inspector says why a building is not working.
	// Research (owner-approved design, 2 Dec 2026: docs/plans/RESEARCH_AND_LONG_GAME.md).
	const float CampaignHours = 12; // the bot's limit; the target for a person is 6–10 hours on Standard
	// Content wave 1 (owner-approved order, 2 Dec 2026: docs/plans/CONTENT_IDEAS.md).
	static ColonySim Rich() { var s = Peaceful(); foreach (var i in ColonySim.Stored) s.Stock[i] = 5000; return s; }
	static ColonySim.Hostile Walker(ColonySim s, float x, float z, float hp = 100, string species = "runner") { var h = new ColonySim.Hostile { Id = 900 + s.Hostiles.Count, Species = species, X = x, Z = z, PrevX = x, PrevZ = z, Hp = hp, MaxHp = hp, Speed = 1.6f, Damage = 1, Light = 1 }; s.Hostiles.Add(h); return h; }
	static void ContentChecks(Action<bool, string> check)
	{
		// Sorter: its item straight on, the rest to the sides; it learns the first item; the inspector button cycles it.
		var s = Rich();
		s.Build("sorter", 0, 0, 0); var so = s.At(0, 0); so.Filter = "gear";
		s.Build("belt", 1, 0, 0); s.Build("belt", 0, -1, 3); s.Build("belt", 0, 1, 1);
		so.Held["gear"] = 1; s.Advance(1);
		so.Held["plate"] = 1; s.Advance(1);
		bool ahead(ColonySim sim, int x, int z, string item) => sim.At(x, z).Cargo.Exists(c => c.Item == item);
		check(ahead(s, 1, 0, "gear") && !ahead(s, 1, 0, "plate") && (ahead(s, 0, -1, "plate") || ahead(s, 0, 1, "plate")), "a sorter sends its item straight on and everything else to the sides");
		s.CycleFilter(so.Id); check(so.Filter != "gear" && so.Filter != null, $"the Sort button picks the next item ({so.Filter})");
		s.Build("sorter", 5, 0, 0); var learn = s.At(5, 0); learn.Held["copper"] = 1; s.Advance(1);
		check(learn.Filter == "copper", "a new sorter learns the first item it sees");
		// Overflow gate: straight on while it can, to a side only when the way ahead is blocked.
		s.Build("overflow", 10, 0, 0); var ov = s.At(10, 0); s.Build("belt", 10, -1, 3);
		ov.Held["plate"] = 1; s.Advance(1);
		check(ahead(s, 10, -1, "plate"), "with nothing ahead, the overflow gate sends to the side");
		s.Build("belt", 11, 0, 0); s.At(10, -1).Cargo.Clear(); ov.Held["plate"] = 1; s.Advance(1);
		check(ahead(s, 11, 0, "plate") && !ahead(s, 10, -1, "plate"), "with room ahead, the overflow gate sends straight on");

		// Traps: walked over, never attacked; spikes hurt once per hostile, tar slows; a spent trap is gone.
		var t = Rich(); t.Build("smelter", 32, 0, 0); t.Build("spikeTrap", 24, 0, 0); t.Build("tarTrap", 27, 0, 0);
		var spike = t.At(24, 0); var tar = t.At(27, 0); var runner = Walker(t, 20, 0);
		t.Advance(60 * 5);
		check(runner.Hp <= 41 && runner.Hp > 0 && spike.Shots == ColonySim.TrapCharges(spike) - 1 && spike.Hp == ColonySim.MaxHp(spike), $"a spike pit hurts a hostile that steps in, once, and is not attacked ({runner.Hp:0} HP left, {spike.Shots} charges)");
		check(tar.Shots == ColonySim.TrapCharges(tar) - 1 && runner.Slow > 0, $"a tar trap slows the hostile ({runner.Slow:0.0} s)");
		spike.Shots = 1; var second = Walker(t, 20, 0); t.Advance(60 * 3);
		check(t.At(24, 0) == null, "a trap used up is gone (rebuilt in the calm)");
		// Gate: items ride through it; hostiles must break it like a barricade.
		var g = Rich(); g.Build("smelter", 32, 0, 0); g.Build("gate", 25, 0, 0); g.Build("belt", 25, 2, 0);
		var gate = g.At(25, 0); var belt = g.At(25, 2); Walker(g, 20, 0); Walker(g, 20, 2); g.Advance(60 * 5);
		check(gate.Hp < ColonySim.MaxHp(gate) && belt.Hp == ColonySim.MaxHp(belt), $"hostiles break a gate but walk over a belt (gate {gate.Hp:0}/{ColonySim.MaxHp(gate):0})");
		var gi = Rich(); gi.Build("belt", 0, 0, 0); gi.Build("gate", 1, 0, 0); gi.Build("belt", 2, 0, 0); gi.Build("warehouse", 5, 0, 0);
		gi.Stock["plate"] = 100; gi.At(0, 0).Cargo.Add(new ColonySim.Cargo { Item = "plate", Pos = .5f }); int plates0 = gi.Stock["plate"]; gi.Advance(60 * 3);
		check(gi.Stock["plate"] == plates0 + 1, "a gate carries belt items through the wall line");
		// Factorio-style belts (owner, 3 Dec 2026): a belt fed only from a side is a curve that carries the item round;
		// a side feeder onto a straight run drops its item in the middle of the tile; a belt may end in any side of a machine.
		var fb = Rich(); fb.Build("belt", 0, 0, 1); fb.Build("belt", 0, 1, 0); fb.Build("belt", 1, 1, 0); fb.Build("warehouse", 4, 1, 0);
		check(fb.At(0, 1).CurveFrom == 3 && fb.At(1, 1).CurveFrom == -1, $"a belt fed only from its side turns into a curve ({fb.At(0, 1).CurveFrom})");
		fb.Stock["gear"] = 0; fb.At(0, 0).Cargo.Add(new ColonySim.Cargo { Item = "gear", Pos = .5f }); fb.Advance(60 * 3);
		check(fb.Stock["gear"] == 1, "items ride round a curve");
		fb.Build("belt", -1, 1, 0); check(fb.At(0, 1).CurveFrom == -1, "a belt fed from behind again runs straight");
		var sb = Rich(); for (int x = 0; x < 4; x++) sb.Build("belt", x, 0, 0); sb.Build("belt", 2, -1, 1);
		sb.At(2, -1).Cargo.Add(new ColonySim.Cargo { Item = "gear", Pos = .9f }); sb.Advance(3);
		var mid = sb.At(2, 0).Cargo.Find(c => c.Item == "gear");
		check(mid != null && mid.Pos >= .45f && mid.Pos < .8f, $"a side feeder puts its item in the middle of the belt ({mid?.Pos})");

		// Searchlight: a long cone where it points, turning to follow the nearest hostile; needs power.
		var l = Rich(); l.Build("generator", 0, 10, 0); l.Build("searchlight", 0, 0, 0); var sl = l.At(0, 0); l.Advance(2);
		check(l.Lit(15, 0) && !l.Lit(0, 15), "a searchlight lights a long cone ahead of it");
		Walker(l, 0, 16); l.Advance(60 * 3);
		check(l.Lit(0, 15), $"it turns to follow the nearest hostile (aim {sl.Aim * 180 / MathF.PI:0}°)");

		// Charcoal: wood generators burn it first; one lasts as long as 3.75 wood.
		var c = Rich(); c.Stock["charcoal"] = 10; c.Build("generator", 0, 0, 0); int wood0 = c.Stock["wood"]; c.Advance(60 * 30);
		check(c.Stock["charcoal"] < 10 && c.Stock["wood"] == wood0, $"a wood generator burns charcoal first ({c.Stock["charcoal"]} charcoal left, wood untouched)");
		// Crushed ore: 2 make 3 plates.
		var o = Rich(); o.Build("generator", 0, 10, 0); o.Build("smelter", 0, 0, 0); var sm = o.At(0, 0); sm.Held["crushedOre"] = 2; o.Advance(60 * 2);
		check(sm.Output == 3 && sm.OutputItem == "plate", $"a smelter makes 3 plates from 2 crushed ore ({sm.Output} {sm.OutputItem})");
		// Accumulator: charges from spare power, then carries the load when the generator stops.
		var a = Rich(); a.Build("generator", 0, 0, 0); a.Build("accumulator", 6, 0, 0); a.Build("assembler", 12, 0, 0);
		var acc = a.At(6, 0); a.Advance(60 * 60);
		float charged = acc.Fuel; a.TogglePause(a.At(0, 0).Id); a.Advance(60 * 5);
		check(charged > 1000 && a.PowerFactor >= .999f && acc.Fuel < charged, $"an accumulator charges in the calm and carries the load ({charged:0} stored, factor {a.PowerFactor:0.00})");
		// Shells: a mortar loads a shell (10 shots) before gears.
		var m = Rich(); m.Stock["shell"] = 5; m.Build("generator", 0, 10, 0); m.Build("mortar", 0, 0, 0); m.Build("smelter", 20, 0, 0); Walker(m, 9, 0, 5000);
		int gears0 = m.Stock["gear"]; m.Advance(60 * 3);
		check(m.Stock["shell"] == 4 && m.Stock["gear"] == gears0, $"a mortar loads shells before gears ({m.Stock["shell"]} shells left)");
		check(m.Consumed.GetValueOrDefault("shell") > 0, "shells were used");

		// Swarm types and elites.
		var w = new ColonySim(); w.StartNew(ColonySim.Difficulty.Normal);
		w.NextType = "Flood"; w.Countdown = .01f; w.Advance(2);
		int flood = w.Hostiles.Count;
		check(w.SwarmType == "Flood" && flood > ColonySim.SwarmSize(1) * 1.4f, $"a Flood swarm is larger ({flood} hostiles)");
		check(Array.IndexOf(ColonySim.SwarmTypes, w.NextType) >= 0, $"the next swarm's type is known ahead ({w.NextType})");
		w.Hostiles.Clear(); w.NextType = "Boss"; w.Countdown = .01f; w.Advance(2);
		check(w.Hostiles.Exists(h => h.Elite == "boss" && h.Species == "walker"), "a Boss swarm brings one huge Abyss Walker");
		var e = new ColonySim(); e.StartNew(ColonySim.Difficulty.Normal); e.Researched.Add("era2"); e.Researched.Add("era3"); e.Tick = 60 * 60 * 60;
		e.NextType = "Mixed"; e.Countdown = .01f; e.Advance(2);
		check(e.SwarmLevel >= 6 && e.Hostiles.Exists(h => h.Elite is "armoured" or "swift" or "regenerating" or "splitting"), $"from threat 6 some hostiles are elites (threat {e.SwarmLevel})");
		check(e.Hostiles.Exists(h => h.Species == "spitter"), "Fog Spitters join the swarms from threat 5");
		var (mix, mixElites) = e.SwarmPreview(e.SwarmLevel, "Mixed"); int previewed = 0; foreach (var (sp0, n0) in mix) { previewed += n0; if (e.Hostiles.FindAll(h => h.Species == sp0).Count != n0) previewed = -999; }
		check(previewed == e.Hostiles.Count && mixElites == e.Hostiles.FindAll(h => h.Elite != null).Count, $"the incoming-swarm panel shows what lands, by species ({previewed} of {e.Hostiles.Count}, {mixElites} elites)");
		var sp = Rich(); sp.Build("turret", 0, 0, 0); var post = sp.At(0, 0); var spit = Walker(sp, 22, 0, 200, "spitter"); spit.Damage = 10;
		for (int i = 0; i < 60 * 15 && post.Hp >= ColonySim.MaxHp(post); i++) sp.Advance();
		check(post.Hp < ColonySim.MaxHp(post) && MathF.Sqrt(spit.X * spit.X + spit.Z * spit.Z) > ColonySim.MistSight, $"a Fog Spitter in its mist strikes a sentry first, from beyond its sight ({post.Hp:0} HP, spitter at {spit.X:0.0})");
		sp.Advance(60 * 10);
		check(spit.Hp < 200, $"spitting gives it away: the sentry answers ({spit.Hp:0} HP left)");
		var split = Rich(); split.Build("smelter", 30, 0, 0); var sh = Walker(split, 0, 0); sh.Elite = "splitting"; sh.Hp = -1; split.Advance(1);
		check(split.Hostiles.Count == 3 && split.Hostiles.TrueForAll(h => h.Species == "runner"), "a splitting elite bursts into three runners");
		var regen = Rich(); regen.Build("smelter", 30, 0, 0); var rg = Walker(regen, 0, 0); rg.Elite = "regenerating"; rg.Hp = 50; regen.Advance(60);
		check(rg.Hp > 51, $"a regenerating elite heals ({rg.Hp:0.0} HP)");

		// Save and load keep the new state; the research tree locks the new cards in a new game.
		var sv = Rich(); sv.Build("sorter", 0, 0, 0); sv.At(0, 0).Filter = "rivet"; sv.Build("generator", 0, 10, 0); sv.Build("searchlight", 4, 0, 1);
		var el = Walker(sv, 30, 30); el.Elite = "armoured"; sv.NextType = "Night";
		var back = new ColonySim(); back.Load(sv.Save());
		check(back.At(0, 0).Filter == "rivet" && back.Hostiles.Exists(h => h.Elite == "armoured") && back.NextType == "Night", "save and load keep the sorter's item, elites and the next swarm's type");
		var fresh = new ColonySim(); fresh.StartNew(ColonySim.Difficulty.Normal);
		check(fresh.Locked("gate")?.StartsWith("Research Field works") == true && fresh.Locked("shellWorks")?.StartsWith("Research Shells") == true, $"the new buildings are researched first ({fresh.Locked("gate")})");
	}

	// Field training (beta plan B5): with the tutorial on Relaxed the first swarm waits for an iron drill and a smelter.
	static void TrainingChecks(Action<bool, string> check)
	{
		var t = new ColonySim(); t.StartNew(ColonySim.Difficulty.Easy); t.TrainingWait = true; float c0 = t.Countdown; t.Advance(60 * 60);
		check(t.Countdown == c0 && t.FirstSwarmWaits, "with the tutorial on Relaxed, the first swarm waits for a drill and a smelter");
		var spot = t.DrillSpot(0, 0).Value; foreach (var i in ColonySim.Stored) t.Stock[i] = 400; var e1 = t.Build("drill", spot.x, spot.z, 0); var e2 = t.Build("smelter", spot.x + 5, spot.z + 5, 0) ?? null; if (e2 != null) e2 = t.Build("smelter", 8, 8, 0); t.Advance(60);
		check(t.Countdown < c0 && !t.FirstSwarmWaits, $"and its clock runs once both stand ({e1 ?? "drill ok"}, {e2 ?? "smelter ok"})");
		var n = new ColonySim(); n.StartNew(ColonySim.Difficulty.Normal); n.TrainingWait = true; float n0 = n.Countdown; n.Advance(60);
		check(n.Countdown < n0, "on Standard the clock runs from the start");
	}

	static void ResearchChecks(Action<bool, string> check, ColonySim s)
	{
		var unlocked = new List<string>(); bool treeOk = true;
		foreach (var t in ColonySim.Techs)
		{
			foreach (var k in t.Unlocks) { if (!ColonySim.Kinds.ContainsKey(k) || unlocked.Contains(k)) treeOk = false; unlocked.Add(k); }
			foreach (var n in t.Needs) if (!ColonySim.TechById.TryGetValue(n, out var need) || need.Tier > t.Tier) treeOk = false;
		}
		check(treeOk, "the research tree: every unlock is a real building, unlocked once, and every need is a research of the same or an earlier tier");
		check(ColonySim.TechById["era2"].Cost >= 3 * ColonySim.TechById["coalPower"].Cost && ColonySim.TechById["era3"].Cost >= 3 * ColonySim.TechById["pulse"].Cost,
			"each era costs at least three times an ordinary research of its tier (owner, 2 Dec 2026)");
		check(s.Locked("foundry")?.StartsWith("Research Steelmaking") == true && s.Build("foundry", 30, 30, 0)?.StartsWith("Research") == true,
			$"a new game locks the steel foundry behind Steelmaking and Build refuses it ({s.Locked("foundry")})");
		check(s.Locked("drill") == null && s.Locked("gunTurret") == null && s.Locked("researchOffice") == null && s.Locked("warehouse") == null,
			"the first factory, the gun turret, the warehouse and the Research office are open from the start");
		check(s.Research("coalPower")?.StartsWith("Needs") == true, $"a research whose needs are not done or queued is refused ({s.Research("coalPower")})");
		check(s.Research("steelmaking") == null && s.Research("electrics") == null && s.Research("coalPower") == null && s.ResearchQueue.Count == 3, "with its needs queued ahead, a later research queues");
		s.Research("electrics");
		check(s.ResearchQueue.Count == 1 && s.Researching == "steelmaking", "taking a research off the queue also takes off what needed it");
		s.Stock["plate"] = 900; s.Stock["gear"] = 900; s.Stock["wood"] = 900;
		check(s.Build("researchOffice", -3, 0, 2) == null, "a Research office stands with its back on the lighthouse");
		var office = s.Buildings[^1]; int plates = s.Stock["plate"]; float t0 = s.Time;
		while (!s.Has("steelmaking") && s.Time - t0 < 600) s.Advance(ColonySim.TicksPerSecond);
		float took = s.Time - t0;
		check(s.Has("steelmaking") && s.Locked("foundry") == null && took > 120 && took < 240,
			$"one level-1 office researches Steelmaking (20 points, 8 s each) in {took:0} s, and the foundry opens");
		check(s.Stock["plate"] < plates && s.ResearchMade >= 20, $"research spends plates and gears from storage ({plates} → {s.Stock["plate"]} plates)");
		check(s.Diagnose(office)?.StartsWith("No research chosen") == true, $"an idle office says T opens research ({s.Diagnose(office)})");
		// Eras: an assembler climbs to 4, stops with the reason, and goes on to 8 once Era II is researched.
		foreach (var item in ColonySim.Stored) s.Stock[item] = 900;
		s.Build("assembler", 20, 20, 0); var asm = s.Buildings[^1];
		while (asm.Level < 6 && s.Upgrade(asm.Id) == null) { }
		string stop = s.Upgrade(asm.Id);
		check(asm.Level == 4 && stop?.Contains("timber era") == true && stop.Contains("Era II"), $"without Era II upgrades stop at level 4 ({stop})");
		s.Researched.Add("era2"); foreach (var item in ColonySim.Stored) s.Stock[item] = 20000;
		while (asm.Level < 10 && s.Upgrade(asm.Id) == null) { }
		check(asm.Level == 8 && s.Upgrade(asm.Id)?.Contains("Era III") == true, $"Era II opens levels 5–8; Era III is next ({asm.Level})");
		s.Build("belt", 25, 25, 0); var belt = s.Buildings[^1];
		while (belt.Level < 20 && s.Upgrade(belt.Id) == null) { }
		check(belt.Level == 14, $"belts follow the eras at 7 and 14 of their 21 levels ({belt.Level})");
		// Saves keep research; a save from before research keeps what it had built.
		s.Research("electrics"); s.Research("coalPower");
		var back = new ColonySim(); back.Load(s.Save());
		check(back.ResearchRules && back.Has("steelmaking") && back.Has("era2") && back.Researching == "electrics" && back.ResearchQueue.Contains("coalPower") && back.LevelCap(ColonySim.Kinds["assembler"]) == 8,
			"save and load keep research, the queue and the era cap");
		var old = new ColonySim(); old.StartNew(ColonySim.Difficulty.Normal); old.ResearchRules = false;
		foreach (var item in ColonySim.Stored) old.Stock[item] = 2000;
		old.Build("foundry", 30, 30, 0); old.Build("assembler", 30, 40, 0); var lvl = old.Buildings[^1];
		while (lvl.Level < 6) old.Upgrade(lvl.Id);
		old.GoalsMet.Add(9); old.GoalsMet.Add(3);
		var json = old.Save().Replace($"\"Version\":{ColonySim.SaveVersion}", "\"Version\":2");
		var loaded = new ColonySim(); loaded.Load(json);
		check(loaded.ResearchRules && loaded.Has("steelmaking") && loaded.Has("era2") && !loaded.Has("era3") && !loaded.Has("coalPower"),
			"a save from before research keeps what it built: its foundry and level-6 assembler count as Steelmaking and Era II, nothing more");
		check(loaded.GoalsMet.Contains(10) && loaded.GoalsMet.Contains(3) && !loaded.GoalsMet.Contains(9), "an old save's later goals move up one past the new research goal");
		var fresh = new ColonySim(); fresh.StartNew(ColonySim.Difficulty.Normal);
		check(Objectives.Goals[9].Title == "Start research" && !Objectives.Goals[9].Done(fresh), "the harbour goals include starting research");
	}

	static void DiagnoseChecks(Action<bool, string> check)
	{
		// Hand play 3 Dec 2026: a smelter dropped two tiles past a drill's outlet snaps up against it.
		var snap = new ColonySim(); snap.StartNew(ColonySim.Difficulty.Normal); snap.Countdown = float.MaxValue;
		foreach (var item in ColonySim.Stored) snap.Stock[item] = 400;
		var ds = snap.DrillSpot(0, 0).Value; snap.Build("drill", ds.x, ds.z, 0); var (ex, ez) = ColonySim.Edge(ds.x, ds.z, 3, 0); var (ddx, ddz) = ColonySim.Dirs[0];
		int far; (int x, int z)? snapped = null;
		for (far = 3; far >= 2; far--) { int px = ex + ddx * far, pz = ez + ddz * far; snapped = BuildTools.OutletSnap(snap, "smelter", px, pz, px, pz, 0); if (snapped != null) break; }
		check(snapped is { } sp && BuildTools.FeedNote(snap, "smelter", sp.x, sp.z, 0)?.Contains("Fed straight") == true && snap.Build("smelter", sp.x, sp.z, 0) == null && far == 3, "a smelter dropped short of a drill's outlet snaps against it");
		// Recovery (owner, 3 Dec 2026: "always be able to recover from resource-situations"): with an empty store and
		// nothing but the lighthouse, the keepers' salvage pays for a sawmill, an iron drill and a smelter in turn.
		var broke = new ColonySim(); broke.StartNew(ColonySim.Difficulty.Normal); broke.Countdown = float.MaxValue;
		foreach (var item in ColonySim.Stored) broke.Stock[item] = 0;
		var trees = new List<(float, float)>(); for (int i = 0; i < 16; i++) trees.Add((-46 + i % 4, 40 + i / 4)); broke.SetTrees(trees);
		check(broke.Diagnose(broke.Buildings.Find(b => b.Kind.Role == ColonySim.Role.Hq))?.Contains("salvage") == true, "the lighthouse says the keepers salvage while storage is empty");
		var rebuilt = new List<string>(); var drillSpot = broke.DrillSpot(0, 0);
		(int, int) Free(string kind, int x0, int z0) { for (int r = 0; r < 30; r++) for (int dx = -r; dx <= r; dx++) for (int dz = -r; dz <= r; dz++) { var bl = broke.Blocker(kind, x0 + dx, z0 + dz); if (bl == null || bl.StartsWith("Need")) return (x0 + dx, z0 + dz); } return (x0, z0); }
		foreach (var (kind, at) in new[] { ("sawmill", broke.SawmillSpot(-40, 30) ?? (0, 0)), ("drill", drillSpot ?? (0, 0)), ("smelter", Free("smelter", 12, 12)) })
			for (int sec = 0; sec < 240; sec++) { if (broke.Build(kind, at.Item1, at.Item2, 0) == null) { rebuilt.Add(kind); break; } broke.Advance(ColonySim.TicksPerSecond); }
		check(rebuilt.Count == 3, $"a colony with an empty store and no production can rebuild a sawmill, a drill and a smelter ({string.Join(", ", rebuilt)}; {broke.Stock["wood"]} wood, {broke.Stock["plate"]} plates)");
		// Beta test 3 Dec 2026: a sawmill vanished on load (checked for trees before the island's trees were set).
		{ var w = new ColonySim(); w.StartNew(ColonySim.Difficulty.Normal); w.SetTrees(new[] { (20f, 20f), (21f, 20f) }); check(w.Build("sawmill", 18, 18, 0) == null, "a sawmill stands beside trees");
		  var r = new ColonySim(); r.Load(w.Save()); check(r.Buildings.Exists(o => o.Kind.Id == "sawmill"), "a saved sawmill comes back on load before the trees are known"); }
		{ var f = new ColonySim(); f.StartNew(ColonySim.Difficulty.Normal); f.SetTrees(new[] { (30f, 30f), (31f, 30f), (36f, 30f) }); f.Build("sawmill", 33, 30, 0); var felledMill = f.At(33, 30); int reach = felledMill.Trees, wood = f.Stock["wood"];
		  check(f.Build("smelter", 30, 30, 0) == null && f.Stock["wood"] == wood - 36 + 4, $"building over trees fells them instead of refusing ({f.Stock["wood"]} wood)");
		  check(felledMill.Trees == reach - 2 && f.TreesUnder(30, 30, 3) == 0, $"a nearby sawmill recounts after a felling ({reach} → {felledMill.Trees})");
		  var g = new ColonySim(); g.Load(f.Save()); g.SetTrees(new[] { (30f, 30f), (31f, 30f), (36f, 30f) }); check(g.TreesUnder(30, 30, 3) == 0 && g.Cleared.Count == 2, "felled trees stay felled after save and load"); }
		// Hand play 3 Dec 2026: a belt begun one row off the smelter's output arrow ran past it and the smelter sat "Output full".
		{ var o = new ColonySim(); o.StartNew(ColonySim.Difficulty.Normal); foreach (var item in ColonySim.Stored) o.Stock[item] = 450; o.Build("smelter", 20, 20, 0);
		  var off = BuildTools.PlanBelt(o, (22, 19), (30, 19), false, 0); check(off.Error == null && off.Tiles[0].X == 22 && off.Tiles[0].Z == 20, $"a belt begun beside the output arrow starts on the outlet ({off.Tiles[0].X}, {off.Tiles[0].Z})");
		  var onIt = BuildTools.PlanBelt(o, (20, 20), (30, 20), false, 0); check(onIt.Error == null && onIt.Tiles[0].X == 22, "a belt dragged from the machine itself starts on its outlet"); }
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal); foreach (var item in ColonySim.Stored) s.Stock[item] = 450;
		s.Build("assembler", 12, 12, 0); var asm = s.At(12, 12);
		check(s.Diagnose(asm)?.StartsWith("Waiting for iron plates: belt them into it from any side") == true, $"an unfed assembler names its input and how to feed it ({s.Diagnose(asm)})");
		var (sx, sz, sd) = s.StorageSpot("assembler").Value; s.Build("assembler", sx, sz, sd); var fed = s.At(sx, sz); s.Stock["plate"] = 150; s.Stock["gear"] = 0;
		check(s.Diagnose(fed) == "Waiting for iron plates: storage has 150, and machines leave 200 for building.", $"a storage-fed machine explains the reserve ({s.Diagnose(fed)})");
		s.Stock["plate"] = 450; s.Stock["gear"] = s.Capacity / 2; s.Advance(1);
		check(s.Diagnose(fed)?.StartsWith("Resting: storage holds plenty of gears") == true && fed.Held.GetValueOrDefault("plate") == 0, $"a storage-fed machine rests while storage holds half its cap of its product, and draws nothing ({s.Diagnose(fed)})");
		asm.Output = ColonySim.OutputCapacity;
		check(s.Diagnose(asm)?.StartsWith("Output full: nothing takes it at its front") == true, "a full outlet says so");
		s.TogglePause(asm.Id); check(s.Diagnose(asm) == "Paused: P resumes it.", "paused says how to resume");
		s.Build("gunTurret", 20, 20, 0); var gun = s.At(20, 20); s.Stock["gear"] = 0; gun.Shots = 0;
		check(s.Diagnose(gun)?.StartsWith("Out of ammunition") == true, "a gun turret with no gears in storage is out of ammunition");
		s.Stock["gear"] = 5; check(s.Diagnose(gun) == null, "with gears in storage it is fine");
		s.PowerSupply = 40; s.PowerLoad = 80; s.PowerFactor = .5f; var powered = s.Buildings.Find(b => b.Kind.Power > 0 && !b.Paused);
		check(powered == null || s.Diagnose(powered)?.StartsWith("Power short: 40 made for 80 used, so it runs at 50") == true, $"a power shortfall gives the numbers ({(powered == null ? "no powered building" : s.Diagnose(powered))})");
		s.PowerFactor = 1;
		s.Build("sawmill", 60, -60, 0); var mill = s.At(60, -60);
		check(mill == null || mill.Trees > 0 || s.Diagnose(mill) == "No trees within 5 tiles: move it (M) next to a grove.", "a sawmill with no trees says to move it");
	}

	// Beta plan B3: save slots, autosave and rolling checkpoints; B4: continue endlessly.
	static void SaveSlotChecks(Action<bool, string> check)
	{
		string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ironhaven-slots-" + Guid.NewGuid().ToString("N"));
		var slots = new SaveSlots(dir);
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Easy); s.Wave = 4;
		var now = new DateTime(2026, 12, 2, 13, 40, 0);
		string a = slots.NewManualName(now); slots.Write(a, s.Save()); string b = slots.NewManualName(now); slots.Write(b, s.Save());
		check(a != b && slots.List().Count == 2, "two saves in the same second get two slots");
		var line = slots.List()[0].Line;
		check(line.StartsWith("Relaxed · swarm 4 · "), $"a slot shows difficulty and swarm ({line})");
		slots.Write(SaveSlots.Auto, s.Save()); slots.Write(SaveSlots.Auto, s.Save());
		check(slots.List().FindAll(x => x.Kind == SaveSlots.SlotKind.Autosave).Count == 1, "the autosave is one slot, overwritten");
		for (int w = 1; w <= 5; w++) { s.Wave = w; slots.Checkpoint(w, s.Save()); }
		var points = slots.List().FindAll(x => x.Kind == SaveSlots.SlotKind.Checkpoint);
		check(points.Count == 3 && slots.LatestCheckpoint().Wave == 5 && !slots.Exists("checkpoint-002"), "checkpoints roll: the newest three are kept");
		check(slots.LatestCheckpoint().Title == "Before swarm 6", "a checkpoint is named for the swarm it comes before");
		var back = new ColonySim(); back.Load(slots.Read(slots.LatestCheckpoint().Name));
		check(back.Wave == 5 && back.Level == ColonySim.Difficulty.Easy, "a checkpoint loads");
		var other = new ColonySim(); other.StartNew(ColonySim.Difficulty.Hard); other.Wave = 1; System.Threading.Thread.Sleep(20); slots.Checkpoint(1, other.Save());
		check(slots.LatestCheckpoint(s.Colony).Wave == 5 && slots.LatestCheckpoint(other.Colony).Wave == 1 && slots.Exists("checkpoint-001"), "retry offers only the colony's own checkpoint; a new colony's first one is kept");
		slots.Write("save-future", s.Save().Replace("\"Version\":" + ColonySim.SaveVersion, "\"Version\":99"));
		bool refused = false; try { new ColonySim().Load(slots.Read("save-future")); } catch (InvalidOperationException) { refused = true; }
		check(refused && slots.List().Find(x => x.Name == "save-future").TooNew, "a save from a newer version is marked and refused");
		var old = System.IO.Path.Combine(dir, "..", "ironhaven-old-" + Guid.NewGuid().ToString("N") + ".json"); System.IO.File.WriteAllText(old, s.Save());
		int before = slots.List().Count; slots.Adopt(old, now.AddDays(-1));
		check(!System.IO.File.Exists(old) && slots.List().Count == before + 1, "the old single save becomes a slot");
		System.IO.Directory.Delete(dir, true);

		// Checkpoint signal: once, as the countdown passes the lead with the field clear.
		var c = new ColonySim(); c.StartNew(ColonySim.Difficulty.Normal); c.Countdown = ColonySim.CheckpointLead + .5f;
		c.Advance(ColonySim.TicksPerSecond);
		check(c.CheckpointWanted, "a checkpoint is asked for shortly before the swarm");

		// The long game (owner-approved design §4, 2 Dec 2026): no fixed swarm count; the Great Beacon wins; Continue endlessly.
		var past = new ColonySim(); past.StartNew(ColonySim.Difficulty.Normal); past.Wave = 25; past.Advance(1);
		check(!past.Won && past.Countdown > 0, "swarm 25 is no longer the end: the swarms keep coming");
		check(past.Locked("beacon")?.StartsWith("Research The Great Beacon") == true, $"the Great Beacon is researched last ({past.Locked("beacon")})");
		var e = new ColonySim(); e.StartNew(ColonySim.Difficulty.Normal); e.ResearchRules = false; foreach (var item in ColonySim.Stored) e.Stock[item] = 50000;
		check(e.Build("beacon", 20, 20, 0) == null, "the Great Beacon can be built once researched");
		var bc = e.Buildings[^1];
		while (bc.Level < ColonySim.BeaconStages && e.Upgrade(bc.Id) == null && !e.Won) { }
		check(e.Won && e.Victory && bc.Level == ColonySim.BeaconStages, $"raising the Great Beacon's last stage wins the campaign (stage {bc.Level})");
		e.ContinueEndless();
		check(!e.Won && e.Endless && e.Victory && e.Countdown == e.Rule.Interval, "Continue endlessly resumes with the victory kept");
		int wave0 = e.Wave; e.Countdown = .01f; e.Advance(2);
		check(e.Wave == wave0 + 1 && e.Hostiles.Count > 0, $"the next swarm lands ({e.Hostiles.Count} hostiles)");
		var drawn = e.Hostiles.Find(h => h.CoreHunter) ?? e.Hostiles[0]; e.Advance(1);
		check(e.Hostiles.Exists(h => h.TargetId == bc.Id), "hostiles make for the Great Beacon before the lighthouse");
		e.Hostiles.Clear(); e.Advance(1);
		check(!e.Won, "an endless colony never wins again");
		var er = new ColonySim(); er.Load(e.Save());
		check(er.Endless && er.Victory && er.Wave == wave0 + 1, "endless mode and the victory survive save and load");
		var free = new ColonySim(); free.StartNew(ColonySim.Difficulty.Normal, endless: true);
		check(free.Endless && !free.Victory, "a new game can start in Endless mode");
		// Threat: time and research make swarms stronger, not their number.
		var th = new ColonySim(); th.StartNew(ColonySim.Difficulty.Normal); th.Countdown = 1e9f; float t0 = th.Threat; // no swarm: the clock alone
		th.Advance((int)(ColonySim.TicksPerSecond * 60 * ColonySim.ThreatMinutes)); float t1 = th.Threat; th.Researched.Add("era2"); float t2 = th.Threat;
		check(MathF.Abs(t1 - t0 - 1) < .05f && t2 - t1 >= 2, $"threat rises one level per {ColonySim.ThreatMinutes} minutes and two for a new era ({t0:0.0} → {t1:0.0} → {t2:0.0})");
		check(ColonySim.Difficulties[ColonySim.Difficulty.Normal].Interval == 300 && ColonySim.Difficulties[ColonySim.Difficulty.Easy].Interval == 420 && ColonySim.Difficulties[ColonySim.Difficulty.Hard].Interval == 240,
			"swarms come 5 minutes apart on Standard, 7 on Relaxed, 4 on Veteran");
		// A colony from before the Beacon that had won the 25 swarms continues endlessly.
		var won = new ColonySim(); won.StartNew(ColonySim.Difficulty.Normal); won.Victory = true; won.Won = true;
		var oldWon = new ColonySim(); oldWon.Load(won.Save().Replace("\"Version\":4", "\"Version\":3"));
		check(oldWon.Endless && oldWon.Victory && !oldWon.Won && oldWon.Countdown > 0, "an old save that won the 25 swarms continues endlessly");
	}
	// Phase A acceptance (BETA_PLAN): every tool in one colony per difficulty, then save and reload.
	static void PhaseAAcceptance(Action<bool, string> check)
	{
		foreach (var level in new[] { ColonySim.Difficulty.Easy, ColonySim.Difficulty.Normal, ColonySim.Difficulty.Hard })
		{
			var s = new ColonySim(); s.StartNew(level); foreach (var item in ColonySim.Stored) s.Stock[item] = 450;
			var failed = new List<int>(); bool Step(int n, bool good) { if (!good) failed.Add(n); return good; }
			bool ok = s.Build("assembler", 12, 12, 0) == null && s.Build("turret", 16, 12, 0) == null;
			ok &= Step(1, BuildTools.BuildBelt(s, BuildTools.PlanBelt(s, (8, 12), (10, 12), false, 0)) == null);
			var factory = new List<int>(); foreach (var b in s.Buildings) if (b.Kind.Role != ColonySim.Role.Hq && b.X >= 8 && b.Z >= 10) factory.Add(b.Id);
			var bp = BuildTools.Copy(s, factory);
			ok &= Step(2, BuildTools.Paste(s, BuildTools.PlanPaste(s, bp, 12, 20), out var pasted) == null);                       // legal paste
			ok &= Step(3, BuildTools.Paste(s, BuildTools.PlanPaste(s, bp, 12, 20), out _) != null);                               // over a blocked spot
			var unfit = new List<ColonySim.Building>();
			ok &= Step(4, s.Move(BuildTools.Moves(s, BuildTools.Lift(s, pasted), 13, 20), false, false, unfit) == null);          // across its own old place
			int cx = (int)IslandShape.CopperX, cz = (int)IslandShape.CopperZ; ok &= Step(5, s.Build("copperDrill", cx, cz, 0) == null);
			var drill = BuildTools.Lift(s, new List<int> { s.At(cx, cz).Id });
			ok &= Step(6, s.Move(BuildTools.Moves(s, drill, 30, 30), false, false, unfit) != null && s.Move(BuildTools.Moves(s, drill, 30, 30), true, false, unfit) == null); // refused, then packed
			ok &= Step(7, BuildTools.UpgradeGroup(s, pasted.ConvertAll(id => s.Find(id)), out int up) == null && up == pasted.Count); // group upgrade
			int before = s.Buildings.Count; foreach (var id in factory) s.Demolish(id); ok &= Step(8, s.Buildings.Count == before - factory.Count); // group dismantle
			var poorStock = new Dictionary<string, int>(s.Stock); foreach (var item in ColonySim.Stored) s.Stock[item] = 0;
			ok &= Step(9, BuildTools.Paste(s, BuildTools.PlanPaste(s, bp, 12, 30), out _) != null && s.Buildings.Count == before - factory.Count); // too poor
			foreach (var (k, v) in poorStock) s.Stock[k] = v;
			var back = new ColonySim(); back.Load(s.Save());
			ok &= Step(10, back.Level == level && back.Buildings.Count == s.Buildings.Count && back.Packed.GetValueOrDefault("copperDrill") == 1);
			ok &= Step(11, pasted.TrueForAll(id => s.Find(id) is { Level: 2 } b && back.At(b.X, b.Z) is { Level: 2 } r && r.Kind == b.Kind && r.Dir == b.Dir));
			check(ok, $"Phase A acceptance on {level}{(failed.Count > 0 ? $" (failed steps: {string.Join(",", failed)})" : "")}: paste, blocked, too poor, move, pack, group upgrade and dismantle, then save and reload");
		}
	}
	// Beta plan A4: moving a group, packing what cannot stand.
	static void MoveChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal);
		foreach (var item in ColonySim.Stored) s.Stock[item] = 450;
		s.Build("assembler", 12, 12, 0); s.Build("turret", 16, 12, 0); var asm = s.At(12, 12); s.Upgrade(asm.Id);
		int count = s.Buildings.Count; var stock = new Dictionary<string, int>(s.Stock);
		var lifted = BuildTools.Lift(s, new List<int> { asm.Id, s.At(16, 12).Id });
		var unfit = new List<ColonySim.Building>();
		check(s.Move(BuildTools.Moves(s, lifted, 15, 12), false, false, unfit) == null && unfit.Count == 0 && s.At(13, 12)?.Id == asm.Id && asm.Level == 2 && s.Buildings.Count == count,
			"a group moves one tile across its own old place, keeping id and level");
		check(s.At(12 + 2, 12 - 2) == null || s.At(12 + 2, 12 - 2).Id != asm.Id, "the old tiles are let go");
		check(s.Stock["plate"] == stock["plate"] && s.Stock["wood"] == stock["wood"], "a move costs nothing");
		var turned = BuildTools.Turn(BuildTools.Lift(s, new List<int> { asm.Id }));
		check(s.Move(BuildTools.Moves(s, turned, 13, 20), false, false, unfit) == null && asm.Dir == 1, "R turns what is moved");
		check(BuildTools.Lift(s, new List<int> { s.Buildings.Find(b => b.Kind.Role == ColonySim.Role.Hq).Id }).Count == 0, "the lighthouse is never lifted");
		int cx = (int)IslandShape.CopperX, cz = (int)IslandShape.CopperZ;
		check(s.Build("copperDrill", cx, cz, 0) == null, "a copper drill on its deposit");
		var drill = s.At(cx, cz); var dl = BuildTools.Lift(s, new List<int> { drill.Id });
		var dry = s.Move(BuildTools.Moves(s, dl, 30, 30), false, true, unfit);
		check(dry != null && unfit.Count == 1 && s.At(cx, cz)?.Id == drill.Id, $"a drill moved off its ore is refused, nothing changes ({dry})");
		check(s.Move(BuildTools.Moves(s, dl, 30, 30), true, false, unfit) == null && s.Find(drill.Id) == null && s.Packed.GetValueOrDefault("copperDrill") == 1, "Shift packs it instead");
		var saved = s.Save(); var back = new ColonySim(); back.Load(saved);
		check(back.Packed.GetValueOrDefault("copperDrill") == 1, "the packed inventory survives save and load");
		int copper = s.Stock["copper"] = 0; s.Stock["plate"] = 0; s.Stock["gear"] = 0;
		check(s.Build("copperDrill", cx, cz, 0) == null && !s.Packed.ContainsKey("copperDrill"), "building that kind again takes the packed one, free");
		check(s.Demolish(s.At(cx, cz).Id, undo: true) && s.Packed.GetValueOrDefault("copperDrill") == 1 && s.Stock["plate"] == 0 && s.Stock["copper"] == 0, "undoing an unpacked building packs it again, no refund");
		var hit = s.At(16 + 0, 20) ?? s.Buildings.Find(b => b.Kind.Id == "turret"); hit.LastHit = s.Time;
		check(s.Move(BuildTools.Moves(s, BuildTools.Lift(s, new List<int> { hit.Id }), 40, 10), false, false, unfit)?.Contains("under attack") == true, "a building under attack cannot be moved");
	}
	// Beta plan A8: barricades in rows.
	static void WallRowChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal);
		s.Stock["wood"] = 400; s.Stock["plate"] = 400; int count = s.Buildings.Count;
		var row = BuildTools.PlanWall(s, (8, 10), (14, 12), false);
		check(row.Error == null && row.Tiles.Count == 9 && row.Summary.StartsWith("9 barricades · 45 wood · 18 plate"), $"a barricade row is an L with its price ({row.Summary})");
		check(BuildTools.BuildBelt(s, row) == null && s.Buildings.Count == count + 9 && s.At(14, 12)?.Kind.Id == "wall", "the whole row is built");
		var through = BuildTools.PlanWall(s, (11, 8), (11, 14), true);
		check(through.Error == null && through.Tiles.Count == 6, "a new row runs through an existing wall, keeping it");
		var turret = BuildTools.PlanWall(s, (-7, -4), (0, -4), false);
		check(turret.Error == "Blocked by the sentry turret" && turret.Bad == (-3, -4), "a row through a turret is refused");
		s.Stock["plate"] = 3;
		var poor = BuildTools.PlanWall(s, (8, 20), (12, 20), false);
		check(poor.Error == "Need 7 more plate for 5 barricades" && BuildTools.BuildBelt(s, poor) != null, $"a row the stock cannot cover builds nothing ({poor.Error})");
	}

	// Beta plan A7: placement overlays.
	static void OverlayChecks(Action<bool, string> check)
	{
		var s = new ColonySim(); s.StartNew(ColonySim.Difficulty.Normal); s.ResearchRules = false; // overlays, not research
		var gun = BuildTools.ReachOf(s, "gunTurret", 10, 10, 0);
		var w = ColonySim.Kinds["gunTurret"].Weapon;
		check(gun.Radius == w.Range && Math.Abs(gun.LitRadius - w.Range * 1.2f) < .01f && gun.Note.StartsWith("Range"), $"a turret shows its range and its longer range on lit hostiles ({gun.Note})");
		check(BuildTools.ReachOf(s, "gunTurret", 10, 10, 0, 6).Radius > gun.Radius, "a higher level reaches further");
		check(BuildTools.ReachOf(s, "sawmill", 10, 10, 0).Radius == 5, "a sawmill shows the 5 tiles it cuts");
		check(BuildTools.ReachOf(s, "lamp", 10, 10, 0).Radius == LightRules.LampRadius, "a lamp shows its light");
		check(BuildTools.ReachOf(s, "drill", 10, 10, 0) == null, "a drill has no overlay");
		var lone = BuildTools.ReachOf(s, "bridge", 10, 12, 0);
		check(lone.Partner == null && lone.Note.StartsWith("No partner within 4"), "a lone bridge says it has no partner yet");
		s.Stock["wood"] += 100; s.Stock["plate"] += 100; s.Stock["gear"] += 100;
		s.Build("bridge", 10, 12, 0);
		var off = BuildTools.ReachOf(s, "bridge", 13, 12, 0);
		check(off.Partner == (10, 12) && off.Note == "Ends the bridge 3 tiles back", $"a bridge placed ahead shows the on-ramp it ends ({off.Note})");
		check(BuildTools.ReachOf(s, "bridge", 16, 12, 0).Partner == null, "beyond reach there is no partner");
		var on = BuildTools.ReachOf(s, "bridge", 7, 12, 0);
		check(on.Partner == (10, 12) && on.Note == "Pairs with the bridge 3 tiles ahead", $"a bridge placed behind one shows it pairs ahead ({on.Note})");
	}

	// A placement probe for planning the bot's layout (IRONHAVEN_PROBE=1): builds the plan for free in the hero colony and in
	// a new game with the test forest, then lists free strips. Not a check.
	static void Probe()
	{
		var grove = new List<(float, float)>(); for (int i = 0; i < 16; i++) grove.Add((-46 + i % 4, 40 + i / 4));
		var forest = new List<(float, float)>(grove); var rnd = new Random(5);
		for (int gi = 0; gi < 25; gi++)
		{
			float ga = (float)(rnd.NextDouble() * Math.PI * 2), gr = 30 + (float)rnd.NextDouble() * 140, cx = MathF.Cos(ga) * gr, cz = MathF.Sin(ga) * gr;
			if (IslandShape.Height(cx, cz) < .35f) continue;
			for (int i = 0; i < 44; i++)
			{
				float tx = cx + (float)(rnd.NextDouble() * 12 - 6), tz = cz + (float)(rnd.NextDouble() * 12 - 6);
				bool reserved = MathF.Sqrt(tx * tx + tz * tz) < 26 || (tx > 28 && tx < 82 && MathF.Abs(tz + 18) < 8) || (tx > -64 && tx < 50 && tz > 20 && tz < 100)
					|| (MathF.Abs(tx - IslandShape.CoalX) < 14 && MathF.Abs(tz - IslandShape.CoalZ) < 14) || (MathF.Abs(tx - IslandShape.OreX) < 20 && MathF.Abs(tz - IslandShape.OreZ) < 20)
					|| (MathF.Abs(tx - IslandShape.CopperX) < 20 && MathF.Abs(tz - IslandShape.CopperZ) < 20);
				if (!reserved) forest.Add((tx, tz));
			}
		}
		var hero = Peaceful(); hero.SeedFromLayout(); hero.SetTrees(grove);
		var fresh = new ColonySim(); fresh.StartNew(ColonySim.Difficulty.Normal); fresh.SetTrees(forest);
		foreach (var (name, s, steps) in new[] { ("hero", hero, Playthrough.Plan(-40, 41)), ("new", fresh, Playthrough.Plan(-40, 41, true)) })
		{
			foreach (var st in steps) { var e = s.Build(st.Kind, st.X, st.Z, st.Dir, free: true); if (e != null) Console.WriteLine($"probe {name}: {st.Kind} at {st.X},{st.Z}: {e}"); }
			// Free strips 5 tall and 36 wide (game tree-free zones: copper street, coal yard, the ring within 18 of the lighthouse).
			for (int z = -60; z <= 60; z++)
				for (int x = -60; x <= 60; x += 2)
				{
					bool free = true;
					for (int dx = 0; dx < 36 && free; dx++) for (int dz = 0; dz < 5 && free; dz++) if (s.Blocker("belt", x + dx, z + dz) != null) free = false;
					if (free) Console.WriteLine($"probe {name}: strip free x {x}..{x + 35}, z {z}..{z + 4}");
				}
		}
	}

	public static void Run(Action<bool, string> check)
	{
		if (Environment.GetEnvironmentVariable("IRONHAVEN_PROBE") == "1") { Probe(); return; }
		if (Environment.GetEnvironmentVariable("IRONHAVEN_ONLY") == "content") { ContentChecks(check); TrainingChecks(check); return; } // quick runs while working on content
		if (Environment.GetEnvironmentVariable("IRONHAVEN_ONLY") == "quick") { ContentChecks(check); TrainingChecks(check); BeltRouteChecks(check); DiagnoseChecks(check); OverlayChecks(check); return; } // no campaigns
		check(ColonySim.TicksPerSecond == 60 && MathF.Abs(ColonySim.Step - 1f / 60) < 1e-7f, "the simulation runs at 60 ticks per second");

		// The starting factory runs: ore is mined, smelted, carried and stored; gears come off the assemblers.
		var sim = Peaceful(); sim.SeedFromLayout();
		int plates0 = sim.Stock["plate"], gears0 = sim.Stock["gear"];
		sim.Advance(60 * 60);
		check(sim.Stock["plate"] > plates0 + 100, $"the slice factory stores plates by itself ({plates0} → {sim.Stock["plate"]} in 60 s)");
		check(sim.Stock["gear"] > gears0 + 10, $"the assemblers' gears reach the warehouse ({gears0} → {sim.Stock["gear"]} in 60 s)");
		check(sim.PowerFactor > .99f, $"the starting colony has the power it needs ({sim.PowerSupply:0} supply, {sim.PowerLoad:0} load)");
		bool within = true; foreach (var s in ColonySim.Stored) if (sim.Stock[s] > sim.Capacity) within = false;
		check(within, $"every resource stays within its capacity ({sim.Capacity} each)");

		// Determinism: the same commands give the same colony.
		var twin = Peaceful(); twin.SeedFromLayout(); twin.Advance(60 * 60);
		bool same = true; foreach (var s in ColonySim.Stored) if (twin.Stock[s] != sim.Stock[s]) same = false;
		check(same, "the simulation is deterministic");

		// Placement rules, the same per-tile deposit rule as the grid.
		var empty = new ColonySim();
		check(empty.Build("drill", 40, 40, 0) == "No iron ore under it", "an iron drill needs iron ore under it");
		check(empty.Build("copperDrill", 40, 40, 0) == "No copper ore under it" && empty.Build("coalMine", 40, 40, 0) == "No coal under it", "copper drills and coal mines need their deposit");
		check(empty.Build("copperDrill", (int)IslandShape.CopperX, (int)IslandShape.CopperZ, 0) == null, "a copper drill builds on the copper deposit");
		check(empty.Build("smelter", 40, 40, 0) == null, "a smelter builds on plain ground");
		check(empty.Build("smelter", 41, 41, 0) == "Blocked by the smelter", "buildings cannot overlap, and the refusal names what is in the way");
		check(empty.Build("lighthouse", 30, 30, 0) == "Not in this build yet", "a second lighthouse cannot be built");
		var poor = new ColonySim(); poor.Stock["wood"] = 10;
		check(poor.Build("smelter", 40, 40, 0) == "Need 26 more wood" && poor.Stock["wood"] == 10, "a building you cannot afford says what is missing and costs nothing");

		// Every resource has a source and a use, and every item can ride a belt (the content itself).
		foreach (var item in ColonySim.AllItems)
		{
			bool made = false, used = false;
			foreach (var k in ColonySim.Kinds.Values)
			{
				if (k.Recipes != null) foreach (var r in k.Recipes) { if (r.Output == item) made = true; foreach (var (i, _) in r.Inputs) if (i == item) used = true; }
				foreach (var (i, _) in k.Cost) if (i == item) used = true;
				if (k.Fuel == item) used = true;
				if (item == "shell" && k.Role == ColonySim.Role.Turret) used = true; /* mortar ammunition */
			}
			check(made && used, $"{item} has a source and a use");
		}

		// Belts out-carry their machines (owner, 28 Nov 2026: belts must never be the visible bottleneck).
		var drill = ColonySim.Kinds["drill"];
		float drillPerSecond = ColonySim.Speed(drill, 11) / drill.Recipes[0].Seconds;
		check(ColonySim.BeltItemsPerSecond(1) > drillPerSecond * 1.5f, $"a level 1 belt ({ColonySim.BeltItemsPerSecond(1):0} items/s) out-carries a level 11 drill ({drillPerSecond:0.0}/s)");
		float field = 0; foreach (var m in FactoryLayout.Machines) if (m.Kind == "drill") field += ColonySim.Speed(drill, m.Level) / drill.Recipes[0].Seconds;
		check(ColonySim.BeltItemsPerSecond(ColonySim.StartBeltLevel) > field, $"the starting collector ({ColonySim.BeltItemsPerSecond(ColonySim.StartBeltLevel):0}/s) carries all six drills ({field:0}/s)");
		// Smooth belts: at 60 ticks an item moves a small, even step, and its drawn position is interpolated.
		check(ColonySim.BeltTilesPerSecond(1) * ColonySim.Step < .1f, "a level 1 item moves under a tenth of a tile per tick");

		// Upgrades, dismantling, repair, rotation and pause.
		var shop = new ColonySim(); foreach (var s in ColonySim.Stored) shop.Stock[s] = 500;
		shop.Build("smelter", 40, 40, 0); var smelter = shop.Buildings[^1];
		var price = ColonySim.UpgradeCost(smelter); int plateBefore = shop.Stock["plate"];
		check(shop.Upgrade(smelter.Id) == null && smelter.Level == 2 && shop.Stock["plate"] == plateBefore - price["plate"], "an upgrade pays its price and raises the level");
		check(MathF.Abs(smelter.Hp - 250 * 1.25f) < .01f, "an upgrade raises health by a quarter of the base per level");
		smelter.Hp -= 100; check(shop.Repair(smelter.Id) == null && smelter.Hp == ColonySim.MaxHp(smelter), "repair restores health for wood and plate");
		int woodBefore = shop.Stock["wood"];
		check(shop.Demolish(smelter.Id) && shop.Stock["wood"] == woodBefore + 36 * 4 / 5 && shop.At(40, 40) == null, "dismantling refunds 80 % and frees the tiles");
		var turn = new ColonySim(); turn.Build("smelter", 40, 40, 0); var t = turn.Buildings[^1];
		turn.Rotate(t.Id); check(t.Dir == 1 && t.InDir == 3, "rotating turns the outlet and the intake together");
		turn.TogglePause(t.Id); t.Held["ore"] = 4; turn.Advance(60); check(t.Output == 0, "a paused machine makes nothing");

		// Power: without generator fuel, the load is more than the lighthouse alone supplies.
		var dark = Peaceful(); dark.SeedFromLayout(); dark.Stock["wood"] = 0; dark.Advance(60 * 15);
		check(dark.PowerFactor < .9f, $"without generator fuel the factory is short of power ({dark.PowerFactor:0.00})");

		// The scripted player: from the starting colony, every building type built and upgraded once, every chain run.
		var play = Peaceful(); play.SeedFromLayout();
		var grove = new List<(float, float)>(); for (int i = 0; i < 16; i++) grove.Add((-46 + i % 4, 40 + i / 4)); play.SetTrees(grove);
		var p = new Playthrough(play, -40, 41);
		p.Run(60 * 60);
		Console.WriteLine("     playthrough " + p.Report());
		check(p.Stuck == null, $"every planned building could be placed ({p.Stuck ?? "all"})");
		check(p.Next == p.Steps.Count, $"the scripted player built all {p.Steps.Count} steps ({p.Next})");
		foreach (var kind in ColonySim.Kinds.Keys) if (kind != "beacon") check(p.Upgraded.Contains(kind), $"{kind} was upgraded at least once");
		foreach (var item in ColonySim.AllItems) if (item != "shell") check(p.OnBelts.Contains(item), $"{item} rode a belt"); /* shells come too late for this short run; the max run and the fight checks cover them */
		foreach (var res in ColonySim.Stored) if (res != "shell") check( /* shells are spent only in a fight: the shells check */play.Produced.GetValueOrDefault(res) > 0 && play.Consumed.GetValueOrDefault(res) > 0, $"{res} was obtained and used ({play.Produced.GetValueOrDefault(res):0} in, {play.Consumed.GetValueOrDefault(res)} out)");
		check(p.LowestStock >= 0, $"stock never went below zero (lowest {p.LowestStock})");

		// The max goal: from the same start, one building of every type to its top level (21 for belts, 11 otherwise),
		// which needs the late-game components. Peaceful, as a test of the economy and the upgrade path.
		var top = Peaceful(); top.SeedFromLayout(); top.SetTrees(grove);
		var tp = new Playthrough(top, -40, 41) { MaxGoal = true };
		for (int s = 0; s < 12 * 3600 && !tp.MaxDone; s++) { top.Advance(ColonySim.TicksPerSecond); tp.Tick(); }
		var missing = new List<string>(); foreach (var k in ColonySim.Kinds.Keys) if (!tp.Maxed.Contains(k)) missing.Add(k);
		Console.WriteLine($"     max goal: {tp.Maxed.Count}/{ColonySim.Kinds.Count} types at max after {top.Time / 60:0} min (missing {string.Join(",", missing)}); lowest stock {tp.LowestStock}");
		foreach (var line in tp.Log) if (line.Contains("at max") || line.Contains("running") || line.Contains("no room") || line.Contains("line part")) Console.WriteLine("       " + line);
		Console.WriteLine($"       stock: {string.Join(" ", ColonySim.Stored.Select(s => s + ":" + top.Stock[s]))} capacity {top.Capacity}");
		foreach (var kind in ColonySim.Kinds.Keys) if (kind != "beacon") check(tp.Maxed.Contains(kind), $"{kind} reached max level ({ColonySim.Kinds[kind].MaxLevel})");
		check(tp.LowestStock >= 0, "no resource went below zero on the way to max");
		// Owner: twelve hours was far too long; the scripted player builds more lines (and pauses what is overstocked).
		check(tp.LinesBuilt >= 12, $"the scripted player built extra production lines ({tp.LinesBuilt})");
		check(tp.MaxDone && top.Time < 120 * 60, $"every type at max within two hours of play ({top.Time / 60:0} min)");
		// Playable with swarms: the scripted player, attacked from the second minute, survives the first ten swarms.
		var real = new ColonySim(); real.SeedFromLayout(); real.SetTrees(grove);
		// (Playing to win: the plain build-everything player held only by repairing mid-fight, which repair now forbids.)
		var rp = new Playthrough(real, -40, 41) { Survive = true };
		rp.Play(ColonySim.PrepSeconds + 10 * (real.Rule.Interval + 150)); // the clock waits while a swarm is on the island
		Console.WriteLine("     with swarms " + rp.Report());
		check(!real.Lost && real.Wave >= 10, $"the scripted player survives ten swarms (swarm {real.Wave}, lost {real.Lost}, {real.Buildings.Count} buildings)");
		rp.Play(16 * real.Rule.Interval + 300); // more swarms, reported (balance information, not a pass condition)
		Console.WriteLine($"     hero colony: swarm {real.Wave}, threat {real.Threat:0.0}, lost {real.Lost}, {real.Buildings.Count} buildings, {real.Time:0} s");
		// Playing to win (owner, 29 Nov 2026, after watching the bot lose at swarm 14: "why is no proper production built to
		// get more defence"): fortifying each swarm's approach, sawmills at the groves for wood, gear lines for ammunition.
		// Groves scattered over the island as in the game (kept off the deposits and the building ground).
		var forest = new List<(float, float)>(grove); var rnd = new Random(5);
		for (int gi = 0; gi < 25; gi++)
		{
			float ga = (float)(rnd.NextDouble() * Math.PI * 2), gr = 30 + (float)rnd.NextDouble() * 140, cx = MathF.Cos(ga) * gr, cz = MathF.Sin(ga) * gr;
			if (IslandShape.Height(cx, cz) < .35f) continue;
			for (int i = 0; i < 44; i++)
			{
				float tx = cx + (float)(rnd.NextDouble() * 12 - 6), tz = cz + (float)(rnd.NextDouble() * 12 - 6);
				bool reserved = MathF.Sqrt(tx * tx + tz * tz) < 26 || (tx > 28 && tx < 82 && MathF.Abs(tz + 18) < 8) || (tx > -64 && tx < 50 && tz > 20 && tz < 100)
					|| (MathF.Abs(tx - IslandShape.CoalX) < 14 && MathF.Abs(tz - IslandShape.CoalZ) < 14) || (MathF.Abs(tx - IslandShape.OreX) < 20 && MathF.Abs(tz - IslandShape.OreZ) < 20)
					|| (MathF.Abs(tx - IslandShape.CopperX) < 20 && MathF.Abs(tz - IslandShape.CopperZ) < 20);
				if (!reserved) forest.Add((tx, tz));
			}
		}
		// A hand-play snapshot (IRONHAVEN_SNAPSHOT=path, IRONHAVEN_HOURS=h): the scripted player's Normal game after h hours,
		// saved for loading in the game, so a person can test the mid and late game without playing hours first.
		if (Environment.GetEnvironmentVariable("IRONHAVEN_SNAPSHOT") is { Length: > 0 } snapPath)
		{
			var snap = new ColonySim(); snap.StartNew(ColonySim.Difficulty.Normal); snap.SetTrees(forest);
			new Playthrough(snap, -40, 41) { Survive = true }.Play(float.Parse(Environment.GetEnvironmentVariable("IRONHAVEN_HOURS") ?? "1", System.Globalization.CultureInfo.InvariantCulture) * 3600);
			System.IO.File.WriteAllText(snapPath, snap.Save()); Console.WriteLine($"     snapshot: {snap.Time / 3600:0.0} h, swarm {snap.Wave}, {snap.Buildings.Count} buildings, researched {snap.Researched.Count}");
			return;
		}
		// A new game (owner, 1 Dec 2026: "why do you start with a whole area built and upgraded? no difficulty selector?"):
		// the lighthouse, a little stock and the difficulty's sentries; nothing else is built.
		foreach (var (level, rules) in ColonySim.Difficulties)
		{
			var fresh = new ColonySim(); fresh.StartNew(level);
			check(fresh.Buildings.Count == 1 + rules.Sentries && fresh.Buildings.Exists(b => b.Kind.Role == ColonySim.Role.Hq) && fresh.Stock["wood"] == rules.Wood && fresh.Stock["plate"] == rules.Plate && fresh.Countdown == rules.Prep,
				$"{rules.Name}: a new game is the lighthouse, {rules.Sentries} sentries and {rules.Wood} wood / {rules.Plate} plates, {rules.Prep:0} s before the first swarm");
		}
		// First steps on a new game: nothing done; the opening of the scripted player meets the first five within 8 minutes.
		var guide = new ColonySim(); guide.StartNew(ColonySim.Difficulty.Normal);
		check(Objectives.Progress(guide) == (0, 0), "a new game starts at the first goal (Cut wood)");
		// A met goal stays met, also across a save (hand test 2 Dec 2026: the smelter goal flickered between cycles).
		var latch = new ColonySim(); latch.StartNew(ColonySim.Difficulty.Normal); latch.SetTrees(grove);
		latch.Build("sawmill", -44, 37, 0); var before = Objectives.Progress(latch);
		latch.Demolish(latch.Buildings.Find(b => b.Kind.Id == "sawmill").Id);
		var relatch = new ColonySim(); relatch.Load(latch.Save());
		check(before.done == 1 && Objectives.Progress(latch).done == 1 && Objectives.Progress(relatch).done == 1, "a met goal stays met when its building goes, and after a save");
		// Tutorial (owner, 2 Dec 2026): every step but the last explains why, and the opening order is sawmill, then drill.
		check(Objectives.Goals.GetRange(0, Objectives.Goals.Count - 1).TrueForAll(g => !string.IsNullOrEmpty(g.Why) && g.Tab != null), "every tutorial step says why and which tab to open");
		check(Objectives.Goals[0].Card == "sawmill" && Objectives.Goals[1].Card == "drill", "the tutorial starts with a sawmill, then an iron drill");
		// Harbour goals (beta plan Phase 0): after the first steps, concrete mid-game goals instead of one vague line; the
		// tutorial ends after the first swarm, every highlighted card is a real building, and the last goal is the campaign.
		check(Objectives.Goals[Objectives.FirstSteps - 1].Title == "Hold the first swarm" && Objectives.Goals[Objectives.FirstSteps].Title == "Raise storage", "the first steps end with the first swarm; the harbour goals start with storage");
		check(Objectives.Goals.Count - Objectives.FirstSteps >= 7, $"there are at least 7 harbour goals ({Objectives.Goals.Count - Objectives.FirstSteps})");
		check(Objectives.Goals.TrueForAll(g => g.Card == null || ColonySim.Kinds.ContainsKey(g.Card)), "every goal's highlighted card is a building in the game");
		var full = new ColonySim(); full.StartNew(ColonySim.Difficulty.Normal); full.Build("warehouse", 20, 20, 0);
		check(Objectives.Goals[Objectives.FirstSteps].Done(full) && !Objectives.Goals[^1].Done(full), "a warehouse meets Raise storage; only a victory meets the last goal");
		// Locked cards (beta plan Phase 0): a card priced in a material the colony never had says what makes it; it unlocks
		// once that material has been in storage; the lock never changes what Build allows.
		var locks = new ColonySim(); locks.StartNew(ColonySim.Difficulty.Normal);
		var studies = new ColonySim(); studies.StartNew(ColonySim.Difficulty.Normal); ResearchChecks(check, studies);
		ContentChecks(check);
		TrainingChecks(check);
		locks.ResearchRules = false; // the material hint on its own (research is checked above)
		check(locks.Locked("coalMine") == "Make steel first (Steel foundry, Z → 7)" && locks.Locked("pulseTurret") != null && locks.Locked("drill") == null && locks.Locked("gunTurret") == null,
			$"a new game locks steel-priced cards and names the foundry ({locks.Locked("coalMine")}); starting materials are open");
		locks.Stock["steel"] = 1; check(locks.Locked("coalMine") == null, "a card unlocks once its material has been in storage");
		locks.Stock["steel"] = 0; check(locks.Locked("coalMine") == null, "and stays unlocked after it is spent");
		var woods = new ColonySim(); woods.StartNew(ColonySim.Difficulty.Normal); woods.SetTrees(grove);
		var spot = woods.SawmillSpot(-40, 30);
		check(spot is { } sp && woods.Blocker("sawmill", sp.x, sp.z) == null && woods.TreesNear(sp.x, sp.z) >= 4, $"the tutorial finds a free sawmill spot with 4+ trees in reach ({spot})");
		check(woods.SawmillSpot(60, -60, 10) == null, "no spot is offered where no trees grow");
		var drillAt = woods.DrillSpot(0, 0);
		check(drillAt is { } da && woods.Build("drill", da.x, da.z, 0) == null && woods.Buildings.Find(b => b.Kind.Id == "drill").DepositTiles == 9, $"the tutorial's drill spot takes a drill with ore under all nine tiles ({drillAt})");
		var asmAt = woods.StorageSpot("assembler");
		if (asmAt is { } aa) woods.Build("assembler", aa.x, aa.z, aa.dir);
		var asm = woods.Buildings.Find(b => b.Kind.Id == "assembler");
		check(asm != null && woods.At(ColonySim.Edge(asm.X, asm.Z, asm.Size, asm.InDir).x, ColonySim.Edge(asm.X, asm.Z, asm.Size, asm.InDir).z)?.Kind.Role == ColonySim.Role.Hq,
			$"the tutorial's assembler spot puts its back on the lighthouse ({asmAt})");
		var gunAt = woods.GunSpot(); float gb = ColonySim.SideBearing[woods.SwarmSide];
		check(gunAt is { } gs && woods.Blocker("gunTurret", gs.x, gs.z) == null && gs.x * MathF.Cos(gb) + gs.z * MathF.Sin(gb) > 3,
			$"the tutorial's gun spot is free and lies toward where the swarm lands ({gunAt})");
		BeltRouteChecks(check); GroupUpgradeChecks(check); UndoChecks(check); OverlayChecks(check); WallRowChecks(check); BlueprintChecks(check); MoveChecks(check); PhaseAAcceptance(check); SaveSlotChecks(check); DiagnoseChecks(check);
		woods.Stock["plate"] = 300; int gearsBefore = woods.Stock["gear"];
		for (int s = 0; s < 30; s++) woods.Advance(ColonySim.TicksPerSecond);
		check(woods.Stock["gear"] > gearsBefore, $"an assembler fed from the lighthouse with nothing at its outlet puts gears into storage ({gearsBefore} → {woods.Stock["gear"]})");
		guide.SetTrees(grove); var gp =new Playthrough(guide, -40, 41) { Survive = true }; gp.Play(480);
		check(Objectives.Progress(guide).done >= 5, $"the opening meets the first goals in order: wood, ore, smelter, plates, gears ({Objectives.Progress(guide).done} met, next: {(Objectives.Progress(guide).index < 0 ? "none" : Objectives.Goals[Objectives.Progress(guide).index].Title)})");
		// Live minimap (beta plan Phase 0, 2 Dec 2026): the whole island fits, conversions round-trip, the landing marker
		// sits on the coast where ColonySim lands the swarm, and the camera jump finds the swarm's middle.
		var (u0, v0) = MapMath.ToMap(0, 0); var (bx, bz) = MapMath.ToWorld(.8f, .3f); var (bu, bv) = MapMath.ToMap(bx, bz);
		check(MathF.Abs(u0 - .5f) < 1e-5f && MathF.Abs(v0 - .5f) < 1e-5f && MathF.Abs(bu - .8f) < 1e-4f && MathF.Abs(bv - .3f) < 1e-4f, "minimap: the lighthouse is in the middle and map ↔ world conversions round-trip");
		bool islandFits = true;
		for (int ang = 0; ang < 64; ang++) { var (lx, lz) = MapMath.Landing(ang * MathF.Tau / 64); var (lu, lv) = MapMath.ToMap(lx, lz); if (lu < 0 || lu > 1 || lv < 0 || lv > 1) islandFits = false; }
		check(islandFits, "minimap: every coast a swarm can land on is inside the map");
		var landing = new ColonySim(); landing.StartNew(ColonySim.Difficulty.Normal); int side = landing.SwarmSide; landing.CallSwarm(); landing.Advance(1);
		var (mx, mz) = MapMath.Landing(ColonySim.SideBearing[side]); var centre = MapMath.Centre(landing.Hostiles.ConvertAll(h => (h.X, h.Z)));
		check(centre is { } c0 && MathF.Sqrt((c0.x - mx) * (c0.x - mx) + (c0.z - mz) * (c0.z - mz)) < 25, $"minimap: the landing marker is where the swarm comes ashore (marker {mx:0},{mz:0}, swarm {centre})");
		check(MapMath.Centre(new List<(float, float)>()) == null, "the swarm jump has nothing to find when no hostiles are on the island");
		// Sound (beta plan Phase 0): every effect renders, is audible, never clips, is short (the horn is the longest) and
		// ends in silence; the PCM is 16-bit; world sounds fade with distance from the camera and stop beyond it.
		foreach (var name in SoundSynth.Names)
		{
			var s = SoundSynth.Render(name); float peak = 0; bool finite = true;
			foreach (var v in s) { peak = MathF.Max(peak, MathF.Abs(v)); if (!float.IsFinite(v)) finite = false; }
			check(finite && s.Length > SoundSynth.Rate / 50 && s.Length <= SoundSynth.Rate * 2.5f && peak > .15f && peak <= .9001f && MathF.Abs(s[^1]) < 1e-3f && SoundSynth.Pcm16(s).Length == s.Length * 2,
				$"sound '{name}': {s.Length / (float)SoundSynth.Rate:0.00} s, peak {peak:0.00}, ends silent");
		}
		check(SoundSynth.Falloff(0, 0, 20) == 1 && SoundSynth.Falloff(10, 0, 20) < 1 && SoundSynth.Falloff(60, 0, 20) == 0, "a fight far from the camera is silent; one in view is heard, louder nearer the focus");
		// Owner backlog (1 Dec 2026): Veteran keeps at least Standard's preparation time; the next swarm's clock runs only
		// once the last swarm is beaten; the first Abyss Walkers are milder.
		check(ColonySim.Difficulties[ColonySim.Difficulty.Hard].Prep >= ColonySim.Difficulties[ColonySim.Difficulty.Normal].Prep, "Veteran has at least Standard's preparation time");
		var clock = new ColonySim(); clock.StartNew(ColonySim.Difficulty.Normal); clock.CallSwarm(); clock.Advance(1);
		float during = clock.Countdown; clock.Advance(60 * 5);
		check(clock.Hostiles.Count == 0 || clock.Countdown == during, $"the next swarm's clock waits while hostiles are on the island ({during:0} → {clock.Countdown:0})");
		clock.Hostiles.Clear(); clock.Advance(60); check(clock.Countdown < during, "and runs again once they are gone");
		var hardSave = new ColonySim(); hardSave.StartNew(ColonySim.Difficulty.Hard); var hardLoaded = new ColonySim(); hardLoaded.Load(hardSave.Save());
		check(hardLoaded.Level == ColonySim.Difficulty.Hard, "the difficulty is saved with the game");
		// The scripted player plays a new game to win, building everything from nothing: Easy and Normal must be won; Hard
		// is reported (balance information: the bot is no expert).
		foreach (var level in new[] { ColonySim.Difficulty.Easy, ColonySim.Difficulty.Normal, ColonySim.Difficulty.Hard })
		{
			if (Environment.GetEnvironmentVariable("IRONHAVEN_CAMPAIGN") is { Length: > 0 } only && only != level.ToString()) continue; // a pacing run of one level
			var win = new ColonySim(); win.StartNew(level); win.SetTrees(forest);
			var wp = new Playthrough(win, -40, 41) { Survive = true };
			wp.Play(CampaignHours * 3600); // the campaign: research the tree, build and raise the Great Beacon
			var hq = win.Buildings.Find(b => b.Kind.Role == ColonySim.Role.Hq);
			foreach (var m in wp.Milestones) Console.WriteLine($"       {level} {m}");
			Console.WriteLine($"     {level} from a new game: {win.Time / 3600:0.0} h, swarm {win.Wave}, threat {win.Threat:0.0}, won {win.Won}, {wp.TurretsBuilt} turrets, {wp.WallsBuilt} barricades, {wp.LinesBuilt} lines, plan {wp.Next}/{wp.Steps.Count}{(wp.Next < wp.Steps.Count ? $" (next {wp.Steps[wp.Next].Kind} at {wp.Steps[wp.Next].X},{wp.Steps[wp.Next].Z}: {win.Blocker(wp.Steps[wp.Next].Kind, wp.Steps[wp.Next].X, wp.Steps[wp.Next].Z) ?? "free"}; {win.Locked(wp.Steps[wp.Next].Kind) ?? "researched"})" : "")}, lighthouse {hq?.Hp ?? 0:0} HP, {win.Time:0} s");
			foreach (var line in wp.Log) if (line.Contains("cannot build") || line.Contains("line part")) Console.WriteLine("       " + line);
			foreach (var wk in new[] { "kiln", "rivetPress", "shellWorks", "crusher" }) if (win.Buildings.Find(b => b.Kind.Id == wk) is { } wb) Console.WriteLine($"       {wk} at {wb.X},{wb.Z}: paused {wb.Paused}, {win.Diagnose(wb) ?? "working"}, made {win.Produced.GetValueOrDefault(wb.Kind.Recipes[0].Output)}");
			if (level == ColonySim.Difficulty.Normal)
			{
				// First steps: every goal is met by a won game (the player sees them complete in order).
				check(Objectives.Progress(win).done == Objectives.Goals.Count, $"every first-steps goal is met in a won game ({Objectives.Progress(win).done}/{Objectives.Goals.Count})");
			}
			if (level == ColonySim.Difficulty.Hard) continue;
			check(win.Won, $"{level}: the scripted player wins a new game: it researches the tree and raises the Great Beacon ({win.Time / 3600:0.0} h, swarm {win.Wave}, lost {win.Lost})");
			check(wp.Next == wp.Steps.Count && wp.TurretsBuilt >= 20 && wp.LinesBuilt >= 6, $"{level}: it built its whole plan, the defence and the production behind it ({wp.TurretsBuilt} turrets, {wp.LinesBuilt} lines)");
		}
		// Save and load (owner: every menu button must work): a colony mid-swarm comes back the same.
		var saved = new ColonySim(); saved.SeedFromLayout(); saved.Advance(60 * 30); saved.CallSwarm(); saved.Advance(60 * 5);
		string json = null;
		try { json = saved.Save(); } catch (Exception e) { Console.WriteLine("     save threw " + e.GetType().Name + ": " + e.Message); }
		check(json != null, "a colony can be saved");
		if (json != null)
		{
			var loaded = new ColonySim(); loaded.Load(json);
			bool sameStock = true; foreach (var s in ColonySim.Stored) if (loaded.Stock[s] != saved.Stock[s]) sameStock = false;
			check(loaded.Tick == saved.Tick && loaded.Wave == saved.Wave && loaded.Buildings.Count == saved.Buildings.Count && loaded.Hostiles.Count == saved.Hostiles.Count && sameStock,
				$"loading restores time, swarm, buildings, hostiles and stock ({loaded.Buildings.Count}/{saved.Buildings.Count} buildings, {loaded.Hostiles.Count}/{saved.Hostiles.Count} hostiles)");
			int cargo0 = 0, cargo1 = 0; foreach (var b in saved.Buildings) cargo0 += b.Cargo.Count; foreach (var b in loaded.Buildings) cargo1 += b.Cargo.Count;
			check(cargo0 == cargo1 && cargo0 > 0, $"belt cargo is saved ({cargo1}/{cargo0})");
			loaded.Advance(60 * 10); check(!loaded.Lost, "a loaded colony keeps running");
		}
		var aim = new ColonySim(); aim.SeedFromLayout(); aim.AimBeam(0, 20); aim.Advance(1);
		check(!aim.BeamAuto && MathF.Abs(aim.BeamHeading - MathF.PI / 2) < 1e-4f, "Aim light holds the beam where it was aimed");
		aim.SetAutoBeam(true); aim.Advance(1); check(aim.BeamAuto, "Auto light hands the beam back to the swarm side");
		// Swarms: they land, walk in, are shot, are slowed by light, and the lighthouse can fall.
		var war = new ColonySim(); war.SeedFromLayout(); war.CallSwarm(); war.Advance(1);
		check(war.Wave == 1 && war.Hostiles.Count == ColonySim.SwarmSize(1), $"a called swarm lands ({war.Hostiles.Count} hostiles)");
		float x0 = war.Hostiles[0].X, z0 = war.Hostiles[0].Z; war.Advance(60);
		check(MathF.Abs(war.Hostiles[0].X - x0) + MathF.Abs(war.Hostiles[0].Z - z0) > .5f, "hostiles walk inland");
		war.Advance(60 * 100);
		check(war.Hostiles.Count < ColonySim.SwarmSize(1) && !war.Lost, $"the sentries kill the first swarm's hostiles ({war.Hostiles.Count} left after 100 s)");
		// Combat events for damage numbers, flinches and deaths (owner: "no damage numbers or anything combat related").
		check(war.Events.Exists(e => e.Kind == ColonySim.Combat.HostileHit && e.Amount > 0) && war.Events.Exists(e => e.Kind == ColonySim.Combat.HostileDied),
			$"the simulation reports hits and deaths for the presentation ({war.Events.Count} events)");
		var bite = new ColonySim(); bite.SeedFromLayout(); bite.Countdown = float.MaxValue; var victim = bite.Buildings.Find(b => b.Kind.Id == "lamp");
		bite.Hostiles.Add(new ColonySim.Hostile { Id = 1, Species = "runner", X = victim.X + .5f, Z = victim.Z, Hp = 1e6f, MaxHp = 1e6f, Speed = 1, Damage = 10 });
		bite.Advance(60);
		check(bite.Events.Exists(e => e.Kind == ColonySim.Combat.BuildingHit && e.Id == victim.Id && e.Amount == 10), "a hostile's blow on a building is reported with its damage");
		check(war.Events.Count <= 2000, "with nobody taking them, the events stop at their cap");
		// Belt bridges (owner, 30 Nov 2026: large builds were too hard; overground look, underground rules).
		var span = Peaceful(); foreach (var s in ColonySim.Stored) span.Stock[s] = 500;
		span.Build("warehouse", 53, 40, 0);
		for (int x = 40; x <= 41; x++) span.Build("belt", x, 40, 0);
		span.Build("bridge", 42, 40, 0); var onRamp = span.Buildings[^1];
		span.Build("wall", 44, 40, 0);                                  // something in the way
		for (int z = 38; z <= 42; z++) span.Build("belt", 45, z, 1);   // a belt crossing underneath, running south
		span.Build("bridge", 46, 40, 0); var offRamp = span.Buildings[^1];
		for (int x = 47; x <= 51; x++) span.Build("belt", x, 40, 0);
		check(onRamp.Link == offRamp.Id && onRamp.Span == 4 && offRamp.OffRamp, $"a bridge pairs with the next bridge ahead facing the same way (span {onRamp.Span})");
		var cross = span.At(45, 38); cross.Cargo.Add(new ColonySim.Cargo { Item = "coal", Pos = .5f });
		int platesBefore = span.Stock["plate"];
		span.At(40, 40).Cargo.Add(new ColonySim.Cargo { Item = "plate", Pos = .5f });
		span.Advance(60 * 4);
		check(span.Stock["plate"] == platesBefore + 1, "an item crosses the bridge over a wall and a belt and reaches the warehouse");
		bool coalStayed = false; foreach (var z in new[] { 39, 40, 41, 42 }) if (span.At(45, z).Cargo.Exists(c => c.Item == "coal")) coalStayed = true;
		check(coalStayed, "the belt underneath keeps its own cargo and direction");
		var far = Peaceful(); foreach (var s in ColonySim.Stored) far.Stock[s] = 500;
		far.Build("bridge", 40, 40, 0); var a = far.Buildings[^1]; far.Build("bridge", 46, 40, 0);
		check(a.Link == 0, "a bridge beyond reach (6 tiles at level 1, reach 4) stays an ordinary belt");
		for (int i = 0; i < 8; i++) far.Upgrade(a.Id);
		check(a.Level == 9 && ColonySim.BridgeReach(a) == 6 && a.Link != 0, $"upgrading lengthens the reach (level {a.Level}, reach {ColonySim.BridgeReach(a)})");
		span.Demolish(offRamp.Id);
		check(onRamp.Link == 0 && onRamp.Span == 1, "removing the off-ramp unpairs the on-ramp");
		var saveBridge = Peaceful(); foreach (var s in ColonySim.Stored) saveBridge.Stock[s] = 500;
		saveBridge.Build("bridge", 40, 40, 0); saveBridge.Build("bridge", 43, 40, 0);
		var reloaded = new ColonySim(); reloaded.Load(saveBridge.Save());
		var reOn = reloaded.Buildings.Find(o => o.Kind.Id == "bridge" && o.X == 40);
		check(reOn != null && reOn.Link != 0 && reOn.Span == 3, "bridge pairs come back after save and load");
		// Repair waits until the building has taken no damage for 3 s (owner, 29 Nov 2026).
		foreach (var s in ColonySim.Stored) bite.Stock[s] = 100;
		float hurtHp = victim.Hp;
		check(bite.Repair(victim.Id) == "Under attack: repair 3 s after the last hit" && victim.Hp == hurtHp && bite.Stock["wood"] == 100, "a building under attack cannot be repaired, and nothing is paid");
		bite.Hostiles.Clear(); bite.Advance(60 * 2);
		check(bite.Repair(victim.Id) != null, "still not 2 s after the last hit");
		bite.Advance(70);
		check(bite.Repair(victim.Id) == null && victim.Hp > hurtHp, "3 s after the last hit it can be repaired");
		var lamp = new ColonySim(); lamp.SeedFromLayout(); lamp.Advance(1);
		var l = lamp.Buildings.Find(b => b.Kind.Id == "lamp");
		check(lamp.Lit(l.X + 2, l.Z) && !lamp.Lit(l.X + 40, l.Z + 40), "a powered lamp lights its radius, not beyond");
		var doomed = new ColonySim(); doomed.SeedFromLayout();
		doomed.Buildings.Find(b => b.Kind.Id == "lighthouse").Hp = 0; doomed.Advance(1);
		check(doomed.Lost, "the colony falls with the lighthouse");
		var gun = new ColonySim(); foreach (var s in ColonySim.Stored) gun.Stock[s] = 100;
		gun.Build("lighthouse", 0, 0, 0, free: true); gun.Build("gunTurret", 30, 30, 0); var g = gun.Buildings[^1]; gun.Stock["gear"] = 1; gun.Countdown = float.MaxValue;
		gun.Hostiles.Add(new ColonySim.Hostile { Id = 1, X = 33, Z = 30, Hp = 10000, MaxHp = 10000, Speed = 0, Damage = 0 });
		gun.Advance(60 * 30);
		check(gun.Stock["gear"] == 0 && g.Shots == 0 && MathF.Abs(gun.Hostiles[0].Hp - (10000 - 16 * 28)) < .01f, $"a gun turret fires 16 shots per gear and stops when gears run out, never below zero (hp {gun.Hostiles[0].Hp})");
	}

	static ColonySim Peaceful() { var s = new ColonySim(); s.Countdown = float.MaxValue; return s; }
}
