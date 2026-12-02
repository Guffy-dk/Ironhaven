using Godot;

namespace Ironhaven;

// The live minimap layer (beta plan Phase 0, 2 Dec 2026). The land texture under it is drawn once; this draws, five
// times a second, what changes: every building (lighthouse gold, turrets blue, the rest pale green), every hostile as a
// red dot, a pulsing marker where the current or next swarm comes ashore, and the ground the camera sees. A click or
// drag on the map moves the camera there (before, the legend promised a SWARM marker the map never drew).
public partial class MinimapOverlay : Control
{
	public ColonyView View;
	public GameCamera Camera;
	double redraw;
	bool dragging;

	public override void _Ready() => MouseFilter = MouseFilterEnum.Stop;


	public override void _Process(double delta)
	{
		// Cover the map texture (anchors alone left this at size 0 under the TextureRect).
		if (GetParentControl() is { } map && Size != map.Size) { Position = Vector2.Zero; Size = map.Size; }
		redraw -= delta; if (redraw > 0) return; redraw = .2;
		QueueRedraw();
	}

	Vector2 ToLocal(float x, float z) { var (u, v) = MapMath.ToMap(x, z); return new Vector2(u * Size.X, v * Size.Y); }

	public override void _Draw()
	{
		if (View == null) return;
		float scale = Size.X / MapMath.Width;
		foreach (var b in View.Buildings)
		{
			var at = ToLocal(b.X, b.Z);
			bool hq = b.Type == "lighthouse", turret = b.Icon is "turret" or "mortar" or "pulseTurret";
			float r = (hq ? 2.6f : b.Footprint >= 3 ? 1.6f : 1.1f) * scale;
			var c = hq ? Hud.BrassHi : turret ? Hud.Power : b.Icon == "wall" ? Hud.Muted : new Color("#abd3ae");
			DrawRect(new Rect2(at - new Vector2(r, r), new Vector2(2 * r, 2 * r)), c);
		}
		// The lighthouse beam (beta plan B7): a pale wedge from the lighthouse where the light points.
		if (View.BeamOn && View.BeamReach > 0)
		{
			var origin = ToLocal(0, 0); const float half = 14 * Mathf.Pi / 180;
			var a = ToLocal(Mathf.Cos(View.BeamHeading - half) * View.BeamReach, Mathf.Sin(View.BeamHeading - half) * View.BeamReach);
			var b = ToLocal(Mathf.Cos(View.BeamHeading + half) * View.BeamReach, Mathf.Sin(View.BeamHeading + half) * View.BeamReach);
			DrawColoredPolygon(new[] { origin, a, b }, new Color(1f, .9f, .6f, .22f));
			DrawLine(origin, (a + b) / 2, new Color(1f, .9f, .6f, .6f), 1f);
		}
		// The swarm's landing: a ring on the coast and a line toward the lighthouse; it pulses when the swarm is near.
		bool soon = View.Attacking || View.Countdown <= 40;
		float pulse = soon ? .55f + .45f * Mathf.Sin((float)Time.GetTicksMsec() / 160f) : .6f;
		var land = ToLocal(View.LandingX, View.LandingZ); var home = ToLocal(0, 0);
		var danger = Hud.Danger with { A = pulse };
		DrawArc(land, 5 * scale, 0, Mathf.Tau, 20, danger, 1.5f * scale);
		DrawLine(land, land + (home - land).Normalized() * 11 * scale, danger, 1.2f * scale);
		foreach (var (x, z) in View.Hostiles)
		{
			var at = ToLocal(x, z);
			DrawRect(new Rect2(at - new Vector2(1.2f, 1.2f) * scale, new Vector2(2.4f, 2.4f) * scale), Hud.Danger);
		}
		// What the camera sees: the four screen corners projected onto the ground.
		if (Camera != null && IsInstanceValid(Camera))
		{
			var screen = Camera.GetViewport().GetVisibleRect().Size;
			var corners = new[] { Vector2.Zero, new Vector2(screen.X, 0), screen, new Vector2(0, screen.Y) };
			var pts = new Vector2[5]; bool ok = true;
			for (int i = 0; i < 4; i++)
			{
				var g = Camera.GroundAt(corners[i]);
				if (g is not Vector3 p) { ok = false; break; }
				pts[i] = ToLocal(p.X, p.Z);
			}
			if (ok) { pts[4] = pts[0]; DrawPolyline(pts, Hud.Ink with { A = .8f }, 1f); }
		}
	}

	public override void _GuiInput(InputEvent e)
	{
		if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb)
		{
			dragging = mb.Pressed;
			if (mb.Pressed) { MoveCamera(mb.Position); AcceptEvent(); }
		}
		else if (e is InputEventMouseMotion mm && dragging) { MoveCamera(mm.Position); AcceptEvent(); }
	}

	void MoveCamera(Vector2 local)
	{
		if (Camera == null || Size.X <= 0) return;
		var (x, z) = MapMath.ToWorld(local.X / Size.X, local.Y / Size.Y);
		Camera.Snap(new Vector3(x, Camera.Focus.Y, z), Camera.TargetZoom);
		QueueRedraw();
	}
}
