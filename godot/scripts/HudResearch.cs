using Godot;

namespace Ironhaven;

// The research screen (T; owner-approved design, 2 Dec 2026: docs/plans/RESEARCH_AND_LONG_GAME.md §3.3). One column per
// tier; each research is a button: a click queues it (its needs must be done or queued ahead), another click takes it
// off. The header names what the offices work on, how fast and how long it has left. The world keeps running.
public partial class Hud
{
	PanelContainer researchPanel; ScrollContainer researchScroll; GridContainer researchGrid; Label researchHead, researchRate; string shownResearch = "";

	void UpdateResearch()
	{
		if (researchPanel == null)
		{
			researchPanel = PlatePanel(16); researchPanel.Visible = false; root.AddChild(researchPanel);
			researchPanel.AnchorLeft = researchPanel.AnchorRight = .5f; researchPanel.OffsetTop = 112; researchPanel.GrowHorizontal = Control.GrowDirection.Both;
			var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 8); researchPanel.AddChild(col);
			var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 12);
			head.AddChild(L("RESEARCH", display, 26, Ink)); head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
			var close = Btn("Close  (T)", 12); close.Pressed += () => OnAction?.Invoke("research"); head.AddChild(close);
			col.AddChild(head);
			researchHead = L("", text, 15, Ink); researchHead.AutowrapMode = TextServer.AutowrapMode.WordSmart; researchHead.CustomMinimumSize = new Vector2(760, 0); col.AddChild(researchHead);
			researchRate = L("", mono, 10, Muted); researchRate.AutowrapMode = TextServer.AutowrapMode.WordSmart; researchRate.CustomMinimumSize = new Vector2(760, 0); col.AddChild(researchRate); // wraps: the rate line ran past the panel
			researchGrid = new GridContainer { Columns = 3 }; researchGrid.AddThemeConstantOverride("h_separation", 14); researchGrid.AddThemeConstantOverride("v_separation", 6);
			// Scrolls when the tree is taller than the room above the build bar (content wave 1: nine tier-I researches).
			researchScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; col.AddChild(researchScroll);
			researchScroll.AddChild(researchGrid);
		}
		researchPanel.Visible = View.ResearchOpen && !View.Blocking;
		if (!researchPanel.Visible) { shownResearch = ""; return; }
		researchScroll.CustomMinimumSize = new Vector2(0, Mathf.Max(280, GetViewport().GetVisibleRect().Size.Y - 112 - 110 - 250));
		researchHead.Text = View.ResearchLine;
		researchRate.Text = View.ResearchRate;
		string key = string.Join(",", View.Techs.ConvertAll(t => t.Id + t.State + (int)t.Points));
		if (key == shownResearch) return;
		shownResearch = key;
		foreach (var c in researchGrid.GetChildren()) c.QueueFree();
		// Three columns, one per tier, filled row by row.
		var tiers = new System.Collections.Generic.List<ColonyView.TechRow>[3];
		for (int i = 0; i < 3; i++) tiers[i] = View.Techs.FindAll(t => t.Tier == i + 1);
		for (int i = 0; i < 3; i++)
			researchGrid.AddChild(L($"{new[] { "I", "II", "III" }[i]} · {ColonySim.TierNames[i + 1].ToUpperInvariant()}", mono, 10, BrassHi));
		int rows = System.Math.Max(tiers[0].Count, System.Math.Max(tiers[1].Count, tiers[2].Count));
		for (int r = 0; r < rows; r++)
			for (int i = 0; i < 3; i++)
				researchGrid.AddChild(r < tiers[i].Count ? TechButton(tiers[i][r]) : new Control());
	}

	Control TechButton(ColonyView.TechRow t)
	{
		bool done = t.State == "done", active = t.State == "active", queued = t.State.StartsWith("queued"), open = t.State == "open", era = t.Id.StartsWith("era");
		var p = new PanelContainer { CustomMinimumSize = new Vector2(250, 66) };
		var s = Box(done ? new Color("#1c2a22") : Well, active ? Signal : queued ? Sea : era ? Brass : new Color(0, 0, 0, .8f), active || queued || era ? 2 : 1, 3);
		s.SetContentMarginAll(7); p.AddThemeStyleboxOverride("panel", s);
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 1); p.AddChild(col);
		var top = new HBoxContainer();
		top.AddChild(L(t.Name, textMedium, 13, done ? Ok : Ink));
		top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		string tag = done ? "DONE" : active ? $"{(int)t.Points} / {t.Cost}" : queued ? "QUEUED " + t.State[6..] : open ? $"{t.Cost} PTS" : "LOCKED";
		top.AddChild(L(tag, mono, 10, done ? Ok : active ? Signal : queued ? Sea : open ? Muted : Dim));
		col.AddChild(top);
		var gives = L(t.Gives, text, 11, Muted); gives.AutowrapMode = TextServer.AutowrapMode.WordSmart; gives.CustomMinimumSize = new Vector2(236, 0); col.AddChild(gives);
		if (!done && t.Price != "") col.AddChild(L("Costs " + t.Price, mono, 9, Muted));
		if (t.Needs != "") col.AddChild(L("Needs " + t.Needs, mono, 9, Dim));
		if (active) { var bar = new ProgressBar { MaxValue = t.Cost, Value = t.Points, ShowPercentage = false, CustomMinimumSize = new Vector2(0, 4) }; col.AddChild(bar); }
		if (!done && t.State != "locked")
		{
			p.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
			p.TooltipText = queued || active ? "Click to take it off the queue" : "Click to queue it";
			string id = t.Id;
			p.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) OnAction?.Invoke("research:" + id); };
			// The text inside took the click (only the border queued; hand play 3 Dec 2026): everything inside lets it through.
			PassClicks(p);
		}
		else if (!done) { p.Modulate = new Color(1, 1, 1, .55f); p.TooltipText = "Needs " + t.Needs; }
		return p;
	}
}
