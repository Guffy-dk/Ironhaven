using System.Collections.Generic;

namespace Ironhaven;

// What the HUD shows. The HUD reads only this, so it can be wired to the new simulation later without change.
// In the vertical slice it is filled by SliceColony; screenshots from the slice say so.
public class ColonyView
{
	public record Resource(string Id, string Name, int Amount, int RatePerMinute);
	public enum State { Running, Waiting, Blocked, NoPower, Paused }
	public record Ingredient(string Item, int Count, int Held = 0);
	public record Building(int Id, string Type, string Name, string Icon, float X, float Z, int Footprint, int Level, int MaxLevel,
		string Status, string Recipe, int Hp, int MaxHp, Dictionary<string, int> UpgradeCost)
	{
		public State Condition { get; init; } = State.Running;
		public string Era { get; init; }
		public Ingredient[] Inputs { get; init; } = System.Array.Empty<Ingredient>();
		public Ingredient Output { get; init; }
		public float Seconds { get; init; }
		public float Speed { get; init; } = 1;
		public float Cycle { get; init; }
		public string Benefit { get; init; }
		public bool Rotates { get; init; } = true;
		public float PerMinute => Seconds > 0 && Output != null ? Output.Count * 60f / Seconds * Speed : 0;
	}

	public List<Resource> Resources = new();
	public int PowerGenerated, PowerLoad, StorageUsed, StorageCapacity;
	public int Wave, FinalWave = 25, Day = 1, HostilesRemaining;
	public float Countdown, CountdownSpan = 110;
	public bool Attacking, Paused, AutoLight = true;
	public string SwarmSide = "North", Connection = "SOLO", Version = "0.1 PREVIEW";
	public List<Building> Buildings = new();
	public int? SelectedId;
	public string ActiveTab = "production";
	public string ActiveTool;
	public Building Selected => SelectedId is int id ? Buildings.Find(b => b.Id == id) : null;
	// The deposit under the cursor (null over buildings or plain ground) and the ground point it was read at.
	public Deposits.Deposit Hovered;
	public float HoverX, HoverZ;
	// While a build card is active: the snapped footprint under the cursor and whether it fits.
	public Deposits.Fit Placement;
	// A short message after a command that could not be carried out ("Need 12 more wood").
	public string Notice;
}

// Build-bar content: one card per building, grouped as in 0.22 (Z/X/C/V/N/J), extended by the new game later.
public static class BuildCatalog
{
	public record Card(string Type, string Name, string Icon, Dictionary<string, int> Cost);
	public static readonly (string Id, string Key, string Label)[] Tabs =
	{
		("industry", "N", "Industry"), ("fabrication", "J", "Fabrication"), ("production", "Z", "Production"),
		("defense", "X", "Defense"), ("power", "C", "Power"), ("logistics", "V", "Logistics"),
	};
	static Dictionary<string, int> C(params (string, int)[] items) { var d = new Dictionary<string, int>(); foreach (var (k, v) in items) d[k] = v; return d; }
	// 3×3 and 5×5 costs as in the 0.22 prototype (base cost × footprint factor).
	public static readonly Dictionary<string, Card[]> Cards = new()
	{
		["production"] = new Card[]
		{
			new("drill", "Iron drill", "drill", C(("wood", 45), ("plate", 30))),
			new("copperDrill", "Copper drill", "drill", C(("wood", 45), ("plate", 54))),
			new("coalMine", "Coal mine", "drill", C(("plate", 108), ("steel", 18), ("gear", 18))),
			new("smelter", "Smelter", "smelter", C(("wood", 36), ("plate", 36))),
			new("assembler", "Assembler", "assembler", C(("wood", 45), ("plate", 75))),
			new("sawmill", "Sawmill", "sawmill", C(("plate", 36))),
			new("foundry", "Steel foundry", "steel", C(("plate", 90), ("gear", 15))),
			new("circuitLab", "Circuit assembler", "circuit", C(("plate", 75), ("gear", 15))),
			new("componentFactory", "Component factory", "module", C(("plate", 210), ("steel", 60), ("circuit", 48))),
		},
		["defense"] = new Card[]
		{
			new("turret", "Sentry turret", "turret", C(("wood", 12), ("plate", 16))),
			new("gunTurret", "Gun turret", "turret", C(("wood", 15), ("plate", 22), ("gear", 3))),
			new("mortar", "Mortar turret", "mortar", C(("plate", 40), ("steel", 18), ("circuit", 6), ("gear", 8))),
			new("pulseTurret", "Pulse turret", "pulseTurret", C(("plate", 45), ("steel", 20), ("circuit", 15), ("module", 4))),
			new("wall", "Barricade", "wall", C(("wood", 5), ("plate", 2))),
			new("repair", "Repair", "repair", C(("wood", 4), ("plate", 2))),
			new("demolish", "Dismantle", "demolish", C()),
		},
		["power"] = new Card[]
		{
			new("generator", "Generator", "generator", C(("wood", 75), ("plate", 60))),
			new("coalGenerator", "Coal generator", "generator", C(("plate", 165), ("steel", 36), ("gear", 24))),
			new("lamp", "Harbor lamp", "lamp", C(("wood", 12), ("plate", 35), ("gear", 3))),
		},
		["logistics"] = new Card[]
		{
			new("belt", "Conveyor", "belt", C(("wood", 1))),
			new("warehouse", "Warehouse", "storage", C(("wood", 150), ("plate", 180))),
			new("splitter", "Dispatch hub", "splitter", C(("wood", 2), ("plate", 6), ("gear", 2))),
		},
		["industry"] = System.Array.Empty<Card>(),
		["fabrication"] = System.Array.Empty<Card>(),
	};
}
