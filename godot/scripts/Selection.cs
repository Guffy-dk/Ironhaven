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

	// The building under the cursor. The ground point alone missed a click on a roof, which lies over the tiles behind the
	// building (hand test 2 Dec 2026: clicking the smelter's roof showed the ore readout). Walk the view ray down from
	// roof height and take the first building it passes over, then fall back to the ground tile.
	ColonySim.Building TallestHit(Vector3 ground)
	{
		var cam = GetViewport().GetCamera3D();
		if (cam != null)
		{
			var from = cam.GlobalPosition;
			for (float h = 11f; h > .2f; h -= .25f)
			{
				float t = (from.Y - (ground.Y + h)) / (from.Y - ground.Y);
				if (t <= 0 || t >= 1) continue;
				var at = from.Lerp(ground, t);
				// Roof height by kind: the lighthouse tower stands far above the machines.
				if (sim.At(Deposits.Tile(at.X), Deposits.Tile(at.Z)) is { } b && b.Kind.Role != ColonySim.Role.Belt && b.Kind.Size >= 2
					&& h <= (b.Kind.Role == ColonySim.Role.Hq ? 11f : 1.4f * b.Kind.Size)) return b;
			}
		}
		return sim.At(Deposits.Tile(ground.X), Deposits.Tile(ground.Z));
	}

	// The plain belt or bridge under the mouse while nothing is selected (R turns it, Q removes it).
	ColonySim.Building HoveredBelt()
	{
		if (colony.SelectedId != null || colony.Group.Count > 0) return null;
		return sim.At(Deposits.Tile(colony.HoverX), Deposits.Tile(colony.HoverZ)) is { Kind.Role: ColonySim.Role.Belt } b && b.Kind.Id != "gate" ? b : null;
	}
	void ClickSelect(Vector3 p, bool add)
	{
		var hit = TallestHit(p);
		if (!add)
		{
			colony.Group.Clear();
			Select(hit != null && (hit.Kind.Role != ColonySim.Role.Belt || hit.Kind.Id == "gate") ? hit.Id : null); // a gate has health and a repair button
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
