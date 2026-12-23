using System;
using System.Collections.Generic;
using System.Linq;
using Wake.Core;

/// Finds a way through a course by trying: keeps the best runs so far and gives each one a tenth of a second of every idea it has.
public static class Bot
{
    public sealed class Run { public bool done; public float time, reached; public int falls; public List<(Keys keys, int ticks)> log = new List<(Keys, int)>(); public List<float> splits = new List<float>(); }

    sealed class Node { public Body b; public float score, along; public Node from; public Keys k; public int ticks; }

    public static bool Trace;
    const int Slice = 10;

    public static Run Solve(Course c, int width = 60, float start = 0f, float limit = 25f, float walk = 0f)
    {
        var ph = new Wake.Core.Physics(c);
        var run = new Run();
        var b = ph.Start(0, start);
        for (int leg = 0; leg < c.spawns.Count; leg++)
        {
            int goal = leg < c.cuts.Count ? c.cuts[leg] : c.path.Count - 1, first = leg == 0 ? 0 : c.cuts[leg - 1];
            var n = Leg(ph, c, b, c.AlongAt(first), c.AlongAt(goal), leg, width, limit) ?? Leg(ph, c, b, c.AlongAt(first), c.AlongAt(goal), leg, width * 5, limit);
            if (n == null) { run.reached = leg; return run; }
            var steps = new List<(Keys, int)>();
            for (var x = n; x.from != null; x = x.from) steps.Add((x.k, x.ticks));
            steps.Reverse();
            run.log.AddRange(steps);
            b = n.b;
            run.splits.Add(b.time - start);
        }
        run.done = b.finished;
        run.time = b.time - start;
        return run;
    }

    /// Whether the ring can be touched from the checkpoint before it.
    public static bool Reaches(Course c, int ring, out float time)
    {
        var ph = new Wake.Core.Physics(c);
        var p = c.pieces.First(x => x.kind == Kind.Ring && x.index == ring);
        float at = c.Along(p.pos, 0f, 1e6f);
        int leg = c.cuts.Count(i => c.AlongAt(i) < at);
        time = 0f;
        for (int back = 0; back < 2 && leg - back >= 0; back++)
        {
          for (int way = 0; way < 2; way++)
          {
            var b = ph.Start(leg - back, 0f);
            var via = c.PointAt(at);
            bool been = way == 0;
            var all = new List<Node> { new Node { b = b } };
            for (int step = 0; step < 260; step++)
            {
                var next = new List<Node>();
                foreach (var n in all)
                    foreach (var k in Ideas(ph, c, n.b, been ? p.pos : via))
                    {
                        var x = Try(ph, c, n, k, leg - back);
                        if (x == null) continue;
                        if ((x.b.rings >> ring & 1) == 1) { time = x.b.time; return true; }
                        x.score = -(x.b.pos - (been ? p.pos : via)).Length;
                        if (!been && x.score > -2f) been = true;
                        next.Add(x);
                    }
                if (next.Count == 0) break;
                all = Best(next, 260);
            }
          }
        }
        return false;
    }

    static List<Node> Best(List<Node> l, int width)
    {
        var seen = new HashSet<(int, int, int, int, int, bool)>();
        var keep = new List<Node>();
        var sorted = l.OrderByDescending(n => n.score).ToArray();
        void Fill(IEnumerable<Node> from, int room)
        {
            foreach (var n in from)
            {
                if (keep.Count >= room) return;
                var b = n.b;
                if (seen.Add(((int)Math.Floor(b.pos.x * 1.6f), (int)Math.Floor(b.pos.y * 1.6f), (int)Math.Floor(b.pos.z * 1.6f), (int)Math.Floor(b.vel.y / 3f), (int)(b.vel.Yaw / 40f), b.grounded))) keep.Add(n);
            }
        }
        // some places are kept for runs with their feet on something, or everybody jumps off together
        Fill(sorted.Where(n => n.b.grounded || n.b.OnRail), width / 3);
        Fill(sorted, width);
        return keep;
    }

    static IEnumerable<Keys> Ideas(Wake.Core.Physics ph, Course c, Body b, V3 to)
    {
        var d = (to - b.pos).Level;
        float yaw = d.Yaw;
        foreach (float off in new[] { 0f, 28f, -28f, 70f, -70f })
        {
            var m = V3.Ahead(yaw + off);
            yield return new Keys { move = m, yaw = yaw, hold = true };
            if (b.time - b.ground < 0.12f || b.OnWall || b.OnRail) yield return new Keys { move = m, yaw = yaw, jump = true, hold = true };
        }
        yield return new Keys { move = V3.Ahead(yaw), yaw = yaw };
        yield return new Keys { yaw = yaw, hold = true };
        yield return new Keys { move = V3.Ahead(yaw + 180f), yaw = yaw, hold = true };
        if (b.grounded || b.sliding) yield return new Keys { move = V3.Ahead(yaw), yaw = yaw, slide = true, hold = true };
        if (ph.BestHook(b, yaw) >= 0) yield return new Keys { move = V3.Ahead(yaw), yaw = yaw, hook = true, hold = true };
    }

    static Node Try(Wake.Core.Physics ph, Course c, Node n, Keys k, int leg)
    {
        var b = n.b;
        for (int i = 0; i < Slice; i++)
        {
            var kk = k;
            kk.jump = k.jump && i == 0;
            ph.Tick(ref b, kk);
            if (b.pos.y < c.Low(leg)) return null;
            if (b.finished) return new Node { b = b, from = n, k = k, ticks = i + 1 };
        }
        return new Node { b = b, from = n, k = k, ticks = Slice };
    }

    static Node Leg(Wake.Core.Physics ph, Course c, Body b, float from, float to, int leg, int width, float limit)
    {
        var all = new List<Node> { new Node { b = b, along = from } };
        for (int step = 0; step < limit * 12; step++)
        {
            var next = new List<Node>();
            foreach (var n in all)
            {
                var aim = c.PointAt(Math.Min(to + 1f, n.along + 4.5f));
                foreach (var k in Ideas(ph, c, n.b, aim))
                {
                    var x = Try(ph, c, n, k, leg);
                    if (x == null) continue;
                    if (x.b.finished || leg < c.cuts.Count && x.b.check > leg && x.b.grounded) return x;
                    x.along = Math.Max(n.along, c.Along(x.b.pos, n.along, 9f));
                    float off = (x.b.pos - c.PointAt(x.along)).Length;
                    x.score = x.along - off * 0.35f + x.b.vel.Dot((c.PointAt(x.along + 2f) - c.PointAt(x.along)).Unit) * 0.08f - (x.b.knock > 0f ? 1.5f : 0f);
                    next.Add(x);
                }
            }
            if (next.Count == 0) return null;
            all = Best(next, width);
            if (Trace && step % 10 == 0) Console.WriteLine($"  leg {leg} step {step} n {all.Count} best along {all[0].along:0.0} of {to:0.0} at {all[0].b.pos.x:0.0},{all[0].b.pos.y:0.0},{all[0].b.pos.z:0.0} ground {all[0].b.grounded}");
        }
        return null;
    }
}
