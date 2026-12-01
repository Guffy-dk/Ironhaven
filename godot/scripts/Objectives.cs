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
	public record Goal(string Title, string Hint, Func<ColonySim, bool> Done, string Why = null, string Tab = null, string Card = null);

	static int Count(ColonySim s, string kind) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Id == kind) n++; return n; }
	static int Turrets(ColonySim s) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Role == ColonySim.Role.Turret) n++; return n; }

	public static readonly List<Goal> Goals = new()
	{
		new("Cut wood", "Z → Sawmill (6). Place it beside trees: it cuts what grows within 5 tiles. Wood goes straight to storage.",
			s => Count(s, "sawmill") > 0,
			Why: "Wood pays for drills, smelters and belts, so it comes first: build a sawmill (Z → 6). Look for the groves around the yard: the preview counts the trees in reach.", Tab: "production", Card: "sawmill"),
		new("Mine iron ore", "Z → Iron drill (1) on the rust-red ore field west of the lighthouse. The more ore tiles under it, the better.",
			s => Count(s, "drill") > 0,
			Why: "Iron plates pay for nearly everything else, and plates are made from iron ore. Put an iron drill (Z → 1) on the rust-red field. Its amber arrow shows where the ore comes out.", Tab: "production", Card: "drill"),
		new("Belt the ore to a smelter", "V → Conveyor: drag a belt from the drill's outlet (the arrow) to a smelter (Z → 4). The smelter takes ore in at its back.",
			s => s.Produced.GetValueOrDefault("plate") > 0 || s.Buildings.Exists(b => b.Kind.Id == "smelter" && (b.Held.GetValueOrDefault("ore") > 0 || b.Working || b.Output > 0)),
			Why: "A smelter (Z → 4) turns ore into plates. Place one a few tiles from the drill, then drag a conveyor (V → 1) from the drill's amber arrow to the smelter's blue arrow.", Tab: "production", Card: "smelter"),
		new("Bring plates home", "Belt the smelter's plates into the lighthouse or a warehouse. Everything you build is paid from storage.",
			s => s.Produced.GetValueOrDefault("plate") >= 20,
			Why: "Plates only count once they reach storage. Run a conveyor (V → 1) from the smelter's amber arrow into the lighthouse, or into a warehouse beside it. Then let the game run until 20 plates have been made.", Tab: "logistics", Card: "belt"),
		new("Make gears", "Z → Assembler (5) with its back against the lighthouse or a warehouse: it draws plates from storage. Gears are gun ammunition.",
			s => s.Produced.GetValueOrDefault("gear") >= 10,
			Why: "Guns fire gears. An assembler (Z → 5) with its blue arrow against the lighthouse or a warehouse draws plates straight from storage and makes gears.", Tab: "production", Card: "assembler"),
		new("Arm the approach", "X → Sentry or Gun turret. The swarm panel says where the next swarm lands: put guns between that coast and your machines.",
			s => Turrets(s) >= Math.Max(4, s.Rule.Sentries + 2),
			Why: "The swarm panel at the top left shows when and where the next swarm lands. Put guns (X → 2, Gun turret) between that coast and your machines. Each shot uses gears.", Tab: "defense", Card: "gunTurret"),
		new("Hold the first swarm", "Light slows hostiles: Auto light follows the swarm, L aims the beam. Repair (X) after a fight.",
			s => s.Wave >= 2 || s.Wave == 1 && s.Hostiles.Count == 0,
			Why: "When the swarm lands, the lighthouse beam slows what it lights. Watch your guns, and after the fight repair what was hit (X, Repair card).", Tab: "defense", Card: null),
		new("Grow the harbour", "Copper (north-east field) and coal (south) lead to steel, circuits and stronger turrets. Warehouses raise storage. Hold all 25 swarms.",
			s => s.Won),
	};

	// The first goal not yet met (or -1 when all are), and how many are done.
	public static (int index, int done) Progress(ColonySim s)
	{
		int first = -1, done = 0;
		for (int i = 0; i < Goals.Count; i++)
			if (Goals[i].Done(s)) done++; else if (first < 0) first = i;
		return (first, done);
	}
}
