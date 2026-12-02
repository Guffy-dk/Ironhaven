using System;
using System.Collections.Generic;

namespace Ironhaven;

// Minimap geometry, pure C# (tested headless). Phase 0 of the beta plan (2 Dec 2026): the minimap was drawn once at load,
// so it never showed what the player built, where the swarm was or where the camera looked. The HUD now draws those
// live over the land texture, and a click on the map moves the camera there; both use these conversions.
public static class MapMath
{
	public const int Width = 212, Height = 150;
	// The whole island fits top to bottom (the first live map cut off the north and south coasts, where swarms land).
	public const float SpanZ = IslandShape.Radius * 2.3f;         // world units down the map's height
	public const float Span = SpanZ * Width / Height;             // world units across its width

	// World (x, z) → map fraction (0..1 across, 0..1 down); and back.
	public static (float u, float v) ToMap(float x, float z) => (x / Span + .5f, z / SpanZ + .5f);
	public static (float x, float z) ToWorld(float u, float v) => ((u - .5f) * Span, (v - .5f) * SpanZ);

	// Where the next swarm comes ashore on a bearing: the first sea point walking out from the lighthouse (the same walk
	// ColonySim.Spawn makes), so the map's landing marker sits on the coast the hostiles will cross.
	public static (float x, float z) Landing(float bearing)
	{
		float r = 40;
		while (r < IslandShape.Radius * 1.3f && IslandShape.Height(MathF.Cos(bearing) * r, MathF.Sin(bearing) * r) > 0) r += 2;
		r -= 3;
		return (MathF.Cos(bearing) * r, MathF.Sin(bearing) * r);
	}

	// The middle of a swarm (for the camera jump): the mean of the hostile positions, or null when none.
	public static (float x, float z)? Centre(IReadOnlyList<(float X, float Z)> points)
	{
		if (points.Count == 0) return null;
		float sx = 0, sz = 0; foreach (var (x, z) in points) { sx += x; sz += z; }
		return (sx / points.Count, sz / points.Count);
	}
}
