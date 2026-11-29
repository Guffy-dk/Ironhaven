using System;

namespace Ironhaven;

// What lies in the ground, tile by tile (owner, 29 Nov 2026: "still hard to see that there is ore, and what kind";
// then "hard to see exactly how far it goes: a grid when placing buildings that fits the area").
// One rule decides ore everywhere: a tile is ore when the stain at its centre reaches ReadoutStain. The hover readout,
// the placement grid (baked from IsOreTile) and the drill check all use it, so what the grid shows is what counts.
// Pure maths on IslandShape and FactoryLayout, tested without Godot; the new simulation can reuse it.
public static class Deposits
{
	public record Deposit(string Item, string Name, string Rock, string Richness, string MinedBy);

	// Pass 2 of the grid: at 0.2 the grid marked ore up to six tiles out into plain turf. 0.42 is where the ground
	// visibly turns to iron, and loose ore lies only on ore tiles, so the grid edge and the visible edge agree.
	public const float ReadoutStain = .42f;

	// Tiles are centred on whole coordinates (a 3×3 machine at X covers X−1..X+1), edges on the halves.
	public static int Tile(float v) => (int)MathF.Floor(v + .5f);
	public static bool IsOreTile(int tx, int tz) => IslandShape.OreStain(tx, tz) >= ReadoutStain;
	public static bool IsCopperTile(int tx, int tz) => IslandShape.CopperStain(tx, tz) >= ReadoutStain;
	public static bool IsCoalTile(int tx, int tz) => IslandShape.CoalStain(tx, tz) >= ReadoutStain;
	// What a tile yields: "ore" (iron), "copperOre", "coal" or null. The same rule drives the grid, the readout and the miners.
	public static string ItemAt(int tx, int tz) => IsOreTile(tx, tz) ? "ore" : IsCopperTile(tx, tz) ? "copperOre" : IsCoalTile(tx, tz) ? "coal" : null;

	public static Deposit At(float x, float z)
	{
		int tx = Tile(x), tz = Tile(z);
		static string Rich(float s) => s > .85f ? "Rich" : s > .62f ? "Medium" : "Thin";
		if (IsOreTile(tx, tz)) return new Deposit("ore", "Iron ore", "Banded ironstone · magnetite and hematite", Rich(IslandShape.OreStain(tx, tz)), "Iron drill");
		if (IsCopperTile(tx, tz)) return new Deposit("copperOre", "Copper ore", "Dark schist · malachite in the cracks", Rich(IslandShape.CopperStain(tx, tz)), "Copper drill");
		if (IsCoalTile(tx, tz)) return new Deposit("coal", "Coal", "Black seams in pale sandstone", Rich(IslandShape.CoalStain(tx, tz)), "Coal mine");
		return null;
	}

	// Placement preview: the footprint snapped to the tile grid, how many of its tiles are ore, and what blocks it.
	public record Fit(int X, int Z, int Size, int OreTiles, int Tiles, string Blocked, bool NeedsOre, string Ore = "Iron ore")
	{
		public bool Ok => Blocked == null && (!NeedsOre || OreTiles > 0);
	}

	public static int FootprintOf(string kind) => kind is "storage" or "warehouse" ? 5 : kind is "belt" or "wall" or "lamp" or "splitter" or "turret" ? 1 : 3;
	public static bool MinesIron(string kind) => kind is "drill";
	public static bool IsMiner(string kind) => kind is "drill" or "copperDrill" or "coalMine";

	public static Fit Check(string kind, float x, float z)
	{
		int size = FootprintOf(kind), r = (size - 1) / 2;
		int cx = Tile(x), cz = Tile(z); // odd footprints centre on a tile
		int ore = 0; string blocked = null;
		for (int dx = -r; dx <= r; dx++)
			for (int dz = -r; dz <= r; dz++)
			{
				int tx = cx + dx, tz = cz + dz;
				if (MinesIron(kind) && IsOreTile(tx, tz)) ore++;
				if (blocked == null && FactoryLayout.Machines.Exists(m => FactoryLayout.Occupies(m, tx, tz))) blocked = "Blocked by a building";
				if (blocked == null && FactoryLayout.OnBelt(tx, tz)) blocked = "Blocked by a belt";
				if (blocked == null && IslandShape.Height(tx, tz) < 0) blocked = "Not on land";
			}
		if (blocked == null && IsMiner(kind) && !MinesIron(kind)) blocked = kind == "coalMine" ? "No coal here" : "No copper ore here";
		return new Fit(cx, cz, size, ore, size * size, blocked, IsMiner(kind));
	}
}
