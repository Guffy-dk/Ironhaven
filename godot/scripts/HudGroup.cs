using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// The group panel and the selection box (owner, 1 Dec 2026: "you cannot mark things or multitask"). A box drag or
// Shift-clicks select several buildings; the panel lists them by type and acts on all of them at once: upgrade one
// level each (as many as the stock allows, cheapest first), pause or resume, repair, dismantle. U, P and Q do the same.
public partial class Hud
{
	PanelContainer groupPanel; VBoxContainer groupBody; string shownGroup = "";
	Panel selectBox; Label boxCount;

	void UpdateGroup()
	{
		if (groupPanel == null)
		{
			groupPanel = PlatePanel(12); groupPanel.CustomMinimumSize = new Vector2(320, 0); root.AddChild(groupPanel);
			groupPanel.AnchorLeft = groupPanel.AnchorRight = 1; groupPanel.OffsetLeft = -328; groupPanel.OffsetRight = -8; groupPanel.OffsetTop = 72;
			groupBody = new VBoxContainer(); groupBody.AddThemeConstantOverride("separation", 8); groupPanel.AddChild(groupBody);
			selectBox = new Panel { MouseFilter = Control.MouseFilterEnum.Ignore };
			var st = Box(new Color(BrassHi, .12f), BrassHi, 1, 2); selectBox.AddThemeStyleboxOverride("panel", st);
			root.AddChild(selectBox);
			boxCount = L("", mono, 11, Ink); boxCount.MouseFilter = Control.MouseFilterEnum.Ignore; root.AddChild(boxCount);
		}
		selectBox.Visible = boxCount.Visible = View.BoxActive;
		if (View.BoxActive)
		{
			float x0 = Mathf.Min(View.BoxX0, View.BoxX1), y0 = Mathf.Min(View.BoxY0, View.BoxY1);
			selectBox.Position = new Vector2(x0, y0); selectBox.Size = new Vector2(Mathf.Abs(View.BoxX1 - View.BoxX0), Mathf.Abs(View.BoxY1 - View.BoxY0));
			// The live count beside the cursor (beta plan A9).
			boxCount.Text = View.BoxCount == 1 ? "1 building" : $"{View.BoxCount} buildings"; boxCount.Position = new Vector2(View.BoxX1 + 12, View.BoxY1 + 4);
		}
		bool show = View.Group.Count > 1;
		groupPanel.Visible = show;
		if (!show) { shownGroup = ""; return; }
		string key = string.Join(",", View.GroupLines.ConvertAll(l => $"{l.Kind}{l.Count}{l.Paused}{l.Damaged}")) + "|" + string.Join(",", View.GroupUpgradeCost.Values) + "|" + string.Join(",", View.Resources.ConvertAll(r => r.Amount));
		if (key == shownGroup) return;
		shownGroup = key;
		foreach (var c in groupBody.GetChildren()) c.QueueFree();
		groupBody.AddChild(L($"{View.Group.Count} BUILDINGS SELECTED", display, 22, Ink));
		foreach (var line in View.GroupLines)
		{
			var row = new HBoxContainer(); row.AddThemeConstantOverride("separation", 8);
			row.AddChild(Pic(Icon(line.Icon), 20, Ink));
			row.AddChild(L($"{line.Count} × {line.Name}", text, 15, Ink));
			if (line.Paused > 0) row.AddChild(L($"{line.Paused} paused", text, 13, Muted));
			if (line.Damaged > 0) row.AddChild(L($"{line.Damaged} damaged", text, 13, Danger));
			groupBody.AddChild(row);
		}
		groupBody.AddChild(Section("Upgrade each one level"));
		if (View.GroupUpgradeCost.Count == 0) groupBody.AddChild(L("All at their top level", text, 14, Muted));
		else
		{
			var costs = new HBoxContainer(); costs.AddThemeConstantOverride("separation", 12);
			foreach (var (item, n) in View.GroupUpgradeCost)
			{
				int have = View.Resources.Find(r => r.Id == item)?.Amount ?? 0;
				costs.AddChild(Pic(Icon(item), 16, have >= n ? Ink : Danger)); costs.AddChild(L($"{n}", textBold, 14, have >= n ? Ink : Danger));
			}
			groupBody.AddChild(costs);
		}
		foreach (var (label, action, danger) in new[] { ("Upgrade all  (U)", "upgrade", false), ("Pause / resume all  (P)", "pause", false), ("Repair all", "repair", false), ("Dismantle all  (Q)", "dismantle", true), ("Clear selection  (Esc)", "clearGroup", false) })
		{
			var b = Btn(label, 14, action == "upgrade"); b.CustomMinimumSize = new Vector2(0, 34);
			if (danger) b.AddThemeColorOverride("font_color", Danger);
			b.Pressed += () => OnAction?.Invoke(action); groupBody.AddChild(b);
		}
	}
}
