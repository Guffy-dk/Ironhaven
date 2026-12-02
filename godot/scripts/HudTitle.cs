using Godot;

namespace Ironhaven;

// The title screen and the end-of-game screen (owner, 1 Dec 2026: "why is there no start menu before you play? why is
// there no difficulty selector?"). The title stands over the island with the HUD hidden: Continue (when a save
// exists), New game (then Easy, Normal or Hard, each saying what it changes), Settings, Quit. When the lighthouse
// falls or the last swarm is beaten, a panel under the banner offers Try again, Main menu and Quit.
public partial class Hud
{
	Control titleLayer; VBoxContainer titleMain, titleSettings; HBoxContainer titleDifficulty; Button continueButton;
	Button tDisplay, tVsync, tQuality, tSound, tMusic, tAmbience;
	PanelContainer endPanel; Label endSummary;

	void BuildTitle()
	{
		titleLayer = new Control { MouseFilter = Control.MouseFilterEnum.Stop };
		titleLayer.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(titleLayer);
		// A dark wash from the left so the menu reads over the moving island.
		var shade = new TextureRect { MouseFilter = Control.MouseFilterEnum.Ignore, StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
		var grad = new Gradient(); grad.SetColor(0, new Color(.03f, .05f, .06f, .9f)); grad.SetColor(1, new Color(.03f, .05f, .06f, .05f));
		shade.Texture = new GradientTexture2D { Gradient = grad, Width = 256, Height = 4, FillFrom = new Vector2(0, 0), FillTo = new Vector2(1, 0) };
		shade.SetAnchorsPreset(Control.LayoutPreset.FullRect); shade.AnchorRight = .62f;
		titleLayer.AddChild(shade);

		var column = new VBoxContainer { Position = new Vector2(96, 150) };
		column.AddThemeConstantOverride("separation", 10);
		titleLayer.AddChild(column);
		var logo = L("IRONHAVEN", display, 104, BrassHi);
		logo.AddThemeConstantOverride("outline_size", 8); logo.AddThemeColorOverride("font_outline_color", PlateLo);
		column.AddChild(logo);
		column.AddChild(L("Build a harbour industry. Research, hold the lighthouse and light the Great Beacon.", text, 20, Ink));
		column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 26) });

		titleMain = new VBoxContainer(); titleMain.AddThemeConstantOverride("separation", 10); column.AddChild(titleMain);
		continueButton = TitleButton("Continue", "continue", titleMain);
		TitleButton("New game", "newGame", titleMain);
		TitleButton("Settings", "settings", titleMain);
		titleSettings = new VBoxContainer(); titleSettings.AddThemeConstantOverride("separation", 8); titleMain.AddChild(titleSettings);
		tDisplay = TitleButton("", "fullscreen", titleSettings); tVsync = TitleButton("", "vsync", titleSettings); tQuality = TitleButton("", "quality", titleSettings); tSound = TitleButton("", "sound", titleSettings);
		tMusic = TitleButton("", "music", titleSettings); tAmbience = TitleButton("", "ambience", titleSettings);
		TitleButton("Quit to desktop", "quit", titleMain);

		// New game: one card per difficulty, saying what it changes.
		titleDifficulty = new HBoxContainer(); titleDifficulty.AddThemeConstantOverride("separation", 16); column.AddChild(titleDifficulty);
		foreach (var (level, rules) in ColonySim.Difficulties)
		{
			var card = PlatePanel(16); card.CustomMinimumSize = new Vector2(300, 250); titleDifficulty.AddChild(card);
			var c = new VBoxContainer(); c.AddThemeConstantOverride("separation", 8); card.AddChild(c);
			c.AddChild(L(rules.Name.ToUpperInvariant(), display, 34, level == ColonySim.Difficulty.Normal ? BrassHi : Ink));
			var blurb = L(rules.Blurb, text, 15, Muted); blurb.AutowrapMode = TextServer.AutowrapMode.WordSmart; blurb.CustomMinimumSize = new Vector2(268, 0); c.AddChild(blurb);
			c.AddChild(L($"{rules.Wood} wood · {rules.Plate} plates · {rules.Sentries} sentries", mono, 11, Dim));
			c.AddChild(new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill });
			var start = Btn("Start " + rules.Name.ToLowerInvariant(), 17, level == ColonySim.Difficulty.Normal); start.CustomMinimumSize = new Vector2(0, 44);
			var action = "start:" + level; start.Pressed += () => OnAction?.Invoke(action); c.AddChild(start);
		}
		// Tutorial on or off for the game about to start (owner, 2 Dec 2026), remembered between launches.
		// Campaign or Endless (owner-approved design §4.2, 2 Dec 2026).
		modeButton = TitleButton("", "endlessToggle", null); modeButton.CustomMinimumSize = new Vector2(420, 44); modeButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; column.AddChild(modeButton);
		tutorialButton = TitleButton("", "tutorialToggle", null); tutorialButton.CustomMinimumSize = new Vector2(420, 44); tutorialButton.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; column.AddChild(tutorialButton);
		loadingLabel = L("Loading the harbour…", display, 34, BrassHi); loadingLabel.Visible = false; column.AddChild(loadingLabel);
		var back = TitleButton("‹ Back", "titleBack", null); back.CustomMinimumSize = new Vector2(160, 40); back.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin; column.AddChild(back); backButton = back;

		var version = L(View.Version, mono, 13, Dim, HorizontalAlignment.Right);
		version.AnchorLeft = version.AnchorRight = 1; version.AnchorTop = version.AnchorBottom = 1;
		version.OffsetLeft = -260; version.OffsetRight = -24; version.OffsetTop = -40; version.OffsetBottom = -16;
		titleLayer.AddChild(version);
	}
	Button backButton, tutorialButton, modeButton; Label loadingLabel;

	Button TitleButton(string label, string action, VBoxContainer into)
	{
		var b = Btn(label, 19); b.CustomMinimumSize = new Vector2(340, 50); b.Alignment = HorizontalAlignment.Left;
		b.Pressed += () => OnAction?.Invoke(action); into?.AddChild(b); return b;
	}

	void UpdateTitle()
	{
		if (titleLayer == null) { if (!View.TitleOpen) return; BuildTitle(); }
		titleLayer.Visible = View.TitleOpen;
		root.Visible = !View.TitleOpen;
		if (!View.TitleOpen) return;
		bool main = View.TitleStep == "main";
		bool loading = View.TitleStep == "loading";
		titleMain.Visible = main; titleDifficulty.Visible = backButton.Visible = tutorialButton.Visible = modeButton.Visible = !main && !loading;
		modeButton.Text = View.EndlessPick ? "   Mode:  Endless · no goal, the swarms never stop" : "   Mode:  Campaign · research the tree and light the Great Beacon";
		loadingLabel.Visible = loading;
		tutorialButton.Text = View.TutorialPick ? "   Tutorial for new players:  ON" : "   Tutorial for new players:  OFF";
		continueButton.Visible = View.HasSave;
		titleSettings.Visible = View.SettingsOpen;
		tDisplay.Text = "   Display: " + (View.Fullscreen ? "Full screen" : "Window");
		tVsync.Text = "   VSync: " + (View.VSync ? "On" : "Off");
		tQuality.Text = "   Graphics: " + View.Quality;
		tSound.Text = "   Effects: " + SoundText(View.SoundVolume);
		tMusic.Text = "   Music: " + SoundText(View.MusicVolume); tAmbience.Text = "   Ambience: " + SoundText(View.AmbienceVolume);
	}

	// Won or lost: what was reached, and the way on.
	HBoxContainer endRow; string shownEnd = "";
	void UpdateEnd()
	{
		if (endPanel == null)
		{
			endPanel = PlatePanel(18); root.AddChild(endPanel); endPanel.Visible = false;
			endPanel.AnchorLeft = endPanel.AnchorRight = .5f; endPanel.AnchorTop = endPanel.AnchorBottom = .5f;
			endPanel.OffsetTop = 90; endPanel.GrowHorizontal = Control.GrowDirection.Both; endPanel.GrowVertical = Control.GrowDirection.End;
			var c = new VBoxContainer(); c.AddThemeConstantOverride("separation", 10); endPanel.AddChild(c);
			endSummary = L("", text, 17, Ink, HorizontalAlignment.Center); endSummary.CustomMinimumSize = new Vector2(440, 0); c.AddChild(endSummary);
			endRow = new HBoxContainer(); endRow.AddThemeConstantOverride("separation", 10); endRow.Alignment = BoxContainer.AlignmentMode.Center; c.AddChild(endRow);
		}
		endPanel.Visible = View.GameOver && !View.MenuOpen;
		// Won: Continue endlessly first (beta plan B4). Lost: retry from the checkpoint before this swarm when there is one.
		string key = View.GameWon + "|" + View.RetryLabel;
		if (endPanel.Visible && key != shownEnd)
		{
			shownEnd = key;
			foreach (var old in endRow.GetChildren()) old.QueueFree();
			var buttons = new System.Collections.Generic.List<(string, string, bool)>();
			if (View.GameWon) buttons.Add(("Continue endlessly", "endless", true));
			else if (View.RetryLabel != null) buttons.Add((View.RetryLabel, "retry", true));
			buttons.Add(("Try again", "restart", buttons.Count == 0)); buttons.Add(("Main menu", "mainMenu", false)); buttons.Add(("Quit", "quit", false));
			foreach (var (label, action, brass) in buttons)
			{
				var b = Btn(label, 16, brass); b.CustomMinimumSize = new Vector2(150, 44); b.Pressed += () => OnAction?.Invoke(action); endRow.AddChild(b);
			}
		}
		endSummary.Text = View.Summary ?? "";
	}
}
