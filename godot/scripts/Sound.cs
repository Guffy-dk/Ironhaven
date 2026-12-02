using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Sound effects in the scene (beta plan Phase 0, 2 Dec 2026). The PCM comes from SoundSynth; here each effect becomes an
// AudioStreamWav, played from a small pool of players on an "Effects" bus. A per-effect gap and voice cap keep a big
// fight from turning into noise (forty turrets firing play a few shots, not forty), and world sounds are scaled by
// their distance from the camera's focus. Volume is a setting (Off / 33 / 66 / 100 %), kept in settings.cfg.
public partial class HarbourSlice
{
	readonly Dictionary<string, AudioStreamWav> sounds = new();
	readonly List<AudioStreamPlayer> voices = new();
	readonly Dictionary<string, ulong> lastPlayed = new();
	const int Voices = 16;
	// The shortest gap between two plays of one effect (ms), and how many of it may sound at once.
	static readonly Dictionary<string, (int gapMs, int max)> SoundLimits = new()
	{
		["shot"] = (55, 4), ["heavyShot"] = (120, 2), ["hit"] = (45, 3), ["death"] = (70, 3), ["struck"] = (90, 2), ["fell"] = (200, 2),
		["belt"] = (40, 2), ["click"] = (30, 2), ["build"] = (60, 2), ["refuse"] = (250, 1), ["horn"] = (3000, 1), ["goal"] = (500, 1), ["upgrade"] = (80, 2),
	};

	void BuildSound()
	{
		if (AudioServer.GetBusIndex("Effects") < 0)
		{
			AudioServer.AddBus(); int bus = AudioServer.BusCount - 1;
			AudioServer.SetBusName(bus, "Effects"); AudioServer.SetBusSend(bus, "Master");
		}
		foreach (var name in SoundSynth.Names)
			sounds[name] = new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SoundSynth.Rate, Stereo = false, Data = SoundSynth.Pcm16(SoundSynth.Render(name)) };
		for (int i = 0; i < Voices; i++) { var p = new AudioStreamPlayer { Bus = "Effects" }; AddChild(p); voices.Add(p); }
		ApplyVolume();
	}

	void ApplyVolume()
	{
		int bus = AudioServer.GetBusIndex("Effects"); if (bus < 0) return;
		AudioServer.SetBusMute(bus, colony.SoundVolume <= 0);
		AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(colony.SoundVolume, 1) / 100f));
	}

	// An interface or colony sound, at full level.
	void Sfx(string name, float gain = 1) => PlaySound(name, gain);

	// A sound from a place in the world: quieter with distance from the camera's focus, silent beyond.
	void SfxAt(string name, float x, float z, float gain = 1)
	{
		if (camera == null) return;
		float g = SoundSynth.Falloff(x - camera.Focus.X, z - camera.Focus.Z, camera.Zoom) * gain;
		if (g > .04f) PlaySound(name, g);
	}

	void PlaySound(string name, float gain)
	{
		if (voices.Count == 0 || colony.SoundVolume <= 0 || !sounds.TryGetValue(name, out var stream)) return;
		var (gap, max) = SoundLimits.GetValueOrDefault(name, (50, 2));
		ulong now = Time.GetTicksMsec();
		if (lastPlayed.TryGetValue(name, out var last) && now - last < (ulong)gap) return;
		int playing = 0; AudioStreamPlayer free = null;
		foreach (var v in voices) { if (v.Playing) { if (v.Stream == stream) playing++; } else free ??= v; }
		if (playing >= max || free == null) return;
		lastPlayed[name] = now;
		free.Stream = stream; free.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(gain, .01f, 1)); free.PitchScale = 1 + (float)GD.RandRange(-.06, .06);
		free.Play();
	}

	// Sounds from the step's combat events (called before they are cleared) and from the swarm clock.
	int heardWave = -1;
	void CombatSounds(List<ColonySim.CombatEvent> events)
	{
		var fired = new HashSet<int>();
		foreach (var e in events)
			switch (e.Kind)
			{
				case ColonySim.Combat.HostileHit:
					// One shot per turret per step (splash damage reports several hits from one shot).
					if (fired.Add(e.From) && sim.Find(e.From) is { } t) SfxAt(t.Kind.Id == "mortar" ? "heavyShot" : "shot", t.X, t.Z, .7f);
					SfxAt("hit", e.X, e.Z, .5f);
					break;
				case ColonySim.Combat.HostileDied: SfxAt("death", e.X, e.Z, .8f); break;
				case ColonySim.Combat.BuildingHit: SfxAt("struck", e.X, e.Z, .6f); break;
				case ColonySim.Combat.BuildingFell: SfxAt("fell", e.X, e.Z); break;
			}
		if (heardWave < 0) heardWave = sim.Wave;
		if (sim.Wave > heardWave) { heardWave = sim.Wave; Sfx("horn", .9f); }
	}

	void FreeSound() { foreach (var s in sounds.Values) s.Dispose(); sounds.Clear(); }
}
