using System;
namespace Ironhaven;

// The game camera's rules as pure maths (no Godot types), shared by GameCamera and the tests.
// Framing starts from the approved 0.22 camera: looking north from the south, about 45° down, zoom given as half
// the visible height in tiles (default 14 = 28 tiles tall), with 0.22's held-key pan curve. Godot adds a real
// perspective lens and a gentle tilt with zoom: flatter close up for depth, steeper far out for an overview.
public static class CameraMath
{
	// MaxZoom shows the whole island (radius 202) on screen for planning large factories.
	public const float DefaultZoom = 14f, MinZoom = 3f, MaxZoom = 230f;
	public const float FovDegrees = 30f;                   // long lens: little distortion, real depth and parallax
	public const float CloseTilt = 38f, FarTilt = 56f;      // degrees below the horizon
	public const float PanBase = .5f, PanBoost = 3f, PanRamp = 1.1f, PanShift = 1.8f; // from public/camera-pan.js

	static float Smooth(float t) { t = Math.Clamp(t, 0f, 1f); return t * t * (3 - 2 * t); }

	// Tilt eases on a log scale of zoom, so each wheel step changes it by a similar amount.
	public static float TiltDegrees(float zoom)
	{
		float t = (MathF.Log(Math.Clamp(zoom, MinZoom, MaxZoom)) - MathF.Log(6f)) / (MathF.Log(48f) - MathF.Log(6f));
		return CloseTilt + (FarTilt - CloseTilt) * Smooth(t);
	}

	// Distance from the focus point that shows 2·zoom tiles of height through the lens.
	public static float Distance(float zoom) => Math.Clamp(zoom, MinZoom, MaxZoom) / MathF.Tan(FovDegrees * MathF.PI / 360f);

	// Camera offset from the focus point: south of it (+z), raised by the tilt.
	public static (float x, float y, float z) Offset(float zoom)
	{
		float d = Distance(zoom), a = TiltDegrees(zoom) * MathF.PI / 180f;
		return (0, d * MathF.Sin(a), d * MathF.Cos(a));
	}

	public static float PanRampFactor(float held) => 1 + (PanBoost - 1) * Smooth(held / PanRamp);

	// Tiles to travel this frame (0.22 panTravel): screen-heights per second, so it feels the same at every zoom.
	public static float PanTravel(float dt, float held, float zoom, bool shift, float preference = 1f)
		=> dt * PanBase * 2 * zoom * PanRampFactor(held) * (shift ? PanShift : 1) * preference;

	// Mouse-wheel zoom is multiplicative, so it feels the same close up and far out.
	public static float WheelZoom(float zoom, float notches, float speed = 1f)
		=> Math.Clamp(zoom * MathF.Pow(1.15f, notches * speed), MinZoom, MaxZoom);
}
