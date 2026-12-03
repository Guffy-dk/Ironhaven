using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// The in-game HUD, written for Godot from the approved 0.22 "harbour steel and brass" design (owner, 25 Nov 2026):
// weathered steel plates with rivets, brass headers, recessed wells, amber signal colour, OFL fonts, material icons.
// It renders a ColonyView and never touches game state, so screenshots show exactly what the player sees.
public partial class Hud : CanvasLayer
{
	// Theme colours from public/ui-theme.css.
	public static readonly Color Ink = new("#ebe4d4"), Muted = new("#aeb3ac"), Dim = new("#848b86"),
		Plate = new("#1b2326"), PlateHi = new("#263034"), PlateLo = new("#12181a"), Well = new("#0d1213"), Edge = new("#050708"),
		Brass = new("#b88a4c"), BrassHi = new("#e6bb74"), Signal = new("#efa63c"), Sea = new("#8cc4b7"), Danger = new("#ec6b4e"), Power = new("#9fc9e8");
	static readonly string[] MaterialCells = { "wood", "plate", "gear", "copper", "steel", "circuit", "module", "coal", "ore", "copperOre", "concentrate", "bearing", "aggregate", "firebrick", "coke", "alloy", "resin", "cable", "hull", "hydraulics", "switchgear", "freightFrame", "harborKit" };

	public ColonyView View = new();
	public GameCamera Camera;
	public Texture2D Minimap;
	public System.Action<string> OnTab, OnTool;
	// Inspector commands for the selected building: "upgrade", "rotate", "pause", "dismantle".
	public System.Action<string> OnAction;

	Font display, text, textMedium, textBold, mono;
	Texture2D atlas;
	readonly Dictionary<string, Texture2D> icons = new();
	Control root, badges;
	HBoxContainer resourceRow, cardRow, tabRow;
	Label waveLabel, dayLabel, waveTitle, countdown, waveDetail, waveMix, warningText, coords, autoLight;
	ProgressBar waveFill;
	PanelContainer warning, inspector;
	string shownTab, shownSelection, resourceSignature;
	readonly List<(Label amount, Label rate)> resourceLabels = new();

	public override void _Ready()
	{
		// The game's language is English: numbers use a decimal point whatever the player's system locale is.
		System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
		display = Variation("res://ui/fonts/BigShouldersDisplay-Variable.woff2", 780, 1.1f);
		text = GD.Load<FontFile>("res://ui/fonts/IBMPlexSansCondensed-Regular.woff2");
		textMedium = GD.Load<FontFile>("res://ui/fonts/IBMPlexSansCondensed-Medium.woff2");
		textBold = GD.Load<FontFile>("res://ui/fonts/IBMPlexSansCondensed-SemiBold.woff2");
		mono = Variation("res://ui/fonts/IBMPlexMono-Medium.woff2", 0, 0.6f);
		atlas = GD.Load<Texture2D>("res://ui/material-icons.webp");
		root = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		AddChild(root);
		badges = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		badges.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		root.AddChild(badges);
		BuildTopBar(); BuildWarning(); BuildSwarms(); BuildInspector(); BuildMap(); BuildLightTools(); BuildToolbar(); BuildDepositTip(); BuildPlaceTip();
	}

	// Release the fonts, icons and minimap the HUD holds when the game closes (no leaked resources at exit).
	public override void _ExitTree()
	{
		foreach (var r in new Resource[] { display, mono, text, textMedium, textBold, atlas, Minimap }) r?.Dispose();
		foreach (var t in icons.Values) t.Dispose();
		icons.Clear(); display = mono = null; text = textMedium = textBold = null; atlas = null; Minimap = null;
	}
	FontVariation Variation(string path, int weight, float spacing)
	{
		var v = new FontVariation { BaseFont = GD.Load<FontFile>(path), SpacingGlyph = (int)spacing };
		if (weight > 0) v.VariationOpentype = new Godot.Collections.Dictionary { { TextServerManager.GetPrimaryInterface().NameToTag("wght"), weight } };
		return v;
	}

	// ---------- building blocks ----------
	public Texture2D Icon(string name)
	{
		if (!icons.TryGetValue(name, out var t))
		{
			string path = $"res://ui/icons/{name}.svg";
			t = ResourceLoader.Exists(path) ? GD.Load<Texture2D>(path) : GD.Load<Texture2D>("res://ui/icons/hq.svg");
			icons[name] = t;
		}
		return t;
	}

	public Texture2D MaterialIcon(string item)
	{
		if (ColonySim.IsResearch(item)) return Icon("research");
		int cell = System.Array.IndexOf(MaterialCells, item);
		if (cell < 0 && ResourceLoader.Exists($"res://ui/icons/{item}.svg")) return Icon(item); // content-wave items: line icons
		if (cell < 0) cell = 23;
		var size = atlas.GetSize(); float w = size.X / 6f, h = size.Y / 4f;
		return new AtlasTexture { Atlas = atlas, Region = new Rect2(cell % 6 * w, cell / 6 * h, w, h) };
	}

	static StyleBoxFlat Box(Color bg, Color border, int borderWidth = 1, int radius = 4, int shadow = 0)
	{
		var s = new StyleBoxFlat { BgColor = bg, BorderColor = border, ShadowColor = new Color(0, 0, 0, .5f), ShadowSize = shadow, ShadowOffset = new Vector2(0, 3) };
		s.SetBorderWidthAll(borderWidth); s.SetCornerRadiusAll(radius); s.SetContentMarginAll(8);
		return s;
	}

	// A riveted steel plate: vertical gradient, dark edge, a faint top rim, a rivet in each corner.
	PanelContainer PlatePanel(int margin = 10)
	{
		var gradient = new Gradient(); gradient.SetColor(0, PlateHi); gradient.SetColor(1, PlateLo); gradient.AddPoint(.38f, Plate);
		var tex = new GradientTexture2D { Gradient = gradient, FillFrom = new Vector2(0, 0), FillTo = new Vector2(0, 1), Width = 4, Height = 64 };
		var style = new StyleBoxTexture { Texture = tex };
		style.SetContentMarginAll(margin);
		var panel = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Stop };
		panel.AddThemeStyleboxOverride("panel", style);
		var frame = new Rivets { MouseFilter = Control.MouseFilterEnum.Ignore };
		panel.AddChild(frame);
		frame.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		return panel;
	}

	partial class Rivets : Control
	{
		public override void _Draw()
		{
			var r = GetRect(); var size = r.Size;
			DrawRect(new Rect2(Vector2.Zero, size), Edge, false, 1.5f);
			DrawLine(new Vector2(2, 1), new Vector2(size.X - 2, 1), new Color(1, .93f, .8f, .08f), 1);
			foreach (var p in new[] { new Vector2(5, 5), new Vector2(size.X - 5, 5), new Vector2(5, size.Y - 5), new Vector2(size.X - 5, size.Y - 5) })
			{
				DrawCircle(p + new Vector2(0, .6f), 2.4f, new Color(0, 0, 0, .55f));
				DrawCircle(p, 1.7f, new Color("#3b3529"));
				DrawCircle(p - new Vector2(.3f, .4f), 1f, new Color("#8d8270"));
			}
		}
		public override void _Notification(int what) { if (what == NotificationResized) QueueRedraw(); }
	}

	PanelContainer WellPanel()
	{
		var p = new PanelContainer();
		var s = Box(Well, new Color(0, 0, 0, .8f), 1, 3); s.SetContentMarginAll(8);
		p.AddThemeStyleboxOverride("panel", s);
		return p;
	}

	Label L(string s, Font f, int size, Color c, HorizontalAlignment align = HorizontalAlignment.Left)
	{
		var l = new Label { Text = s, HorizontalAlignment = align, MouseFilter = Control.MouseFilterEnum.Ignore };
		l.AddThemeFontOverride("font", f); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c);
		return l;
	}

	Button Btn(string s, int size = 13, bool brass = false)
	{
		var b = new Button { Text = s, FocusMode = Control.FocusModeEnum.None };
		b.AddThemeFontOverride("font", textMedium); b.AddThemeFontSizeOverride("font_size", size);
		b.AddThemeColorOverride("font_color", brass ? BrassHi : Ink); b.AddThemeColorOverride("font_hover_color", Ink);
		var normal = Box(PlateHi, brass ? Brass : new Color("#3a4448"), 1, 3); normal.ContentMarginLeft = normal.ContentMarginRight = 10; normal.ContentMarginTop = normal.ContentMarginBottom = 5;
		var hover = (StyleBoxFlat)normal.Duplicate(); hover.BgColor = new Color("#313d42");
		var pressed = (StyleBoxFlat)normal.Duplicate(); pressed.BgColor = Well;
		b.AddThemeStyleboxOverride("normal", normal); b.AddThemeStyleboxOverride("hover", hover); b.AddThemeStyleboxOverride("pressed", pressed);
		b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		return b;
	}

	TextureRect Pic(Texture2D t, int size, Color? tint = null)
		=> new() { Texture = t, CustomMinimumSize = new Vector2(size, size), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = tint ?? Colors.White, MouseFilter = Control.MouseFilterEnum.Ignore };

	HBoxContainer Header(string title, string extra = null)
	{
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6);
		row.AddChild(L("•", display, 16, Signal));
		row.AddChild(L(title, display, 16, BrassHi));
		if (extra != null) row.AddChild(L(extra, mono, 12, Dim));
		row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
		return row;
	}

	HBoxContainer Price(Dictionary<string, int> cost, Dictionary<string, int> stock)
	{
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6);
		foreach (var (item, n) in cost)
		{
			var cell = new HBoxContainer(); cell.AddThemeConstantOverride("separation", 2);
			cell.AddChild(Pic(MaterialIcon(item), 16));
			bool missing = stock != null && stock.TryGetValue(item, out var have) && have < n;
			cell.AddChild(L(n.ToString(), textBold, 12, missing ? Danger : Ink));
			row.AddChild(cell);
		}
		return row;
	}

	Dictionary<string, int> Stock()
	{
		var d = new Dictionary<string, int>(); foreach (var r in View.Resources) d[r.Id] = r.Amount; return d;
	}

	// ---------- layout ----------
	void Place(Control c, Control.LayoutPreset preset, Vector2 offset, Vector2? size = null)
	{
		root.AddChild(c);
		c.SetAnchorsPreset(preset);
		if (size is Vector2 s) c.CustomMinimumSize = s;
		c.Position = offset;
	}

	void BuildTopBar()
	{
		var bar = PlatePanel(8);
		root.AddChild(bar);
		bar.AnchorLeft = 0; bar.AnchorRight = 1; bar.OffsetLeft = 8; bar.OffsetRight = -8; bar.OffsetTop = 6; bar.OffsetBottom = 62;
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10); bar.AddChild(row);
		// Brand plate: brass IH mark, name and version.
		var mark = new PanelContainer(); var ms = Box(Signal.Darkened(.15f), Brass.Darkened(.3f), 1, 3); ms.SetContentMarginAll(4); mark.AddThemeStyleboxOverride("panel", ms);
		mark.AddChild(L("IH", display, 20, PlateLo, HorizontalAlignment.Center)); mark.CustomMinimumSize = new Vector2(38, 38);
		row.AddChild(mark);
		brand = new VBoxContainer(); brand.AddThemeConstantOverride("separation", -4);
		brand.AddChild(L("IRONHAVEN", display, 26, Ink));
		brand.AddChild(L(View.Version, mono, 11, Signal));
		row.AddChild(brand);
		row.AddChild(new VSeparator());
		resourceRow = new HBoxContainer(); resourceRow.AddThemeConstantOverride("separation", 4); resourceRow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		row.AddChild(resourceRow);
		var actions = new HBoxContainer(); actions.AddThemeConstantOverride("separation", 6);
		// Help and the menu (the sound and connection buttons come back with sound and multiplayer).
		var help = Btn("?", 14); help.Pressed += () => OnAction?.Invoke("help"); actions.AddChild(help);
		var menu = Btn("☰", 14); menu.Pressed += () => OnAction?.Invoke("menu"); actions.AddChild(menu);
		row.AddChild(actions);
	}

	// Narrow windows (content wave 1 brought the top bar to 13 cells; at 1600 px storage fell off the right edge): below
	// 1850 px the brand text goes and the cells shrink to their content; below 1700 px the small names under the numbers go
	// too (each cell keeps its name as a tooltip).
	VBoxContainer brand; readonly List<(Control Cell, Label Name)> resourceCells = new(); int topBarWidth = -1;
	void FitTopBar()
	{
		int w = (int)GetViewport().GetVisibleRect().Size.X, bucket = w < 1700 ? 2 : w < 1850 ? 1 : 0;
		if (bucket == topBarWidth) return;
		topBarWidth = bucket; brand.Visible = bucket == 0;
		foreach (var (cell, name) in resourceCells) { cell.CustomMinimumSize = new Vector2(bucket == 0 ? 112 : 0, 0); name.Visible = bucket < 2; }
	}
	Control ResourceCell(Texture2D icon, string amount, string rate, Color rateColor, string name, Color? tint = null)
	{
		var well = WellPanel(); well.CustomMinimumSize = new Vector2(112, 0); well.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; well.TooltipText = name;
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 6);
		row.AddChild(Pic(icon, 26, tint));
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", -3);
		var top = new HBoxContainer(); top.AddThemeConstantOverride("separation", 4);
		var amountLabel = L(amount, textBold, 18, Ink); top.AddChild(amountLabel);
		var rateLabel = L(rate ?? "", mono, 11, rateColor); top.AddChild(rateLabel); rateLabel.Visible = rate != null; // always in the tree, so it is freed with it
		resourceLabels.Add((amountLabel, rateLabel));
		col.AddChild(top);
		var nameLabel = L(name, mono, 9, Dim); col.AddChild(nameLabel); resourceCells.Add((well, nameLabel));
		row.AddChild(col); well.AddChild(row);
		return well;
	}

	void BuildWarning()
	{
		warning = new PanelContainer();
		var s = Box(new Color("#2a1512", .92f), Danger.Darkened(.2f), 1, 3, 6); s.ContentMarginLeft = s.ContentMarginRight = 16; s.ContentMarginTop = s.ContentMarginBottom = 6;
		warning.AddThemeStyleboxOverride("panel", s);
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 10);
		row.AddChild(L("↑", display, 20, Danger));
		warningText = L("", display, 19, Ink); row.AddChild(warningText);
		warning.AddChild(row);
		root.AddChild(warning);
		warning.AnchorLeft = warning.AnchorRight = .5f; warning.OffsetTop = 72;
		warning.GrowHorizontal = Control.GrowDirection.Both;
		// A click on the banner shows the swarm (Phase 0: in fights the player could not find the hostiles).
		warning.MouseFilter = Control.MouseFilterEnum.Stop; warning.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
		warning.TooltipText = "Show the swarm";
		warning.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) OnAction?.Invoke("findSwarm"); };
		row.AddChild(L("· CLICK TO VIEW", mono, 10, Muted));
		PassClicks(warning);
	}

	void BuildSwarms()
	{
		var panel = PlatePanel(); panel.CustomMinimumSize = new Vector2(250, 0);
		Place(panel, Control.LayoutPreset.TopLeft, new Vector2(8, 72));
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 6); panel.AddChild(col);
		col.AddChild(Header("SWARMS"));
		var well = WellPanel(); col.AddChild(well);
		var w = new VBoxContainer(); w.AddThemeConstantOverride("separation", 4); well.AddChild(w);
		var top = new HBoxContainer(); waveLabel = L("", mono, 10, Muted); dayLabel = L("", mono, 10, Dim);
		top.AddChild(waveLabel); top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }); top.AddChild(dayLabel); w.AddChild(top);
		var mid = new HBoxContainer(); waveTitle = L("", display, 28, Ink); countdown = L("", display, 32, Signal);
		mid.AddChild(waveTitle); mid.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }); mid.AddChild(countdown); w.AddChild(mid);
		waveFill = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 8), MaxValue = 1 };
		var bg = Box(PlateLo, Edge, 1, 2); bg.SetContentMarginAll(0); var fg = Box(Signal, Signal.Darkened(.3f), 1, 2); fg.SetContentMarginAll(0);
		waveFill.AddThemeStyleboxOverride("background", bg); waveFill.AddThemeStyleboxOverride("fill", fg); w.AddChild(waveFill);
		var foot = new HBoxContainer(); waveDetail = L("", mono, 10, Muted);
		foot.AddChild(waveDetail); foot.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }); var call = Btn("Call swarm ↗", 11); call.Pressed += () => OnAction?.Invoke("callSwarm"); foot.AddChild(call); w.AddChild(foot);
		// Who is coming (beta plan B7): the next swarm by species, or what is still ashore.
		waveMix = L("", text, 12, Ink); waveMix.AutowrapMode = TextServer.AutowrapMode.WordSmart; waveMix.CustomMinimumSize = new Vector2(234, 0); w.AddChild(waveMix);
	}

	// ---------- building inspector (redesign, owner 28 Nov 2026: "really tedious to look at; buttons, costs, text") ----------
	// Reading order: what it is (icon, name, level, state) → what it does now (recipe, rate, cycle, health) → what the next
	// level gives and costs (benefit, cost rows with need / have, one primary button) → secondary actions with their keys.
	// Prose is proportional type; mono only for keys and small labels; numbers are bold and aligned.
	VBoxContainer inspectorBody;
	public static readonly Dictionary<string, string> ItemNames = new()
	{
		["wood"] = "Wood", ["plate"] = "Iron plates", ["gear"] = "Gears", ["copper"] = "Copper", ["steel"] = "Steel", ["circuit"] = "Circuits",
		["module"] = "Components", ["coal"] = "Coal", ["ore"] = "Iron ore", ["copperOre"] = "Copper ore",
		["crushedOre"] = "Crushed ore", ["charcoal"] = "Charcoal", ["rivet"] = "Rivets", ["shell"] = "Shells",
	};
	static readonly Color Ok = new("#8fc79a");

	void BuildInspector()
	{
		inspector = PlatePanel(12); inspector.CustomMinimumSize = new Vector2(320, 0);
		root.AddChild(inspector);
		inspector.AnchorLeft = inspector.AnchorRight = 1; inspector.OffsetLeft = -328; inspector.OffsetRight = -8; inspector.OffsetTop = 72;
		inspectorBody = new VBoxContainer(); inspectorBody.AddThemeConstantOverride("separation", 10);
		inspector.AddChild(inspectorBody);
	}

	Label Section(string s)
	{
		var l = L(s.ToUpperInvariant(), display, 14, Brass); return l;
	}

	PanelContainer Pill(string s, Color c, bool filled = false)
	{
		var p = new PanelContainer();
		var st = Box(filled ? c : new Color(c, .14f), new Color(c, filled ? 1 : .55f), 1, 10); st.ContentMarginLeft = st.ContentMarginRight = 9; st.ContentMarginTop = 1; st.ContentMarginBottom = 2;
		p.AddThemeStyleboxOverride("panel", st);
		p.AddChild(L(s, textBold, 12, filled ? PlateLo : c));
		return p;
	}

	Control KeyCap(string k, Color? ink = null)
	{
		var p = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
		var s = Box(new Color(0, 0, 0, .35f), new Color(ink ?? Muted, .6f), 1, 3); s.ContentMarginLeft = s.ContentMarginRight = 5; s.ContentMarginTop = 0; s.ContentMarginBottom = 1;
		p.AddThemeStyleboxOverride("panel", s);
		p.AddChild(L(k, mono, 11, ink ?? Muted, HorizontalAlignment.Center));
		return p;
	}

	// An item with a quantity badge in its lower-right corner, like a stack in an inventory slot.
	Control Stack(string item, int count, int held = -1)
	{
		var slot = new PanelContainer { CustomMinimumSize = new Vector2(46, 46), TooltipText = ItemNames.GetValueOrDefault(item, item) };
		var s = Box(Well, held >= 0 && held < count ? new Color(Danger, .7f) : new Color(1, 1, 1, .08f), 1, 4); s.SetContentMarginAll(4);
		slot.AddThemeStyleboxOverride("panel", s);
		var layer = new Control { MouseFilter = Control.MouseFilterEnum.Ignore };
		var pic = Pic(MaterialIcon(item), 34); pic.Position = new Vector2(2, 1); layer.AddChild(pic);
		var badge = L(count.ToString(), textBold, 13, Ink, HorizontalAlignment.Right);
		badge.AddThemeConstantOverride("outline_size", 4); badge.AddThemeColorOverride("font_outline_color", PlateLo);
		badge.Position = new Vector2(14, 20); badge.Size = new Vector2(24, 18); layer.AddChild(badge);
		slot.AddChild(layer);
		if (held < 0) return slot;
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 2);
		col.AddChild(slot);
		col.AddChild(L($"{held} held", text, 11, held < count ? Danger : Dim, HorizontalAlignment.Center));
		return col;
	}

	ProgressBar cycleMeter;
	ProgressBar Meter(float fraction, Color fill, int height = 6)
	{
		var bar = new ProgressBar { ShowPercentage = false, MaxValue = 1, Value = Mathf.Clamp(fraction, 0, 1), CustomMinimumSize = new Vector2(0, height), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
		var bg = Box(PlateLo, Edge, 1, 3); bg.SetContentMarginAll(0); var fg = Box(fill, fill.Darkened(.3f), 0, 3); fg.SetContentMarginAll(0);
		bar.AddThemeStyleboxOverride("background", bg); bar.AddThemeStyleboxOverride("fill", fg);
		return bar;
	}

	Button ActionButton(string label, string key, bool danger = false)
	{
		var b = new Button { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 34) };
		var normal = Box(PlateHi, danger ? new Color(Danger, .45f) : new Color("#3a4448"), 1, 4); normal.SetContentMarginAll(4);
		var hover = (StyleBoxFlat)normal.Duplicate(); hover.BgColor = new Color("#313d42");
		b.AddThemeStyleboxOverride("normal", normal); b.AddThemeStyleboxOverride("hover", hover); b.AddThemeStyleboxOverride("pressed", hover); b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
		var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center }; row.AddThemeConstantOverride("separation", 6);
		row.AddChild(L(label, textMedium, 13, danger ? Danger : Ink)); row.AddChild(KeyCap(key, danger ? Danger : null));
		b.AddChild(row); row.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		return b;
	}

	static (string text, Color color) Describe(ColonyView.State state) => state switch
	{
		ColonyView.State.Running => ("Running", Ok),
		ColonyView.State.Waiting => ("Waiting for input", Signal),
		ColonyView.State.Resting => ("Resting: storage is stocked", Ok),
		ColonyView.State.Blocked => ("Output blocked", Signal),
		ColonyView.State.NoPower => ("No power", Danger),
		_ => ("Paused", Muted),
	};

	void FillInspector(ColonyView.Building b)
	{
		foreach (var c in inspectorBody.GetChildren()) c.QueueFree();
		var stock = Stock();

		// 1. Identity: medallion, name, level and state.
		var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 12);
		var medal = new PanelContainer { CustomMinimumSize = new Vector2(58, 58), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
		var ms = Box(Well, Brass, 2, 29); ms.SetContentMarginAll(10); medal.AddThemeStyleboxOverride("panel", ms);
		medal.AddChild(Pic(Icon(b.Icon), 34, BrassHi)); head.AddChild(medal);
		var id = new VBoxContainer(); id.AddThemeConstantOverride("separation", 2); id.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
		id.AddChild(L(b.Name, display, 30, Ink));
		var chips = new HBoxContainer(); chips.AddThemeConstantOverride("separation", 6);
		chips.AddChild(Pill($"Level {b.Level} / {b.MaxLevel}", BrassHi));
		var (stateText, stateColor) = Describe(b.Condition); chips.AddChild(Pill("●  " + stateText, stateColor));
		id.AddChild(chips);
		if (b.Era != null) id.AddChild(L(b.Era, text, 12, Dim));
		head.AddChild(id);
		inspectorBody.AddChild(head);
		// Why it is not working, in plain words (beta plan B6).
		if (b.Why != null)
		{
			var why = L(b.Why, textMedium, 13, b.Condition == ColonyView.State.NoPower || b.Why.StartsWith("Out of") ? Danger : Signal);
			why.AutowrapMode = TextServer.AutowrapMode.WordSmart; why.CustomMinimumSize = new Vector2(200, 0); inspectorBody.AddChild(why);
		}
		inspectorBody.AddChild(new HSeparator());

		// 2. Production: the recipe as item stacks, the rate, the current cycle.
		if (b.Output != null)
		{
			var prod = new HBoxContainer(); prod.AddChild(Section("Production")); prod.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
			prod.AddChild(L($"{b.PerMinute:0}", textBold, 20, Ink)); prod.AddChild(L(" / min", text, 13, Muted));
			inspectorBody.AddChild(prod);
			var well = WellPanel(); var recipeRow = new HBoxContainer(); recipeRow.AddThemeConstantOverride("separation", 8); recipeRow.Alignment = BoxContainer.AlignmentMode.Center;
			for (int i = 0; i < b.Inputs.Length; i++)
			{
				if (i > 0) recipeRow.AddChild(L("+", display, 20, Dim));
				recipeRow.AddChild(Stack(b.Inputs[i].Item, b.Inputs[i].Count, b.Inputs[i].Held));
			}
			if (b.Inputs.Length > 0) recipeRow.AddChild(L("→", display, 24, Signal));
			recipeRow.AddChild(Stack(b.Output.Item, b.Output.Count));
			var cycle = new VBoxContainer(); cycle.AddThemeConstantOverride("separation", 4); cycle.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
			cycle.AddChild(L($"{b.Seconds / b.Speed:0.0} s per cycle", text, 12, Muted));
			cycleMeter = Meter(b.Cycle, Signal); cycle.AddChild(cycleMeter);
			cycle.AddChild(L($"Speed {b.Speed:0.00}×", text, 12, Dim));
			recipeRow.AddChild(cycle);
			well.AddChild(recipeRow); inspectorBody.AddChild(well);
		}
		else if (!string.IsNullOrEmpty(b.Recipe))
		{
			// Wraps inside the panel (hand test 2 Dec 2026: the lighthouse line ran off screen and pushed the costs with it).
			var recipe = L(b.Recipe, text, 13, Muted); recipe.AutowrapMode = TextServer.AutowrapMode.WordSmart; recipe.CustomMinimumSize = new Vector2(200, 0);
			inspectorBody.AddChild(recipe);
		}

		// Health.
		var hp = new HBoxContainer(); hp.AddThemeConstantOverride("separation", 8);
		hp.AddChild(L("Health", text, 12, Muted)); hp.AddChild(Meter(b.Hp / (float)b.MaxHp, b.Hp < b.MaxHp * .3f ? Danger : Ok, 8));
		hp.AddChild(L($"{b.Hp} / {b.MaxHp}", textMedium, 12, Ink));
		inspectorBody.AddChild(hp);

		// 3. Upgrade: what it gives, what it costs (need / have per material), one primary button.
		if (b.Level < b.MaxLevel && b.UpgradeCost != null)
		{
			inspectorBody.AddChild(new HSeparator());
			var up = new HBoxContainer(); up.AddChild(Section($"Upgrade to level {b.Level + 1}"));
			inspectorBody.AddChild(up);
			if (b.Benefit != null) inspectorBody.AddChild(L(b.Benefit, textMedium, 14, Ink));
			bool affordable = true;
			var costs = new VBoxContainer(); costs.AddThemeConstantOverride("separation", 3);
			foreach (var (item, need) in b.UpgradeCost)
			{
				int have = stock.GetValueOrDefault(item); bool short_ = have < need; affordable &= !short_;
				var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
				row.AddChild(Pic(MaterialIcon(item), 22));
				row.AddChild(L(ItemNames.GetValueOrDefault(item, item), text, 14, Ink));
				row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
				row.AddChild(L(need.ToString(), textBold, 15, short_ ? Danger : Ink));
				row.AddChild(L(short_ ? $"  need {need - have} more" : $"  of {have}", text, 12, short_ ? Danger : Dim));
				costs.AddChild(row);
			}
			inspectorBody.AddChild(costs);
			var buy = new Button { FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(0, 44), Disabled = !affordable };
			var on = Box(Signal, Signal.Darkened(.35f), 1, 5); var hover = (StyleBoxFlat)on.Duplicate(); hover.BgColor = Signal.Lightened(.12f);
			var off = Box(PlateHi, new Color("#3a4448"), 1, 5);
			buy.AddThemeStyleboxOverride("normal", on); buy.AddThemeStyleboxOverride("hover", hover); buy.AddThemeStyleboxOverride("pressed", on);
			buy.AddThemeStyleboxOverride("disabled", off); buy.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
			var label = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore }; label.AddThemeConstantOverride("separation", 10);
			label.AddChild(L(affordable ? "UPGRADE" : "NOT ENOUGH MATERIALS", display, 19, affordable ? PlateLo : Dim));
			label.AddChild(KeyCap("U", affordable ? PlateLo : Dim));
			buy.AddChild(label); label.SetAnchorsPreset(Control.LayoutPreset.FullRect);
			buy.Pressed += () => OnAction?.Invoke("upgrade");
			inspectorBody.AddChild(buy);
		}
		else inspectorBody.AddChild(Pill($"Fully upgraded · level {b.MaxLevel}", BrassHi));

		// 4. Secondary actions with their keys.
		var actions = new GridContainer { Columns = 2 }; actions.AddThemeConstantOverride("h_separation", 6); actions.AddThemeConstantOverride("v_separation", 6);
		void Action(Button button, string id) { button.Pressed += () => OnAction?.Invoke(id); actions.AddChild(button); }
		if (b.Rotates) Action(ActionButton("Rotate", "R"), "rotate");
		if (b.Output != null) Action(ActionButton(b.Condition == ColonyView.State.Paused ? "Resume" : "Pause", "P"), "pause");
		if (b.Filter != null) Action(ActionButton($"Sort: {b.Filter.ToLowerInvariant()}", "F"), "sort");
		if (b.Type != "lighthouse") Action(ActionButton("Dismantle", "Q", true), "dismantle");
		inspectorBody.AddChild(actions);
	}

	void BuildMap()
	{
		var panel = PlatePanel(8);
		root.AddChild(panel);
		panel.AnchorLeft = panel.AnchorRight = 1; panel.AnchorTop = panel.AnchorBottom = 1;
		panel.OffsetLeft = -252; panel.OffsetRight = -8; panel.OffsetTop = -232; panel.OffsetBottom = -8;
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 5); panel.AddChild(col);
		var head = Header("MAP", "0, 0"); coords = (Label)head.GetChild(2); col.AddChild(head);
		var well = WellPanel(); var mapRect = new TextureRect { Texture = Minimap, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, CustomMinimumSize = new Vector2(212, 150) };
		well.AddChild(mapRect); col.AddChild(well);
		mapRect.AddChild(new MinimapOverlay { View = View, Camera = Camera }); // live buildings, swarm, landing, view; click to move
		var legend = new HBoxContainer(); legend.AddThemeConstantOverride("separation", 8);
		legend.AddChild(L("● BASE", mono, 9, BrassHi)); legend.AddChild(L("● IRON", mono, 9, OreMap)); legend.AddChild(L("● COPPER", mono, 9, CopperMap)); legend.AddChild(L("● COAL", mono, 9, Muted)); legend.AddChild(L("● SWARM", mono, 9, Danger)); col.AddChild(legend);
	}

	// Iron ore on the minimap and in its legend: rust, apart from the land's green and the swarm's red.
	public static string SoundText(int volume) => volume <= 0 ? "Off" : volume + " %";
	public static readonly Color OreMap = new("#c0703f"), CopperMap = new("#5fa98a"), CoalMap = new("#151515");

	// Deposit readout (owner, 29 Nov 2026: ore and its kind must be plain to see): a small plate beside the cursor
	// naming the ore, its rock, its richness and the machine that mines it, as resource hover in factory games.
	PanelContainer depositTip;
	Label tipName, tipRock, tipRich, tipMined;
	TextureRect tipIcon;
	void BuildDepositTip()
	{
		depositTip = PlatePanel(9); depositTip.MouseFilter = Control.MouseFilterEnum.Ignore; depositTip.Visible = false;
		root.AddChild(depositTip);
		var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 9); depositTip.AddChild(row);
		tipIcon = new TextureRect { CustomMinimumSize = new Vector2(34, 34), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered };
		row.AddChild(tipIcon);
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 0); row.AddChild(col);
		tipName = L("", display, 20, BrassHi); tipRock = L("", text, 12, Muted);
		var facts = new HBoxContainer(); facts.AddThemeConstantOverride("separation", 10);
		tipRich = L("", textBold, 12, Signal); tipMined = L("", text, 12, Ink); facts.AddChild(tipRich); facts.AddChild(tipMined);
		col.AddChild(tipName); col.AddChild(tipRock); col.AddChild(facts);
	}

	// Placement readout beside the cursor while a build card is active: what is being placed, its footprint, how many
	// of its tiles lie on ore (for drills), and what blocks it.
	Button speedButton, autoLightButton;

	// ---------- Esc menu, settings and help ----------
	PanelContainer menuPanel, helpPanel; Label helpBuild; Button loadButton, restartButton, mainMenuButton, quitButton;
	Button MenuButton(string label, string action, VBoxContainer into)
	{
		var b = Btn(label, 16); b.CustomMinimumSize = new Vector2(300, 40); b.Pressed += () => OnAction?.Invoke(action); into.AddChild(b); return b;
	}
	// Explicit anchors in the middle and growth both ways (SetAnchorsPreset(Center) left the menu around the top-left
	// corner, half off screen: found by the --uitest click test, 29 Nov 2026).
	static void Centre(Control c)
	{
		c.AnchorLeft = c.AnchorRight = c.AnchorTop = c.AnchorBottom = .5f;
		c.OffsetLeft = c.OffsetRight = c.OffsetTop = c.OffsetBottom = 0;
		c.GrowHorizontal = c.GrowVertical = Control.GrowDirection.Both;
	}
	void BuildMenu()
	{
		menuPanel = PlatePanel(18); root.AddChild(menuPanel); menuPanel.Visible = false;
		Centre(menuPanel);
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 8); menuPanel.AddChild(col);
		col.AddChild(L("IRONHAVEN", display, 34, Ink, HorizontalAlignment.Center));
		col.AddChild(L("Game paused", mono, 12, Muted, HorizontalAlignment.Center));
		MenuButton("Resume  (Esc)", "resume", col);
		MenuButton("Save game", "save", col);
		loadButton = MenuButton("Load game", "load", col);
		restartButton = MenuButton("Restart", "restart", col);
		mainMenuButton = MenuButton("Main menu", "mainMenu", col);
		MenuButton("Settings", "settings", col);
		MenuButton("Help  (F1)", "help", col);
		quitButton = MenuButton("Quit to desktop", "quit", col);

		helpPanel = PlatePanel(18); root.AddChild(helpPanel); helpPanel.Visible = false;
		Centre(helpPanel);
		var h = new VBoxContainer(); h.AddThemeConstantOverride("separation", 6); helpPanel.AddChild(h);
		h.AddChild(L("HOW TO PLAY", display, 28, BrassHi));
		h.AddChild(L("Build a factory on the island, research the tree (T) and light the Great Beacon while the swarms keep coming.", text, 15, Ink));
		foreach (var line in new[]
		{
			"Build bar: Z production · J fabrication · X defence · C power · V logistics · keys 1–9 and 0 pick a card",
			"Click to build · drag belts and barricades into a route (R mid-drag swaps the corner) · R rotates · with nothing selected, R turns and Q removes the belt under the mouse · Esc or right click cancels",
			"Click a building: U upgrade · R rotate · P pause · Q dismantle · M move",
			"Shift-click or drag a box to select a group: U, P, Q and M act on all of it",
			"Ctrl+C copies the selection, Ctrl+V pastes it (R turns, click places) · Ctrl+Z takes back the last build",
			"Moving: Shift+click packs what cannot stand there; its build card then places it free",
			"Machines take input from a belt at their back, or from a warehouse their back touches",
			"Drills need their ore under them; sawmills need trees within 5 tiles",
			"Generators burn wood or coal from storage; without power everything slows",
			"Light slows hostiles: Auto light follows the swarm, L aims the beam at the mouse",
			"I opens the production report (made, used and net per minute) · B marks every building that is not working",
			"T (or a click on a Research office) opens research: offices turn goods from storage into points; research opens buildings and each new era of upgrades",
			"Camera: WASD or arrows · mouse wheel zooms · middle mouse drags · edge scrolling and speeds in Settings › Controls",
			"Ⅱ pauses · 1× changes speed · Call swarm brings the next swarm early",
		}) h.AddChild(L("•  " + line, text, 14, Muted));
		// For bug reports (beta plan B9): the build and where its logs and crash files are.
		helpBuild = L("", mono, 11, Muted); helpBuild.AutowrapMode = TextServer.AutowrapMode.WordSmart; helpBuild.CustomMinimumSize = new Vector2(560, 0); h.AddChild(helpBuild);
		var close = Btn("Close", 14); close.Pressed += () => OnAction?.Invoke("help"); h.AddChild(close);
	}
	void UpdateMenu()
	{
		if (menuPanel == null) BuildMenu();
		menuPanel.Visible = View.MenuOpen && !View.HelpOpen && !View.SlotsOpen && !View.SettingsOpen; helpPanel.Visible = View.HelpOpen;
		if (View.HelpOpen) helpBuild.Text = $"Build {View.Version} · logs and crash files: {ProjectSettings.GlobalizePath("user://logs")} (attach them to a bug report)";
		UpdateSlots();
		// Unsaved progress: the first click turns the button into its question (beta plan B3).
		restartButton.Text = View.ConfirmSlot == "restart" ? "Restart? Unsaved progress is lost" : "Restart";
		mainMenuButton.Text = View.ConfirmSlot == "mainMenu" ? "Main menu? Unsaved progress is lost" : "Main menu";
		quitButton.Text = View.ConfirmSlot == "quit" ? "Quit? Unsaved progress is lost" : "Quit to desktop";
		loadButton.Disabled = !View.HasSave;
		UpdateSettings();
		if (autoLightButton != null) autoLightButton.Text = "Auto light: " + (View.AutoLight ? "ON" : "OFF");
	}
	Label notice, banner;
	void UpdateNotice()
	{
		if (banner == null)
		{
			// Victory or defeat across the middle of the screen.
			banner = L("", display, 56, BrassHi, HorizontalAlignment.Center);
			banner.AddThemeConstantOverride("outline_size", 10); banner.AddThemeColorOverride("font_outline_color", PlateLo);
			root.AddChild(banner); Centre(banner); banner.CustomMinimumSize = new Vector2(1000, 120);
		}
		banner.Text = View.Banner ?? ""; banner.Visible = View.Banner != null;
		if (speedButton != null) speedButton.Text = $"{View.Speed}×";
		if (notice == null)
		{
			notice = L("", textBold, 16, Danger, HorizontalAlignment.Center);
			notice.AddThemeConstantOverride("outline_size", 6); notice.AddThemeColorOverride("font_outline_color", PlateLo);
			root.AddChild(notice); notice.AnchorLeft = notice.AnchorRight = .5f; notice.OffsetTop = 112; notice.GrowHorizontal = Control.GrowDirection.Both; notice.CustomMinimumSize = new Vector2(600, 24);
		}
		notice.Text = View.Notice ?? ""; notice.Visible = View.Notice != null;
		// Red only for what went wrong; confirmations ("Upgraded 22", "Bridge paired", "Game saved") in brass.
		bool bad = View.Notice != null && System.Text.RegularExpressions.Regex.IsMatch(View.Notice, @"^(Need|Not |No |Cannot|Could not|Blocked|Under attack|Trees|The lighthouse cannot)|Upgraded \d+ of");
		notice.AddThemeColorOverride("font_color", bad ? Danger : BrassHi);
	}

	PanelContainer placeTip;
	Label placeName, placeOre, placeState;
	void BuildPlaceTip()
	{
		placeTip = PlatePanel(9); placeTip.MouseFilter = Control.MouseFilterEnum.Ignore; placeTip.Visible = false;
		root.AddChild(placeTip);
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 0); placeTip.AddChild(col);
		placeName = L("", display, 18, BrassHi); placeOre = L("", textBold, 13, Ink); placeState = L("", text, 12, Muted);
		col.AddChild(placeName); col.AddChild(placeOre); col.AddChild(placeState);
	}

	void UpdatePlaceTip()
	{
		if (View.PasteNote != null && Camera != null) // a blueprint in hand (beta plan A3)
		{
			var at = new Vector3(View.PasteX + .5f, 0, View.PasteZ + .5f);
			placeTip.Visible = !Camera.IsPositionBehind(at);
			if (!placeTip.Visible) return;
			placeName.Text = View.PasteHead.Contains('·') ? View.PasteHead : $"{View.PasteHead}  ·  {View.PasteCount}"; placeOre.Visible = false; placeState.Text = View.PasteNote;
			placeState.AddThemeColorOverride("font_color", View.PasteOk ? Muted : Danger);
			placeTip.Position = Camera.UnprojectPosition(at) + new Vector2(14, 6);
			placeTip.CustomMinimumSize = new Vector2(placeState.GetThemeFont("font").GetStringSize(placeState.Text, HorizontalAlignment.Left, -1, placeState.GetThemeFontSize("font_size")).X + 28, 0);
			placeTip.Size = Vector2.Zero;
			return;
		}
		var f = View.Placement;
		placeTip.Visible = f != null && View.ActiveTool != null && Camera != null;
		if (!placeTip.Visible) return;
		string name = View.ActiveTool;
		foreach (var cards in BuildCatalog.Cards.Values) foreach (var c in cards) if (c.Type == View.ActiveTool) name = c.Name;
		placeName.Text = $"{name.ToUpperInvariant()}  ·  {f.Size}×{f.Size}";
		placeOre.Visible = (f.NeedsOre || View.PlaceNote != null) && f.Blocked == null;
		placeOre.Text = View.PlaceNote ?? $"{f.Ore} under it: {f.OreTiles} / {f.Tiles} tiles";
		placeOre.AddThemeColorOverride("font_color", View.PlaceNote != null ? (View.PlaceNote.StartsWith("No") ? Danger : Sea) : f.OreTiles == f.Tiles ? Sea : f.OreTiles > 0 ? Signal : Danger);
		string how = View.ActiveTool is "belt" or "wall" ? "Drag to lay a route" : "Click to build · R rotate";
		placeState.Text = f.Blocked ?? (f.NeedsOre && f.OreTiles == 0 ? "No ore here" : f.NeedsOre && f.OreTiles < f.Tiles ? "Fits · part of it stands off the ore" : "Fits") + $"   ·   {how} · Esc cancels";
		placeState.AddThemeColorOverride("font_color", f.Ok ? Muted : Danger);
		if (View.RouteNote != null) // a belt being dragged speaks for its whole route, not the tile under the cursor
		{
			placeOre.Visible = false; placeState.Text = View.RouteNote + "   ·   Esc cancels";
			placeState.AddThemeColorOverride("font_color", View.RouteOk ? Muted : Danger);
		}
		var world = new Vector3(f.X + f.Size / 2f, 0, f.Z + f.Size / 2f);
		if (Camera.IsPositionBehind(world)) { placeTip.Visible = false; return; }
		placeTip.Position = Camera.UnprojectPosition(world) + new Vector2(14, 6);
		// Hand test 2 Dec 2026: the bottom line ("… Esc cancels") was cut off, as the box took its width from the upper lines.
		float wide = 0;
		foreach (var l in new[] { placeName, placeOre, placeState })
			if (l.Visible) wide = Mathf.Max(wide, l.GetThemeFont("font").GetStringSize(l.Text, HorizontalAlignment.Left, -1, l.GetThemeFontSize("font_size")).X);
		placeTip.CustomMinimumSize = new Vector2(wide + 28, 0);
		placeTip.Size = Vector2.Zero;
	}

	void UpdateDepositTip()
	{
		var d = View.Hovered;
		depositTip.Visible = d != null && Camera != null && View.PasteNote == null; // not under a blueprint or move tip (hand test, 2 Dec)
		if (!depositTip.Visible) return;
		if (tipName.Text != d.Name) tipIcon.Texture = MaterialIcon(d.Item);
		tipName.Text = d.Name.ToUpperInvariant(); tipRock.Text = d.Rock;
		tipRich.Text = d.Richness.ToUpperInvariant() + " DEPOSIT"; tipMined.Text = "Mine with " + d.MinedBy;
		var world = new Vector3(View.HoverX, 0, View.HoverZ);
		if (Camera.IsPositionBehind(world)) { depositTip.Visible = false; return; }
		depositTip.Position = Camera.UnprojectPosition(world) + new Vector2(18, 14);
		depositTip.Size = Vector2.Zero; // shrink to the text again
	}

	void BuildLightTools()
	{
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 4);
		root.AddChild(col);
		col.AnchorTop = col.AnchorBottom = 1; col.OffsetLeft = 8; col.OffsetTop = -126; col.OffsetBottom = -8; col.OffsetRight = 168;
		var plate = PlatePanel(6); var inner = new VBoxContainer(); inner.AddThemeConstantOverride("separation", 4); plate.AddChild(inner);
		autoLightButton = Btn("Auto light: ON", 12); autoLightButton.Pressed += () => OnAction?.Invoke("autoLight"); inner.AddChild(autoLightButton);
		var aim = Btn("Aim light (L)", 12); aim.Pressed += () => OnAction?.Invoke("aimLight"); inner.AddChild(aim);
		var zoom = new HBoxContainer(); zoom.AddThemeConstantOverride("separation", 4);
		var plus = Btn("+", 14); plus.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; plus.Pressed += () => { if (Camera != null) Camera.TargetZoom = CameraMath.WheelZoom(Camera.TargetZoom, -2); };
		var minus = Btn("−", 14); minus.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; minus.Pressed += () => { if (Camera != null) Camera.TargetZoom = CameraMath.WheelZoom(Camera.TargetZoom, 2); };
		zoom.AddChild(plus); zoom.AddChild(minus); inner.AddChild(zoom);
		col.AddChild(plate);
	}

	void BuildToolbar()
	{
		var panel = PlatePanel(8);
		root.AddChild(panel);
		panel.AnchorLeft = panel.AnchorRight = .5f; panel.AnchorTop = panel.AnchorBottom = 1;
		panel.GrowHorizontal = Control.GrowDirection.Both; panel.GrowVertical = Control.GrowDirection.Begin;
		panel.OffsetBottom = -8;
		var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 6); panel.AddChild(col);
		var head = new HBoxContainer(); head.AddThemeConstantOverride("separation", 4);
		tabRow = new HBoxContainer(); tabRow.AddThemeConstantOverride("separation", 2); head.AddChild(tabRow);
		head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(24, 0) });
		var save = Btn("Save", 12); save.Pressed += () => OnAction?.Invoke("save"); head.AddChild(save);
		var pause = Btn("Ⅱ", 12); pause.TooltipText = "Pause or resume the game (Space). You can still build while paused."; pause.FocusMode = Control.FocusModeEnum.None; pause.Pressed += () => OnAction?.Invoke("pauseGame"); head.AddChild(pause);
		speedButton = Btn("1×", 12); speedButton.Pressed += () => OnAction?.Invoke("speed"); head.AddChild(speedButton);
		col.AddChild(head);
		cardRow = new HBoxContainer(); cardRow.AddThemeConstantOverride("separation", 5); col.AddChild(cardRow);
	}

	void RebuildTabs()
	{
		foreach (var c in tabRow.GetChildren()) c.QueueFree();
		foreach (var (id, key, label) in BuildCatalog.Tabs)
		{
			if (BuildCatalog.Cards[id].Length == 0) continue;
			bool active = id == View.ActiveTab;
			var tab = new Button { FocusMode = Control.FocusModeEnum.None, Text = $"{key}   {label.ToUpperInvariant()}" };
			tab.AddThemeFontOverride("font", display); tab.AddThemeFontSizeOverride("font_size", 16);
			tab.AddThemeColorOverride("font_color", active ? Signal : Muted); tab.AddThemeColorOverride("font_hover_color", Ink);
			var s = Box(active ? Well : new Color(0, 0, 0, 0), active ? Brass.Darkened(.2f) : new Color(0, 0, 0, 0), 1, 3); s.ContentMarginLeft = s.ContentMarginRight = 12; s.ContentMarginTop = s.ContentMarginBottom = 3;
			tab.AddThemeStyleboxOverride("normal", s); tab.AddThemeStyleboxOverride("hover", s); tab.AddThemeStyleboxOverride("pressed", s); tab.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
			tab.Pressed += () => { View.ActiveTab = id; OnTab?.Invoke(id); };
			tabRow.AddChild(tab);
		}
	}

	// A clickable panel's contents let the click through to it: a container inside stops the mouse by default, so only the
	// panel's border reacted (hand play 3 Dec 2026: research needed several clicks).
	static void PassClicks(Control panel) { foreach (var c in panel.FindChildren("*", "Control", true, false)) ((Control)c).MouseFilter = Control.MouseFilterEnum.Ignore; }

	void RebuildCards()
	{
		foreach (var c in cardRow.GetChildren()) c.QueueFree();
		var stock = Stock(); int n = 0;
		foreach (var card in BuildCatalog.Cards[View.ActiveTab])
		{
			n++;
			bool active = card.Type == View.ActiveTool, coach = card.Type == View.CoachCard; // coach: the tutorial's next card
			var p = new PanelContainer { CustomMinimumSize = new Vector2(100, 118) };
			var s = Box(active ? new Color("#1f2a2e") : Well, active ? Signal : coach ? Sea : new Color(0, 0, 0, .8f), active || coach ? 3 : 1, 3); s.SetContentMarginAll(6);
			p.AddThemeStyleboxOverride("panel", s);
			var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 2); col.Alignment = BoxContainer.AlignmentMode.Center;
			var top = new HBoxContainer(); top.AddChild(L((n % 10).ToString(), mono, 10, Dim)); top.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }); top.AddChild(coach ? L("NEXT", mono, 10, Sea) : L("0", mono, 10, Dim));
			col.AddChild(top);
			var icon = Pic(Icon(card.Icon), 34, BrassHi); icon.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter; col.AddChild(icon);
			var name = L(card.Name, textMedium, 12, Ink, HorizontalAlignment.Center); name.AutowrapMode = TextServer.AutowrapMode.WordSmart; name.CustomMinimumSize = new Vector2(88, 0); col.AddChild(name);
			// A locked card (its materials never seen) is dimmed and names what it needs instead of a red price.
			if (View.Locked.TryGetValue(card.Type, out var why) && !active)
			{
				string missing = why.StartsWith("Research ") ? "RESEARCH " + ColonySim.TechFor(card.Type).Name.ToUpperInvariant() : "NEEDS " + why.Split(' ')[1].ToUpperInvariant();
				var needs = L(missing, mono, 9, Muted, HorizontalAlignment.Center); needs.AutowrapMode = TextServer.AutowrapMode.WordSmart; needs.CustomMinimumSize = new Vector2(88, 0); col.AddChild(needs);
				p.Modulate = new Color(1, 1, 1, .5f); p.TooltipText = why;
			}
			else if (View.Packed.TryGetValue(card.Type, out int packed)) col.AddChild(L($"PACKED ×{packed} · FREE", mono, 9, Ok, HorizontalAlignment.Center));
			else { var price = Price(card.Cost, stock); price.Alignment = BoxContainer.AlignmentMode.Center; col.AddChild(price); }
			p.AddChild(col);
			string type = card.Type;
			p.GuiInput += e => { if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true }) OnTool?.Invoke(View.ActiveTool == type ? null : type); };
			PassClicks(p);
			cardRow.AddChild(p);
		}
	}

	// ---------- refresh ----------
	double refreshTimer;
	public override void _Process(double delta)
	{
		UpdateBadges(); UpdateDepositTip(); UpdatePlaceTip(); UpdateNotice(); UpdateMenu(); UpdateTitle(); UpdateEnd(); UpdateGroup(); UpdateGoals(); UpdateCoach(); UpdateDiagnostics(); UpdateResearch();
		// The cycle bar moves every frame without rebuilding the inspector.
		if (cycleMeter != null && IsInstanceValid(cycleMeter) && View.Selected is { } sel) cycleMeter.Value = sel.Cycle;
		refreshTimer -= delta; if (refreshTimer > 0) return; refreshTimer = .2;
		Refresh();
	}

	public void Refresh()
	{
		// The top bar is rebuilt only when its set of resources changes; otherwise its labels are updated in place
		// (rebuilding ten panels five times a second showed up as frame-time spikes in the benchmark).
		string signature = string.Join(",", View.Resources.ConvertAll(r => r.Id));
		if (signature != resourceSignature)
		{
			resourceSignature = signature; resourceLabels.Clear(); resourceCells.Clear(); topBarWidth = -1;
			foreach (var c in resourceRow.GetChildren()) c.QueueFree();
			foreach (var r in View.Resources) resourceRow.AddChild(ResourceCell(MaterialIcon(r.Id), "", "", Dim, r.Name));
			resourceRow.AddChild(ResourceCell(Icon("power"), "", null, Dim, "POWER · GEN / LOAD", Power));
			resourceRow.AddChild(ResourceCell(Icon("storage"), "", null, Dim, "STORAGE · FULLEST ITEM", Muted));
		}
		FitTopBar();
		for (int i = 0; i < View.Resources.Count; i++)
		{
			var r = View.Resources[i]; var (amount, rate) = resourceLabels[i];
			amount.Text = r.Amount.ToString();
			rate.Text = r.RatePerMinute > 0 ? "+" + r.RatePerMinute : r.RatePerMinute < 0 ? "−" + -r.RatePerMinute : "±0";
			rate.AddThemeColorOverride("font_color", r.RatePerMinute > 0 ? Sea : r.RatePerMinute < 0 ? Danger : Dim);
		}
		resourceLabels[^2].amount.Text = $"{View.PowerGenerated}/{View.PowerLoad}" + (View.PowerStoreCapacity > 0 ? $" · {100 * View.PowerStored / View.PowerStoreCapacity}%" : "");
		resourceLabels[^1].amount.Text = $"{View.StorageUsed}/{View.StorageCapacity}";

		int seconds = Mathf.Max(0, Mathf.FloorToInt(View.Countdown));
		waveLabel.Text = View.Paused ? "GAME PAUSED" : View.Attacking ? "PERIMETER CONTACT" : View.SwarmWaits ? "WAITS FOR A DRILL AND A SMELTER" : "PREPARE YOUR COLONY";
		dayLabel.Text = $"DAY {View.Day:00}";
		waveTitle.Text = View.Paused ? "Paused" : View.Attacking ? "Swarm attacking" : "Next swarm";
		countdown.Text = View.Attacking ? View.HostilesRemaining.ToString() : $"{seconds / 60:00}:{seconds % 60:00}";
		countdown.AddThemeColorOverride("font_color", View.Attacking || seconds <= 20 ? Danger : Signal);
		waveFill.Value = View.Attacking ? 1 : Mathf.Clamp(1 - View.Countdown / View.CountdownSpan, 0, 1);
		// Where it lands, always (hand test 2 Dec 2026: the tutorial pointed at the panel for this, and it only said so in the
		// last 40 seconds).
		// The swarm's number and the threat it lands with (owner-approved design §4.3: strength follows time and research).
		// Swarm types are announced ahead (content wave 1); elites ashore are counted.
		string kind = View.SwarmType == "Mixed" ? "" : $" · {View.SwarmType.ToUpperInvariant()}";
		waveDetail.Text = $"SWARM {View.Wave + (View.Attacking ? 0 : 1)}{kind} · THREAT {View.Threat:0}{(View.Endless ? " · ENDLESS" : "")} · {View.SwarmSide.ToUpperInvariant()}{(View.Elites > 0 ? $" · {View.Elites} ELITE{(View.Elites > 1 ? "S" : "")}" : "")}";
		waveMix.Text = (View.Attacking ? "Ashore: " : "Coming: ") + View.SwarmMix;
		warningText.Text = (View.Attacking ? "SWARM ATTACKING FROM " : "NEXT SWARM FROM ") + View.SwarmSide.ToUpperInvariant();
		warning.Visible = View.Attacking || seconds <= 40;

		if (shownTab != View.ActiveTab + View.ActiveTool + View.CoachCard + View.LockKey) { shownTab = View.ActiveTab + View.ActiveTool + View.CoachCard + View.LockKey; RebuildTabs(); RebuildCards(); }
		var b = View.Selected; string key = b == null ? "" : $"{b.Id}:{b.Level}:{b.Condition}:{b.Why}:{b.Hp}:{string.Join(",", View.Resources.ConvertAll(r => r.Amount))}";
		inspector.Visible = b != null;
		if (b != null && key != shownSelection) { cycleMeter = null; shownSelection = key; FillInspector(b); }
		if (Camera != null) coords.Text = $"{Mathf.RoundToInt(Camera.Focus.X)}, {Mathf.RoundToInt(Camera.Focus.Z)}";
	}

	// Type and level badges over every building (owner, 29 Nov 2026: "we must easily tell miners, smelters, warehouses
	// and assemblers apart without clicking the machine"). The badge carries the building's pictogram, the same one as
	// its build card and inspector, then its level as a normal number. Zoomed out to the overview only the pictogram
	// shows; at island zoom the badges are hidden, as the minimap takes over.
	public const float BadgeLevelZoom = 45, BadgeIconZoom = 90;
	readonly Dictionary<int, (PanelContainer plate, Label level)> badgeLabels = new();
	void UpdateBadges()
	{
		if (Camera == null) return;
		var seen = new HashSet<int>();
		bool icons = Camera.Zoom < BadgeIconZoom, levels = Camera.Zoom < BadgeLevelZoom;
		foreach (var b in View.Buildings)
		{
			if (!icons) continue;
			// Barricades stand in long rows; a badge on each became a wall of yellow tags (real-time run, 29 Nov 2026).
			if (b.Icon == "wall") continue;
			var world = new Vector3(b.X, 1.2f + b.Footprint * .55f, b.Z);
			if (Camera.IsPositionBehind(world)) continue;
			var at = Camera.UnprojectPosition(world);
			if (!badgeLabels.TryGetValue(b.Id, out var badge))
			{
				var s = Box(BrassHi, Brass.Darkened(.4f), 1, 3); s.ContentMarginLeft = s.ContentMarginRight = 4; s.ContentMarginTop = s.ContentMarginBottom = 1;
				var plate = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				plate.AddThemeStyleboxOverride("panel", s);
				var row = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
				row.AddThemeConstantOverride("separation", 3);
				row.AddChild(Pic(Icon(b.Icon), 16, PlateLo));
				var level = L("", textBold, 13, PlateLo, HorizontalAlignment.Center);
				row.AddChild(level); plate.AddChild(row);
				badges.AddChild(plate); badge = (plate, level); badgeLabels[b.Id] = badge;
			}
			badge.level.Text = b.Level.ToString(); badge.level.Visible = levels;
			badge.plate.ResetSize();
			badge.plate.Position = at - new Vector2(badge.plate.Size.X / 2, badge.plate.Size.Y);
			badge.plate.Visible = true; seen.Add(b.Id);
		}
		foreach (var (id, badge) in badgeLabels) if (!seen.Contains(id)) badge.plate.Visible = false;
	}
}
