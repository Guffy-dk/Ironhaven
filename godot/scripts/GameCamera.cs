using Godot;

namespace Ironhaven;

// The player's camera: WASD or arrows with the held-key ramp, Shift to speed up, mouse wheel to zoom toward the
// cursor, middle mouse to drag. Screenshots are taken through this camera, so they show what the player sees.
public partial class GameCamera : Camera3D
{
	public Vector3 Focus;
	public float Zoom = CameraMath.DefaultZoom, TargetZoom = CameraMath.DefaultZoom;
	public float Bounds = 90f, PanPreference = 1f, ZoomPreference = 1f;
	public bool PlayerControl = true, EdgePan, Hold; // Hold: a menu is open, so the mouse at the edge does not pan
	float held;
	bool dragging;

	public override void _Ready()
	{
		Fov = CameraMath.FovDegrees;
		Near = 0.5f; Far = 2000f;
		Apply();
	}

	// Jump without easing (loading, minimap clicks, capture).
	public void Snap(Vector3 focus, float zoom)
	{
		Focus = focus; Zoom = TargetZoom = Mathf.Clamp(zoom, CameraMath.MinZoom, CameraMath.MaxZoom);
		Apply();
	}

	public override void _Process(double delta)
	{
		float dt = (float)delta;
		if (PlayerControl)
		{
			var dir = Vector2.Zero;
			if (Input.IsKeyPressed(Key.D) || Input.IsKeyPressed(Key.Right)) dir.X += 1;
			if (Input.IsKeyPressed(Key.A) || Input.IsKeyPressed(Key.Left)) dir.X -= 1;
			if (Input.IsKeyPressed(Key.S) || Input.IsKeyPressed(Key.Down)) dir.Y += 1;
			if (Input.IsKeyPressed(Key.W) || Input.IsKeyPressed(Key.Up)) dir.Y -= 1;
			// Edge scrolling (Settings › Controls): the mouse within a few pixels of the window edge.
			if (EdgePan && !Hold && GetWindow().HasFocus())
			{
				var m = GetViewport().GetMousePosition(); var size = GetViewport().GetVisibleRect().Size; const float edge = 6;
				if (m.X >= 0 && m.Y >= 0 && m.X <= size.X && m.Y <= size.Y)
				{
					if (m.X < edge) dir.X -= 1; else if (m.X > size.X - edge) dir.X += 1;
					if (m.Y < edge) dir.Y -= 1; else if (m.Y > size.Y - edge) dir.Y += 1;
				}
			}
			held = dir == Vector2.Zero ? 0 : held + dt;
			if (dir != Vector2.Zero)
			{
				float travel = CameraMath.PanTravel(dt, held, Zoom, Input.IsKeyPressed(Key.Shift), PanPreference);
				Focus += new Vector3(dir.X, 0, dir.Y).Normalized() * travel;
			}
		}
		// Ease toward the wheel's target zoom.
		Zoom += (TargetZoom - Zoom) * (1 - Mathf.Exp(-dt * 12f));
		Apply();
	}

	public override void _UnhandledInput(InputEvent e)
	{
		if (!PlayerControl) return;
		if (e is InputEventMouseButton mb)
		{
			if (mb.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && mb.Pressed)
			{
				// Zoom toward the cursor: keep the ground point under it in place.
				var under = GroundAt(mb.Position);
				float old = TargetZoom;
				TargetZoom = CameraMath.WheelZoom(TargetZoom, mb.ButtonIndex == MouseButton.WheelUp ? -1 : 1, ZoomPreference);
				if (under is Vector3 p) Focus = p + (Focus - p) * (TargetZoom / old);
			}
			if (mb.ButtonIndex == MouseButton.Middle) dragging = mb.Pressed;
		}
		if (e is InputEventMouseMotion mm && dragging)
		{
			float perPixel = 2 * Zoom / GetViewport().GetVisibleRect().Size.Y;
			float tilt = Mathf.DegToRad(CameraMath.TiltDegrees(Zoom));
			Focus -= new Vector3(mm.Relative.X * perPixel, 0, mm.Relative.Y * perPixel / Mathf.Max(0.3f, Mathf.Sin(tilt)));
		}
	}

	void Apply()
	{
		Focus = new Vector3(Mathf.Clamp(Focus.X, -Bounds, Bounds), Focus.Y, Mathf.Clamp(Focus.Z, -Bounds, Bounds));
		var (x, y, z) = CameraMath.Offset(Zoom);
		Position = Focus + new Vector3(x, y, z);
		LookAt(Focus, Vector3.Up);
	}

	// The tile-plane point under a screen position (y = focus height).
	public Vector3? GroundAt(Vector2 screen)
	{
		var from = ProjectRayOrigin(screen); var dir = ProjectRayNormal(screen);
		if (Mathf.Abs(dir.Y) < 1e-5f) return null;
		float t = (Focus.Y - from.Y) / dir.Y;
		return t > 0 ? from + dir * t : null;
	}

	// The real terrain point under a screen position. GroundAt's flat plane sits at the height the camera started at,
	// so on hills and in the ore field a click landed up to a tile off (owner, 2 Dec 2026: "Markering af bygninger er
	// helt skævt"). March the view ray down through the island's height band, then halve the last step.
	public Vector3? TerrainAt(Vector2 screen)
	{
		var from = ProjectRayOrigin(screen); var dir = ProjectRayNormal(screen);
		if (dir.Y > -1e-4f) return GroundAt(screen);
		float Above(float t) { var p = from + dir * t; return p.Y - IslandShape.Height(p.X, p.Z); }
		float t0 = Mathf.Max(0, (2f - from.Y) / dir.Y), t1 = (-2.4f - from.Y) / dir.Y, step = .25f;
		if (Above(t0) <= 0) return from + dir * t0;
		for (float t = t0 + step; t <= t1 + step; t += step)
		{
			if (Above(t) > 0) continue;
			float lo = t - step, hi = t;
			for (int i = 0; i < 12; i++) { float mid = (lo + hi) / 2; if (Above(mid) > 0) lo = mid; else hi = mid; }
			return from + dir * hi;
		}
		return GroundAt(screen);
	}
}
