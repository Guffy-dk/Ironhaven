using System;
using Ironhaven;
static class IslandMath
{
	static int failures;
	static void Check(bool ok, string what) { if (!ok) { failures++; Console.WriteLine("FAIL " + what); } else Console.WriteLine("ok   " + what); }
	static int Main()
	{
		Check(IslandShape.Height(0, 0) > 0.1f, "the lighthouse stands on dry land");
		Check(IslandShape.Height(90, 0) < -1f && IslandShape.Height(0, -90) < -1f, "beyond the shore is sea");
		float maxColony = 0; for (float x = -14; x <= 14; x++) for (float z = -14; z <= 14; z++) maxColony = MathF.Max(maxColony, MathF.Abs(IslandShape.Height(x, z) - IslandShape.Height(0, 0)));
		Check(maxColony < 0.4f, "the colony floor is nearly level for building");
		bool smooth = true; for (float x = -60; x < 60; x += .5f) if (MathF.Abs(IslandShape.Height(x + .5f, 10) - IslandShape.Height(x, 10)) > .8f) smooth = false;
		Check(smooth, "no cliffs between neighbouring samples");
		Check(IslandShape.Height(1.5f, 2.5f) == IslandShape.Height(1.5f, 2.5f), "deterministic");
		// Ore deposit blended into the terrain (owner, 25 Nov 2026: ore must read, and not look dull or painted on).
		Check(IslandShape.OreStain(IslandShape.OreX, IslandShape.OreZ) > 0.99f, "the iron field is fully stained at its centre");
		bool underDrills = true; foreach (var z in new[] { -13f, -6f, 1f }) foreach (var x in new[] { -30f, -22f }) if (IslandShape.OreStain(x, z) < 0.9f) underDrills = false;
		Check(underDrills, "every drill in the slice stands on stained ore ground");
		Check(IslandShape.OreStain(0, 0) == 0 && IslandShape.OreStain(-6.5f, 13.5f) == 0 && IslandShape.OreStain(-12, 6) < 0.05f, "the lighthouse, warehouses and smelters stay off the stain");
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
		return failures == 0 ? 0 : 1;
	}
}
