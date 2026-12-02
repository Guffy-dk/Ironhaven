using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace Ironhaven;

// Save slots (beta plan B3), pure C# over one folder so it is tested headless: manual saves, one autosave written every
// few minutes, and rolling checkpoints taken shortly before each swarm (the newest three are kept). Each slot is a
// ColonySim save; the list reads only what it shows (difficulty, swarm, endless, version) from the file itself.
public sealed class SaveSlots
{
	public const string Auto = "autosave", CheckpointPrefix = "checkpoint-", ManualPrefix = "save-";
	public const int KeepCheckpoints = 3;
	public const float AutosaveMinutes = 5;

	public enum SlotKind { Manual, Autosave, Checkpoint }
	public sealed record Slot(string Name, SlotKind Kind, DateTime When, string Difficulty, int Wave, bool Endless, bool Victory, bool TooNew, string Colony = "")
	{
		// "Standard · swarm 4/25 · 2 Dec 13:40" for the list.
		public string Line => TooNew ? "Made by a newer version of Ironhaven"
			: $"{Difficulty} · {(Endless ? $"endless, swarm {Wave}" : $"swarm {Wave}/{ColonySim.FinalWave}")}{(Victory && !Endless ? " · won" : "")} · {When:d MMM HH:mm}";
		public string Title => Kind switch { SlotKind.Autosave => "Autosave", SlotKind.Checkpoint => $"Before swarm {Wave + 1}", _ => "Saved game" };
	}

	readonly string dir;
	public SaveSlots(string dir) { this.dir = dir; Directory.CreateDirectory(dir); }
	string PathOf(string name) => Path.Combine(dir, name + ".json");

	public static SlotKind KindOf(string name) =>
		name == Auto ? SlotKind.Autosave : name.StartsWith(CheckpointPrefix) ? SlotKind.Checkpoint : SlotKind.Manual;

	public void Write(string name, string json)
	{
		// Written beside and then moved over the slot, so a crash mid-write never leaves a broken save.
		string path = PathOf(name), temp = path + ".tmp";
		File.WriteAllText(temp, json);
		File.Move(temp, path, true);
	}
	public string Read(string name) => File.Exists(PathOf(name)) ? File.ReadAllText(PathOf(name)) : null;
	public bool Exists(string name) => File.Exists(PathOf(name));
	public void Delete(string name) { if (File.Exists(PathOf(name))) File.Delete(PathOf(name)); }

	// A new manual slot's name, unique to the second (and beyond, if two saves land in the same second).
	public string NewManualName(DateTime now)
	{
		string name = ManualPrefix + now.ToString("yyyyMMdd-HHmmss");
		for (int i = 2; Exists(name); i++) name = ManualPrefix + now.ToString("yyyyMMdd-HHmmss") + "-" + i;
		return name;
	}

	// The checkpoint before swarm wave+1; older ones beyond the newest three are removed.
	public void Checkpoint(int wave, string json)
	{
		Write($"{CheckpointPrefix}{wave:000}", json);
		var points = List().FindAll(s => s.Kind == SlotKind.Checkpoint);
		points.Sort(Newer); // by time: a new colony's first checkpoints outlive an old colony's later ones
		for (int i = KeepCheckpoints; i < points.Count; i++) Delete(points[i].Name);
	}
	// The newest checkpoint, of one colony when given (the defeat screen's retry never jumps to another colony).
	public Slot LatestCheckpoint(string colony = null)
	{
		Slot best = null;
		foreach (var s in List()) if (s.Kind == SlotKind.Checkpoint && !s.TooNew && (colony == null || s.Colony == colony) && (best == null || Newer(s, best) < 0)) best = s;
		return best;
	}

	// Newest first; checkpoints written in the same instant (only in tests) fall back to their swarm number.
	static int Newer(Slot a, Slot b) { int c = b.When.CompareTo(a.When); return c != 0 ? c : b.Wave.CompareTo(a.Wave); }

	// Every slot, newest first.
	public List<Slot> List()
	{
		var slots = new List<Slot>();
		foreach (var path in Directory.GetFiles(dir, "*.json"))
		{
			string name = Path.GetFileNameWithoutExtension(path);
			try
			{
				using var doc = JsonDocument.Parse(File.ReadAllText(path));
				var r = doc.RootElement;
				int version = r.TryGetProperty("Version", out var v) ? v.GetInt32() : 1;
				var level = r.TryGetProperty("Level", out var l) ? (ColonySim.Difficulty)l.GetInt32() : ColonySim.Difficulty.Normal;
				string difficulty = ColonySim.Difficulties.TryGetValue(level, out var rule) ? rule.Name : level.ToString();
				int wave = r.TryGetProperty("Wave", out var w) ? w.GetInt32() : 0;
				bool endless = r.TryGetProperty("Endless", out var e) && e.GetBoolean();
				bool won = r.TryGetProperty("Victory", out var vi) && vi.GetBoolean() || r.TryGetProperty("Won", out var wo) && wo.GetBoolean();
				string colony = r.TryGetProperty("Colony", out var co) && co.ValueKind == JsonValueKind.String ? co.GetString() : "";
				slots.Add(new Slot(name, KindOf(name), File.GetLastWriteTime(path), difficulty, wave, endless, won, version > ColonySim.SaveVersion, colony));
			}
			catch (Exception) { } // an unreadable file is left out of the list, not deleted
		}
		slots.Sort((a, b) => b.When.CompareTo(a.When));
		return slots;
	}

	// The old single save (user://save.json) becomes a manual slot the first time the folder is used.
	public void Adopt(string oldPath, DateTime when)
	{
		if (!File.Exists(oldPath)) return;
		string name = ManualPrefix + when.ToString("yyyyMMdd-HHmmss");
		if (!Exists(name)) File.Copy(oldPath, PathOf(name));
		File.SetLastWriteTime(PathOf(name), when);
		File.Delete(oldPath);
	}
}
