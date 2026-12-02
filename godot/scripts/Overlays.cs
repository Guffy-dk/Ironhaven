using Godot;

namespace Ironhaven;

// Placement overlays (beta plan A7): while placing, or with one building selected, a ring for what it reaches (turret
// range with a fainter ring for lit hostiles, a sawmill's 5-tile cut, a lamp's light) and a line from a bridge to the
// partner it would join. The numbers come from BuildTools.ReachOf, which the headless checks test.
public partial class HarbourSlice
{
	MeshInstance3D reachRing, litRing, pairLine;

	MeshInstance3D OverlayRing(Color c)
	{
		var mi = new MeshInstance3D
		{
			Mesh = new TorusMesh { InnerRadius = .97f, OuterRadius = 1f, Rings = 96, RingSegments = 4 }, Visible = false,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
			MaterialOverride = new StandardMaterial3D { AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = true, RenderPriority = 9 },
		};
		AddChild(mi);
		return mi;
	}

	void UpdateOverlays()
	{
		reachRing ??= OverlayRing(new Color(.95f, .8f, .45f, .9f));
		litRing ??= OverlayRing(new Color(.55f, .8f, .95f, .55f));
		if (pairLine == null)
		{
			pairLine = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(1, .05f, .12f) }, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
				MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#7fd18b"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true, RenderPriority = 9 } };
			AddChild(pairLine);
		}
		reachRing.Visible = litRing.Visible = pairLine.Visible = false;
		if (sim == null) return;
		BuildTools.Reach reach = null; int x = 0, z = 0;
		if (colony.ActiveTool is string tool && tool != "belt" && colony.Placement is { } fit)
		{
			x = fit.X; z = fit.Z; reach = BuildTools.ReachOf(sim, tool, x, z, placeDir);
		}
		else if (colony.ActiveTool == null && colony.SelectedId is int id && sim.Find(id) is { } sel && sel.Kind.Id != "bridge")
		{
			x = sel.X; z = sel.Z; reach = BuildTools.ReachOf(sim, sel.Kind.Id, x, z, sel.Dir, sel.Level);
		}
		if (reach == null) return;
		float y = Height(x, z) + .15f;
		void Ring(MeshInstance3D ring, float r) { ring.Position = new Vector3(x, y, z); ring.Scale = new Vector3(r, 1, r); ring.Visible = true; }
		if (reach.Radius > 0) Ring(reachRing, reach.Radius);
		if (reach.LitRadius > 0) Ring(litRing, reach.LitRadius);
		if (reach.Partner is { } p)
		{
			var a = new Vector3(x, y, z); var b = new Vector3(p.x, Height(p.x, p.z) + .15f, p.z);
			pairLine.Position = (a + b) / 2; pairLine.Scale = new Vector3(a.DistanceTo(b), 1, 1);
			pairLine.Rotation = new Vector3(0, Mathf.Atan2(-(b.Z - a.Z), b.X - a.X), 0); pairLine.Visible = true;
		}
	}
}
