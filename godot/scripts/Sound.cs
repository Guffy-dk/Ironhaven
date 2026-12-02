using Godot;
using System.Collections.Generic;

namespace Ironhaven;

// Sound in the scene. Phase 0 (2 Dec 2026) synthesised every effect in SoundSynth; beta plan B1 (owner, 2 Dec 2026: "Yes,
// download CC0") replaces them with recorded CC0 sounds where we have them (assets/audio-manifest.json), keeping the
// synthesised one for anything missing, so a checkout without fetched assets still makes sound.
//
// Buses: Effects (world), UI (clicks), Music and Ambience, each sending to Master. Effects play from a small pool with a
// per-effect gap and voice cap (forty turrets firing play a few shots, not forty), scaled by their distance from the
// camera's focus. Music plays a calm build track and crossfades to a swarm track while hostiles are ashore. Ambience is
// the shore: waves on a loop and a gull now and then while it is calm. Volumes are settings, kept in settings.cfg.
public partial class HarbourSlice
{
	readonly Dictionary<string, AudioStream> sounds = new();             // the first variant of each effect
	readonly Dictionary<string, List<AudioStream>> variants = new();     // every variant; one is picked per play
	readonly List<AudioStreamPlayer> voices = new();
	readonly Dictionary<string, ulong> lastPlayed = new();
	const int Voices = 16;
	// The shortest gap between two plays of one effect (ms), and how many of it may sound at once.
	static readonly Dictionary<string, (int gapMs, int max)> SoundLimits = new()
	{
		["shot"] = (55, 4), ["gunShot"] = (90, 3), ["heavyShot"] = (120, 2), ["hit"] = (45, 3), ["death"] = (70, 3), ["struck"] = (90, 2), ["fell"] = (200, 2),
		["belt"] = (40, 2), ["click"] = (30, 2), ["build"] = (60, 2), ["refuse"] = (250, 1), ["horn"] = (3000, 1), ["goal"] = (500, 1), ["upgrade"] = (80, 2),
	};
	// Recorded CC0 files per effect (res:// paths). Kenney clips ship in godot/audio/kenney; the OpenGameArt files are
	// fetched into godot/assets/audio by scripts/fetch-assets.mjs and the build.
	const string Kenney = "res://audio/kenney/", Oga = "res://assets/audio/";
	static readonly Dictionary<string, string[]> SoundFiles = new()
	{
		["shot"] = new[] { Oga + "sfx-gunshots/magnum.wav" },
		["gunShot"] = new[] { Oga + "sfx-gunshots/black_powder.wav" },
		["heavyShot"] = new[] { Oga + "sfx-cannon-fire/cannon_fire.ogg" },
		["hit"] = new[] { Kenney + "impactPunch_medium_000.ogg", Kenney + "impactPunch_medium_001.ogg", Kenney + "impactPunch_medium_002.ogg" },
		["death"] = new[] { Kenney + "impactSoft_heavy_000.ogg", Kenney + "impactSoft_heavy_001.ogg" },
		["struck"] = new[] { Kenney + "impactMetal_medium_000.ogg", Kenney + "impactMetal_medium_001.ogg" },
		["fell"] = new[] { Oga + "sfx-cannon-hit/cannon_hit.ogg" },
		["belt"] = new[] { Kenney + "impactPlate_light_000.ogg", Kenney + "impactPlate_light_001.ogg" },
		["build"] = new[] { Kenney + "impactWood_heavy_000.ogg", Kenney + "impactWood_heavy_001.ogg" },
		["upgrade"] = new[] { Kenney + "impactMetal_heavy_000.ogg" },
		["horn"] = new[] { Oga + "sfx-horn/horn.ogg" },
		["click"] = new[] { Kenney + "click_002.ogg" },
		["refuse"] = new[] { Kenney + "error_004.ogg" },
		["goal"] = new[] { Kenney + "confirmation_002.ogg" },
	};
	static readonly HashSet<string> UiSounds = new() { "click", "refuse", "goal" };
	static readonly string[] CalmMusic = { Oga + "music-exploration/exploration_theme.ogg", Oga + "music-heavenly-loop/heavenly_loop.ogg" };
	static readonly string[] SwarmMusic = { Oga + "music-battle/battle.mp3", Oga + "music-battle-a/battle_theme_a.mp3" };
	const string Waves = Oga + "ambience-waves/waves.ogg";
	static readonly string[] Gulls = { Oga + "ambience-seagulls/seagull_1.wav", Oga + "ambience-seagulls/seagull_3.wav", Oga + "ambience-seagulls/seagull_5.wav" };
	public int RecordedSounds; // how many effects use a recorded file (the rest are synthesised); the UI test reads it

	static void Bus(string name, float db = 0)
	{
		if (AudioServer.GetBusIndex(name) >= 0) return;
		AudioServer.AddBus(); int bus = AudioServer.BusCount - 1;
		AudioServer.SetBusName(bus, name); AudioServer.SetBusSend(bus, "Master"); AudioServer.SetBusVolumeDb(bus, db);
	}
	static AudioStream LoadAudio(string path) => ResourceLoader.Exists(path) ? ResourceLoader.Load<AudioStream>(path) : null;

	void BuildSound()
	{
		Bus("Effects"); Bus("UI"); Bus("Music"); Bus("Ambience");
		RecordedSounds = 0;
		foreach (var name in SoundSynth.Names)
		{
			var list = new List<AudioStream>();
			if (SoundFiles.TryGetValue(name, out var files)) foreach (var f in files) if (LoadAudio(f) is { } s) list.Add(s);
			if (list.Count > 0) RecordedSounds++;
			else list.Add(new AudioStreamWav { Format = AudioStreamWav.FormatEnum.Format16Bits, MixRate = SoundSynth.Rate, Stereo = false, Data = SoundSynth.Pcm16(SoundSynth.Render(name)) });
			variants[name] = list; sounds[name] = list[0];
		}
		// The gun turret's own shot (a black-powder crack); without the file it borrows the sentry's.
		if (SoundFiles.TryGetValue("gunShot", out var gun) && LoadAudio(gun[0]) is { } g) { variants["gunShot"] = new() { g }; sounds["gunShot"] = g; RecordedSounds++; }
		else if (sounds.TryGetValue("shot", out var shot)) { variants["gunShot"] = variants["shot"]; sounds["gunShot"] = shot; }
		for (int i = 0; i < Voices; i++) { var p = new AudioStreamPlayer { Bus = "Effects" }; AddChild(p); voices.Add(p); }
		BuildMusic();
		ApplyVolume();
	}

	void ApplyVolume()
	{
		SetBus("Effects", colony.SoundVolume); SetBus("UI", colony.SoundVolume);
		SetBus("Music", colony.MusicVolume); SetBus("Ambience", colony.AmbienceVolume);
	}
	static void SetBus(string name, int percent)
	{
		int bus = AudioServer.GetBusIndex(name); if (bus < 0) return;
		AudioServer.SetBusMute(bus, percent <= 0);
		AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(percent, 1) / 100f));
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
		if (voices.Count == 0 || colony.SoundVolume <= 0 || !variants.TryGetValue(name, out var list)) return;
		var (gap, max) = SoundLimits.GetValueOrDefault(name, (50, 2));
		ulong now = Time.GetTicksMsec();
		if (lastPlayed.TryGetValue(name, out var last) && now - last < (ulong)gap) return;
		int playing = 0; AudioStreamPlayer free = null;
		foreach (var v in voices) { if (v.Playing) { if (list.Contains(v.Stream)) playing++; } else free ??= v; }
		if (playing >= max || free == null) return;
		lastPlayed[name] = now;
		free.Stream = list[list.Count == 1 ? 0 : GD.RandRange(0, list.Count - 1)];
		free.Bus = UiSounds.Contains(name) ? "UI" : "Effects";
		free.VolumeDb = Mathf.LinearToDb(Mathf.Clamp(gain, .01f, 1)); free.PitchScale = 1 + (float)GD.RandRange(-.06, .06);
		free.Play();
	}

	// ---------- music and ambience ----------
	readonly AudioStreamPlayer[] music = new AudioStreamPlayer[2]; int musicNow; bool musicSwarm; int calmIndex, swarmIndex;
	readonly List<AudioStream> calm = new(), swarm = new();
	AudioStreamPlayer waves, gull; double gullIn = 12;
	readonly List<AudioStream> gulls = new();
	const float Crossfade = 3f, MusicDb = -6f;

	void BuildMusic()
	{
		foreach (var f in CalmMusic) if (LoadAudio(f) is { } s) { NoLoop(s); calm.Add(s); }
		foreach (var f in SwarmMusic) if (LoadAudio(f) is { } s) { Loop(s); swarm.Add(s); }
		for (int i = 0; i < 2; i++) { music[i] = new AudioStreamPlayer { Bus = "Music", VolumeDb = -80 }; int me = i; music[i].Finished += () => { if (me == musicNow && !musicSwarm) NextCalm(); }; AddChild(music[i]); }
		if (LoadAudio(Waves) is { } w) { Loop(w); waves = new AudioStreamPlayer { Bus = "Ambience", Stream = w, VolumeDb = -4 }; AddChild(waves); waves.Play(); }
		foreach (var f in Gulls) if (LoadAudio(f) is { } s) gulls.Add(s);
		gull = new AudioStreamPlayer { Bus = "Ambience", VolumeDb = -12 }; AddChild(gull);
		if (calm.Count > 0) { calmIndex = (int)(GD.Randi() % (uint)calm.Count); Start(calm[calmIndex]); }
	}
	static void Loop(AudioStream s) { if (s is AudioStreamOggVorbis o) o.Loop = true; else if (s is AudioStreamMP3 m) m.Loop = true; else if (s is AudioStreamWav w) w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; }
	static void NoLoop(AudioStream s) { if (s is AudioStreamOggVorbis o) o.Loop = false; else if (s is AudioStreamMP3 m) m.Loop = false; }

	// Start a track on the idle player; UpdateMusic fades it in and the other out.
	void Start(AudioStream track)
	{
		musicNow = 1 - musicNow; var p = music[musicNow];
		p.Stream = track; p.VolumeDb = -40; p.Play();
	}
	void NextCalm() { if (calm.Count == 0) return; calmIndex = (calmIndex + 1) % calm.Count; Start(calm[calmIndex]); }

	// Every frame: the swarm track while hostiles are ashore, calm otherwise; fades both ways; gulls while calm.
	void UpdateMusic(double dt)
	{
		if (music[0] == null) return;
		bool fight = sim != null && sim.Hostiles.Count > 0 && !colony.TitleOpen;
		if (fight != musicSwarm)
		{
			musicSwarm = fight; GD.Print(fight ? "Music: swarm track" : "Music: calm track");
			if (fight && swarm.Count > 0) { Start(swarm[swarmIndex]); swarmIndex = (swarmIndex + 1) % swarm.Count; }
			else if (!fight) NextCalm();
		}
		float step = (float)dt * 40f / Crossfade; // dB per frame: about 40 dB over the crossfade
		for (int i = 0; i < 2; i++)
		{
			var p = music[i]; if (!p.Playing) continue;
			float target = i == musicNow ? MusicDb : -60;
			p.VolumeDb = Mathf.MoveToward(p.VolumeDb, target, step);
			if (i != musicNow && p.VolumeDb <= -59) p.Stop();
		}
		if (gulls.Count > 0 && !fight && (gullIn -= dt) <= 0)
		{
			gullIn = GD.RandRange(18.0, 45.0);
			if (!gull.Playing) { gull.Stream = gulls[GD.RandRange(0, gulls.Count - 1)]; gull.PitchScale = 1 + (float)GD.RandRange(-.08, .08); gull.Play(); }
		}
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
					if (fired.Add(e.From) && sim.Find(e.From) is { } t) SfxAt(t.Kind.Id == "mortar" ? "heavyShot" : t.Kind.Id == "gunTurret" ? "gunShot" : "shot", t.X, t.Z, .7f);
					SfxAt("hit", e.X, e.Z, .5f);
					break;
				case ColonySim.Combat.HostileDied: SfxAt("death", e.X, e.Z, .8f); break;
				case ColonySim.Combat.BuildingHit: SfxAt("struck", e.X, e.Z, .6f); break;
				case ColonySim.Combat.BuildingFell: SfxAt("fell", e.X, e.Z); break;
			}
		if (heardWave < 0) heardWave = sim.Wave;
		if (sim.Wave > heardWave) { heardWave = sim.Wave; Sfx("horn", .9f); }
	}

	void FreeSound() { foreach (var list in variants.Values) foreach (var s in list) if (s is AudioStreamWav) s.Dispose(); sounds.Clear(); variants.Clear(); }
}
