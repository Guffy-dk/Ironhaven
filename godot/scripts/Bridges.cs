using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Belt bridges in the scene (owner, 30 Nov 2026: overground look, underground rules). A paired on-ramp draws a ramp up
// on its own tile, a deck on trestle legs across the span and stops at its off-ramp, which draws the ramp down. The deck
// stands high enough (DeckHeight) for a belt, a barricade or a hostile to pass beneath and stays open, so what lies under
// it remains readable from the game camera. An unpaired bridge is drawn as an ordinary belt tile with a raised stub, so the
// player sees it is waiting for its partner. Rebuilt whenever bridges pair or unpair. Presentation only.
public partial class HarbourSlice
{
	public const float DeckHeight = 1.25f;   // above the belt plane (belts sit .2 above the ground)
	static BoxMesh bridgePost, bridgeBeam;

	Node3D BridgeNode(ColonySim.Building b)
	{
		if (b.Link == 0 && !b.OffRamp)
		{
			// Waiting for a partner: a flat belt with a short raised lip at its front.
			var tile = BeltTile(b);
			bridgePost ??= new BoxMesh { Size = new Vector3(.08f, 1, .08f) };
			foreach (var s in new[] { -.4f, .4f }) tile.AddChild(new MeshInstance3D { Mesh = bridgePost, MaterialOverride = railMat, Position = new Vector3(s, .25f, .42f), Scale = new Vector3(1, .5f, 1) });
			return tile;
		}
		BeltTile(b).QueueFree(); // makes sure the shared belt meshes and materials exist
		var (dx, dz) = ColonySim.Dirs[b.Dir];
		var frame = new Node3D { Position = new Vector3(b.X, Height(b.X, b.Z) + .2f, b.Z), Rotation = new Vector3(0, Mathf.Atan2(dx, dz), 0) };
		AddChild(frame);
		float rise = DeckHeight, slope = Mathf.Atan(rise), ramp = Mathf.Sqrt(1 + rise * rise);
		// The ramp on this tile: up toward the deck on an on-ramp, down from it on an off-ramp.
		var up = new Node3D { Position = new Vector3(0, rise / 2, 0), Rotation = new Vector3(b.OffRamp ? slope : -slope, 0, 0) };
		frame.AddChild(up); Belt(up, ramp, b.Level);
		if (b.Link != 0)
		{
			// The deck from the end of the ramp to the start of the off-ramp, on paired legs every tile and a half.
			float length = b.Span - 1, mid = .5f + length / 2;
			var deck = new Node3D { Position = new Vector3(0, rise, mid) };
			frame.AddChild(deck); Belt(deck, length, b.Level);
			bridgePost ??= new BoxMesh { Size = new Vector3(.08f, 1, .08f) }; bridgeBeam ??= new BoxMesh { Size = new Vector3(.9f, .07f, .07f) };
			int legs = Mathf.Max(1, Mathf.RoundToInt(length / 1.5f));
			for (int i = 0; i <= legs; i++)
			{
				float z = .5f + length * i / legs;
				var (wx, wz) = (b.X + dx * z, b.Z + dz * z);
				float ground = Height(wx, wz) - (Height(b.X, b.Z) + .2f), h = rise - ground;
				foreach (var s in new[] { -.4f, .4f })
					frame.AddChild(new MeshInstance3D { Mesh = bridgePost, MaterialOverride = railMat, Position = new Vector3(s, ground + h / 2 - .05f, z), Scale = new Vector3(1, h, 1) });
				frame.AddChild(new MeshInstance3D { Mesh = bridgeBeam, MaterialOverride = railMat, Position = new Vector3(0, rise - .14f, z) });
				frame.AddChild(new MeshInstance3D { Mesh = bridgeBeam, MaterialOverride = railMat, Position = new Vector3(0, ground + h * .45f, z), Rotation = new Vector3(0, 0, Mathf.Atan2(h * .5f, .8f)) });
			}
		}
		return frame;
	}

	// A length of belt (rubber with moving ribs, side rails, a roller under it) centred on `parent`, along its +z.
	void Belt(Node3D parent, float length, int level)
	{
		var rubber = new MeshInstance3D { Mesh = beltRubber, MaterialOverride = rubberMat, Scale = new Vector3(1, 1, length) };
		rubber.SetInstanceShaderParameter("speed", ColonySim.BeltTilesPerSecond(level) / length);
		parent.AddChild(rubber);
		foreach (var s in new[] { -.36f, .36f }) parent.AddChild(new MeshInstance3D { Mesh = beltRail, MaterialOverride = railMat, Position = new Vector3(s, .02f, 0), Scale = new Vector3(1, 1, length) });
	}

	// Bridges pair and unpair as others are built, turned, upgraded or removed: redraw them all (there are few).
	void RefreshBridges()
	{
		foreach (var b in sim.Buildings)
		{
			if (b.Kind.Id != "bridge" || !simNodes.TryGetValue(b.Id, out var old)) continue;
			old.QueueFree();
			simNodes[b.Id] = BridgeNode(b);
		}
	}

	// Cargo height on a bridge, above the belt plane: up the on-ramp's first tile, level across the deck, down the off-ramp.
	static float BridgeLift(ColonySim.Building b, ColonySim.Cargo c)
	{
		if (b.Link != 0) return DeckHeight * Mathf.Min(c.Pos * b.Span, 1f);
		if (b.OffRamp) return DeckHeight * (1 - Mathf.Clamp(c.Pos, 0f, 1f));
		return 0;
	}
}
