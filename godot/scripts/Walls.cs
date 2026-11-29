using Godot;
using System;
using System.Collections.Generic;

namespace Ironhaven;

// Barricades that join up (owner, 29 Nov 2026: "walls look hideous and do not look connected when several are built in
// a direction"). The old model was one fixed comb of stakes per tile: a row running north-south became a line of
// separate combs. Now each barricade is a post at its tile centre plus a run toward every neighbouring barricade
// (diagonal neighbours too, unless a straight neighbour already closes that corner), so a row of any direction reads
// as one wall. A lone barricade is a short run east-west. The era follows the level, as the other buildings
// (ART_BIBLE v1.1): 1-4 a tarred-log palisade on pine rails, 5-8 granite walling with a brick cap, 9-11 cast concrete.
// Presentation only: built from shared meshes and the material library, rebuilt when a neighbour comes or goes.
public partial class HarbourSlice
{
	static readonly (int dx, int dz)[] WallStraight = { (1, 0), (0, 1), (-1, 0), (0, -1) };
	static readonly (int dx, int dz)[] WallDiagonal = { (1, 1), (-1, 1), (-1, -1), (1, -1) };
	readonly Dictionary<string, Mesh> wallMeshes = new();

	bool IsWall(int x, int z) => sim.At(x, z) is { } o && o.Kind.Role == ColonySim.Role.Wall && o.X == x && o.Z == z;

	Node3D WallNode(ColonySim.Building b)
	{
		var node = new Node3D { Position = new Vector3(b.X, Height(b.X, b.Z), b.Z) };
		AddChild(node);
		FillWall(b, node);
		return node;
	}

	// The barricade's post and its runs, from what stands around it now.
	void FillWall(ColonySim.Building b, Node3D node)
	{
		foreach (var c in node.GetChildren()) c.QueueFree();
		int era = b.Level <= 4 ? 1 : b.Level <= 8 ? 2 : 3;
		var runs = new List<(float dx, float dz)>();
		foreach (var (dx, dz) in WallStraight) if (IsWall(b.X + dx, b.Z + dz)) runs.Add((dx, dz));
		foreach (var (dx, dz) in WallDiagonal)
			if (IsWall(b.X + dx, b.Z + dz) && !IsWall(b.X + dx, b.Z) && !IsWall(b.X, b.Z + dz)) runs.Add((dx, dz));
		if (runs.Count == 0) { runs.Add((1, 0)); runs.Add((-1, 0)); }
		var (post, postLift) = Post(era);
		Part(node, post, new Vector3(0, postLift, 0), 0, era == 1 ? "tarred-timber" : era == 2 ? "granite-plinth" : "cast-concrete");
		foreach (var (dx, dz) in runs)
		{
			float reach = MathF.Sqrt(dx * dx + dz * dz) / 2, yaw = MathF.Atan2(dx, dz);
			var mid = new Vector3(dx, 0, dz).Normalized() * reach / 2;
			// The neighbour may stand a little higher or lower: the run meets it halfway.
			float rise = (Height(b.X + dx, b.Z + dz) - Height(b.X, b.Z)) / 4;
			mid.Y = rise;
			if (era == 1)
			{
				// Stakes along the run, alternately taller, and two pine rails on the outer face.
				int stakes = Math.Max(1, (int)MathF.Round(reach / .16f));
				for (int i = 1; i <= stakes; i++)
				{
					var at = new Vector3(dx, 0, dz).Normalized() * (reach * i / (stakes + .35f)); at.Y = rise * 2 * i / (stakes + .35f);
					var (stake, lift) = Stake(i % 2 == 0);
					Part(node, stake, at + new Vector3(0, lift, 0), yaw + i, "silvered-pine");
				}
				foreach (float h in new[] { .45f, .9f })
					Part(node, Box($"rail{reach}", new Vector3(.07f, .1f, reach)), mid + new Vector3(0, h, 0) + Side(yaw, .12f), yaw, "tarred-timber");
				// A low bank of earth along the foot, so the palisade sits in the ground rather than on it.
				Part(node, Box($"bank{reach}", new Vector3(.42f, .14f, reach)), mid + new Vector3(0, .03f, 0), yaw, "granite-plinth");
			}
			else if (era == 2)
			{
				Part(node, Box($"stone{reach}", new Vector3(.46f, .78f, reach)), mid + new Vector3(0, .39f, 0), yaw, "granite-plinth");
				Part(node, Box($"cap{reach}", new Vector3(.54f, .09f, reach)), mid + new Vector3(0, .82f, 0), yaw, "harbour-brick");
			}
			else
			{
				Part(node, Box($"cast{reach}", new Vector3(.5f, .92f, reach)), mid + new Vector3(0, .46f, 0), yaw, "cast-concrete");
				Part(node, Box($"seam{reach}", new Vector3(.52f, .04f, reach)), mid + new Vector3(0, .62f, 0), yaw, "cast-concrete-fine");
			}
		}
	}

	// After a barricade is added or removed, the ones around it rebuild their runs.
	void RejoinWalls(int x, int z)
	{
		for (int dx = -1; dx <= 1; dx++)
			for (int dz = -1; dz <= 1; dz++)
				if ((dx != 0 || dz != 0) && sim.At(x + dx, z + dz) is { } n && n.Kind.Role == ColonySim.Role.Wall && simNodes.TryGetValue(n.Id, out var node))
					FillWall(n, node);
	}

	static Vector3 Side(float yaw, float d) => new(MathF.Cos(yaw) * d, 0, -MathF.Sin(yaw) * d);

	void Part(Node3D parent, Mesh mesh, Vector3 at, float yaw, string material)
	{
		var mi = new MeshInstance3D { Mesh = mesh, Position = at, Rotation = new Vector3(0, yaw, 0), MaterialOverride = SurfaceLibrary.Get(material) };
		parent.AddChild(mi);
	}

	// Meshes are centred: a part stands on the ground when raised by half its height (the second value).
	(Mesh, float) Post(int era) => era switch
	{
		1 => (Cached("post1", () => new CylinderMesh { TopRadius = .06f, BottomRadius = .13f, Height = 1.45f, RadialSegments = 8 }), .725f),
		2 => (Cached("post2", () => new BoxMesh { Size = new Vector3(.6f, 1f, .6f) }), .5f),
		_ => (Cached("post3", () => new BoxMesh { Size = new Vector3(.64f, 1.1f, .64f) }), .55f),
	};
	(Mesh, float) Stake(bool tall) => (Cached(tall ? "stakeT" : "stake", () => new CylinderMesh { TopRadius = .03f, BottomRadius = .1f, Height = tall ? 1.35f : 1.2f, RadialSegments = 7 }), tall ? .675f : .6f);
	Mesh Box(string key, Vector3 size) => Cached(key, () => new BoxMesh { Size = size });

	Mesh Cached(string key, Func<PrimitiveMesh> make)
	{
		if (wallMeshes.TryGetValue(key, out var m)) return m;
		var p = make(); wallMeshes[key] = p;
		return p;
	}

	void FreeWalls() { foreach (var m in wallMeshes.Values) m.Dispose(); wallMeshes.Clear(); }
}
