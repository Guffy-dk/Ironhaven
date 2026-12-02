using System.Collections.Generic;
using Godot;

namespace Ironhaven;

// Settings in four pages (beta plan B2): Display, Audio, Controls and Gameplay. One panel serves the title screen and
// the Esc menu; Back or Esc returns to where it was opened.
public partial class Hud
{
	public static readonly string[] SettingsPages = { "Display", "Audio", "Controls", "Gameplay" };
	PanelContainer settingsPanel; Label fpsLabel;
	readonly Dictionary<string, VBoxContainer> settingsPage = new(); readonly Dictionary<string, Button> settingsTab = new();
	Button sWindow, sVsync, sQuality, sScale, sFps, sEffects, sMusic, sAmbience, sPan, sZoom, sEdge, sAutosave, sTutorial, sFocus;

	Button SettingButton(string action, VBoxContainer into) { var b = MenuButton("", action, into); b.CustomMinimumSize = new Vector2(520, 38); b.Alignment = HorizontalAlignment.Left; return b; }
	Label SettingNote(string s, VBoxContainer into) { var l = L(s, text, 13, Muted); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.CustomMinimumSize = new Vector2(520, 0); into.AddChild(l); return l; }

	void BuildSettings()
	{
		settingsPanel = PlatePanel(18); AddChild(settingsPanel); settingsPanel.Visible = false; // on the layer itself, above the title screen too
		Centre(settingsPanel);
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 8); settingsPanel.AddChild(col);
		col.AddChild(L("SETTINGS", display, 30, Ink, HorizontalAlignment.Center));
		var tabs = new HBoxContainer(); tabs.AddThemeConstantOverride("separation", 6); tabs.Alignment = BoxContainer.AlignmentMode.Center; col.AddChild(tabs);
		foreach (var p in SettingsPages)
		{
			var page = p; var tab = Btn(p, 15); tab.CustomMinimumSize = new Vector2(124, 36); tab.Pressed += () => OnAction?.Invoke("settingsPage:" + page); tabs.AddChild(tab); settingsTab[p] = tab;
			var box = new VBoxContainer(); box.AddThemeConstantOverride("separation", 6); box.CustomMinimumSize = new Vector2(520, 360); col.AddChild(box); settingsPage[p] = box;
		}

		var d = settingsPage["Display"];
		sWindow = SettingButton("fullscreen", d); sVsync = SettingButton("vsync", d); sQuality = SettingButton("quality", d); sScale = SettingButton("uiScale", d); sFps = SettingButton("fps", d);
		SettingNote("Graphics: High has global illumination. Medium drops it. Low also drops volumetric fog, ambient occlusion and soft shadows and draws the world at 77 % resolution. UI scale makes the panels and text larger or smaller.", d);

		var a = settingsPage["Audio"];
		sEffects = SettingButton("sound", a); sMusic = SettingButton("music", a); sAmbience = SettingButton("ambience", a);
		SettingNote("Each volume steps Off · 33 % · 66 % · 100 %. Music changes with the swarms; ambience is the sea and the gulls.", a);

		var c = settingsPage["Controls"];
		sPan = SettingButton("panSpeed", c); sZoom = SettingButton("zoomSpeed", c); sEdge = SettingButton("edgePan", c);
		foreach (var line in new[]
		{
			"WASD or arrows  move the camera  ·  Shift  faster  ·  wheel  zoom  ·  middle mouse  drag",
			"Z X J C V  build tabs  ·  1–9, 0  pick a card  ·  R  rotate  ·  Esc or right click  cancel",
			"U  upgrade  ·  P  pause  ·  Q  dismantle  ·  M  move  ·  F  sorter item",
			"Ctrl+C / Ctrl+V  copy and paste  ·  Ctrl+Z  take back the last build",
			"T  research  ·  I  production report  ·  B  idle buildings  ·  L  aim the light  ·  F1  help",
		}) { var k = L(line, mono, 12, Muted); k.AutowrapMode = TextServer.AutowrapMode.WordSmart; k.CustomMinimumSize = new Vector2(520, 0); c.AddChild(k); }
		SettingNote("Keys cannot be rebound yet (a known issue in this test build).", c);

		var g = settingsPage["Gameplay"];
		sAutosave = SettingButton("autosave", g); sTutorial = SettingButton("tutorialToggle", g); sFocus = SettingButton("pauseUnfocused", g);
		SettingNote("Autosave writes one slot that is overwritten each time; a checkpoint is also saved before each swarm. The tutorial setting applies to the next new game.", g);

		var back = Btn("Back  (Esc)", 16); back.CustomMinimumSize = new Vector2(300, 40); back.Pressed += () => OnAction?.Invoke("settings"); col.AddChild(back);
		back.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;

		// The frame counter for testers (Display page).
		fpsLabel = L("", mono, 12, Ink); fpsLabel.MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(fpsLabel);
		fpsLabel.AnchorLeft = fpsLabel.AnchorRight = .5f; fpsLabel.OffsetLeft = -40; fpsLabel.OffsetRight = 40; fpsLabel.OffsetTop = 58; fpsLabel.HorizontalAlignment = HorizontalAlignment.Center;
	}

	void UpdateSettings()
	{
		if (settingsPanel == null) BuildSettings();
		settingsPanel.Visible = View.SettingsOpen;
		if (settingsPanel.Visible && settingsPanel.GetIndex() != GetChildCount() - 1) MoveChild(settingsPanel, -1);
		foreach (var p in SettingsPages)
		{
			settingsPage[p].Visible = View.SettingsPage == p;
			settingsTab[p].Modulate = View.SettingsPage == p ? new Color(1.3f, 1.15f, .8f) : new Color(.8f, .8f, .8f);
		}
		sWindow.Text = "Window: " + (View.Fullscreen ? "Full screen" : "Windowed");
		sVsync.Text = "VSync: " + (View.VSync ? "On" : "Off");
		sQuality.Text = "Graphics: " + View.Quality;
		sScale.Text = $"UI scale: {View.UiScale} %";
		sFps.Text = "Frame counter: " + (View.ShowFps ? "On" : "Off");
		sEffects.Text = "Effects: " + SoundText(View.SoundVolume);
		sMusic.Text = "Music: " + SoundText(View.MusicVolume);
		sAmbience.Text = "Ambience: " + SoundText(View.AmbienceVolume);
		sPan.Text = "Camera speed: " + View.PanSpeed;
		sZoom.Text = "Zoom speed: " + View.ZoomSpeed;
		sEdge.Text = "Edge scrolling: " + (View.EdgePan ? "On (the mouse at the screen edge moves the camera)" : "Off");
		sAutosave.Text = "Autosave: " + (View.AutosaveMinutes > 0 ? $"every {View.AutosaveMinutes} minutes" : "Off");
		sTutorial.Text = "Tutorial for new games: " + (View.TutorialPick ? "On" : "Off");
		sFocus.Text = "Pause when the game is in the background: " + (View.PauseUnfocused ? "On" : "Off");
		fpsLabel.Visible = View.ShowFps && !View.TitleOpen;
		if (fpsLabel.Visible) fpsLabel.Text = $"{Engine.GetFramesPerSecond():0} fps";
	}
}
