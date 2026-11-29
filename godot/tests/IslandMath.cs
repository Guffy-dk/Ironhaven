using System;
using Ironhaven;
static class IslandMath
{
	static int failures;
	static void Check(bool ok, string what) { if (!ok) { failures++; Console.WriteLine("FAIL " + what); } else Console.WriteLine("ok   " + what); }
	static int Main()
	{
		Check(IslandShape.Height(0, 0) > 0.1f, "the lighthouse stands on dry land");
		float beyond = IslandShape.Radius * 1.4f;
		Check(IslandShape.Height(beyond, 0) < -1f && IslandShape.Height(0, -beyond) < -1f, "beyond the shore is sea");
		// Owner, 28 Nov 2026: ten times the first slice island's area, so large factories fit.
		int land = 0; for (float x = -IslandShape.Radius * 1.3f; x <= IslandShape.Radius * 1.3f; x += 2) for (float z = -IslandShape.Radius * 1.3f; z <= IslandShape.Radius * 1.3f; z += 2) if (IslandShape.Height(x, z) > 0) land += 4;
		float firstSlice = MathF.PI * 64 * 64;
		Check(land > firstSlice * 9 && land < firstSlice * 12, $"the island has about ten times the first slice's land ({land} tiles, {land / firstSlice:0.0}×)");
		float maxColony = 0; for (float x = -14; x <= 14; x++) for (float z = -14; z <= 14; z++) maxColony = MathF.Max(maxColony, MathF.Abs(IslandShape.Height(x, z) - IslandShape.Height(0, 0)));
		Check(maxColony < 0.4f, "the colony floor is nearly level for building");
		bool smooth = true; for (float x = -60; x < 60; x += .5f) if (MathF.Abs(IslandShape.Height(x + .5f, 10) - IslandShape.Height(x, 10)) > .8f) smooth = false;
		Check(smooth, "no cliffs between neighbouring samples");
		Check(IslandShape.Height(1.5f, 2.5f) == IslandShape.Height(1.5f, 2.5f), "deterministic");
		// Ore deposit blended into the terrain (owner, 25 Nov 2026: ore must read, and not look dull or painted on).
		Check(IslandShape.OreStain(IslandShape.OreX, IslandShape.OreZ) > 0.99f, "the iron field is fully stained at its centre");
		var drills = FactoryLayout.Machines.FindAll(m => m.Kind == "drill");
		Check(drills.Count == 6 && drills.TrueForAll(m => IslandShape.OreStain(m.X, m.Z) > 0.9f), "every drill in the slice stands on stained ore ground");
		Check(FactoryLayout.Machines.FindAll(m => m.Kind is "warehouse" or "lighthouse").TrueForAll(m => IslandShape.OreStain(m.X, m.Z) < 0.05f), "the lighthouse and warehouses stay off the stain");

		// Owner, 28 Nov 2026: machines must visibly hand material onto the belts, not stand far from them.
		foreach (var m in FactoryLayout.Machines.FindAll(m => m.OutX != 0 || m.OutZ != 0))
		{
			var (outX, outZ) = FactoryLayout.Edge(m, m.OutX, m.OutZ);
			Check(FactoryLayout.OnBelt(outX, outZ), $"{m.Kind} at {m.X},{m.Z} hands over onto a belt tile right outside its wall ({outX},{outZ})");
			string input = m.Kind == "assembler" ? "plate" : "ore";
			if (m.InX != 0 || m.InZ != 0) { var (ix, iz) = FactoryLayout.Edge(m, m.InX, m.InZ); Check(FactoryLayout.OnBelt(ix, iz, input), $"{m.Kind} at {m.X},{m.Z} takes {input} from the belt at its wall ({ix},{iz})"); }
		}
		foreach (var b in FactoryLayout.Belts)
		{
			int dx = Math.Sign(b.X1 - b.X0), dz = Math.Sign(b.Z1 - b.Z0), nx = b.X1 + dx, nz = b.Z1 + dz;
			bool fed = FactoryLayout.Machines.Exists(m => FactoryLayout.Occupies(m, nx, nz)) || FactoryLayout.OnBelt(nx, nz)
				|| FactoryLayout.Belts.Exists(o => o != b && (o.X0, o.Z0) == (b.X1, b.Z1)) // turns a corner into the next belt
				|| FactoryLayout.Machines.Exists(m => m.Kind == "smelter" && FactoryLayout.Edge(m, m.InX, m.InZ) == (b.X1, b.Z1));
			Check(fed, $"the {b.Item} belt ending at {b.X1},{b.Z1} runs into a receiver");
			foreach (var (tx, tz) in FactoryLayout.Tiles(b)) if (FactoryLayout.Machines.Exists(m => FactoryLayout.Occupies(m, tx, tz))) Check(false, $"belt tile {tx},{tz} is free of buildings");
		}
		// Owner, 29 Nov 2026: assemblers in the slice, readable apart from the other types; they take plates off a belt.
		var shops = FactoryLayout.Machines.FindAll(m => m.Kind == "assembler");
		Check(shops.Count == 3 && shops.TrueForAll(m => { var (ix, iz) = FactoryLayout.Edge(m, m.InX, m.InZ); return FactoryLayout.OnBelt(ix, iz, "plate"); }), "every assembler takes plates from the plate belt at its wall");
		Check(shops.Exists(m => m.Level <= 4) && shops.Exists(m => m.Level is > 4 and <= 8) && shops.Exists(m => m.Level > 8), "the assemblers show all three eras");
		var all = FactoryLayout.Machines; bool overlap = false;
		for (int a = 0; a < all.Count; a++) for (int c = a + 1; c < all.Count; c++)
			if (Math.Abs(all[a].X - all[c].X) * 2 < all[a].Size + all[c].Size && Math.Abs(all[a].Z - all[c].Z) * 2 < all[a].Size + all[c].Size) overlap = true;
		Check(!overlap, "no two buildings overlap");
		int partial = 0, ring = 0; float minS = 1, maxS = 0;
		for (int k = 0; k < 360; k++)
		{
			float a = k * MathF.PI / 180, x = IslandShape.OreX + MathF.Cos(a) * IslandShape.OreHalfX * 0.95f, z = IslandShape.OreZ + MathF.Sin(a) * IslandShape.OreHalfZ * 0.95f;
			float s = IslandShape.OreStain(x, z); ring++; if (s > 0.05f && s < 0.95f) partial++;
			minS = MathF.Min(minS, s); maxS = MathF.Max(maxS, s);
		}
		Check(partial > ring / 4, $"the deposit edge fades instead of a hard outline ({partial}/{ring} partial)");
		Check(maxS - minS > 0.4f, $"the edge is ragged, not a traced ellipse (range {minS:0.00}-{maxS:0.00})");
		// Game camera (owner, 28 Nov 2026: screenshots must be what the player sees, from the game's own camera).
		float tilt = CameraMath.TiltDegrees(CameraMath.DefaultZoom);
		Check(tilt > 42 && tilt < 50, $"default view keeps 0.22's framing, about 45° down ({tilt:0.0}°)");
		Check(CameraMath.TiltDegrees(CameraMath.MinZoom) < CameraMath.TiltDegrees(CameraMath.MaxZoom), "close up is flatter for depth, far out is steeper for overview");
		var (ox, oy, oz) = CameraMath.Offset(CameraMath.DefaultZoom);
		Check(ox == 0 && oy > 0 && oz > 0, "the camera sits south of its focus and looks north");
		float visible = 2 * CameraMath.Distance(14) * MathF.Tan(CameraMath.FovDegrees * MathF.PI / 360f);
		Check(MathF.Abs(visible - 28) < .01f, $"default zoom shows 28 tiles of height ({visible:0.00})");
		Check(CameraMath.PanRampFactor(0) == 1 && MathF.Abs(CameraMath.PanRampFactor(5) - 3) < 1e-4f, "held keys ramp pan speed from 1× to 3×");
		Check(MathF.Abs(CameraMath.PanTravel(1, 0, 28, false) / CameraMath.PanTravel(1, 0, 14, false) - 2) < 1e-4f, "pan speed scales with zoom, so it feels the same at every zoom");
		Check(CameraMath.WheelZoom(CameraMath.MinZoom, -5) == CameraMath.MinZoom && CameraMath.WheelZoom(CameraMath.MaxZoom, 5) == CameraMath.MaxZoom, "zoom stays within its limits");
		Check(MathF.Abs(CameraMath.WheelZoom(10, 1) / 10 - CameraMath.WheelZoom(40, 1) / 40) < 1e-5f, "a wheel notch scales zoom by the same factor everywhere");
		// Owner, 29 Nov 2026: light slows enemies (lighthouse beam and street lamps).
		Check(LightRules.InBeam(0, -40, 0, 0, 0, -1, 90, .25f) && !LightRules.InBeam(30, -40, 0, 0, 0, -1, 90, .25f) && !LightRules.InBeam(0, -95, 0, 0, 0, -1, 90, .25f), "the beam lights what is inside its cone and reach only");
		Check(LightRules.InLamp(3, 4, 0, 0) && !LightRules.InLamp(5, 5, 0, 0), "a street lamp lights a six-tile radius");
		float f = 1; for (int i = 0; i < 4; i++) f = LightRules.Ease(f, true, .05f);
		Check(f < 1 && f > LightRules.LitSpeed, $"speed eases down instead of snapping ({f:0.00} after 0.2 s)");
		for (int i = 0; i < 40; i++) f = LightRules.Ease(f, true, .05f);
		Check(MathF.Abs(f - LightRules.LitSpeed) < 1e-5f, "lit hostiles settle at the lit speed");
		for (int i = 0; i < 40; i++) f = LightRules.Ease(f, false, .05f);
		Check(f == 1, "speed recovers fully in darkness");
		// Owner, 29 Nov 2026: ore and its kind must be plain to see; hovering the field names it.
		var core = Deposits.At(IslandShape.OreX, IslandShape.OreZ);
		Check(core is { Item: "ore", Name: "Iron ore", Richness: "Rich", MinedBy: "Iron drill" }, "the deposit core reads as rich iron ore, mined with the iron drill");
		Check(Deposits.At(0, 0) == null && Deposits.At(20, 30) == null, "the colony floor and plain turf have no ore readout");
		bool graded = false; for (float x = IslandShape.OreX; x > IslandShape.OreX - 30; x -= .25f) if (Deposits.At(x, IslandShape.OreZ) is { Richness: "Thin" or "Medium" }) graded = true;
		Check(graded, "richness grades down toward the rim of the deposit");
		// Owner, 29 Nov 2026: a placement grid that shows exactly how far the ore goes.
		Check(Deposits.Tile(2.49f) == 2 && Deposits.Tile(2.51f) == 3 && Deposits.Tile(-.49f) == 0, "tiles centre on whole coordinates, edges on the halves");
		var d0 = FactoryLayout.Machines.Find(m => m.Kind == "drill");
		var onDrill = Deposits.Check("drill", d0.X, d0.Z);
		Check(!onDrill.Ok && onDrill.Blocked == "Blocked by a building", "a drill cannot be placed on another drill");
		var turf = Deposits.Check("drill", 40, 40);
		Check(turf.Blocked == null && turf.OreTiles == 0 && !turf.Ok, "an iron drill on plain turf has no ore and does not fit");
		Check(Deposits.Check("smelter", 40, 40).Ok, "a smelter fits on plain turf");
		Check(!Deposits.Check("copperDrill", IslandShape.OreX, IslandShape.OreZ - 14).Ok, "a copper drill finds no copper in the iron field");
		bool edgeFit = false;
		for (int x = -60; x < 0 && !edgeFit; x++) for (int z = -40; z < 20 && !edgeFit; z++) { var fit = Deposits.Check("drill", x, z); if (fit.Ok && fit.OreTiles > 0 && fit.OreTiles < 9) edgeFit = true; }
		Check(edgeFit, "at the deposit edge a drill counts only the tiles that are ore");
		bool agrees = true;
		for (int x = -60; x < 10; x++) for (int z = -40; z < 25; z++) if (Deposits.IsOreTile(x, z) != (Deposits.At(x, z) != null)) agrees = false;
		Check(agrees, "the hover readout and the grid use the same ore tiles");
		int oreTiles = 0; for (int x = -80; x < 30; x++) for (int z = -60; z < 40; z++) if (Deposits.IsOreTile(x, z)) oreTiles++;
		Check(oreTiles > 150 && oreTiles < 500, $"the iron field covers {oreTiles} tiles, the visibly iron ground, not a halo in the turf");
		MaxCost.Report();
		SimChecks.Run(Check);
		return failures == 0 ? 0 : 1;
	}
}
