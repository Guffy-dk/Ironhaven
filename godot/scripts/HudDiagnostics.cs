using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Diagnostics on screen (beta plan B6): a banner when gun turrets run out of ammunition (a click shows one), the
// production report (I: stock, made and used per minute, net), and bottleneck markers (B: a short tag over every
// building that is not doing its job; the inspector says why in full).
public partial class Hud
{
	PanelContainer ammoBanner; Label ammoText;
	PanelContainer reportPanel; VBoxContainer reportRows; Label reportSpan; string shownReport = "";
	readonly List<Label> markerPool = new();

	void UpdateDiagnostics()
	{
		if (ammoBanner == null) BuildDiagnostics();
		ammoBanner.Visible = View.AmmoOut > 0 && !View.Blocking;
		if (ammoBanner.Visible) ammoText.Text = View.AmmoOut == 1 ? "A turret is out of ammunition" : $"{View.AmmoOut} turrets are out of ammunition";

		reportPanel.Visible = View.ReportOpen && !View.Blocking;
		if (reportPanel.Visible)
		{
			string key = string.Join(",", View.Report.ConvertAll(r => $"{r.Stock}:{r.Made:0}:{r.Used:0}"));
			if (key != shownReport) { shownReport = key; FillReport(); }
			reportSpan.Text = (View.ReportSeconds >= 60 ? "last minute" : $"last {View.ReportSeconds} s (a full minute soon)") + " · I closes";
		}

		int used = 0;
		if (View.Markers && Camera != null && !View.Blocking)
			foreach (var m in View.MarkerList)
			{
				var at = new Vector3(m.X, m.Y, m.Z);
				if (Camera.IsPositionBehind(at)) continue;
				if (markerPool.Count <= used)
				{
					var l = L("", mono, 10, Ink); l.MouseFilter = Control.MouseFilterEnum.Ignore;
					var plate = Box(new Color(PlateLo, .86f), Danger, 1, 3); plate.SetContentMarginAll(3); plate.ContentMarginLeft = plate.ContentMarginRight = 6;
					l.AddThemeStyleboxOverride("normal", plate); root.AddChild(l); markerPool.Add(l);
				}
				var label = markerPool[used++]; label.Text = m.Text;
				((StyleBoxFlat)label.GetThemeStylebox("normal")).BorderColor = m.Bad ? Danger : Muted;
				label.AddThemeColorOverride("font_color", m.Bad ? Ink : Muted);
				label.Size = Vector2.Zero; label.Position = Camera.UnprojectPosition(at) - new Vector2(label.GetMinimumSize().X / 2, 10); label.Visible = true;
			}
		for (int i = used; i < markerPool.Count; i++) markerPool[i].Visible = false;
	}

	void BuildDiagnostics()
	{
		// Under the swarm banner, in the same style; a click finds the turret.
		ammoBanner = PlatePanel(10); ammoBanner.Visible = false; root.AddChild(ammoBanner);
		ammoBanner.AnchorLeft = ammoBanner.AnchorRight = .5f; ammoBanner.OffsetTop = 118; ammoBanner.GrowHorizontal = Control.GrowDirection.Both;
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); ammoBanner.AddChild(row);
		row.AddChild(L("!", display, 18, Danger)); ammoText = L("", display, 17, Ink); row.AddChild(ammoText);
		row.AddChild(L("· FIND TURRET", mono, 10, Muted));
		ammoBanner.MouseFilter = Control.MouseFilterEnum.Stop; ammoBanner.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
		ammoBanner.TooltipText = "Show a turret that is out of ammunition (gun turrets and mortars load gears from storage)";
		ammoBanner.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) OnAction?.Invoke("findTurret"); };
		PassClicks(ammoBanner);

		reportPanel = PlatePanel(14); reportPanel.Visible = false; root.AddChild(reportPanel);
		reportPanel.AnchorLeft = reportPanel.AnchorRight = .5f; reportPanel.OffsetTop = 160; reportPanel.GrowHorizontal = Control.GrowDirection.Both;
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 6); reportPanel.AddChild(col);
		var head = new HBoxContainer(); head.AddChild(L("PRODUCTION REPORT", display, 22, Ink)); head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		reportSpan = L("", mono, 10, Muted); head.AddChild(reportSpan); col.AddChild(head);
		reportRows = new VBoxContainer(); reportRows.AddThemeConstantOverride("separation", 3); col.AddChild(reportRows);
	}

	void FillReport()
	{
		foreach (var c in reportRows.GetChildren()) c.QueueFree();
		var grid = new GridContainer { Columns = 5 }; grid.AddThemeConstantOverride("h_separation", 22); grid.AddThemeConstantOverride("v_separation", 4); reportRows.AddChild(grid);
		foreach (var h in new[] { "ITEM", "STOCK", "MADE", "USED", "NET" }) grid.AddChild(L(h, mono, 10, Muted));
		foreach (var r in View.Report)
		{
			float net = r.Made - r.Used;
			grid.AddChild(L(r.Name, textMedium, 13, Ink));
			grid.AddChild(L($"{r.Stock} / {r.Capacity}", text, 13, r.Stock >= r.Capacity ? Signal : Ink));
			grid.AddChild(L(r.Made < .5f ? "—" : $"+{r.Made:0}", text, 13, Ok));
			grid.AddChild(L(r.Used < .5f ? "—" : $"−{r.Used:0}", text, 13, Muted));
			grid.AddChild(L(System.MathF.Abs(net) < .5f ? "0" : net > 0 ? $"+{net:0}" : $"−{-net:0}", textBold, 13, net < -.5f ? Danger : net > .5f ? Ok : Muted));
		}
	}
}
