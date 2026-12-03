using System;
using System.Collections.Generic;

namespace Ironhaven;

// First steps for a new player (Steam checklist item 1, after the owner's "make it practically releasable on Steam",
// 1 Dec 2026). A new game is an empty yard; these goals lead through the opening a player needs: wood, iron ore,
// a belt into a smelter, plates into storage, gears, guns, and the first swarm. Each goal is read from the colony itself
// (what stands, what was produced), so progress needs no saving and a loaded game resumes where it is.
// Pure C#: tested headless.
public static class Objectives
{
	// Why/Tab/Card feed the tutorial (owner, 2 Dec 2026: "the fact you need a sawmill first and a drill is not written
	// anywhere or made obvious from the start"): why this step comes now, and which build card it highlights.
	// Coach: the tutorial shows a card for this step only when it is unique to Ironhaven (owner, 2 Dec 2026: "tutorial should
	// not take forever and common stuff should be excluded"); drills, smelters and belts are left to the panel's hint.
	public record Goal(string Title, string Hint, Func<ColonySim, bool> Done, string Why = null, string Tab = null, string Card = null, bool Coach = false);

	static int Count(ColonySim s, string kind) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Id == kind) n++; return n; }
	static int Turrets(ColonySim s) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Role == ColonySim.Role.Turret) n++; return n; }

	public static readonly List<Goal> Goals = new()
	{
		new("Cut wood", "Z → Sawmill (6). Place it beside trees: it cuts what grows within 5 tiles. Wood goes straight to storage.",
			s => Count(s, "sawmill") > 0,
			Why: "Wood comes from trees, not from a resource field. A sawmill (Z → 6) cuts the trees within 5 tiles and puts the wood straight into storage, no belt needed.", Tab: "production", Card: "sawmill", Coach: true),
		new("Mine iron ore", "Z → Iron drill (1) on the rust-red ore field west of the lighthouse. The more ore tiles under it, the better.",
			s => Count(s, "drill") > 0,
			Why: "Iron plates pay for nearly everything else, and plates are made from iron ore. Put an iron drill (Z → 1) on the rust-red field. Its amber arrow shows where the ore comes out.", Tab: "production", Card: "drill"),
		new("Feed the ore to a smelter", "Smelter (Z → 4) right against the drill's amber arrow, or a belt (V → 1) from that arrow to the smelter's back.",
			s => s.Produced.GetValueOrDefault("plate") > 0 || s.Buildings.Exists(b => b.Kind.Id == "smelter" && (b.Held.GetValueOrDefault("ore") > 0 || b.Working || b.Output > 0)),
			Why: "A smelter (Z → 4) turns ore into plates. Set it right against the drill's amber arrow (the placement tip says it is fed straight from the drill), or place it further off and drag a conveyor (V → 1) from the amber arrow to its blue arrow.", Tab: "production", Card: "smelter"),
		new("Bring plates home", "Belt the smelter's plates into the lighthouse or a warehouse. Everything you build is paid from storage.",
			s => s.Produced.GetValueOrDefault("plate") >= 20,
			Why: "Plates only count once they reach storage. Run a conveyor (V → 1) from the smelter's amber arrow into the lighthouse, or into a warehouse beside it: with a conveyor in hand, blue arrows round the lighthouse show where the belt's last tile must point in. Then let the game run until 20 plates have been made.", Tab: "logistics", Card: "belt"),
		new("Make gears", "Z → Assembler (5) with its back against the lighthouse or a warehouse: it draws plates from storage. Gears are gun ammunition.",
			s => s.Produced.GetValueOrDefault("gear") >= 10,
			Why: "A machine with its back (blue arrow) on the lighthouse or a warehouse takes its input from storage and puts its product back, no belts needed. Put an assembler (Z → 5) there: its gears are your guns' ammunition.", Tab: "production", Card: "assembler", Coach: true),
		new("Arm the approach", "X → Sentry or Gun turret. The swarm panel says where the next swarm lands: put guns between that coast and your machines.",
			s => Turrets(s) >= Math.Max(4, s.Rule.Sentries + 2),
			Why: "Swarms come ashore on the coast the swarm panel names, on a timer. Put gun turrets (X → 2) between that coast and your machines; each shot uses a gear from storage.", Tab: "defense", Card: "gunTurret", Coach: true),
		new("Hold the first swarm", "Light slows hostiles: Auto light follows the swarm, L aims the beam. Repair (X) after a fight.",
			s => s.Wave >= 2 || s.Wave == 1 && s.Hostiles.Count == 0,
			Why: "The lighthouse beam slows everything it lights. Auto light follows the swarm; L aims the beam yourself. Repair (X) what was hit after the fight.", Tab: "defense", Card: null, Coach: true),
		// Chapter 2: harbour goals (beta plan Phase 0, 2 Dec 2026). A novice who finished the first steps had nothing to aim
		// for: storage sat full from minute five and the only goal left was "hold all 25 swarms". These lead through the
		// mid game one concrete step at a time.
		new("Raise storage", "V → Warehouse (3). Storage holds 500 of each item and fills within minutes; what does not fit is lost. A warehouse adds 200 of every item.",
			s => Count(s, "warehouse") > 0,
			Why: "Your storage is nearly full: past 500 of an item, the rest is lost. A warehouse (V → 3) adds room for 200 more of everything, and machines with their back against it draw from storage.", Tab: "logistics", Card: "warehouse"),
		new("Upgrade a machine", "Click a drill or smelter and press U. Each level works 25 % faster; the top bar's + rate shows the gain.",
			s => s.Buildings.Exists(b => b.Kind.Role is ColonySim.Role.Extractor or ColonySim.Role.Machine && b.Level >= 2),
			Why: "More machines are not the only way to grow: select a drill or smelter and press U. Each level makes it 25 % faster for a few plates and gears.", Tab: "production"),
		new("Start research", "Z → Research office (0) anywhere, then click it or press T and pick Steelmaking. Research is paid from storage and opens new buildings and eras.",
			s => s.Researched.Count > 0,
			Why: "Steel, circuits, coal and the stronger guns are researched first. A Research office (Z → 0) turns plates and gears from storage into survey notes; click it or press T to pick what it works on.", Tab: "production", Card: "researchOffice"),
		new("Mine copper", "Z → Copper drill (2) on the green field north-east of the lighthouse; belt its ore into a smelter and the copper on into storage.",
			s => s.Produced.GetValueOrDefault("copper") >= 20,
			Why: "Copper makes circuits, and circuits buy the stronger guns. Put a copper drill (Z → 2) on the green field north-east of the lighthouse and belt it to a smelter, as you did with iron.", Tab: "production", Card: "copperDrill"),
		new("Make circuits", "Research Electrics, then Z → Circuit assembler (8): 2 copper + 1 plate make a circuit. Put its back against a warehouse or the lighthouse.",
			s => s.Produced.GetValueOrDefault("circuit") >= 10,
			Why: "A circuit assembler (Z → 8) with its back against storage turns 2 copper and a plate into a circuit. It only draws while storage holds over 200 of an item, so building never runs dry. Mortars and pulse turrets need circuits.", Tab: "production", Card: "circuitLab"),
		new("Make steel", "Research Steelmaking, then Z → Steel foundry (7): 3 plates make steel, drawn from storage like the assembler.",
			s => s.Produced.GetValueOrDefault("steel") >= 10,
			Why: "Steel (Z → 7, Steel foundry, 3 plates each) buys coal mines, coal generators and mortars. Give it its own iron line so your plates keep rising.", Tab: "production", Card: "foundry"),
		new("Light the approach", "C → Harbor lamp (3) where the swarm lands. Lit hostiles walk slower and guns see them further away.",
			s => Count(s, "lamp") > 0,
			Why: "Light is a weapon here: lit hostiles slow down and turrets reach them sooner. Put a harbor lamp (C → 3) beside the guns on the side the swarm panel names.", Tab: "power", Card: "lamp"),
		new("Hold ten swarms", "Swarms grow every time. Mortars hit groups, barricades hold hostiles in your guns' reach, and upgrades make guns hit harder.",
			s => s.Wave >= 11 || s.Wave == 10 && s.Hostiles.Count == 0,
			Why: "Each swarm is bigger than the last. Mortars (X → 3) hit whole groups, barricades (X → 5) hold hostiles where your guns reach, and every gun upgrade adds 10 % damage.", Tab: "defense", Card: "mortar"),
		new("Light the Great Beacon", "Research the whole tree (T), then build the Great Beacon and raise its five stages. Swarms make for it: guard it well.",
			s => s.Victory),
	};

	// The first steps (the tutorial covers these); the rest are the harbour goals.
	public const int FirstSteps = 7;
	public static bool IsFirstStep(int index) => index >= 0 && index < FirstSteps;

	// The first goal not yet met (or -1 when all are), and how many are done.
	public static (int index, int done) Progress(ColonySim s)
	{
		// A met goal stays met (hand test 2 Dec 2026: "ore in the smelter" flickers off between smelting cycles, which sent
		// the tutorial back a step and paused the game again).
		int first = -1, done = 0;
		for (int i = 0; i < Goals.Count; i++)
			if (s.GoalsMet.Contains(i) || Goals[i].Done(s)) { s.GoalsMet.Add(i); done++; } else if (first < 0) first = i;
		return (first, done);
	}
}
