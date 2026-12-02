using System;
using System.Collections.Generic;

namespace Ironhaven;

// The game's sound effects, synthesised from scratch (beta plan Phase 0, 2 Dec 2026: the game was silent, and silence
// made every action feel dead). Pure C#, no Godot types and no downloaded files: each effect is a few lines of
// oscillators, noise and envelopes, rendered once at start into 16-bit mono PCM. Tested headless (length, level,
// no clipping, silence at the end). A later beta step (B1) can replace any of them with recorded CC0 sounds and add music.
public static class SoundSynth
{
	public const int Rate = 22050;

	// Every effect the game plays, by name.
	public static readonly string[] Names = { "build", "belt", "upgrade", "refuse", "click", "shot", "heavyShot", "hit", "death", "struck", "fell", "horn", "goal" };

	public static float[] Render(string name)
	{
		var rng = new Random(name.GetHashCode() & 0x7fffffff);
		float Noise() => (float)rng.NextDouble() * 2 - 1;
		switch (name)
		{
			// A timber-and-iron thunk: a low knock with a short woody click.
			case "build": return Make(.32f, (t, i) => Env(t, .004f, .22f) * (.75f * Sin(t, 95 - 40 * t) + .35f * Sin(t, 190)) + Env(t, .001f, .025f) * .5f * Noise());
			// A light tick for each belt row.
			case "belt": return Make(.09f, (t, i) => Env(t, .001f, .05f) * (.5f * Sin(t, 520) + .3f * Noise()));
			// Two rising notes.
			case "upgrade": return Make(.42f, (t, i) => .5f * (t < .14f ? Env(t, .005f, .13f) * Sin(t, 660) : Env(t - .14f, .005f, .26f) * Sin(t, 990)));
			// A dull double buzz: no.
			case "refuse": return Make(.3f, (t, i) => .4f * ((t < .12f ? Env(t, .004f, .11f) : t > .16f ? Env(t - .16f, .004f, .12f) : 0) * Square(t, 140)));
			case "click": return Make(.05f, (t, i) => Env(t, .0005f, .03f) * (.45f * Sin(t, 1400) + .2f * Noise()));
			// A gun: a crack of noise over a low punch.
			case "shot": return Make(.22f, (t, i) => Env(t, .0008f, .07f) * .7f * Noise() + Env(t, .001f, .12f) * .5f * Sin(t, 120 - 200 * t));
			// The mortar: a deeper boom with a longer tail.
			case "heavyShot": return Make(.6f, (t, i) => Env(t, .002f, .35f) * .8f * Sin(t, 70 - 40 * t) + Env(t, .001f, .18f) * .45f * Noise());
			// A blow landing on a hostile: a short, soft thwack.
			case "hit": return Make(.1f, (t, i) => Env(t, .001f, .05f) * (.5f * Noise() * Sin(t, 300) + .3f * Sin(t, 210)));
			// A hostile dying: a falling squeal into a wet thud.
			case "death": return Make(.45f, (t, i) => Env(t, .005f, .3f) * .45f * Sin(t, 520 - 700 * t) + (t > .2f ? Env(t - .2f, .002f, .15f) * .5f * Noise() * .6f : 0));
			// A building struck: a hollow knock.
			case "struck": return Make(.2f, (t, i) => Env(t, .002f, .12f) * (.55f * Sin(t, 150) + .25f * Noise()));
			// A building falling: a long crash of rubble.
			case "fell": return Make(1.1f, (t, i) => Env(t, .01f, .7f) * (.6f * Noise() * (.6f + .4f * Sin(t, 18)) + .35f * Sin(t, 55)));
			// The lighthouse horn when a swarm lands: two low notes with a slow swell and a little waver.
			case "horn": return Make(2.2f, (t, i) => Swell(t, 2.2f) * .5f * (Saw(t, 98 + 1.5f * MathF.Sin(t * 30)) * .6f + Sin(t, 147) * .5f));
			// A goal met: a bright three-note chime.
			case "goal": return Make(.7f, (t, i) => .4f * (Env(t, .004f, .5f) * Sin(t, 784) + (t > .09f ? Env(t - .09f, .004f, .5f) * Sin(t, 988) : 0) + (t > .18f ? Env(t - .18f, .004f, .5f) * Sin(t, 1175) : 0)));
		}
		throw new ArgumentException("No such sound: " + name);
	}

	static float[] Make(float seconds, Func<float, int, float> f)
	{
		var s = new float[(int)(seconds * Rate)];
		for (int i = 0; i < s.Length; i++) s[i] = f(i / (float)Rate, i);
		// Never clip: a loud mix is scaled down to a 0.9 peak.
		float peak = 0; foreach (var v in s) peak = Math.Max(peak, Math.Abs(v));
		if (peak > .9f) for (int i = 0; i < s.Length; i++) s[i] *= .9f / peak;
		// A 5 ms fade at the end, so nothing clicks off.
		int fade = Math.Min(s.Length, Rate / 200);
		for (int i = 0; i < fade; i++) s[s.Length - 1 - i] *= i / (float)fade;
		return s;
	}

	static float Sin(float t, float hz) => MathF.Sin(MathF.Tau * hz * t);
	static float Square(float t, float hz) => MathF.Sign(MathF.Sin(MathF.Tau * hz * t)) * .7f;
	static float Saw(float t, float hz) { float p = t * hz; return 2 * (p - MathF.Floor(p + .5f)); }
	// Attack, then exponential decay with the given time constant.
	static float Env(float t, float attack, float decay) => t < 0 ? 0 : t < attack ? t / attack : MathF.Exp(-(t - attack) / decay * 2.3f);
	static float Swell(float t, float length) => MathF.Min(1, t / .35f) * MathF.Min(1, (length - t) / .6f);

	// 16-bit little-endian PCM, as Godot's AudioStreamWav takes it.
	public static byte[] Pcm16(float[] samples)
	{
		var bytes = new byte[samples.Length * 2];
		for (int i = 0; i < samples.Length; i++) { short v = (short)(Math.Clamp(samples[i], -1f, 1f) * 32000); bytes[2 * i] = (byte)v; bytes[2 * i + 1] = (byte)(v >> 8); }
		return bytes;
	}

	// How loud a world sound is at the camera: full at the focus, fading out a zoom and a half away, and nothing beyond.
	// Effects far from the view stay silent, so a fight across the island does not drown out the factory in front of you.
	public static float Falloff(float dx, float dz, float zoom)
	{
		float reach = MathF.Max(12, zoom * 1.5f), d = MathF.Sqrt(dx * dx + dz * dz);
		return d >= reach ? 0 : 1 - d / reach * .85f;
	}
}
