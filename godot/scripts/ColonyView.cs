using System.Collections.Generic;

namespace Ironhaven;

// What the HUD shows. The HUD reads only this, so it can be wired to the new simulation later without change.
// In the vertical slice it is filled by SliceColony; screenshots from the slice say so.
public class ColonyView
{
	public record Resource(string Id, string Name, int Amount, int RatePerMinute);
	public enum State { Running, Waiting, Blocked, NoPower, Paused, Resting }
	public record Ingredient(string Item, int Count, int Held = 0);
	public record Building(int Id, string Type, string Name, string Icon, float X, float Z, int Footprint, int Level, int MaxLevel,
		string Status, string Recipe, int Hp, int MaxHp, Dictionary<string, int> UpgradeCost)
	{
		public State Condition { get; init; } = State.Running;
		public string Era { get; init; }
		public string Why { get; init; } // why it is not doing its job (beta plan B6), or null
		public Ingredient[] Inputs { get; init; } = System.Array.Empty<Ingredient>();
		public Ingredient Output { get; init; }
		public float Seconds { get; init; }
		public float Speed { get; init; } = 1;
		public float Cycle { get; init; }
		public string Benefit { get; init; }
		public bool Rotates { get; init; } = true;
		public string Filter { get; init; } // a sorter's item (its Sort button)
		public float PerMinute => Seconds > 0 && Output != null ? Output.Count * 60f / Seconds * Speed : 0;
	}

	public List<Resource> Resources = new();
	public int PowerGenerated, PowerLoad, StorageUsed, StorageCapacity;
	public int PowerStored, PowerStoreCapacity; // accumulators (beta plan B7: power as generation / load / reserve)
	public float BeamHeading, BeamReach; public bool BeamOn = true; // the lighthouse beam, drawn on the minimap (B7)
	public string SwarmMix = "";
	public bool SwarmWaits; // field training: the first swarm waits for a drill and a smelter (B5) // the incoming or attacking swarm by species, e.g. "12 Shore Runners · 3 Shell Guards"
	public int Wave, FinalWave = 25, Day = 1, HostilesRemaining; public bool Endless; // Endless: after Continue endlessly (B4)
	public float Countdown, CountdownSpan = 110;
	public bool Attacking, Paused, AutoLight = true;
	public string SwarmSide = "North", Connection = "SOLO", Version = "0.1 PREVIEW";
	// Live minimap (Phase 0, 2 Dec 2026): where the hostiles are, and where the current or next swarm comes ashore.
	public List<(float X, float Z)> Hostiles = new();
	public float LandingX, LandingZ;
	public List<Building> Buildings = new();
	public int? SelectedId;
	public string ActiveTab = "production";
	public string ActiveTool;
	// Build cards locked until their materials have been seen, with the reason (ColonySim.Locked); LockKey changes when one unlocks.
	public Dictionary<string, string> Locked = new(); public string LockKey = "";
	public Building Selected => SelectedId is int id ? Buildings.Find(b => b.Id == id) : null;
	// The deposit under the cursor (null over buildings or plain ground) and the ground point it was read at.
	public Deposits.Deposit Hovered;
	public float HoverX, HoverZ;
	// While a build card is active: the snapped footprint under the cursor and whether it fits.
	public Deposits.Fit Placement; public string PlaceNote; // PlaceNote: e.g. a sawmill's trees in reach
	public string RouteNote; public bool RouteOk;           // while a belt is dragged: its cost, or why it cannot be built
	public string PasteHead; public Dictionary<string, int> Packed = new(); // the tip's title (BLUEPRINT or MOVE) and the packed inventory (A4)
	public string PasteNote; public bool PasteOk; public int PasteX, PasteZ, PasteCount; // a blueprint in hand (A3)
	// A short message after a command that could not be carried out ("Need 12 more wood").
	public string Notice;
	// Victory or defeat, shown across the screen; game speed (1, 2 or 4).
	public string Banner;
	public int Speed = 1;
	// The Esc menu, its settings, and the help screen (owner, 29 Nov 2026: every menu button must work).
	public bool MenuOpen, SettingsOpen, HelpOpen, HasSave, Fullscreen, VSync = true;
	// Save slots (beta plan B3): the list, the Save & load page, the button waiting for its second click, and the defeat
	// screen's retry from the newest checkpoint (null without one).
	// Diagnostics (beta plan B6): turrets out of ammunition, the production report (I) and the bottleneck markers (B).
	public int AmmoOut, ReportSeconds; public bool ReportOpen, Markers;
	public record ReportRow(string Item, string Name, int Stock, int Capacity, float Made, float Used);
	public List<ReportRow> Report = new();
	public record Marker(float X, float Y, float Z, string Text, bool Bad);
	public List<Marker> MarkerList = new();
	// Research (owner-approved design, 2 Dec 2026): the T screen's rows, the line on top and the rate.
	public record TechRow(string Id, string Name, int Tier, int Cost, float Points, string Gives, string Needs, string State, string Price = "");
	public List<TechRow> Techs = new(); public bool ResearchOpen; public string ResearchLine = "", ResearchRate = "";
	public List<SaveSlots.Slot> Slots = new(); public bool SlotsOpen; public string ConfirmSlot, RetryLabel;
	public string Quality = "High";
	// Settings pages (beta plan B2).
	public string SettingsPage = "Display", PanSpeed = "Normal", ZoomSpeed = "Normal";
	public int UiScale = 100, AutosaveMinutes = 5; public bool ShowFps, EdgePan, PauseUnfocused = true;
	public int SoundVolume = 66; // effects volume in percent: 0 (off), 33, 66, 100
	public int MusicVolume = 33, AmbienceVolume = 66; // the same steps (beta plan B1)
	// The title screen (owner, 1 Dec 2026: "why is there no start menu before you play? no difficulty selector?"):
	// main page or the difficulty page; and the end of a game, won or lost, with what the player reached.
	public bool TitleOpen; public string TitleStep = "main";
	// Several buildings at once (owner, 1 Dec 2026: "you cannot mark things or multitask"): a box drag or Shift-clicks.
	// Group: what is selected, by type, and what upgrading each one level would cost. Box: the drag in screen pixels.
	// First steps (onboarding): the current goal, its hint, and progress; hidden by the player or once all are met.
	// Tutorial (Tutorial.cs): chosen on the difficulty screen; one coach card per first-steps goal.
	public string SwarmType = "Mixed"; public int Elites; // the current or next swarm's type; elites ashore
	public bool EndlessPick; public float Threat; // the New game page's mode; the threat the next swarm lands with
	public bool Tutorial, TutorialPick = true, CoachOpen; public int TutorialShown = -2; public string CoachStep, CoachTitle, CoachBody, CoachOk, CoachCard;
	public bool ShowGoals; public string GoalTitle, GoalHint, GoalChapter = "FIRST STEPS"; public int GoalDone, GoalCount, GoalIndex;
	public List<int> Group = new();
	public record GroupLine(string Kind, string Name, string Icon, int Count, int Paused, int Damaged);
	public List<GroupLine> GroupLines = new();
	public Dictionary<string, int> GroupUpgradeCost = new();
	public bool BoxActive; public float BoxX0, BoxY0, BoxX1, BoxY1; public int BoxCount; // BoxCount: buildings inside, live (A9)
	public bool GameOver, GameWon; public string Summary, Difficulty = "Normal";
	// Blocks the world and stops the clock: a menu, help or the title is in front of it.
	public bool Blocking => MenuOpen || HelpOpen || TitleOpen;
}

// Build-bar content: one card per building, grouped as in 0.22 (Z/X/C/V/N/J), extended by the new game later.
public static class BuildCatalog
{
	public record Card(string Type, string Name, string Icon, Dictionary<string, int> Cost);
	public static readonly (string Id, string Key, string Label)[] Tabs =
	{
		("industry", "N", "Industry"), ("production", "Z", "Production"), ("fabrication", "J", "Fabrication"),
		("defense", "X", "Defense"), ("power", "C", "Power"), ("logistics", "V", "Logistics"),
	};
	// Cards come from the simulation's content, so names, icons and prices always match what building costs.
	static Card K(string type)
	{
		var k = ColonySim.Kinds[type]; var cost = new Dictionary<string, int>(); foreach (var (item, n) in k.Cost) cost[item] = n;
		return new(type, k.Name, k.Icon, cost);
	}
	public static readonly Dictionary<string, Card[]> Cards = new()
	{
		["production"] = new[] { K("drill"), K("copperDrill"), K("coalMine"), K("smelter"), K("assembler"), K("sawmill"), K("foundry"), K("circuitLab"), K("componentFactory"), K("researchOffice") },
		["defense"] = new[]
		{
			K("turret"), K("gunTurret"), K("mortar"), K("pulseTurret"), K("wall"), K("gate"), K("spikeTrap"), K("tarTrap"),
			new("repair", "Repair", "repair", new() { ["wood"] = 4, ["plate"] = 2 }), new("demolish", "Dismantle", "demolish", new()),
		},
		["power"] = new[] { K("generator"), K("coalGenerator"), K("lamp"), K("searchlight"), K("accumulator"), K("beacon") },
		["logistics"] = new[] { K("belt"), K("bridge"), K("warehouse"), K("splitter"), K("sorter"), K("overflow") },
		["industry"] = System.Array.Empty<Card>(),
		// Content wave 1: processing machines (charcoal, crushed ore, rivets, shells).
		["fabrication"] = new[] { K("kiln"), K("crusher"), K("rivetPress"), K("shellWorks") },
	};
}