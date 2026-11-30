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
	public record Goal(string Title, string Hint, Func<ColonySim, bool> Done);

	static int Count(ColonySim s, string kind) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Id == kind) n++; return n; }
	static int Turrets(ColonySim s) { int n = 0; foreach (var b in s.Buildings) if (b.Kind.Role == ColonySim.Role.Turret) n++; return n; }

	public static readonly List<Goal> Goals = new()
	{
		new("Cut wood", "Z → Sawmill (6). Place it beside trees: it cuts what grows within 5 tiles. Wood goes straight to storage.",
			s => Count(s, "sawmill") > 0),
		new("Mine iron ore", "Z → Iron drill (1) on the rust-red ore field west of the lighthouse. The more ore tiles under it, the better.",
			s => Count(s, "drill") > 0),
		new("Belt the ore to a smelter", "V → Conveyor: drag a belt from the drill's outlet (the arrow) to a smelter (Z → 4). The smelter takes ore in at its back.",
			s => s.Produced.GetValueOrDefault("plate") > 0 || s.Buildings.Exists(b => b.Kind.Id == "smelter" && (b.Held.GetValueOrDefault("ore") > 0 || b.Working || b.Output > 0))),
		new("Bring plates home", "Belt the smelter's plates into the lighthouse or a warehouse. Everything you build is paid from storage.",
			s => s.Produced.GetValueOrDefault("plate") >= 20),
		new("Make gears", "Z → Assembler (5) with its back against the lighthouse or a warehouse: it draws plates from storage. Gears are gun ammunition.",
			s => s.Produced.GetValueOrDefault("gear") >= 10),
		new("Arm the approach", "X → Sentry or Gun turret. The swarm panel says where the next swarm lands: put guns between that coast and your machines.",
			s => Turrets(s) >= Math.Max(4, s.Rule.Sentries + 2)),
		new("Hold the first swarm", "Light slows hostiles: Auto light follows the swarm, L aims the beam. Repair (X) after a fight.",
			s => s.Wave >= 2 || s.Wave == 1 && s.Hostiles.Count == 0),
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
