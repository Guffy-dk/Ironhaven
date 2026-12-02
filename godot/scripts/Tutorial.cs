using Godot;

namespace Ironhaven;

// The tutorial (owner, 2 Dec 2026: "Add a tutorial for new players, that you can skip if you don't want it. The fact you
// need sawmill first and drill is not written anywhere or made obvious from the start"). Chosen on the difficulty
// screen (on by default, remembered). It opens with how the economy works, then shows one coach card per first-steps
// goal (Objectives.cs): what to build, why now, and the build card to use, which is highlighted. Each card pauses the
// game; building still works while paused, and "Got it" lets the game run. "Skip tutorial" ends it at any point; the
// small First steps panel stays either way.
public partial class HarbourSlice
{
	static bool? pendingTutorial; // carried from the difficulty screen through the scene reload
	const int TutorialIntro = -1, TutorialEnd = 99;

	public static readonly string IntroTitle = "Welcome to Ironhaven";
	public static readonly string IntroBody =
		"Hold the lighthouse through 25 swarms by building a harbour industry.\n\n" +
		"Everything you build is paid from storage, mostly with wood and iron plates. You start with a little of each, " +
		"so your first job is to make more, in this order:\n" +
		"  1.  a sawmill, for wood\n  2.  an iron drill on the ore field, for iron ore\n" +
		"  3.  a smelter, fed by a belt from the drill, which turns ore into plates\n  4.  a belt home, so the plates reach storage\n" +
		"Then gears for ammunition, and guns before the first swarm lands.\n\n" +
		"The game is paused while a card is open. You can build while paused, and Space pauses or resumes at any time.";
	public static readonly string EndBody =
		"You have a working harbour and have held your first swarm. The panel on the left now shows harbour goals: " +
		"more storage, upgrades, copper, circuits, steel and light, one step at a time, each toward stronger defences.";

	// A ring and a label on the ground where the tutorial suggests building; gone once that step is done.
	MeshInstance3D markRing; Label3D markLabel; int markX, markZ;
	void ShowMark(int x, int z, string text, float size = 1)
	{
		if (markRing == null)
		{
			markRing = new MeshInstance3D
			{
				Mesh = new TorusMesh { InnerRadius = 1.9f, OuterRadius = 2.15f, Rings = 48, RingSegments = 4 }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
				MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color("#5fb3d9"), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded },
			};
			markLabel = new Label3D { Billboard = BaseMaterial3D.BillboardModeEnum.Enabled, FontSize = 64, OutlineSize = 12, Modulate = new Color("#cfeaf5"), NoDepthTest = true, PixelSize = .01f };
			AddChild(markRing); AddChild(markLabel);
		}
		markRing.Position = new Vector3(x, Height(x, z) + .1f, z); markRing.Scale = new Vector3(size, .3f, size);
		// A small mark (an outlet tile) sits beside a building, whose level badge hid a label at roof height (hand test).
		markLabel.Position = new Vector3(x, Height(x, z) + (size < 1 ? 1.2f : 3f), z + (size < 1 ? 1.8f : 0)); markLabel.Text = text;
		markRing.Visible = markLabel.Visible = true; markX = x; markZ = z;
	}

	void UpdateTutorial(int goal)
	{
		// The ring belongs to the step that placed it, and goes once that step is met.
		if (markRing != null && (!colony.Tutorial || goal != colony.TutorialShown || sim.At(markX, markZ) is { } built && built.Kind.Role != ColonySim.Role.Belt))
			markRing.Visible = markLabel.Visible = false; // also once something is built on it
		if (!colony.Tutorial) { colony.CoachCard = null; return; }
		int want = colony.TutorialShown == -2 ? TutorialIntro : !Objectives.IsFirstStep(goal) ? TutorialEnd : goal;
		// The welcome card waits for its button; a step card gives way as soon as the player finishes the step.
		if (colony.TutorialShown == TutorialIntro && colony.CoachOpen) want = TutorialIntro;
		if (colony.TutorialShown >= 0 && want >= 0 && want < colony.TutorialShown) want = colony.TutorialShown; // never a step back
		if (want != colony.TutorialShown)
		{
			colony.TutorialShown = want; colony.CoachOpen = true; gamePaused = true;
			if (colony.ActiveTool != null) Place(null); // the last step's tool is put away with its card
			if (want == TutorialIntro) { colony.CoachStep = "TUTORIAL"; colony.CoachTitle = IntroTitle; colony.CoachBody = IntroBody; colony.CoachOk = "Show me the first step"; }
			else if (want == TutorialEnd) { colony.CoachStep = "TUTORIAL COMPLETE"; colony.CoachTitle = "The harbour is yours"; colony.CoachBody = EndBody; colony.CoachOk = "Finish tutorial"; }
			else
			{
				var g = Objectives.Goals[want];
				colony.CoachStep = $"TUTORIAL · STEP {want + 1} OF {Objectives.FirstSteps}";
				colony.CoachTitle = g.Title; colony.CoachBody = g.Why; colony.CoachOk = "Got it"; // the hint stays in the small First steps panel
				if (g.Tab != null) colony.ActiveTab = g.Tab;
				// Cut wood: the opening view has no trees in reach, so the camera goes to the nearest good grove.
				if (g.Card == "sawmill" && sim.SawmillSpot(0, 0) is { } spot)
				{
					// Framed a little north of the spot, so it sits below the card rather than under it.
					camera.Focus = new Vector3(spot.x, camera.Focus.Y, spot.z - 5);
					ShowMark(spot.x, spot.z, "Sawmill here");
					colony.CoachBody += "\n\nThe camera has moved to a grove: the blue ring marks a good spot.";
				}
				// Smelter: in line with the player's drill, so a short straight belt joins the amber arrow to the blue one.
				if (g.Card == "smelter" && sim.Buildings.Find(b => b.Kind.Id == "drill") is { } d)
				{
					var (dx, dz) = ColonySim.Dirs[d.Dir];
					int sx = d.X + dx * 6, sz = d.Z + dz * 6;
					if (sim.Blocker("smelter", sx, sz) == null)
					{
						camera.Focus = new Vector3(sx, camera.Focus.Y, sz - 5);
						ShowMark(sx, sz, "Smelter here");
						colony.CoachBody += "\n\nThe blue ring marks a spot in line with your drill: place the smelter there without turning it, then belt the three tiles between.";
					}
				}
				// Plates home: the belt must begin on the smelter's outlet tile (hand test 2 Dec 2026: a belt began one tile off).
				if (g.Card == "belt" && sim.Buildings.Find(b => b.Kind.Id == "smelter") is { } sm)
				{
					var (ox, oz) = ColonySim.Edge(sm.X, sm.Z, sm.Kind.Size, sm.Dir);
					camera.Focus = new Vector3(ox, camera.Focus.Y, oz - 5);
					ShowMark(ox, oz, "Belt starts here", .3f);
					colony.CoachBody += "\n\nThe small ring is the smelter's outlet: start the conveyor on that tile.";
				}
				// Gears: the assembler's back must touch the lighthouse's 3×3 tower, not just its wider stone base.
				if (g.Card == "assembler" && sim.StorageSpot("assembler") is { } at)
				{
					camera.Focus = new Vector3(at.x, camera.Focus.Y, at.z - 5);
					ShowMark(at.x, at.z, "Assembler here");
					placeDir = at.dir;
					colony.CoachBody += at.dir == 0
						? "\n\nThe blue ring marks a spot with its back on the lighthouse."
						: "\n\nThe blue ring marks a spot with its back on the lighthouse; the assembler is already turned to fit.";
				}
				// Guns: toward the coast the first swarm lands on (hand test 2 Dec 2026: nothing said where that was).
				if (g.Card == "gunTurret" && sim.GunSpot() is { } gun)
				{
					camera.Focus = new Vector3(gun.x, camera.Focus.Y, gun.z - 5);
					ShowMark(gun.x, gun.z, "Guns here");
					colony.CoachBody += $"\n\nThis swarm lands {colony.SwarmSide.ToLowerInvariant()} (the panel says so, and the minimap marks the coast in red). The blue ring is a good first gun spot; put the others beside it.";
				}
				if (g.Card == "drill" && sim.DrillSpot(0, 0) is { } ore)
				{
					camera.Focus = new Vector3(ore.x, camera.Focus.Y, ore.z - 5);
					ShowMark(ore.x, ore.z, "Iron drill here");
					colony.CoachBody += "\n\nThe blue ring marks a spot with ore under all nine tiles.";
				}
			}
		}
		colony.CoachCard = Objectives.IsFirstStep(want) ? Objectives.Goals[want].Card : null;
	}

	// Coach card buttons: "coachOk" closes the card and lets the game run; "coachSkip" ends the tutorial.
	bool TutorialAct(string action)
	{
		switch (action)
		{
			case "coachOk":
				colony.CoachOpen = false; gamePaused = false;
				if (colony.TutorialShown == TutorialEnd) colony.Tutorial = false;
				return true;
			case "coachSkip":
				colony.CoachOpen = false; colony.Tutorial = false; colony.CoachCard = null; gamePaused = false;
				Say("Tutorial skipped. The First steps panel still shows the next goal.");
				return true;
			case "tutorialToggle":
				colony.TutorialPick = !colony.TutorialPick; StoreTutorialPick();
				return true;
		}
		return false;
	}

	void StoreTutorialPick()
	{
		var cfg = new ConfigFile(); cfg.Load(SettingsPath);
		cfg.SetValue("game", "tutorial", colony.TutorialPick); cfg.Save(SettingsPath); cfg.Dispose();
	}
	void LoadTutorialPick()
	{
		var cfg = new ConfigFile();
		if (cfg.Load(SettingsPath) == Error.Ok) colony.TutorialPick = (bool)cfg.GetValue("game", "tutorial", true);
		cfg.Dispose();
	}
}

public partial class Hud
{
	PanelContainer coachPanel; Label coachStep, coachTitle, coachBody; Button coachOk, coachSkip;

	void UpdateCoach()
	{
		if (coachPanel == null)
		{
			coachPanel = PlatePanel(18); root.AddChild(coachPanel);
			coachPanel.AnchorLeft = coachPanel.AnchorRight = .5f; coachPanel.AnchorTop = coachPanel.AnchorBottom = 0;
			coachPanel.OffsetTop = 92; coachPanel.GrowHorizontal = Control.GrowDirection.Both; coachPanel.GrowVertical = Control.GrowDirection.End;
			var c = new VBoxContainer(); c.AddThemeConstantOverride("separation", 10); coachPanel.AddChild(c);
			coachStep = L("", mono, 12, Brass); c.AddChild(coachStep);
			coachTitle = L("", display, 30, BrassHi); c.AddChild(coachTitle);
			coachBody = L("", text, 16, Ink); coachBody.AutowrapMode = TextServer.AutowrapMode.WordSmart; coachBody.CustomMinimumSize = new Vector2(560, 0); c.AddChild(coachBody);
			var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); c.AddChild(row);
			coachOk = Btn("Got it", 16, true); coachOk.CustomMinimumSize = new Vector2(220, 44); coachOk.FocusMode = Control.FocusModeEnum.None;
			coachOk.Pressed += () => OnAction?.Invoke("coachOk"); row.AddChild(coachOk);
			var skip = coachSkip = Btn("Skip tutorial", 14); skip.CustomMinimumSize = new Vector2(160, 44); skip.FocusMode = Control.FocusModeEnum.None;
			skip.Pressed += () => OnAction?.Invoke("coachSkip"); row.AddChild(skip);
		}
		coachPanel.Visible = View.Tutorial && View.CoachOpen && !View.MenuOpen && !View.HelpOpen;
		if (!coachPanel.Visible) return;
		coachStep.Text = View.CoachStep; coachTitle.Text = View.CoachTitle; coachBody.Text = View.CoachBody; coachOk.Text = View.CoachOk; coachSkip.Visible = View.CoachStep != "TUTORIAL COMPLETE"; // nothing left to skip
		coachPanel.Size = Vector2.Zero;
		var screen = GetViewport().GetVisibleRect().Size;
		coachPanel.Position = new Vector2((screen.X - coachPanel.Size.X) / 2, 92); // centred by hand: anchors grew it to the right only
	}
}
