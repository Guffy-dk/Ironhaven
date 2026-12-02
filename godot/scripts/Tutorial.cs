using System;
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
	// Short on purpose (owner, 2 Dec 2026: "tutorial should not take forever and common stuff should be excluded. Just
	// stuff that is totally unique to ironhaven should be shown"): drills, smelters and belts work as in any factory game
	// and are left to the First steps panel.
	public static readonly string IntroBody =
		"Hold the lighthouse while the swarms come, every few minutes and stronger with time. Everything is paid from storage, which is the lighthouse (500 of each item), " +
		"mostly with wood and iron plates.\n\n" +
		"Drills, smelters and belts work as you would expect; the panel on the left lists the opening goals. " +
		"These cards show only what works differently here. Space pauses, and you can build while paused.";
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

	static int CoachSteps => Objectives.Goals.FindAll(g => g.Coach && Objectives.IsFirstStep(Objectives.Goals.IndexOf(g))).Count;
	static int CoachNumber(int goal) { int n = 0; for (int i = 0; i <= goal; i++) if (Objectives.Goals[i].Coach) n++; return n; }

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
			colony.TutorialShown = want;
			if (want == TutorialEnd)
			{
				// No closing card: the tutorial simply ends after the first swarm.
				colony.Tutorial = false; colony.CoachOpen = false; colony.CoachCard = null;
				Say("Tutorial done. The panel on the left now shows harbour goals.");
				return;
			}
			var step = want >= 0 ? Objectives.Goals[want] : null;
			if (step != null && !step.Coach)
			{
				// A common step: no card, no pause, the panel's hint is enough. A card that paused the game and was answered by
				// building rather than "Got it" lets the game run again (hand test: it stayed paused with nothing on screen).
				if (colony.CoachOpen) gamePaused = false;
				colony.CoachOpen = false;
			}
			else
			{
				colony.CoachOpen = true; gamePaused = true;
				if (colony.ActiveTool != null) Place(null); // the last step's tool is put away with its card
			}
			if (want == TutorialIntro) { colony.CoachStep = "TUTORIAL"; colony.CoachTitle = IntroTitle; colony.CoachBody = IntroBody; colony.CoachOk = "Start"; }
			else if (step.Coach)
			{
				var g = step;
				colony.CoachStep = $"TUTORIAL · {CoachNumber(want)} OF {CoachSteps}";
				colony.CoachTitle = g.Title; colony.CoachBody = g.Why; colony.CoachOk = "Got it";
				if (g.Tab != null) colony.ActiveTab = g.Tab;
				// Cut wood: the opening view has no trees in reach, so the camera goes to the nearest good grove.
				if (g.Card == "sawmill" && sim.SawmillSpot(0, 0) is { } spot)
				{
					camera.Focus = new Vector3(spot.x, camera.Focus.Y, spot.z - 5); // framed below the card
					ShowMark(spot.x, spot.z, "Sawmill here");
				}
				// Gears: the assembler's back must touch the lighthouse's 3×3 tower, not just its wider stone base.
				if (g.Card == "assembler" && sim.StorageSpot("assembler") is { } at)
				{
					camera.Focus = new Vector3(at.x, camera.Focus.Y, at.z - 5);
					ShowMark(at.x, at.z, "Assembler here");
					placeDir = at.dir;
				}
				// Guns: toward the coast the first swarm lands on.
				if (g.Card == "gunTurret" && sim.GunSpot() is { } gun)
				{
					camera.Focus = new Vector3(gun.x, camera.Focus.Y, gun.z - 5);
					ShowMark(gun.x, gun.z, "Guns here");
					colony.CoachBody += $" This one lands {colony.SwarmSide.ToLowerInvariant()}.";
				}
			}
		}
		colony.CoachCard = Objectives.IsFirstStep(want) ? Objectives.Goals[want].Card : null;
		// Field training (beta plan B5): a ring on the ground where the step's building should go, also for the steps without a
		// card. The iron drill goes on the richest ore near the lighthouse; the smelter a few tiles toward home from it.
		if (want >= 0 && want < TutorialEnd && (markRing == null || !markRing.Visible))
		{
			var card = Objectives.Goals[want].Card;
			if (card == "drill" && sim.DrillSpot(0, 0) is { } ore) { ShowMark(ore.x, ore.z, "Iron drill here"); FrameMark(want, ore.x, ore.z); }
			else if (card == "smelter" && sim.Buildings.Find(b => b.Kind.Id == "drill") is { } drill)
			{
				// In line with the drill's outlet, turned the same way, so a straight belt from the amber arrow reaches the
				// smelter's blue arrow (beta test: a ring off the outlet's row left the belt beside the input).
				var (ox, oz) = ColonySim.Edge(drill.X, drill.Z, drill.Kind.Size, drill.Dir); var (dx, dz) = ColonySim.Dirs[drill.Dir];
				for (int gap = 5; gap <= 8; gap++)
				{
					int sx = ox + dx * gap, sz = oz + dz * gap;
					if (sim.Blocker("smelter", sx, sz) != null) continue;
					ShowMark(sx, sz, "Smelter here"); FrameMark(want, sx, sz); placeDir = drill.Dir; break;
				}
			}
		}
	}
	// The camera goes to a step's ring once, when the step begins (hand test: the drill ring lay off screen).
	int framedStep = -3;
	void FrameMark(int step, int x, int z)
	{
		if (framedStep == step) return;
		framedStep = step; camera.Focus = new Vector3(x, camera.Focus.Y, z - 5);
	}
	// Coach card buttons: "coachOk" closes the card and lets the game run; "coachSkip" ends the tutorial.
	bool TutorialAct(string action)
	{
		switch (action)
		{
			case "coachOk":
				colony.CoachOpen = false; gamePaused = false;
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
		coachStep.Text = View.CoachStep; coachTitle.Text = View.CoachTitle; coachBody.Text = View.CoachBody; coachOk.Text = View.CoachOk; 
		coachPanel.Size = Vector2.Zero;
		var screen = GetViewport().GetVisibleRect().Size;
		coachPanel.Position = new Vector2((screen.X - coachPanel.Size.X) / 2, 92); // centred by hand: anchors grew it to the right only
	}
}
