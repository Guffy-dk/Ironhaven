using System;
using System.Collections.Generic;

namespace Ironhaven;

// Building tools of beta plan Phase A, as pure C# so they are tested headless (godot/tests/SimChecks.cs).
// A2, belt routes (hand test 2 Dec 2026: every belt into storage took two straight drags and a guess at the corner):
// a drag lays an L-shaped route, previewed tile by tile, checked whole and built all or nothing.
public static class BuildTools
{
	public readonly record struct Step(int X, int Z, int Dir);

	// The L from `from` to `to`: along x first (or z first when `zFirst`), each tile facing the next, the corner facing the
	// second leg and the last tile carrying on the way it came. A single tile faces `singleDir`.
	public static List<Step> Route((int x, int z) from, (int x, int z) to, bool zFirst, int singleDir)
	{
		var cells = new List<(int x, int z)> { from };
		void Leg(int dx, int dz) { var (x, z) = cells[^1]; int n = Math.Abs(dx + dz), sx = Math.Sign(dx), sz = Math.Sign(dz); for (int i = 1; i <= n; i++) cells.Add((x + sx * i, z + sz * i)); }
		if (zFirst) { Leg(0, to.z - from.z); Leg(to.x - from.x, 0); } else { Leg(to.x - from.x, 0); Leg(0, to.z - from.z); }
		var route = new List<Step>();
		for (int i = 0; i < cells.Count; i++)
		{
			int dir = cells.Count == 1 ? singleDir
				: i + 1 < cells.Count ? ColonySim.DirOf(cells[i + 1].x - cells[i].x, cells[i + 1].z - cells[i].z)
				: route[^1].Dir;
			route.Add(new Step(cells[i].x, cells[i].z, dir));
		}
		return route;
	}

	public record BeltPlan(List<Step> Tiles, string Error, (int x, int z)? Bad, int Wood, string Kind = "belt", string Summary = null);

	// What a drag would build. Tiles under a building or an existing belt at the start are skipped (a drag may begin on the
	// machine or belt it leaves); the route ends where it first meets a building or a belt after that, its last tile
	// pointing in, so ends join. No existing belt is ever turned. Anything else in the way rejects the whole route.
	// The route joins by itself (beta test 3 Dec 2026: a drag beside the lighthouse ran its last leg along the wall and
	// pointed past it): the asked corner first, then the other corner, then the last tile turned into whatever beside it
	// takes items. The summary says where the end goes.
	public static BeltPlan PlanBelt(ColonySim s, (int x, int z) from, (int x, int z) to, bool zFirst, int singleDir)
	{
		from = StartAtOutlet(s, from);
		var asked = PlanLeg(s, from, to, zFirst, singleDir, out var into);
		if (asked.Error != null || into != null || from == to) return Finish(s, asked, into);
		var other = PlanLeg(s, from, to, !zFirst, singleDir, out var otherInto);
		if (other.Error == null && otherInto != null) return Finish(s, other, otherInto);
		var last = asked.Tiles[^1];
		for (int d = 0; d < 4; d++)
		{
			if (asked.Tiles.Count > 1 && d == (last.Dir + 2) % 4) continue; // never back into the belt behind it
			var (dx, dz) = ColonySim.Dirs[d];
			if (s.At(last.X + dx, last.Z + dz) is { } beside && beside.Kind.Role != ColonySim.Role.Belt && Takes(beside, last.X, last.Z))
			{
				asked.Tiles[^1] = last with { Dir = d };
				return Finish(s, asked, beside);
			}
		}
		return Finish(s, asked, null);
	}

	// A belt begun up to two tiles off a machine's output arrow (or on the machine itself) starts on the outlet instead: one row
	// off, the belt ran past the smelter and the smelter sat "Output full" (hand play 3 Dec 2026).
	public static (int x, int z) StartAtOutlet(ColonySim s, (int x, int z) from)
	{
		if (s.At(from.x, from.z) is { Kind.Role: ColonySim.Role.Belt }) return from;
		if (s.At(from.x, from.z) is { Kind.Role: ColonySim.Role.Machine or ColonySim.Role.Extractor } on && ColonySim.Edge(on.X, on.Z, on.Kind.Size, on.Dir) is var (ox, oz) && s.At(ox, oz) == null) return (ox, oz);
		if (s.At(from.x, from.z) != null) return from;
		(int x, int z) best = from; int bestD = int.MaxValue;
		for (int dx = -4; dx <= 4; dx++) for (int dz = -4; dz <= 4; dz++)
			if (s.At(from.x + dx, from.z + dz) is { Kind.Role: ColonySim.Role.Machine or ColonySim.Role.Extractor } m && ColonySim.Edge(m.X, m.Z, m.Kind.Size, m.Dir) is var (ex, ez)
				&& Math.Abs(ex - from.x) <= 2 && Math.Abs(ez - from.z) <= 2 && s.At(ex, ez) == null && Math.Abs(ex - from.x) + Math.Abs(ez - from.z) is var d && d < bestD)
			{ best = (ex, ez); bestD = d; }
		return best;
	}

	static BeltPlan PlanLeg(ColonySim s, (int x, int z) from, (int x, int z) to, bool zFirst, int singleDir, out ColonySim.Building into)
	{
		into = null;
		var route = Route(from, to, zFirst, singleDir);
		var tiles = new List<Step>();
		foreach (var t in route)
		{
			if (s.At(t.X, t.Z) is { } there)
			{
				if (tiles.Count == 0) continue; // still leaving the start
				var prev = tiles[^1];
				if (Takes(there, prev.X, prev.Z)) { into = there; break; } // joined what it reached
				return new BeltPlan(tiles, there.Kind.Role == ColonySim.Role.Machine ? $"That is not the {there.Kind.Name.ToLowerInvariant()}'s input side" : $"Blocked by the {there.Kind.Name.ToLowerInvariant()}", (t.X, t.Z), 0);
			}
			if (s.Blocker("belt", t.X, t.Z) is string why) return new BeltPlan(tiles, why, (t.X, t.Z), 0);
			tiles.Add(t);
		}
		if (tiles.Count == 0) return new BeltPlan(tiles, "Nothing to build here", null, 0);
		if (into == null)
		{
			var end = tiles[^1]; var (ax, az) = ColonySim.Dirs[end.Dir];
			if (s.At(end.X + ax, end.Z + az) is { } ahead && Takes(ahead, end.X, end.Z)) into = ahead;
		}
		return new BeltPlan(tiles, null, null, 0);
	}

	static BeltPlan Finish(ColonySim s, BeltPlan plan, ColonySim.Building into)
	{
		if (plan.Error != null) return plan;
		var tiles = plan.Tiles;
		int wood = 0; foreach (var (item, n) in ColonySim.Kinds["belt"].Cost) if (item == "wood") wood += n * tiles.Count;
		if (s.Stock.GetValueOrDefault("wood") < wood) return new BeltPlan(tiles, $"Need {wood - s.Stock["wood"]} more wood for {tiles.Count} belt{(tiles.Count == 1 ? "" : "s")}", null, wood);
		string end = into == null ? "the end leads nowhere yet" : into.Kind.Role == ColonySim.Role.Belt ? "joins the belt" : $"ends in the {into.Kind.Name.ToLowerInvariant()}";
		return new BeltPlan(tiles, null, null, wood, "belt", $"{tiles.Count} belt{(tiles.Count == 1 ? "" : "s")} · {wood} wood · {end} · R puts the other leg first");
	}

	// Machines side by side hand items over without a belt (an outlet tile inside the next machine delivers into it), but
	// nothing said so while placing (beta test 3 Dec 2026: a smelter set against a drill looked unconnected). What a
	// building placed at (x, z) facing `dir` would take from a neighbour's outlet, or hand to the one at its own outlet.
	static IEnumerable<string> Products(ColonySim.Kind k)
	{
		if (ColonySim.IsSawmill(k)) yield return "wood";
		if (k.Deposit != null) yield return k.Deposit;
		if (k.Recipes != null) foreach (var r in k.Recipes) yield return r.Output;
	}
	static bool Wants(ColonySim.Kind k, string item) => k.Recipes != null && Array.Exists(k.Recipes, r => Array.Exists(r.Inputs, i => i.Item == item));
	static bool Feeds(ColonySim.Kind from, ColonySim.Kind to) { foreach (var p in Products(from)) if (Wants(to, p)) return true; return false; }

	public static bool DrawsFromStorage(ColonySim.Kind k) => k.Role == ColonySim.Role.Machine && k.Id != "researchOffice" && k.Recipes != null && Array.Exists(k.Recipes, r => Array.Exists(r.Inputs, i => Array.IndexOf(ColonySim.Stored, i.Item) >= 0));
	public static bool BackOnStorage(ColonySim s, ColonySim.Kind k, int x, int z, int dir) { var (ix, iz) = ColonySim.Edge(x, z, k.Size, (dir + 2) % 4); return s.At(ix, iz)?.Kind.Role is ColonySim.Role.Hq or ColonySim.Role.Storage; }

	// The nearest free spot up to two tiles away where a neighbour's outlet feeds this machine straight, or null when the
	// spot aimed at is blocked, already fed, or nothing feeds it nearby.
	public static (int x, int z)? OutletSnap(ColonySim s, string kind, int cx, int cz, float x, float z, int dir)
	{
		if (!ColonySim.Kinds.TryGetValue(kind, out var k) || k.Role != ColonySim.Role.Machine || s.Blocker(kind, cx, cz) != null) return null;
		static bool Fed(string note) => note?.Contains("Fed straight") ?? false;
		if (Fed(FeedNote(s, kind, cx, cz, dir))) return null;
		(int, int)? best = null; float bestD = float.MaxValue;
		for (int dx = -2; dx <= 2; dx++) for (int dz = -2; dz <= 2; dz++)
		{
			int tx = cx + dx, tz = cz + dz;
			if (s.Blocker(kind, tx, tz) != null || !Fed(FeedNote(s, kind, tx, tz, dir))) continue;
			float d = (tx - x) * (tx - x) + (tz - z) * (tz - z);
			if (d < bestD) { bestD = d; best = (tx, tz); }
		}
		return best;
	}

	public static string FeedNote(ColonySim s, string kind, int x, int z, int dir)
	{
		if (!ColonySim.Kinds.TryGetValue(kind, out var k) || k.Role is not (ColonySim.Role.Machine or ColonySim.Role.Extractor) || kind == "researchOffice") return null;
		var notes = new List<string>();
		var seen = new HashSet<int>();
		foreach (var (tx, tz) in ColonySim.Footprint(x, z, k.Size))
			foreach (var (dx, dz) in ColonySim.Dirs)
				if (s.At(tx + dx, tz + dz) is { Kind.Role: ColonySim.Role.Machine or ColonySim.Role.Extractor } n && seen.Add(n.Id)
					&& ColonySim.Edge(n.X, n.Z, n.Kind.Size, n.Dir) is var (ex, ez) && Math.Abs(ex - x) <= k.Size / 2 && Math.Abs(ez - z) <= k.Size / 2)
					notes.Add(Feeds(n.Kind, k) ? $"Fed straight from the {n.Kind.Name.ToLowerInvariant()}" : $"The {n.Kind.Name.ToLowerInvariant()}'s outlet is blocked by this");
		var (ox, oz) = ColonySim.Edge(x, z, k.Size, dir);
		if (s.At(ox, oz) is { } next && next.Kind.Role is ColonySim.Role.Machine && !seen.Contains(next.Id))
			notes.Add(Feeds(k, next.Kind) ? $"Hands its output straight to the {next.Kind.Name.ToLowerInvariant()}" : $"Its outlet is blocked by the {next.Kind.Name.ToLowerInvariant()}");
		return notes.Count == 0 ? null : string.Join("  ·  ", notes);
	}

	// A8, barricades in rows: the same L as a belt. Barricades already standing on it are kept (a row can be dragged
	// along or through an existing wall); anything else in the way, or a price the stock cannot cover, rejects the row.
	public static BeltPlan PlanWall(ColonySim s, (int x, int z) from, (int x, int z) to, bool zFirst)
	{
		var tiles = new List<Step>();
		foreach (var t in Route(from, to, zFirst, 0))
		{
			if (s.At(t.X, t.Z) is { } there)
			{
				if (there.Kind.Role == ColonySim.Role.Wall) continue;
				return new BeltPlan(tiles, $"Blocked by the {there.Kind.Name.ToLowerInvariant()}", (t.X, t.Z), 0, "wall");
			}
			if (s.Blocker("wall", t.X, t.Z) is string why) return new BeltPlan(tiles, why, (t.X, t.Z), 0, "wall");
			tiles.Add(t);
		}
		if (tiles.Count == 0) return new BeltPlan(tiles, "Already walled", null, 0, "wall");
		var cost = new List<(string Item, int Count)>(); var parts = new List<string>();
		foreach (var (item, n) in ColonySim.Kinds["wall"].Cost) { cost.Add((item, n * tiles.Count)); parts.Add($"{n * tiles.Count} {item}"); }
		if (s.Shortage(cost) is string missing) return new BeltPlan(tiles, $"{missing} for {tiles.Count} barricades", null, 0, "wall");
		return new BeltPlan(tiles, null, null, 0, "wall", $"{tiles.Count} barricades · {string.Join(" · ", parts)} · R puts the other leg first");
	}

	// Whether a belt on (x, z) pointing at `b` hands it items: belts, splitters and storage from any side, a machine at its
	// input side only.
	static bool Takes(ColonySim.Building b, int x, int z)
	{
		switch (b.Kind.Role)
		{
			case ColonySim.Role.Belt or ColonySim.Role.Splitter or ColonySim.Role.Hq or ColonySim.Role.Storage: return true;
			case ColonySim.Role.Machine: return b.Kind.Id != "researchOffice" && ColonySim.Edge(b.X, b.Z, b.Size, b.Dir) != (x, z); // any side but its outlet
			default: return false;
		}
	}

	// A5, group upgrade as one transaction: the price of raising every member below its top level by one, and the upgrade
	// itself, which happens for all of them or, with the exact shortfall named, for none.
	public static Dictionary<string, int> GroupUpgradeCost(IEnumerable<ColonySim.Building> members, out int count)
	{
		var total = new Dictionary<string, int>(); count = 0;
		foreach (var b in members)
		{
			if (b.Level >= b.Kind.MaxLevel) continue;
			count++;
			foreach (var (item, n) in ColonySim.UpgradeCost(b)) total[item] = total.GetValueOrDefault(item) + n;
		}
		return total;
	}

	public static string UpgradeGroup(ColonySim s, List<ColonySim.Building> members, out int upgraded)
	{
		upgraded = 0;
		var total = GroupUpgradeCost(members, out int count);
		if (count == 0) return "All at their top level";
		var cost = new List<(string Item, int Count)>(); foreach (var (item, n) in total) cost.Add((item, n));
		if (s.Shortage(cost) is string why) return $"{why} to upgrade all {count}";
		foreach (var b in members) if (b.Level < b.Kind.MaxLevel && s.Upgrade(b.Id) == null) upgraded++;
		return null;
	}

	// A7, placement overlays: what a building would reach from (x, z) at `level`. Turrets: their range and the longer range
	// on lit hostiles. Sawmills: the 5 tiles they cut. Lamps: their light. Bridges: the partner they would join.
	public record Reach(float Radius, float LitRadius, string Note, (int x, int z)? Partner);
	public static Reach ReachOf(ColonySim s, string kind, int x, int z, int dir, int level = 1)
	{
		if (!ColonySim.Kinds.TryGetValue(kind, out var k)) return null;
		var probe = new ColonySim.Building { Kind = k, X = x, Z = z, Dir = dir, Level = level };
		if (k.Role == ColonySim.Role.Turret && k.Weapon != null)
		{
			var w = ColonySim.WeaponAt(probe);
			return new Reach(w.Range, w.Range * 1.2f, $"Range {w.Range:0.#} tiles · {w.Range * 1.2f:0.#} on lit hostiles", null);
		}
		if (ColonySim.IsSawmill(k)) return new Reach(5, 0, null, null); // the tree count is already in the placement note
		if (k.Role == ColonySim.Role.Lamp) { float r = ColonySim.LampRadius(probe); return new Reach(r, 0, $"Lights {r:0.#} tiles: hostiles in it slow down", null); }
		if (k.Id == "bridge")
		{
			int reach = ColonySim.BridgeReach(probe); var (dx, dz) = ColonySim.Dirs[dir];
			// Ahead: the first bridge in line decides, as the simulation pairs them.
			for (int d = 2; d <= reach; d++)
				if (s.At(x + dx * d, z + dz * d) is { Kind.Id: "bridge" } ahead && ahead.X == x + dx * d && ahead.Z == z + dz * d)
				{
					if (ahead.Dir == dir && ahead.Link == 0 && !ahead.OffRamp) return new Reach(0, 0, $"Pairs with the bridge {d} tiles ahead", (ahead.X, ahead.Z));
					break;
				}
			// Behind: an unpaired on-ramp facing this way would end here.
			for (int d = 2; d <= 9; d++)
				if (s.At(x - dx * d, z - dz * d) is { Kind.Id: "bridge" } back && back.X == x - dx * d && back.Z == z - dz * d)
				{
					if (back.Dir == dir && back.Link == 0 && !back.OffRamp && d <= ColonySim.BridgeReach(back)) return new Reach(0, 0, $"Ends the bridge {d} tiles back", (back.X, back.Z));
					break;
				}
			return new Reach(0, 0, $"No partner within {reach} tiles: build a second bridge facing the same way", null);
		}
		return null;
	}

	// A3, copy and paste: a blueprint is the kinds, offsets, directions and pause state of a selection, never its stock,
	// cargo, ammunition or levels (a paste is level 1). Offsets are from the selection's centre tile.
	public readonly record struct Piece(string Kind, int Dx, int Dz, int Dir, bool Paused);
	public static List<Piece> Copy(ColonySim s, IEnumerable<int> ids)
	{
		var picked = new List<ColonySim.Building>();
		foreach (var id in ids) if (s.Find(id) is { } b && b.Kind.Role != ColonySim.Role.Hq) picked.Add(b);
		var bp = new List<Piece>(); if (picked.Count == 0) return bp;
		int x0 = int.MaxValue, x1 = int.MinValue, z0 = int.MaxValue, z1 = int.MinValue;
		foreach (var b in picked) { x0 = Math.Min(x0, b.X); x1 = Math.Max(x1, b.X); z0 = Math.Min(z0, b.Z); z1 = Math.Max(z1, b.Z); }
		int cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
		foreach (var b in picked) bp.Add(new Piece(b.Kind.Id, b.X - cx, b.Z - cz, b.Dir, b.Paused));
		return bp;
	}

	// A quarter turn clockwise (east → south), offsets and directions together.
	public static List<Piece> Turn(List<Piece> bp)
	{
		var turned = new List<Piece>();
		foreach (var p in bp) turned.Add(p with { Dx = -p.Dz, Dz = p.Dx, Dir = (p.Dir + 1) % 4 });
		return turned;
	}

	public record PastePlan(List<(Piece Piece, int X, int Z)> Pieces, List<(int x, int z)> Bad, string Error, string Summary);
	public static PastePlan PlanPaste(ColonySim s, List<Piece> bp, int x, int z)
	{
		var pieces = new List<(Piece, int, int)>(); var bad = new List<(int, int)>(); string first = null;
		var total = new Dictionary<string, int>();
		foreach (var p in bp)
		{
			int px = x + p.Dx, pz = z + p.Dz;
			pieces.Add((p, px, pz));
			if (s.Blocker(p.Kind, px, pz) is string why) { bad.Add((px, pz)); first ??= $"{ColonySim.Kinds[p.Kind].Name}: {why}"; }
			if (s.Locked(p.Kind) is string locked) { bad.Add((px, pz)); first ??= locked; }
			foreach (var (item, n) in ColonySim.Kinds[p.Kind].Cost) total[item] = total.GetValueOrDefault(item) + n;
		}
		var cost = new List<(string Item, int Count)>(); var parts = new List<string>();
		foreach (var (item, n) in total) { cost.Add((item, n)); parts.Add($"{n} {item}"); }
		string price = string.Join(" · ", parts);
		if (first != null) return new PastePlan(pieces, bad, $"{bad.Count} of {bp.Count} cannot stand here · {first}", price);
		if (s.Shortage(cost) is string missing) return new PastePlan(pieces, bad, $"{missing} for all {bp.Count}", price);
		return new PastePlan(pieces, bad, null, price);
	}

	// Places a planned paste whole or not at all; returns the ids placed (for undo) or the reason.
	public static string Paste(ColonySim s, PastePlan plan, out List<int> ids)
	{
		ids = new List<int>();
		if (plan.Error != null) return plan.Error;
		foreach (var (p, x, z) in plan.Pieces)
		{
			if (s.Build(p.Kind, x, z, p.Dir) is string why) return why; // cannot happen after a fresh plan
			var b = s.At(x, z); ids.Add(b.Id);
			if (p.Paused && !b.Paused) s.TogglePause(b.Id);
		}
		return null;
	}

	// A4, move: the selection lifted as pieces that remember their building, turned and set down like a blueprint.
	public static List<(int Id, Piece P)> Lift(ColonySim s, IEnumerable<int> ids)
	{
		var list = new List<int>(); foreach (var id in ids) if (s.Find(id) is { } b && b.Kind.Role != ColonySim.Role.Hq) list.Add(id);
		var bp = Copy(s, list); var lifted = new List<(int, Piece)>();
		for (int i = 0; i < list.Count; i++) lifted.Add((list[i], bp[i]));
		return lifted;
	}
	public static List<(int Id, Piece P)> Turn(List<(int Id, Piece P)> lifted)
	{
		var turned = Turn(lifted.ConvertAll(l => l.P)); var r = new List<(int, Piece)>();
		for (int i = 0; i < lifted.Count; i++) r.Add((lifted[i].Id, turned[i]));
		return r;
	}
	public static List<(ColonySim.Building B, int X, int Z, int Dir)> Moves(ColonySim s, List<(int Id, Piece P)> lifted, int x, int z)
	{
		var moves = new List<(ColonySim.Building, int, int, int)>();
		foreach (var (id, p) in lifted) if (s.Find(id) is { } b) moves.Add((b, x + p.Dx, z + p.Dz, p.Dir));
		return moves;
	}

	// A6, undo: each build action (one building, a belt route, later a paste) is remembered as the ids it placed; Ctrl+Z
	// takes the last one back with a full refund, as long as its pieces are still at level 1.
	public sealed class UndoLog
	{
		readonly List<List<int>> actions = new();
		public int Count => actions.Count;
		public void Record(List<int> ids) { if (ids.Count == 0) return; actions.Add(ids); if (actions.Count > 30) actions.RemoveAt(0); }
		public void Clear() => actions.Clear();
		public string Undo(ColonySim s, out int removed)
		{
			removed = 0;
			if (actions.Count == 0) return "Nothing to undo";
			var ids = actions[^1]; actions.RemoveAt(actions.Count - 1);
			int raised = 0;
			foreach (var id in ids)
			{
				if (s.Find(id) is not { } b) continue; // already gone
				if (b.Level > 1) { raised++; continue; }
				if (s.Demolish(id, undo: true)) removed++;
			}
			if (removed == 0) return raised > 0 ? "Upgraded since: dismantle it instead" : "Already gone";
			return null;
		}
	}

	// Builds a plan whole, or nothing (the plan was checked against the same colony a moment ago).
	public static string BuildBelt(ColonySim s, BeltPlan plan)
	{
		if (plan.Error != null) return plan.Error;
		foreach (var t in plan.Tiles) if (s.Blocker(plan.Kind, t.X, t.Z) is string why) return why;
		foreach (var t in plan.Tiles) s.Build(plan.Kind, t.X, t.Z, t.Dir);
		return null;
	}
	public static List<int> Ids(ColonySim s, BeltPlan plan)
	{
		var ids = new List<int>(); foreach (var t in plan.Tiles) if (s.At(t.X, t.Z) is { } b) ids.Add(b.Id);
		return ids;
	}
}
