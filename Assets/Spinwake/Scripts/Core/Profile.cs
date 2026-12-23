using System;
using System.Collections.Generic;

namespace Wake.Core
{
    public enum Medal { None, Bronze, Silver, Gold, Wake }

    public static class Clock
    {
        public static string Text(float seconds)
        {
            if (seconds <= 0f || float.IsInfinity(seconds) || float.IsNaN(seconds) || seconds >= 6000f) return "-:--.--";
            int all = (int)(seconds * 100f + 0.0001f);
            return $"{all / 6000}:{all / 100 % 60:00}.{all % 100:00}";
        }

        public static string Delta(float d)
        {
            int all = (int)(Math.Abs(d) * 100f + 0.0001f);
            return $"{(d < 0f ? "-" : "+")}{all / 100}.{all % 100:00}";
        }

        /// Par is what a run without a wasted step takes.
        public static float Need(Medal m, float par) => m switch { Medal.Wake => par * 1.12f, Medal.Gold => par * 1.35f, Medal.Silver => par * 1.75f, _ => float.MaxValue };
        public static Medal For(float time, float par) => time <= 0f ? Medal.None : time <= Need(Medal.Wake, par) ? Medal.Wake : time <= Need(Medal.Gold, par) ? Medal.Gold : time <= Need(Medal.Silver, par) ? Medal.Silver : Medal.Bronze;
    }

    /// Four courses in a row against five rivals who have their good and bad days.
    public sealed class Cup
    {
        public static readonly string[] Rivals = { "Vesper", "Milo", "Juno", "Rook", "Tamsin" };
        public static readonly int[] Prize = { 10, 8, 6, 4, 2, 1 };
        static readonly float[] pace = { 1.22f, 1.36f, 1.5f, 1.66f, 1.85f };

        public readonly int world, level;
        public readonly int[] points = new int[6];
        public readonly float[] last = new float[6];
        public int race;

        public Cup(int world, int level) { this.world = world; this.level = level; }

        /// Seat 0 is you; the rest are the rivals in order.
        public int[] Score(float yours, float par, uint seed)
        {
            var d = new Dice(seed + (uint)race * 77u);
            last[0] = yours;
            for (int i = 0; i < 5; i++) last[i + 1] = par * pace[i] * (level == 0 ? 1.18f : level == 1 ? 1f : 0.9f) * (0.93f + 0.16f * d.Value);
            var order = Order(last, true);
            for (int i = 0; i < 6; i++) points[order[i]] += Prize[i];
            race++;
            return order;
        }

        public bool Over => race >= Profile.PerWorld;
        public int[] Table() { var f = new float[6]; for (int i = 0; i < 6; i++) f[i] = -points[i] + (i == 0 ? 0f : 0.01f * i); return Order(f, true); }

        static int[] Order(float[] v, bool low)
        {
            var o = new[] { 0, 1, 2, 3, 4, 5 };
            Array.Sort(o, (a, b) => low ? v[a].CompareTo(v[b]) : v[b].CompareTo(v[a]));
            return o;
        }
    }

    public static class Today
    {
        static readonly string[] easy = { "hop4", "steps3", "beam2", "crumble4", "slide3", "disc2", "ham2", "bars2" }, fast = { "wall2", "rail2", "boost1", "hook1", "wall3", "hook2", "bars3" }, big = { "arms", "ham3", "press2", "disc3", "slide4", "crumble6" };

        /// Five legs, never the same stretch twice in a row, with a climb and a drop to finish at another height.
        public static string Line(int day)
        {
            var d = new Dice((uint)day);
            var words = new List<string>();
            string last = "";
            int turn = 0;
            string Pick(string[] from) { string w; do w = d.Pick(from); while (w == last); return last = w; }
            for (int leg = 0; leg < 5; leg++)
            {
                words.Add(Pick(leg % 2 == 0 ? easy : fast) + (leg == 1 || leg == 3 ? "r" : ""));
                words.Add(Pick(leg == 4 ? fast : d.Range(2) == 0 ? big : easy));
                if (leg == 2) words.Add(d.Range(2) == 0 ? "pad" : "fan");
                if (leg == 4) break;
                int t = d.Range(3) - 1;
                if (Math.Abs(turn + t) > 1) t = -t;
                turn += t;
                words.Add(t < 0 ? "cp<" : t > 0 ? "cp>" : "cp");
            }
            return string.Join(" ", words) + " end";
        }
    }

    [Serializable]
    public sealed class Profile
    {
        public const int Worlds = 5, PerWorld = 4, Courses = Worlds * PerWorld;

        public float[] best = new float[Courses], splits = new float[Courses * 10];
        public int[] rings = new int[Courses], cups = new int[Worlds];
        public int runs, finishes, falls, jumps, slides, walls, rails, hooks, bounces, hits, caught, escapes, clean, flawless, dailyDay, dailies, built, golds;
        public float metres, seconds, dailyBest;
        public List<string> feats = new List<string>();
        public string[] tracks = new string[6];

        public bool Open(int course) => course % PerWorld == 0 ? course == 0 || best[course - 1] > 0f : best[course - 1] > 0f;
        public bool CupOpen(int world) => best[world * PerWorld + PerWorld - 1] > 0f;
        public int Done { get { int n = 0; foreach (float b in best) if (b > 0f) n++; return n; } }
        public int Rings { get { int n = 0; foreach (int m in rings) n += Bits(m); return n; } }
        public int Medals(Medal least, float[] par) { int n = 0; for (int i = 0; i < Courses; i++) if (Clock.For(best[i], par[i]) >= least) n++; return n; }
        public static int Bits(int m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }

        /// Keeps a finished run. True when it is a new best.
        public bool Keep(int course, float time, int found, IReadOnlyList<float> at)
        {
            rings[course] |= found;
            if (best[course] > 0f && time >= best[course]) return false;
            best[course] = time;
            for (int i = 0; i < 10; i++) splits[course * 10 + i] = i < at.Count ? at[i] : 0f;
            return true;
        }
    }

    public sealed class Feat { public string Name, Text; public Func<Profile, (int have, int need)> Look; }

    public static class Feats
    {
        /// Filled from the course cards when the game opens.
        public static float[] Par = new float[Profile.Courses];
        public static int AllRings = 41;

        static Feat F(string name, string text, int need, Func<Profile, float> have) => new Feat { Name = name, Text = text, Look = p => (Math.Min(need, (int)have(p)), need) };
        static int World(Profile p, int w) { int n = 0; for (int i = 0; i < Profile.PerWorld; i++) if (p.best[w * Profile.PerWorld + i] > 0f) n++; return n; }
        static int CupsWon(Profile p, int least) { int n = 0; foreach (int c in p.cups) if (c >= least) n++; return n; }

        public static readonly Feat[] All =
        {
            F("First steps", "Finish a course", 1, p => p.finishes), F("Morning run", "Finish the four courses of Morning", 4, p => World(p, 0)), F("Rooftop pass", "Finish the four courses of Rooftops", 4, p => World(p, 1)), F("Night owl", "Finish the four courses of Midnight", 4, p => World(p, 2)), F("Storm chaser", "Finish the four courses of Storm", 4, p => World(p, 3)), F("Out of the air", "Finish the four courses of Orbit", 4, p => World(p, 4)),
            F("Silver lining", "Get silver or better on 10 courses", 10, p => p.Medals(Medal.Silver, Par)), F("Gold rush", "Get gold or better on 10 courses", 10, p => p.Medals(Medal.Gold, Par)), F("All that glitters", "Get gold or better on every course", 20, p => p.Medals(Medal.Gold, Par)), F("Leave a wake", "Get a wake medal", 1, p => p.Medals(Medal.Wake, Par)), F("Untouchable", "Get 10 wake medals", 10, p => p.Medals(Medal.Wake, Par)),
            F("Off the map", "Go through a hidden ring", 1, p => p.Rings), F("Pathfinder", "Go through 20 hidden rings", 20, p => p.Rings), F("Every way there is", "Go through every hidden ring", 41, p => p.Rings * 41f / AllRings),
            F("Clean", "Finish a course without falling", 1, p => p.clean), F("Steady", "Finish 25 courses without falling", 25, p => p.clean), F("Sure-footed", "Reach 5 courses in No Falls", 5, p => p.flawless), F("Perfect line", "Reach 15 courses in No Falls", 15, p => p.flawless),
            F("Outrun", "Escape the wake", 1, p => p.escapes), F("Five waves", "Escape the wake 5 times", 5, p => p.escapes), F("Swallowed", "Get caught 10 times", 10, p => p.caught),
            F("Podium", "Finish a cup in the top three", 1, p => CupsWon(p, 1)), F("Champion", "Win a cup", 1, p => CupsWon(p, 3)), F("Clean sweep", "Win the five cups", 5, p => CupsWon(p, 3)),
            F("Every day", "Run 7 courses of the day", 7, p => p.dailies), F("Architect", "Finish a course you built", 1, p => p.built),
            F("Wall flower", "Run on 200 walls", 200, p => p.walls), F("Grinder", "Ride 100 rails", 100, p => p.rails), F("Hang time", "Use 100 hooks", 100, p => p.hooks), F("Marathon", "Cover 42 kilometres", 42, p => p.metres / 1000f)
        };

        public static List<Feat> Check(Profile p)
        {
            var l = new List<Feat>();
            foreach (var f in All) { var (have, need) = f.Look(p); if (have >= need && !p.feats.Contains(f.Name)) { p.feats.Add(f.Name); l.Add(f); } }
            return l;
        }
    }
}
