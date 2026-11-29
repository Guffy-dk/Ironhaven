using System;
using System.Collections.Generic;
using Ironhaven;

// Owner, 29 Nov 2026: "the goal is to reach max level on at least one building of each type, since that takes
// late-game components". What does that cost? Per kind: the whole climb from level 1 to max, and the largest single
// price per resource (it must fit under that resource's storage capacity).
static class MaxCost
{
	public static (Dictionary<string, long> total, Dictionary<string, int> peak) Climb(string kind)
	{
		var k = ColonySim.Kinds[kind];
		var b = new ColonySim.Building { Kind = k, Level = 1 };
		var total = new Dictionary<string, long>(); var peak = new Dictionary<string, int>();
		for (; b.Level < k.MaxLevel; b.Level++)
			foreach (var (item, n) in ColonySim.UpgradeCost(b)) { total[item] = total.GetValueOrDefault(item) + n; peak[item] = Math.Max(peak.GetValueOrDefault(item), n); }
		return (total, peak);
	}

	public static void Report()
	{
		var all = new Dictionary<string, long>(); var peak = new Dictionary<string, int>();
		foreach (var kind in ColonySim.Kinds.Keys)
		{
			var (t, p) = Climb(kind);
			foreach (var (i, n) in t) all[i] = all.GetValueOrDefault(i) + n;
			foreach (var (i, n) in p) peak[i] = Math.Max(peak.GetValueOrDefault(i), n);
			Console.WriteLine($"     max {kind,-17} {string.Join(" ", Fmt(t))}   peak {string.Join(" ", Fmt(p))}");
		}
		Console.WriteLine($"     max ALL               {string.Join(" ", Fmt(all))}   peak {string.Join(" ", Fmt(peak))}");
	}
	static IEnumerable<string> Fmt<T>(Dictionary<string, T> d) { foreach (var s in ColonySim.Stored) if (d.ContainsKey(s)) yield return $"{s}:{d[s]}"; }
}
