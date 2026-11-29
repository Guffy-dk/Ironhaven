namespace Ironhaven;

// What lies in the ground at a point, for the hover readout (owner, 29 Nov 2026: "it is still hard to see with the naked
// eye that there is ore, and what kind"). Pure maths on IslandShape, so it is tested without Godot and the new
// simulation can reuse it. Richness follows the stain; amounts arrive with the simulation.
public static class Deposits
{
	public record Deposit(string Item, string Name, string Rock, string Richness, string MinedBy);

	// The readout starts where the ground visibly turns to iron, not at the faint rim.
	public const float ReadoutStain = .2f;

	public static Deposit At(float x, float z)
	{
		float s = IslandShape.OreStain(x, z);
		if (s < ReadoutStain) return null;
		string rich = s > .75f ? "Rich" : s > .45f ? "Medium" : "Thin";
		return new Deposit("ore", "Iron ore", "Banded ironstone · magnetite and hematite", rich, "Iron drill");
	}
}
