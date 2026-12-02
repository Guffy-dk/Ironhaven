using Godot;

namespace Ironhaven;

// The first-steps panel under the swarm panel: the current goal, what to press and where, and how far along the player
// is (Objectives.cs). A new game shows it; "Hide" puts it away and the ? help reminds where the keys are.
public partial class Hud
{
	PanelContainer goalPanel; Label goalHead, goalTitle, goalHint; ProgressBar goalBar;

	void UpdateGoals()
	{
		if (goalPanel == null)
		{
			goalPanel = PlatePanel(12); goalPanel.CustomMinimumSize = new Vector2(300, 0); root.AddChild(goalPanel);
			goalPanel.Position = new Vector2(8, 244);
			var c = new VBoxContainer(); c.AddThemeConstantOverride("separation", 6); goalPanel.AddChild(c);
			var head = new HBoxContainer(); c.AddChild(head);
			goalHead = L("", display, 15, Brass); goalHead.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; head.AddChild(goalHead);
			var hide = Btn("Hide", 11); hide.Pressed += () => OnAction?.Invoke("hideGoals"); head.AddChild(hide);
			goalBar = new ProgressBar { ShowPercentage = false, CustomMinimumSize = new Vector2(0, 5), MaxValue = 1 }; c.AddChild(goalBar);
			goalTitle = L("", display, 22, Ink); c.AddChild(goalTitle);
			goalHint = L("", text, 14, Muted); goalHint.AutowrapMode = TextServer.AutowrapMode.WordSmart; goalHint.CustomMinimumSize = new Vector2(276, 0); c.AddChild(goalHint);
		}
		goalPanel.Visible = View.ShowGoals && View.GoalTitle != null && !(View.Tutorial && View.CoachOpen); // the coach card says it already
		if (!goalPanel.Visible) return;
		goalHead.Text = $"{View.GoalChapter} · {View.GoalDone}/{View.GoalCount}";
		goalBar.Value = View.GoalCount == 0 ? 0 : (double)View.GoalDone / View.GoalCount;
		goalTitle.Text = View.GoalTitle; goalHint.Text = View.GoalHint;
	}
}
