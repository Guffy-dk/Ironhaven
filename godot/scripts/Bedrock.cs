using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Ice-scoured bedrock for ore deposits (ART_BIBLE v1.1: "ore breaks through the turf as glacially polished bedrock").
// A whaleback (roche moutonnée): a low elongated dome, smooth and gently rising on the stoss side, steep and
// plucked on the lee side, with a ragged footprint. Built procedurally, so every outcrop differs and costs little.
public static class Bedrock
{
	// One mesh, unit footprint (about 1 × 0.6) and unit height; instances scale it.
	public static ArrayMesh Whaleback(int seed, int rings = 9, int segments = 28)
	{
		var rng = new RandomNumberGenerator { Seed = (ulong)(seed * 7919 + 17) };
		var outline = new float[segments];
		for (int s = 0; s < segments; s++) outline[s] = .6f + rng.Randf() * .55f;
		// Smooth the outline once: ragged and blocky, not a loaf.
		for (int pass = 0; pass < 1; pass++)
			for (int s = 0; s < segments; s++) outline[s] = (outline[s] * 2 + outline[(s + 1) % segments] + outline[(s + segments - 1) % segments]) / 4;

		var verts = new List<Vector3>(); var indices = new List<int>();
		verts.Add(new Vector3(0, 1, 0)); // crest
		for (int r = 1; r <= rings; r++)
		{
			float t = r / (float)rings;
			for (int s = 0; s < segments; s++)
			{
				float a = s * Mathf.Tau / segments, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
				float edge = outline[s] * t;
				float x = ca * edge, z = sa * edge * .6f;
				// Stoss side (−x) rises gently; lee side (+x) drops steeply: a different profile exponent per side.
				float lee = Mathf.Clamp(ca, 0, 1);
				float profile = 1 - Mathf.Pow(t, Mathf.Lerp(1.6f, 4.5f, lee));
				// Facets: joints in the rock break the dome into steps; the lee face is plucked.
				float joint = Mathf.Floor((profile + rng.Randf() * .08f) * 5) / 5 * .35f + profile * .65f;
				float rough = (rng.Randf() - .5f) * .1f * t + (lee > .4f && t > .5f ? -rng.Randf() * .2f * lee : 0);
				verts.Add(new Vector3(x, Mathf.Max(0, joint + rough) - .2f, z));
			}
		}
		// Crest fan.
		// Godot's front faces are clockwise seen from outside (here: from above).
		for (int s = 0; s < segments; s++) { indices.Add(0); indices.Add(1 + s); indices.Add(1 + (s + 1) % segments); }
		for (int r = 1; r < rings; r++)
		{
			int a0 = 1 + (r - 1) * segments, b0 = 1 + r * segments;
			for (int s = 0; s < segments; s++)
			{
				int a = a0 + s, a1 = a0 + (s + 1) % segments, b = b0 + s, b1 = b0 + (s + 1) % segments;
				indices.Add(a); indices.Add(b); indices.Add(a1);
				indices.Add(a1); indices.Add(b); indices.Add(b1);
			}
		}
		var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
		foreach (var v in verts) { st.SetUV(new Vector2(v.X, v.Z)); st.AddVertex(v); }
		foreach (var i in indices) st.AddIndex(i);
		st.GenerateNormals();
		return st.Commit();
	}

	// A lump of broken iron ore (owner, 29 Nov 2026: the ore must be plain to see): an angular, flat-faceted block,
	// about unit size, flat underneath so it sits on the ground. Loose ore litters the deposit and rides the ore belts,
	// so what the drills hand over is visibly what lies in the field.
	public static ArrayMesh OreLump(int seed)
	{
		var rng = new RandomNumberGenerator { Seed = (ulong)(seed * 104729 + 31) };
		const int rings = 3, segments = 6;
		var pts = new List<Vector3> { new(0, 1, 0) };
		for (int r = 1; r <= rings; r++)
		{
			float polar = r * Mathf.Pi / (rings + 1);
			for (int s = 0; s < segments; s++)
			{
				float a = (s + (r % 2) * .5f) * Mathf.Tau / segments, k = rng.RandfRange(.72f, 1.15f);
				var p = new Vector3(Mathf.Sin(polar) * Mathf.Cos(a), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(a)) * k;
				pts.Add(new Vector3(p.X * rng.RandfRange(.9f, 1.25f), p.Y * .7f, p.Z));
			}
		}
		pts.Add(new Vector3(0, -1, 0));
		for (int i = 0; i < pts.Count; i++) pts[i] = new Vector3(pts[i].X, Mathf.Max(pts[i].Y, -.25f) + .25f, pts[i].Z) * .5f; // broken flat base
		var tris = new List<(int, int, int)>();
		for (int s = 0; s < segments; s++) tris.Add((0, 1 + s, 1 + (s + 1) % segments));
		for (int r = 1; r < rings; r++)
			for (int s = 0; s < segments; s++)
			{
				int a = 1 + (r - 1) * segments + s, a1 = 1 + (r - 1) * segments + (s + 1) % segments, b = 1 + r * segments + s, b1 = 1 + r * segments + (s + 1) % segments;
				tris.Add((a, b, a1)); tris.Add((a1, b, b1));
			}
		int bottom = pts.Count - 1, last = 1 + (rings - 1) * segments;
		for (int s = 0; s < segments; s++) tris.Add((bottom, last + (s + 1) % segments, last + s));
		var centre = Vector3.Zero; foreach (var p in pts) centre += p; centre /= pts.Count;
		var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
		st.SetSmoothGroup(uint.MaxValue); // flat facets: broken rock, not a pebble
		foreach (var (i, j, k) in tris)
		{
			Vector3 a = pts[i], b = pts[j], c = pts[k];
			// Godot's front faces wind clockwise seen from outside: flip any triangle whose normal points inward.
			if ((b - a).Cross(c - a).Dot((a + b + c) / 3 - centre) > 0) (b, c) = (c, b);
			foreach (var v in new[] { a, b, c }) { st.SetUV(new Vector2(v.X, v.Z)); st.AddVertex(v); }
		}
		st.GenerateNormals();
		return st.Commit();
	}
}
