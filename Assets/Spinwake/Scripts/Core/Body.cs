using System;
using System.Collections.Generic;

namespace Wake.Core
{
    public struct Keys
    {
        /// Direction on the ground, already turned to where the camera looks.
        public V3 move;
        public float yaw;
        public bool jump, hold, slide, hook, walk;
    }

    [Flags] public enum Happened { None = 0, Jump = 1, Land = 2, Bounce = 4, Hit = 8, Wall = 16, Slide = 32, Rail = 64, Hook = 128, Boost = 256, Ring = 512, Check = 1024, Finish = 2048, Crumble = 4096 }

    /// Everything about whoever is running. It is copied whole, so a run can be tried and taken back.
    public struct Body
    {
        public V3 pos, vel;
        public float ground, press, knock, wallTime, slide, railAt, railOff, time;
        public int wall, lastWall, rail, hook, check, rings, touched;
        public bool grounded, sliding, launched, finished;
        public float[] cracks;

        public bool OnWall => wall >= 0;
        public bool OnRail => rail >= 0;
        public bool Hooked => hook >= 0;
        public float Height => sliding ? 0.9f : 1.8f;
    }

    /// The rules of movement, without any engine: the same numbers play the game, record ghosts and check that a course can be finished.
    public sealed class Physics
    {
        public const float Step = 1f / 120f, Radius = 0.4f;
        public const float Walk = 7f, Sprint = 10f, GroundAccel = 70f, AirAccel = 22f, JumpSpeed = 7.5f, Gravity = 9.81f, FallGravity = 2.2f;
        const float Coyote = 0.12f, Buffer = 0.14f, WallTime = 1.8f, WallPush = 6.5f, SlideSpeed = 12.5f, RailSpeed = 14f, HookReach = 21f, CrumbleTime = 0.55f;

        public readonly Course Course;
        readonly Piece[] all;
        readonly Dictionary<(int, int), int[]> near = new Dictionary<(int, int), int[]>();
        readonly int crumbles;
        const float Cell = 6f;

        public Physics(Course course)
        {
            Course = course;
            all = course.pieces.ToArray();
            var lists = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < all.Length; i++)
            {
                var p = all[i];
                if (p.kind == Kind.Crumble) crumbles = Math.Max(crumbles, p.index + 1);
                if (p.kind is Kind.Hook) continue;
                float r = p.Reach + 2f;
                for (int x = (int)Math.Floor((p.pos.x - r) / Cell); x <= (int)Math.Floor((p.pos.x + r) / Cell); x++)
                    for (int z = (int)Math.Floor((p.pos.z - r) / Cell); z <= (int)Math.Floor((p.pos.z + r) / Cell); z++)
                    {
                        if (!lists.TryGetValue((x, z), out var l)) lists[(x, z)] = l = new List<int>();
                        l.Add(i);
                    }
            }
            foreach (var kv in lists) near[kv.Key] = kv.Value.ToArray();
        }

        public Piece this[int i] => all[i];

        public Body Start(int check, float time, int rings = 0)
        {
            var s = Course.spawns[check];
            return new Body { pos = s, time = time, check = check, rings = rings, wall = -1, lastWall = -1, rail = -1, hook = -1, press = -9f, ground = time, cracks = new float[crumbles] };
        }

        static readonly int[] none = new int[0];
        int[] Around(V3 p) => near.TryGetValue(((int)Math.Floor(p.x / Cell), (int)Math.Floor(p.z / Cell)), out var l) ? l : none;

        /// Where the run stands along the route, in metres.
        public float Lost => Course.floor;

        public Happened Tick(ref Body b, Keys k)
        {
            const float dt = Step;
            var ev = Happened.None;
            b.time += dt;
            float t = b.time;
            if (k.jump) b.press = t;
            bool jumping = t - b.press <= Buffer;
            b.railOff -= dt;
            b.knock -= dt;
            if (k.move.Length > 1f) k.move = k.move.Unit;

            if (b.OnRail) { Grind(ref b, k, jumping, ref ev); Touch(ref b, ref ev); return ev; }

            // ---- on the ground or in the air ----
            V3 carry = default;
            if (b.grounded && b.touched >= 0) carry = all[b.touched].VelocityAt(b.pos, t).Level;
            float top = b.sliding ? 0f : k.walk ? Walk : Sprint;
            var wish = k.move * top;
            var flat = b.vel.Level - carry;
            float pace = flat.Flat;
            if (b.sliding)
            {
                b.slide += dt;
                float keep = Math.Max(5f, pace - (b.slide > 0.25f ? 5.5f : 0f) * dt);
                var dir = pace > 0.1f ? flat.Unit : V3.Ahead(k.yaw);
                if (k.move.Length > 0.1f) dir = (dir + k.move * (2.2f * dt)).Unit;
                flat = dir * keep;
                bool roof = Roof(b, t);
                if (!roof && (!k.slide || keep <= 6f || !b.grounded && t - b.ground > Coyote)) b.sliding = false;
            }
            else if (b.knock > 0f) flat = V3.Toward(flat, wish, 4f * dt);
            else if (pace > top + 0.2f && k.move.Length > 0.3f && flat.Unit.Dot(k.move.Unit) > 0.2f)
            {
                // speed that came from a slide, a rail or a boost is lost slowly
                float keep = Math.Max(top, pace - (b.grounded ? 9f : 2f) * dt);
                flat = (flat.Unit * keep + k.move * ((b.grounded ? 30f : 14f) * dt)).Unit * keep;
            }
            else flat = V3.Toward(flat, wish, (b.grounded ? GroundAccel : AirAccel) * dt);
            b.vel = new V3(flat.x + carry.x, b.vel.y, flat.z + carry.z);

            if (k.slide && b.grounded && !b.sliding && pace > 5f && k.move.Length > 0.3f)
            {
                b.sliding = true;
                b.slide = 0f;
                var dir = flat.Unit;
                float v = Math.Max(pace, SlideSpeed);
                b.vel = new V3(dir.x * v + carry.x, b.vel.y, dir.z * v + carry.z);
                ev |= Happened.Slide;
            }

            Walls(ref b, k, dt, ref ev);
            if (b.OnWall && jumping)
            {
                var n = Normal(all[b.wall], b.pos, t);
                var along = b.vel.Level - n * b.vel.Level.Dot(n);
                b.vel = along.Unit * Math.Max(b.vel.Flat, Walk) + n * WallPush + V3.Up * JumpSpeed;
                b.wall = -1;
                b.press = -9f;
                ev |= Happened.Jump;
            }
            if (jumping && t - b.press <= Buffer && t - b.ground <= Coyote && !(b.sliding && Roof(b, t)))
            {
                float lift = b.touched >= 0 ? Math.Max(0f, all[b.touched].VelocityAt(b.pos, t).y) : 0f;
                b.vel.y = JumpSpeed + lift;
                b.press = -9f;
                b.ground = -9f;
                b.grounded = b.sliding = false;
                ev |= Happened.Jump;
            }

            Swing(ref b, k, dt, ref ev);

            if (b.vel.y <= 0f) b.launched = false;
            float g = Gravity;
            if (b.OnWall) g *= 0.18f;
            else if (b.Hooked) g *= 0.35f;
            else if (b.vel.y < 0f || !k.hold && !b.launched) g *= FallGravity;
            if (!b.grounded) b.vel.y = Math.Max(-32f, b.vel.y - g * dt);

            b.pos += b.vel * dt;
            Collide(ref b, t, ref ev);
            Touch(ref b, ref ev);
            return ev;
        }

        // ---- contact --------------------------------------------------------------------------------

        bool Gone(in Body b, Piece p) => p.kind == Kind.Crumble && b.cracks[p.index] > 0f && b.time - b.cracks[p.index] > CrumbleTime;

        /// Distance from the axis of the body to a piece seen from above, and the way out.
        static float Side(Piece p, V3 at, float t, out V3 n)
        {
            var c = p.At(t);
            if (p.kind == Kind.Disc)
            {
                var d = (at - c).Level;
                float l = d.Flat;
                n = l < 1e-4f ? new V3(0f, 0f, 1f) : d * (1f / l);
                return l - p.size.x * 0.5f;
            }
            float yaw = p.YawAt(t);
            var q = (at - c).Turn(-yaw);
            float dx = Math.Abs(q.x) - p.size.x * 0.5f, dz = Math.Abs(q.z) - p.size.z * 0.5f;
            V3 m;
            float r;
            if (dx > 0f && dz > 0f) { r = (float)Math.Sqrt(dx * dx + dz * dz); m = new V3(Math.Sign(q.x) * dx / r, 0f, Math.Sign(q.z) * dz / r); }
            else if (dx > dz) { r = dx; m = new V3(q.x < 0f ? -1f : 1f, 0f, 0f); }
            else { r = dz; m = new V3(0f, 0f, q.z < 0f ? -1f : 1f); }
            n = m.Turn(yaw);
            return r;
        }

        static V3 Normal(Piece p, V3 at, float t) { Side(p, at, t, out var n); return n; }

        bool Roof(in Body b, float t)
        {
            foreach (int i in Around(b.pos))
            {
                var p = all[i];
                if (p.kind is not (Kind.Box or Kind.Wall)) continue;
                float top = p.At(t).y, low = top - p.size.y;
                if (low > b.pos.y + 0.5f && low < b.pos.y + 1.85f && Side(p, b.pos, t, out _) < Radius) return true;
            }
            return false;
        }

        void Collide(ref Body b, float t, ref Happened ev)
        {
            bool was = b.grounded;
            float fall = b.vel.y;
            b.grounded = false;
            foreach (int i in Around(b.pos))
            {
                var p = all[i];
                if (p.kind == Kind.Hammer)
                {
                    var h = p.Head(t);
                    float y = V3.Clamp(h.y, b.pos.y + Radius, b.pos.y + b.Height - Radius);
                    var d = new V3(b.pos.x - h.x, y - h.y, b.pos.z - h.z);
                    if (d.Length < 0.95f + Radius && b.knock <= 0f)
                    {
                        var h2 = p.Head(t - 0.01f);
                        var push = ((h - h2) * 100f).Level;
                        if (push.Length < 1f) push = d.Level;
                        Knock(ref b, push.Unit, 11f, ref ev);
                    }
                    continue;
                }
                if (!p.Solid || Gone(b, p)) continue;
                float top = p.At(t).y, low = top - p.size.y;
                if (b.pos.y > top + (was && fall <= 0f ? 0.09f : 0.02f) || b.pos.y + b.Height < low) continue;
                float side = Side(p, b.pos, t, out var n);
                if (side >= Radius) continue;
                if (p.kind == Kind.Arm)
                {
                    if (b.knock > 0f) continue;
                    var push = p.VelocityAt(b.pos, t).Level;
                    Knock(ref b, push.Length < 1f ? n : push.Unit, 9f, ref ev);
                    b.pos += n * (Radius - side);
                    continue;
                }
                // standing on it
                if (b.pos.y > top - 0.36f && fall <= 0.5f + Math.Max(0f, p.travel.y))
                {
                    if (side < Radius * 0.9f)
                    {
                        b.pos.y = top;
                        b.vel.y = 0f;
                        b.grounded = true;
                        b.touched = i;
                        b.ground = t;
                        b.lastWall = -1;
                        if (p.kind == Kind.Crumble && b.cracks[p.index] <= 0f)
                        {
                            b.cracks = (float[])b.cracks.Clone();
                            b.cracks[p.index] = t;
                            ev |= Happened.Crumble;
                        }
                    }
                    continue;
                }
                // under it
                if (b.pos.y + b.Height - low < 0.35f && fall > 0f) { b.vel.y = 0f; b.pos.y = low - b.Height; continue; }
                b.pos += n * (Radius - side);
                var move = p.Moves ? p.VelocityAt(b.pos, t) : default;
                float into = (b.vel - move).Dot(n);
                if (into < 0f) b.vel -= n * into;
            }
            if (b.grounded && !was && fall < -5f) ev |= Happened.Land;
        }

        static void Knock(ref Body b, V3 way, float force, ref Happened ev)
        {
            b.vel = way * force + V3.Up * (force * 0.45f);
            b.knock = 0.45f;
            b.wall = b.hook = -1;
            b.sliding = b.grounded = false;
            b.ground = -9f;
            ev |= Happened.Hit;
        }

        // ---- walls ----------------------------------------------------------------------------------

        void Walls(ref Body b, Keys k, float dt, ref Happened ev)
        {
            if (b.grounded || b.knock > 0f || b.Hooked) { b.wall = -1; return; }
            int found = -1;
            V3 n = default;
            foreach (int i in Around(b.pos))
            {
                var p = all[i];
                if (p.kind != Kind.Wall || i == b.lastWall && !b.OnWall || b.OnWall && i != b.wall) continue;
                float top = p.At(b.time).y;
                if (b.pos.y + 1f > top || b.pos.y + 1f < top - p.size.y) continue;
                if (Side(p, b.pos, b.time, out var m) > 0.85f) continue;
                found = i;
                n = m;
                break;
            }
            if (found >= 0 && !b.OnWall && k.move.Length > 0.1f && b.vel.Flat > 3f && Math.Abs(b.vel.Level.Unit.Dot(n)) < 0.85f)
            {
                b.wall = b.lastWall = found;
                b.wallTime = WallTime;
                b.vel.y = Math.Max(b.vel.y, 1.2f);
                ev |= Happened.Wall;
            }
            if (!b.OnWall) return;
            b.wallTime -= dt;
            if (found < 0 || b.wallTime <= 0f || k.move.Length < 0.1f || b.vel.Flat < 3f) { b.wall = -1; return; }
            var along = b.vel.Level - n * b.vel.Level.Dot(n);
            along = V3.Toward(along, along.Unit * Math.Max(along.Flat, Sprint), 12f * dt);
            b.vel = new V3(along.x, Math.Max(b.vel.y, -1.5f), along.z) - n * 1.5f;
        }

        // ---- hooks ----------------------------------------------------------------------------------

        public int BestHook(in Body b, float yaw)
        {
            int best = -1;
            float score = 0.45f;
            var chest = b.pos + V3.Up;
            foreach (int i in Course.hooks)
            {
                var d = all[i].pos - chest;
                float l = d.Length;
                if (l > HookReach || l < 3f) continue;
                float s = d.Level.Unit.Dot(V3.Ahead(yaw)) - l * 0.012f;
                if (s > score) { score = s; best = i; }
            }
            return best;
        }

        void Swing(ref Body b, Keys k, float dt, ref Happened ev)
        {
            if (!k.hook) { b.hook = -1; return; }
            if (!b.Hooked)
            {
                if (b.railOff > 0f) return;
                int i = BestHook(b, k.yaw);
                if (i < 0) return;
                b.hook = i;
                b.sliding = false;
                if (b.grounded) { b.vel.y = 4f; b.grounded = false; b.ground = -9f; }
                ev |= Happened.Hook;
            }
            var d = all[b.hook].pos - (b.pos + V3.Up);
            var u = d.Unit;
            b.vel += u * (40f * dt);
            float s = b.vel.Length;
            if (s > 19f) b.vel *= 19f / s;
            if (d.Length > 2.6f && d.Level.Dot(b.vel.Level) > 0f) return;
            // past the hook: let go with a little push
            b.hook = -1;
            b.railOff = 0.35f;
            b.vel.y = Math.Max(b.vel.y, 5.5f);
            b.launched = true;
        }

        // ---- rails ----------------------------------------------------------------------------------

        void Grind(ref Body b, Keys k, bool jumping, ref Happened ev)
        {
            var p = all[b.rail];
            var dir = V3.Ahead(p.yaw);
            float speed = b.vel.Level.Dot(dir), sign = speed < 0f ? -1f : 1f;
            speed = sign * V3.Toward(Math.Abs(speed), RailSpeed, 8f * Step);
            b.railAt += speed * Step;
            float half = p.size.z * 0.5f;
            var rise = V3.Up * (p.travel.y * (b.railAt / p.size.z + 0.5f));
            b.pos = p.pos + dir * b.railAt + rise;
            b.vel = dir * speed;
            if (jumping)
            {
                b.vel += V3.Up * JumpSpeed;
                var side = new V3(dir.z, 0f, -dir.x);
                b.vel += side * (k.move.Dot(side) * 6f);
                b.press = -9f;
                Leave(ref b);
                ev |= Happened.Jump;
            }
            else if (Math.Abs(b.railAt) > half) { b.vel.y = 3.2f; Leave(ref b); b.launched = true; }
        }

        static void Leave(ref Body b) { b.rail = -1; b.railOff = 0.3f; b.ground = -9f; b.grounded = false; b.lastWall = -1; }

        // ---- things you go through --------------------------------------------------------------------

        void Touch(ref Body b, ref Happened ev)
        {
            float t = b.time;
            foreach (int i in Around(b.pos))
            {
                var p = all[i];
                switch (p.kind)
                {
                    case Kind.Rail:
                        if (b.OnRail || b.railOff > 0f || b.vel.y > 1f || b.vel.Flat < 2f) break;
                        var q = (b.pos - p.pos).Turn(-p.yaw);
                        if (Math.Abs(q.x) > 0.75f || Math.Abs(q.z) > p.size.z * 0.5f) break;
                        float y = p.travel.y * (q.z / p.size.z + 0.5f);
                        if (q.y < y - 0.6f || q.y > y + 0.35f) break;
                        b.rail = i;
                        b.railAt = q.z;
                        b.sliding = b.grounded = false;
                        b.wall = b.hook = -1;
                        ev |= Happened.Rail;
                        break;
                    case Kind.Pad:
                        if ((b.pos - p.pos).Level.Flat < p.size.x * 0.5f && Math.Abs(b.pos.y - p.pos.y) < 0.6f && b.vel.y < 2f)
                        {
                            b.vel.y = p.power;
                            b.launched = true;
                            b.grounded = b.sliding = false;
                            b.ground = -9f;
                            ev |= Happened.Bounce;
                        }
                        break;
                    case Kind.Boost:
                        var s = (b.pos - p.pos).Turn(-p.yaw);
                        if (b.grounded && Math.Abs(s.x) < p.size.x * 0.5f && Math.Abs(s.z) < p.size.z * 0.5f)
                        {
                            if (b.vel.Flat < p.power - 1f) ev |= Happened.Boost;
                            var way = V3.Ahead(p.yaw);
                            b.vel = way * p.power + V3.Up * b.vel.y;
                        }
                        break;
                    case Kind.Fan:
                        var f = (b.pos - p.pos).Turn(-p.yaw);
                        if (Math.Abs(f.x) < p.size.x * 0.5f && Math.Abs(f.z) < p.size.z * 0.5f && f.y > -0.5f && f.y < p.size.y)
                        {
                            b.vel.y = Math.Min(p.power, Math.Max(1.5f, b.vel.y + 48f * Step));
                            b.grounded = false;
                            b.launched = true;
                        }
                        break;
                    case Kind.Ring:
                        if ((b.rings >> p.index & 1) == 0 && (b.pos + V3.Up - p.pos).Length < 1.9f) { b.rings |= 1 << p.index; ev |= Happened.Ring; }
                        break;
                    case Kind.Check:
                        if (p.index <= b.check || b.finished) break;
                        if (Inside(p, b.pos)) { b.check = p.index; ev |= Happened.Check; }
                        break;
                    case Kind.Finish:
                        if (!b.finished && b.check == Course.spawns.Count - 1 && Inside(p, b.pos)) { b.finished = true; ev |= Happened.Finish; }
                        break;
                }
            }
        }

        static bool Inside(Piece p, V3 at)
        {
            var q = (at - p.pos).Turn(-p.yaw);
            return Math.Abs(q.x) < p.size.x * 0.5f && Math.Abs(q.z) < p.size.z * 0.5f && q.y > -0.6f && q.y < p.size.y;
        }
    }
}
