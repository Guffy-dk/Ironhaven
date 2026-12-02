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

	public record BeltPlan(List<Step> Tiles, string Error, (int x, int z)? Bad, int Wood);

	// What a drag would build. Tiles under a building or an existing belt at the start are skipped (a drag may begin on the
	// machine or belt it leaves); the route ends where it first meets a building or a belt after that, its last tile
	// pointing in, so ends join. No existing belt is ever turned. Anything else in the way rejects the whole route.
	public static BeltPlan PlanBelt(ColonySim s, (int x, int z) from, (int x, int z) to, bool zFirst, int singleDir)
	{
		var route = Route(from, to, zFirst, singleDir);
		var tiles = new List<Step>();
		foreach (var t in route)
		{
			if (s.At(t.X, t.Z) is { } there)
			{
				if (tiles.Count == 0) continue; // still leaving the start
				var prev = tiles[^1];
				if (Takes(there, prev.X, prev.Z)) break; // joined what it reached
				return new BeltPlan(tiles, there.Kind.Role == ColonySim.Role.Machine ? $"That is not the {there.Kind.Name.ToLowerInvariant()}'s input side" : $"Blocked by the {there.Kind.Name.ToLowerInvariant()}", (t.X, t.Z), 0);
			}
			if (s.Blocker("belt", t.X, t.Z) is string why) return new BeltPlan(tiles, why, (t.X, t.Z), 0);
			tiles.Add(t);
		}
		if (tiles.Count == 0) return new BeltPlan(tiles, "Nothing to build here", null, 0);
		int wood = 0; foreach (var (item, n) in ColonySim.Kinds["belt"].Cost) if (item == "wood") wood += n * tiles.Count;
		if (s.Stock.GetValueOrDefault("wood") < wood) return new BeltPlan(tiles, $"Need {wood - s.Stock["wood"]} more wood for {tiles.Count} belts", null, wood);
		return new BeltPlan(tiles, null, null, wood);
	}

	// Whether a belt on (x, z) pointing at `b` hands it items: belts, splitters and storage from any side, a machine at its
	// input side only.
	static bool Takes(ColonySim.Building b, int x, int z)
	{
		switch (b.Kind.Role)
		{
			case ColonySim.Role.Belt or ColonySim.Role.Splitter or ColonySim.Role.Hq or ColonySim.Role.Storage: return true;
			case ColonySim.Role.Machine: return b.InDir >= 0 && ColonySim.Edge(b.X, b.Z, b.Size, b.InDir) == (x, z);
			default: return false;
		}
	}

	// Builds a plan whole, or nothing (the plan was checked against the same colony a moment ago).
	public static string BuildBelt(ColonySim s, BeltPlan plan)
	{
		if (plan.Error != null) return plan.Error;
		foreach (var t in plan.Tiles) if (s.Blocker("belt", t.X, t.Z) is string why) return why;
		foreach (var t in plan.Tiles) s.Build("belt", t.X, t.Z, t.Dir);
		return null;
	}
}
