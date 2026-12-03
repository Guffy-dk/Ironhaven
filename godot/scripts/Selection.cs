using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Selecting several buildings and acting on them together (owner, 1 Dec 2026: "you cannot mark things or multitask").
// A box drag takes every building whose middle lies in the box (belts and bridges too, so a whole line can go at once);
// Shift-click adds or removes one. The group's actions go through the same simulation commands as the inspector's.
public partial class HarbourSlice
{
	Vector2? boxStart;
	readonly List<MeshInstance3D> groupRings = new();

	// The building under the cursor: the nearest one whose box the view ray passes through, the box being the footprint
	// and the model's real height. The old walk took one roof height per size and skipped one-tile buildings, so a click
	// on a turret's barrel or a lamp's head picked the ground behind it, and a roof click on low machines missed
	// (owner, 2 Dec 2026: "Markering af bygninger er helt skævt"). Plain belts are left to the ground tile.
	readonly Dictionary<int, (Node3D node, float top)> pickTops = new();
	ColonySim.Building PickAt(Vector2 screen)
	{
		var from = camera.ProjectRayOrigin(screen); var dir = camera.ProjectRayNormal(screen);
		ColonySim.Building best = null; float bestT = float.MaxValue;
		foreach (var b in sim.Buildings)
		{
			if (b.Kind.Role == ColonySim.Role.Belt && b.Kind.Id != "gate") continue;
			float half = b.Kind.Size == 1 ? .5f : b.Kind.Size / 2f, ground = Height(b.X, b.Z);
			var lo = new Vector3(b.X - half, ground - .3f, b.Z - half);
			var hi = new Vector3(b.X + half, ground + TopOf(b), b.Z + half);
			if (RayBox(from, dir, lo, hi) is float t && t < bestT) { bestT = t; best = b; }
		}
		if (best != null) return best;
		return camera.TerrainAt(screen) is Vector3 g ? sim.At(Deposits.Tile(g.X), Deposits.Tile(g.Z)) : null;
	}

	// How high the building's model reaches above its ground, measured once per model node.
	float TopOf(ColonySim.Building b)
	{
		if (b.Kind.Role == ColonySim.Role.Hq) return 11f;
		if (!simNodes.TryGetValue(b.Id, out var node) || !IsInstanceValid(node)) return 1f;
		if (pickTops.TryGetValue(b.Id, out var seen) && seen.node == node) return seen.top;
		float ground = Height(b.X, b.Z), top = .3f;
		foreach (var child in node.FindChildren("*", "MeshInstance3D", true, false))
			if (child is MeshInstance3D m && m.Visible) top = Mathf.Max(top, (m.GlobalTransform * m.GetAabb()).End.Y - ground);
		top = Mathf.Min(top, 8f);
		pickTops[b.Id] = (node, top);
		return top;
	}

	// Slab test: the distance along the ray to where it enters the box, or null if it misses.
	static float? RayBox(Vector3 o, Vector3 d, Vector3 lo, Vector3 hi)
	{
		float tmin = 0, tmax = float.MaxValue;
		for (int a = 0; a < 3; a++)
		{
			if (Mathf.Abs(d[a]) < 1e-6f) { if (o[a] < lo[a] || o[a] > hi[a]) return null; continue; }
			float t1 = (lo[a] - o[a]) / d[a], t2 = (hi[a] - o[a]) / d[a];
			if (t1 > t2) (t1, t2) = (t2, t1);
			tmin = Mathf.Max(tmin, t1); tmax = Mathf.Min(tmax, t2);
			if (tmin > tmax) return null;
		}
		return tmin;
	}

	// The plain belt or bridge under the mouse while nothing is selected (R turns it, Q removes it).
	ColonySim.Building HoveredBelt()
	{
		if (colony.SelectedId != null || colony.Group.Count > 0) return null;
		return sim.At(Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ)) is { Kind.Role: ColonySim.Role.Belt } b && b.Kind.Id != "gate" ? b : null;
	}
	void ClickSelect(Vector2 screen, bool add)
	{
		var hit = PickAt(screen);
		if (!add)
		{
			colony.Group.Clear();
			Select(hit != null && (hit.Kind.Role != ColonySim.Role.Belt || hit.Kind.Id == "gate") ? hit.Id : null); // a gate has health and a repair button
			if (hit?.Kind.Id == "researchOffice" && !colony.ResearchOpen) Act("research"); // the office opens the research menu
			return;
		}
		if (hit == null) return;
		// Shift-click: the single selection becomes the first member of a group.
		if (colony.Group.Count == 0 && colony.SelectedId is int one && one != hit.Id) colony.Group.Add(one);
		if (!colony.Group.Remove(hit.Id)) colony.Group.Add(hit.Id);
		Select(null);
		if (colony.Group.Count == 1) { Select(colony.Group[0]); colony.Group.Clear(); }
	}

	// What a box on screen takes: every building but the lighthouse whose centre lies inside it (also counted live while
	// dragging, beta plan A9).
	System.Collections.Generic.List<int> InBox(Vector2 a, Vector2 b)
	{
		var rect = new Rect2(new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y)), new Vector2(Mathf.Abs(b.X - a.X), Mathf.Abs(b.Y - a.Y)));
		var ids = new System.Collections.Generic.List<int>();
		foreach (var o in sim.Buildings)
		{
			if (o.Kind.Role == ColonySim.Role.Hq) continue;
			var at = new Vector3(o.X, Height(o.X, o.Z), o.Z);
			if (!camera.IsPositionBehind(at) && rect.HasPoint(camera.UnprojectPosition(at))) ids.Add(o.Id);
		}
		return ids;
	}

	void BoxSelect(Vector2 a, Vector2 b, bool add)
	{
		if (!add) colony.Group.Clear();
		foreach (var id in InBox(a, b)) if (!colony.Group.Contains(id)) colony.Group.Add(id);
		Select(null);
		if (colony.Group.Count == 1) { Select(colony.Group[0]); colony.Group.Clear(); }
	}

	// Every frame: drop what no longer exists, summarise by type, price one upgrade each, and ring every member.
	void UpdateGroup()
	{
		colony.Group.RemoveAll(id => sim.Find(id) == null);
		colony.GroupLines.Clear(); colony.GroupUpgradeCost.Clear();
		var byKind = new Dictionary<string, (ColonySim.Kind kind, int n, int paused, int damaged)>();
		foreach (var id in colony.Group)
		{
			var o = sim.Find(id);
			var e = byKind.TryGetValue(o.Kind.Id, out var seen) ? seen : (kind: o.Kind, n: 0, paused: 0, damaged: 0);
			byKind[o.Kind.Id] = (o.Kind, e.n + 1, e.paused + (o.Paused ? 1 : 0), e.damaged + (o.Hp < ColonySim.MaxHp(o) - .5f ? 1 : 0));
			if (o.Level < o.Kind.MaxLevel) foreach (var (item, n) in ColonySim.UpgradeCost(o)) colony.GroupUpgradeCost[item] = colony.GroupUpgradeCost.GetValueOrDefault(item) + n;
		}
		foreach (var (id, e) in byKind) colony.GroupLines.Add(new(id, e.kind.Name, e.kind.Icon, e.n, e.paused, e.damaged));
		colony.GroupLines.Sort((p, q) => q.Count.CompareTo(p.Count));
		int i = 0;
		foreach (var id in colony.Group)
		{
			var o = sim.Find(id);
			if (i == groupRings.Count) { var ring = new MeshInstance3D { Mesh = selectionRing.Mesh, MaterialOverride = selectionRing.MaterialOverride, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(ring); groupRings.Add(ring); }
			var r = groupRings[i++]; float size = o.Kind.Size * .76f;
			r.Visible = true; r.Scale = new Vector3(size, .2f, size); r.Position = new Vector3(o.X, Height(o.X, o.Z) + .06f, o.Z);
		}
		for (; i < groupRings.Count; i++) groupRings[i].Visible = false;
	}

	// Group actions: upgrade as many as the stock allows (cheapest first), pause or resume all (resume if any is paused),
	// repair what is damaged and not under attack, dismantle all. True when the action was for the group.
	bool GroupAct(string action)
	{
		if (action == "clearGroup") { colony.Group.Clear(); return true; }
		if (colony.Group.Count < 2) return false;
		var members = colony.Group.ConvertAll(id => sim.Find(id)).FindAll(o => o != null);
		switch (action)
		{
			case "upgrade":
				// One transaction (beta plan A5): all of them, or none with the exact shortfall.
				if (BuildTools.UpgradeGroup(sim, members, out int done) is string why) { Say(why); Sfx("refuse"); }
				else { Say($"Upgraded {done}"); Sfx("upgrade"); }
				return true;
			case "pause":
				bool resume = members.Exists(o => o.Paused);
				foreach (var o in members) if (o.Paused == resume) sim.TogglePause(o.Id);
				Say(resume ? "Resumed" : "Paused");
				return true;
			case "repair":
				int fixedN = 0; foreach (var o in members) if (o.Hp < ColonySim.MaxHp(o) - .5f && sim.Repair(o.Id) == null) fixedN++;
				Say(fixedN == 0 ? "Nothing to repair now" : $"Repaired {fixedN}");
				return true;
			case "dismantle":
				int gone = 0; foreach (var o in members) if (sim.Demolish(o.Id)) gone++;
				colony.Group.Clear(); Say($"Dismantled {gone}");
				return true;
			case "rotate":
				foreach (var o in members) sim.Rotate(o.Id);
				return true;
		}
		return false;
	}
}
