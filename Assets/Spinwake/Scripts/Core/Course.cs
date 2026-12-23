using System;
using System.Collections.Generic;

namespace Wake.Core
{
    public sealed class Course
    {
        public readonly List<Piece> pieces = new List<Piece>();
        /// Where you come back to: the start and then every checkpoint.
        public readonly List<V3> spawns = new List<V3>();
        public readonly List<float> yaws = new List<float>();
        /// The way through, in order.
        public readonly List<V3> path = new List<V3>();
        public readonly List<int> cuts = new List<int>();
        public int[] hooks = new int[0];
        public int rings;
        public float floor, length;
        float[] along;

        public void Done()
        {
            var h = new List<int>();
            floor = float.MaxValue;
            for (int i = 0; i < pieces.Count; i++) if (pieces[i].kind == Kind.Hook) h.Add(i);
            foreach (var p in path) floor = Math.Min(floor, p.y);
            floor -= 9f;
            hooks = h.ToArray();
            along = new float[path.Count];
            for (int i = 1; i < path.Count; i++) along[i] = along[i - 1] + (path[i] - path[i - 1]).Length;
            length = along[along.Length - 1];
        }

        /// Below this you are not coming back.
        public float Low(int check) => Math.Min(spawns[check].y, spawns[Math.Min(check + 1, spawns.Count - 1)].y) - 7f;
        public float AlongAt(int node) => along[node];

        /// Metres of the way that are behind p, looking only near where it was last time.
        public float Along(V3 p, float hint, float window = 30f)
        {
            float best = float.MaxValue, at = hint;
            for (int i = 0; i + 1 < path.Count; i++)
            {
                if (along[i + 1] < hint - 12f || along[i] > hint + window) continue;
                var d = path[i + 1] - path[i];
                float l = d.Dot(d), k = l < 1e-4f ? 0f : V3.Clamp((p - path[i]).Dot(d) / l, 0f, 1f);
                float off = (p - (path[i] + d * k)).Length;
                if (off < best) { best = off; at = along[i] + (along[i + 1] - along[i]) * k; }
            }
            return at;
        }

        public V3 PointAt(float metres)
        {
            for (int i = 0; i + 1 < path.Count; i++)
                if (along[i + 1] >= metres) return path[i] + (path[i + 1] - path[i]) * V3.Clamp((metres - along[i]) / Math.Max(0.01f, along[i + 1] - along[i]), 0f, 1f);
            return path[path.Count - 1];
        }
    }

    /// Turns a line such as "hop4 cp arms cp> slide3 end" into a course. Every word is a stretch of the way:
    /// its number says how long, r adds a hidden route with a ring, and the arrows after a checkpoint turn the course.
    public sealed class Weave
    {
        public static readonly string[] Words = { "hop", "beam", "arms", "slide", "lift", "ham", "disc", "pad", "wall", "bars", "rail", "hook", "crumble", "press", "boost", "fan", "steps", "drop", "cp" };
        public const int MostRings = 6;

        readonly Course c = new Course();
        V3 at;
        float yaw;
        int cracks, n;
        bool route;

        public static Course Make(string text) => new Weave().Run(text);
        Weave() { }

        /// Splits a word into its name, number and marks.
        public static bool Read(string word, out string name, out int n, out bool route, out int turn)
        {
            name = "";
            n = 0;
            turn = 0;
            route = false;
            int i = 0;
            while (i < word.Length && char.IsLetter(word[i])) i++;
            name = word.Substring(0, i);
            if (name.Length > 1 && name[name.Length - 1] == 'r' && Array.IndexOf(Words, name) < 0) { name = name.Substring(0, name.Length - 1); route = true; }
            for (; i < word.Length; i++)
            {
                char ch = word[i];
                if (char.IsDigit(ch)) n = n * 10 + ch - '0';
                else if (ch == 'r') route = true;
                else if (ch == '<') turn--;
                else if (ch == '>') turn++;
                else return false;
            }
            return Array.IndexOf(Words, name) >= 0;
        }

        Course Run(string text)
        {
            Box("Start", 0f, 6f, 0f, 10f, 1.2f, 12f, Kind.Box);
            c.spawns.Add(F(2.5f));
            c.yaws.Add(0f);
            c.path.Add(F(2.5f));
            at = F(12f);
            c.path.Add(F(-0.6f));
            foreach (string word in text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (word == "end") break;
                if (!Read(word, out string name, out n, out route, out int turn)) continue;
                switch (name)
                {
                    case "hop": Hop(Or(4)); break;
                    case "beam": Beam(Or(2)); break;
                    case "arms": Arms(); break;
                    case "slide": Slide(Or(3)); break;
                    case "lift": Lift(Or(2)); break;
                    case "ham": Hammers(Or(2)); break;
                    case "disc": Discs(Or(3)); break;
                    case "pad": Pad(); break;
                    case "wall": Walls(Or(2)); break;
                    case "bars": Bars(Or(3)); break;
                    case "rail": Rails(Or(2)); break;
                    case "hook": Hooks(Or(2)); break;
                    case "crumble": Crumble(Or(4)); break;
                    case "press": Press(Or(2)); break;
                    case "boost": Boost(Or(1)); break;
                    case "fan": Fan(); break;
                    case "steps": Steps(Or(3)); break;
                    case "drop": Drop(); break;
                    case "cp": Check(turn); break;
                }
            }
            End();
            c.Done();
            return c;
        }

        int Or(int normal) => n > 0 ? Math.Min(n, 9) : normal;

        // ---- pieces -------------------------------------------------------------------------------------

        /// d metres ahead of the end of what is built, s to the right, u up.
        V3 F(float d, float s = 0f, float u = 0f) => at + new V3(s, u, d).Turn(yaw);
        void Way(float d, float s = 0f, float u = 0f) => c.path.Add(F(d, s, u));

        Piece Add(Kind kind, string model, V3 pos, float turn, V3 size) { var p = new Piece { kind = kind, model = model, pos = pos, yaw = turn, size = size }; c.pieces.Add(p); return p; }
        Piece Box(string model, float s, float d, float u, float w, float h, float l, Kind kind = Kind.Box) => Add(kind, model, F(d, s, u), yaw, new V3(w, h, l));
        Piece Disc(string model, float s, float d, float u, float r, float h) => Add(Kind.Disc, model, F(d, s, u), yaw, new V3(r * 2f, h, r * 2f));

        void Beam(V3 a, V3 b)
        {
            var d = b - a;
            Add(Kind.Box, "Beam", (a + b) * 0.5f, d.Yaw, new V3(0.7f, 0.4f, d.Flat));
        }

        void Ring(V3 p)
        {
            if (c.rings >= MostRings) return;
            Add(Kind.Ring, "RouteRing", p, yaw, new V3(2.6f, 2.6f, 0.3f)).index = c.rings++;
        }

        /// The golden way over a stretch: a small launcher, a beam and a ring.
        void Over(float length, float side)
        {
            if (!route) return;
            var pad = Add(Kind.Pad, "Launcher", F(-1.6f, side), yaw, new V3(1.8f, 0.2f, 1.8f));
            pad.power = 11f;
            Beam(F(2.2f, side, 4.4f), F(length - 0.5f, side, 4.4f));
            Ring(F(length * 0.5f, side, 5.6f));
        }

        void Check(int turn)
        {
            Box("Checkpoint", 0f, 5.1f, 0f, 9f, 1.2f, 7f);
            var g = Box("Gate", 0f, 5.1f, 0f, 9f, 4.5f, 6.4f, Kind.Check);
            g.index = c.spawns.Count;
            Way(2.4f);
            var middle = F(5.1f);
            c.path.Add(middle);
            c.cuts.Add(c.path.Count - 1);
            yaw += turn * 45f;
            c.spawns.Add(middle);
            c.yaws.Add(yaw);
            at = middle + V3.Ahead(yaw) * (turn == 0 ? 3.5f : 4.3f);
            Way(-0.5f);
        }

        void End()
        {
            Box("Finish", 0f, 8.6f, 0f, 12f, 1.2f, 14f);
            var f = Box("FinishArch", 0f, 5.6f, 0f, 11f, 5f, 3f, Kind.Finish);
            f.index = c.spawns.Count;
            Way(2.2f);
            Way(5.6f);
        }

        // ---- stretches ------------------------------------------------------------------------------------

        void Hop(int k)
        {
            float side = 1.7f;
            if (route) { Disc("Hop", 5.4f, 5.6f, 1.6f, 1.7f, 1f); Disc("Hop", 6.4f, 11.2f, 3.4f, 1.7f, 1f); Ring(F(11.2f, 6.4f, 5f)); }
            for (int i = 0; i < k; i++, side = -side)
            {
                Disc("Hop", side, 3.4f + i * 5f, 0f, 1.7f, 1f);
                Way(3.4f + i * 5f, side);
            }
            at = F(3.4f + (k - 1) * 5f + 1.7f);
        }

        void Steps(int k)
        {
            for (int i = 0; i < k; i++)
            {
                float s = i % 2 == 0 ? 0.8f : -0.8f, d = 3.4f + i * 5f, u = 1.5f * (i + 1);
                Box("Step", s, d, u, 3.4f, 1f, 3f);
                Way(d, s, u);
            }
            if (route) { Disc("Hop", -5f, 3.4f + (k - 1) * 5f, 1.5f * k + 1.6f, 1.7f, 1f); Ring(F(3.4f + (k - 1) * 5f, -5f, 1.5f * k + 3.2f)); }
            at = F(3.4f + (k - 1) * 5f + 1.5f, 0f, 1.5f * k);
        }

        void Beam(int k)
        {
            float d = 1.2f, s = 0f;
            for (int i = 0; i < k; i++)
            {
                float next = i % 2 == 0 ? 2.2f : -2.2f;
                var a = F(d, s);
                var b = F(d + 8f, next);
                Add(Kind.Box, "Beam", (a + b) * 0.5f, (b - a).Yaw, new V3(0.7f, 0.4f, (b - a).Flat));
                Way(d + 0.4f, s);
                Way(d + 7.6f, next);
                d += 9.6f;
                s = next;
            }
            if (route) { Disc("Hop", -s * 2.4f, d - 6f, 1.8f, 1.7f, 1f); Ring(F(d - 6f, -s * 2.4f, 3.4f)); }
            at = F(d - 1.6f);
        }

        void Arms()
        {
            Disc("Arena", 0f, 9.4f, 0f, 8f, 1.2f);
            Arm("SweeperLow", 15f, 0.7f, 0.9f, 75f);
            Arm("SweeperHigh", 13f, 0.55f, 2.55f, -48f);
            void Arm(string model, float l, float h, float u, float spin) { var p = Add(Kind.Arm, model, F(9.4f, 0f, u), yaw, new V3(l, h, h)); p.spin = spin; }
            Over(18.6f, 3f);
            Way(2.2f);
            Way(6f, -4f);
            Way(9.4f, -5f);
            Way(13f, -4f);
            Way(16.8f);
            at = F(17.4f);
        }

        void Slide(int k)
        {
            float[] period = { 2.8f, 3.4f, 2.4f, 3f };
            Over(3.4f + (k - 1) * 5f + 1.6f, 3f);
            for (int i = 0; i < k; i++)
            {
                var p = Box("Slider", 0f, 3.4f + i * 5f, 0f, 3.2f, 0.7f, 3.2f);
                p.travel = new V3(3.6f, 0f, 0f).Turn(yaw);
                p.period = period[i % 4];
                p.phase = i * 0.37f;
                Way(3.4f + i * 5f);
            }
            at = F(3.4f + (k - 1) * 5f + 1.6f);
        }

        void Lift(int k)
        {
            for (int i = 0; i < k; i++)
            {
                float d = 3.6f + i * 5.4f, u = 2f + i * 4f;
                var p = Box("Lift", 0f, d, u, 3.6f, 0.7f, 3.6f);
                p.travel = new V3(0f, 2.4f, 0f);
                p.period = 4.4f;
                p.phase = -0.25f + i * 0.5f;
                Way(d, 0f, u - 2f);
                Way(d, 0f, u + 2f);
            }
            float top = 2f + (k - 1) * 4f + 2f;
            if (route) { Disc("Hop", 5.6f, 3.6f + (k - 1) * 5.4f, top + 1.6f, 1.7f, 1f); Ring(F(3.6f + (k - 1) * 5.4f, 5.6f, top + 3.2f)); }
            at = F(3.6f + (k - 1) * 5.4f + 1.8f, 0f, top);
        }

        void Hammers(int k)
        {
            float l = k * 6f + 5f;
            Box("Deck", 0f, 0.6f + l * 0.5f, 0f, 2.6f, 0.8f, l);
            for (int i = 0; i < k; i++)
            {
                var p = Add(Kind.Hammer, "Hammer", F(5.6f + i * 6f, 0f, 7.4f), yaw, new V3(2f, 1.7f, 1.7f));
                p.power = 62f;
                p.period = 2.6f;
                p.phase = i * 0.33f;
                Way(3.2f + i * 6f);
                Way(8f + i * 6f);
            }
            if (route)
            {
                Beam(F(-0.8f, -3.4f), F(4.2f, -8.2f));
                Beam(F(4.2f, -8.2f), F(l * 0.5f - 0.2f, -8.2f));
                Beam(F(l * 0.5f + 1.8f, -8.2f), F(l - 2f, -8.2f));
                Beam(F(l - 2f, -8.2f), F(l + 2.6f, -3.6f));
                Ring(F(l * 0.5f + 0.8f, -8.2f, 1.7f));
            }
            at = F(0.6f + l);
        }

        void Discs(int k)
        {
            float[] spin = { 40f, -55f, 70f, -62f };
            Over(4.8f + (k - 1) * 8.4f, 3f);
            for (int i = 0; i < k; i++)
            {
                float s = i % 2 == 1 ? 1.2f : -0.6f, d = 4.8f + i * 8.4f;
                Disc("SpinDisc", s, d, 0f, 3.3f, 0.9f).spin = spin[i % 4];
                Way(d, s);
            }
            at = F(4.8f + (k - 1) * 8.4f + 3.3f);
        }

        void Pad()
        {
            var p = Add(Kind.Pad, "BouncePad", F(-1.4f), yaw, new V3(2.6f, 0.24f, 2.6f));
            p.power = 13.5f;
            Way(-1.4f);
            Way(4f, 0f, 7f);
            Box("Landing", 0f, 9.5f, 6f, 9f, 1.2f, 7f);
            Way(8f, 0f, 6f);
            if (route) { Disc("Hop", -7f, 7f, 7.6f, 1.7f, 1f); Ring(F(7f, -7f, 9.2f)); }
            at = F(13f, 0f, 6f);
        }

        void Walls(int k)
        {
            float d = 2.2f, s = 1f;
            for (int i = 0; i < k; i++, s = -s)
            {
                Box("RunWall", s * 2.4f, d + 7f, 3.6f, 0.4f, 5.2f, 14f, Kind.Wall);
                Way(d + 0.5f, s * 1.6f, 0.9f);
                Way(d + 11f, s * 1.6f, 0.9f);
                if (i == 0 && route) Ring(F(d + 8f, -s * 2f, 3.4f));
                d += 13.4f;
            }
            at = F(d + 1.2f);
        }

        void Bars(int k)
        {
            float l = k * 6f + 3f;
            Box("Hall", 0f, 0.4f + l * 0.5f, 0f, 5f, 0.8f, l);
            for (int i = 0; i < k; i++)
            {
                Box("LowBar", 0f, 4.5f + i * 6f, 3.6f, 5f, 2.45f, 0.8f);
                Way(3f + i * 6f);
                Way(6f + i * 6f);
            }
            if (route) { Beam(F(1f, 5.4f, 1.6f), F(l, 5.4f, 1.6f)); Ring(F(l * 0.5f, 5.4f, 3.2f)); }
            at = F(0.4f + l);
        }

        void Rails(int k)
        {
            float d = 0.4f, s = 0f, u = 0.1f;
            for (int i = 0; i < k; i++)
            {
                const float l = 18f;
                var p = Box("Rail", s, d + l * 0.5f, u, 0.3f, 0.3f, l, Kind.Rail);
                Way(d + 0.5f, s, u);
                Way(d + l - 0.5f, s, u);
                if (i == 0 && route) { Box("Rail", 7f, d + l * 0.5f + 1f, u + 1.6f, 0.3f, 0.3f, l - 6f, Kind.Rail); Disc("Hop", 5f, 3f, 0.6f, 1.7f, 1f); Ring(F(d + l * 0.5f + 2f, 7f, u + 3.4f)); }
                d += l + 3.4f;
                s = s > 0f ? -1.6f : 1.6f;
            }
            at = F(d - 1.4f);
        }

        void Hooks(int k)
        {
            float d = 0f;
            for (int i = 0; i < k; i++)
            {
                Add(Kind.Hook, "HookPoint", F(d + 10f, 0f, 6.4f), yaw, new V3(1f, 1f, 1f));
                Way(d + 5f, 0f, 2.2f);
                Way(d + 10f, 0f, 4.6f);
                d += 17f;
                Box("Landing", 0f, d + 3.5f, 0f, 9f, 1.2f, 7f);
                Way(d + 2f);
                Way(d + 5.6f);
                if (i == 0 && route) { Disc("Hop", -7.2f, d + 1f, 1.8f, 1.7f, 1f); Ring(F(d + 1f, -7.2f, 3.4f)); }
                d += 7f;
            }
            at = F(d);
        }

        void Crumble(int k)
        {
            for (int i = 0; i < k; i++)
            {
                float s = (i % 3 - 1) * 1.5f, d = 3f + i * 4.2f;
                Box("Crumble", s, d, 0f, 2.6f, 0.5f, 2.6f, Kind.Crumble).index = cracks++;
                Way(d, s);
            }
            if (route) { Box("Crumble", 5.4f, 6.4f, 1.8f, 2.6f, 0.5f, 2.6f, Kind.Crumble).index = cracks++; Ring(F(6.4f, 5.4f, 3.4f)); }
            at = F(3f + (k - 1) * 4.2f + 1.3f);
        }

        void Press(int k)
        {
            float l = k * 6f + 3f;
            Box("Deck", 0f, 0.6f + l * 0.5f, 0f, 3.6f, 0.8f, l);
            for (int i = 0; i < k; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var p = Box("Press", side * 4.2f, 4.6f + i * 6f, 2.4f, 4f, 2.2f, 2.6f);
                p.travel = new V3(-side * 2.6f, 0f, 0f).Turn(yaw);
                p.period = 2.5f;
                p.phase = i * 0.4f;
                Way(2.4f + i * 6f);
                Way(7f + i * 6f);
            }
            if (route) { Disc("Hop", 0f, l + 1f, 5.6f, 1.7f, 1f); Ring(F(4.6f, 6.4f, 4.2f)); }
            at = F(0.6f + l);
        }

        void Boost(int k)
        {
            float d = 0f;
            for (int i = 0; i < k; i++)
            {
                Box("Hall", 0f, d + 5.9f, 0f, 5f, 0.8f, 11f);
                var p = Add(Kind.Boost, "BoostStrip", F(d + 6.4f), yaw, new V3(3f, 0.1f, 6f));
                p.power = 18f;
                Way(d + 2.4f);
                Way(d + 10.6f);
                d += 11.4f + 13.6f;
                if (i == 0 && route) { Disc("Hop", 6.6f, d - 4f, 2f, 1.7f, 1f); Ring(F(d - 4f, 6.6f, 3.6f)); }
            }
            Box("Landing", 0f, d + 3.5f, 0f, 9f, 1.2f, 7f);
            Way(d + 2f);
            at = F(d + 7f);
        }

        void Fan()
        {
            Box("Checkpoint", 0f, 5.1f, 0f, 9f, 1.2f, 7f);
            var p = Add(Kind.Fan, "Fan", F(5.1f), yaw, new V3(4.4f, 9f, 4.4f));
            p.power = 9.5f;
            Way(4.4f);
            Way(5.6f, 0f, 9f);
            Box("Landing", 0f, 14f, 8f, 9f, 1.2f, 7f);
            Way(12f, 0f, 8f);
            if (route) { Disc("Hop", -7f, 5.1f, 9f, 1.7f, 1f); Ring(F(5.1f, -7f, 10.6f)); }
            at = F(17.5f, 0f, 8f);
        }

        void Drop()
        {
            Box("Landing", 0f, 11f, -7f, 9f, 1.2f, 7f);
            Way(4f, 0f, 0.5f);
            Way(10f, 0f, -7f);
            if (route) { Disc("Hop", 6f, 6f, -2.4f, 1.7f, 1f); Ring(F(6f, 6f, -0.8f)); }
            at = F(14.5f, 0f, -7f);
        }
    }

    /// Small repeatable generator, so today's course is the same for everybody.
    public sealed class Dice
    {
        uint s;
        public Dice(uint seed) { s = seed * 2654435761u + 97u; if (s == 0) s = 1; for (int i = 0; i < 4; i++) Next(); }
        uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }
        public int Range(int n) => (int)(Next() % (uint)Math.Max(1, n));
        public float Value => Next() % 10000 / 10000f;
        public T Pick<T>(IList<T> l) => l[Range(l.Count)];
    }
}
