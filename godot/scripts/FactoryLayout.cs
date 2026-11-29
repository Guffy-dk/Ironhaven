using System.Collections.Generic;
namespace Ironhaven;

// The slice factory as data (pure, tested). Owner, 28 Nov 2026: machines must visibly hand material onto the belts,
// not stand far from them. Rule, as in the game: a machine hands over at the tile just outside the middle of its
// output side, and takes input the same way, so every outlet tile here is a belt tile and every belt ends in a receiver.
// 1 tile = 1 unit = 3 m. Ore flows north→south down the drill field, east past two rows of smelters; plates leave the
// smelters on their far side and run east into two warehouses.
public static class FactoryLayout
{
	public record Machine(string Kind, int Level, int X, int Z, int Size, int OutX, int OutZ, int InX = 0, int InZ = 0);
	public record Belt(int X0, int Z0, int X1, int Z1, string Item);

	public static readonly List<Machine> Machines = new();
	public static readonly List<Belt> Belts = new()
	{
		new(-26, -17, -26, 6, "ore"),   // collector between the two drill rows
		new(-26, 6, -13, 6, "ore"),     // past the smelter inputs
		new(-22, 2, -9, 2, "plate"),    // north smelter row → warehouse
		new(-22, 10, -9, 10, "plate"),  // south smelter row → warehouse
		new(-21, 14, -6, 14, "gear"),   // assemblers → south warehouse
		new(-6, 14, -6, 13, "gear"),
	};

	static FactoryLayout()
	{
		// Hero test: drills at levels across all three eras, low and high head counts.
		int[] west = { 1, 5, 9 }, east = { 4, 8, 11 };
		int lv = 0;
		foreach (var z in new[] { -15, -10, -5 })
		{
			Machines.Add(new("drill", west[lv], -28, z, 3, 1, 0));   // discharge east onto the collector
			Machines.Add(new("drill", east[lv], -24, z, 3, -1, 0));  // discharge west onto the collector
			lv++;
		}
		// Hero test (ART_BIBLE v1.1): smelters at levels that show all three eras and low and high counts.
		int[] north = { 1, 4, 5 }, south = { 8, 9, 11 };
		int i = 0;
		foreach (var x in new[] { -21, -17, -13 })
		{
			Machines.Add(new("smelter", north[i], x, 4, 3, 0, -1, 0, 1));   // ore in from z=6, plates out to z=2
			Machines.Add(new("smelter", south[i], x, 8, 3, 0, 1, 0, -1));   // ore in from z=6, plates out to z=10
			i++;
		}
		// Assemblers (owner, 29 Nov 2026: miners, smelters, warehouses and assemblers must read apart without clicking),
		// one per era (2, 3 and 3 sawtooth roof bays at levels 2, 7 and 11), taking plates from the south plate belt.
		// South of the smelters, nearest the camera: north of them the stacks hid the roofs (first capture).
		int[] shop = { 2, 7, 11 };
		// Gears leave by the south side onto a belt that runs east and turns north into the south warehouse.
		for (int k = 0; k < 3; k++) Machines.Add(new("assembler", shop[k], -21 + k * 5, 12, 3, 0, 1, 0, -1));
		// Warehouses across the three eras (owner approved the hero test, 29 Nov 2026): 4 doors, 3 lanterns, 2 cranes.
		// The two fed by the plate belts take them in at their west wall; the third stands by the harbour road.
		Machines.Add(new("warehouse", 4, -6, 2, 5, 0, 0));
		Machines.Add(new("warehouse", 7, -6, 10, 5, 0, 0));
		Machines.Add(new("warehouse", 10, 2, 10, 5, 0, 0));
		Machines.Add(new("lighthouse", 1, 0, 0, 3, 0, 0));
	}

	public static (int x, int z) Edge(Machine m, int dx, int dz) { int r = (m.Size - 1) / 2; return (m.X + dx * (r + 1), m.Z + dz * (r + 1)); }

	public static bool Occupies(Machine m, int x, int z) { int r = (m.Size - 1) / 2; return System.Math.Abs(x - m.X) <= r && System.Math.Abs(z - m.Z) <= r; }

	public static IEnumerable<(int x, int z)> Tiles(Belt b)
	{
		int dx = System.Math.Sign(b.X1 - b.X0), dz = System.Math.Sign(b.Z1 - b.Z0), n = System.Math.Abs(b.X1 - b.X0) + System.Math.Abs(b.Z1 - b.Z0);
		for (int k = 0; k <= n; k++) yield return (b.X0 + dx * k, b.Z0 + dz * k);
	}

	public static bool OnBelt(int x, int z, string item = null)
	{
		foreach (var b in Belts) if (item == null || b.Item == item) foreach (var t in Tiles(b)) if (t == (x, z)) return true;
		return false;
	}
}
