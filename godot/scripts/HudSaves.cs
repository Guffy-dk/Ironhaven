using Godot;

namespace Ironhaven;

// The Save & load page (beta plan B3), opened from the pause menu: a new save, then every slot newest first with its
// difficulty, swarm and time. Manual saves can be loaded, overwritten or deleted (each of the last two asks with a
// second click); the autosave and the checkpoints before each swarm can be loaded.
public partial class Hud
{
	PanelContainer slotsPanel; VBoxContainer slotRows; string shownSlots = "";

	void UpdateSlots()
	{
		if (slotsPanel == null)
		{
			slotsPanel = PlatePanel(18); root.AddChild(slotsPanel); slotsPanel.Visible = false; Centre(slotsPanel);
			var col = new VBoxContainer(); col.AddThemeConstantOverride("separation", 8); slotsPanel.AddChild(col);
			col.AddChild(L("SAVE & LOAD", display, 30, Ink, HorizontalAlignment.Center));
			col.AddChild(L($"Autosave every {SaveSlots.AutosaveMinutes:0} minutes · a checkpoint before each swarm (the newest {SaveSlots.KeepCheckpoints} kept)", mono, 11, Muted, HorizontalAlignment.Center));
			var save = Btn("Save as a new game", 16, true); save.CustomMinimumSize = new Vector2(560, 40); save.Pressed += () => OnAction?.Invoke("save"); col.AddChild(save);
			var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(560, 360), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
			col.AddChild(scroll);
			slotRows = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; slotRows.AddThemeConstantOverride("separation", 6); scroll.AddChild(slotRows);
			var back = Btn("Back  (Esc)", 14); back.Pressed += () => OnAction?.Invoke("closeSlots"); col.AddChild(back);
		}
		slotsPanel.Visible = View.SlotsOpen && View.MenuOpen && !View.HelpOpen;
		if (!slotsPanel.Visible) { shownSlots = ""; return; }
		string key = string.Join(",", View.Slots.ConvertAll(s => s.Name + s.When.Ticks)) + "|" + View.ConfirmSlot;
		if (key == shownSlots) return;
		shownSlots = key;
		foreach (var c in slotRows.GetChildren()) c.QueueFree();
		if (View.Slots.Count == 0) slotRows.AddChild(L("No saves yet.", text, 15, Muted));
		foreach (var slot in View.Slots)
		{
			var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
			var words = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
			words.AddChild(L(slot.Title, text, 15, slot.Kind == SaveSlots.SlotKind.Manual ? Ink : BrassHi));
			words.AddChild(L(slot.Line, mono, 11, slot.TooNew ? Danger : Muted));
			row.AddChild(words);
			if (slot.Kind == SaveSlots.SlotKind.Manual)
			{
				row.AddChild(SlotButton(View.ConfirmSlot == "overwrite:" + slot.Name ? "Replace it?" : "Overwrite", "overwrite:" + slot.Name, false));
				row.AddChild(SlotButton(View.ConfirmSlot == "delete:" + slot.Name ? "Delete it?" : "Delete", "delete:" + slot.Name, false));
			}
			if (!slot.TooNew) row.AddChild(SlotButton("Load", "load:" + slot.Name, true)); // last, so Load lines up on every row
			slotRows.AddChild(row);
		}
	}

	Button SlotButton(string label, string action, bool brass)
	{
		var b = Btn(label, 13, brass); b.CustomMinimumSize = new Vector2(96, 34); b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
		b.Pressed += () => OnAction?.Invoke(action); return b;
	}
}
