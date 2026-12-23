using System;

namespace Wake.Core
{
    public enum Kind { Box, Disc, Wall, Arm, Hammer, Rail, Pad, Boost, Hook, Fan, Crumble, Ring, Check, Finish }

    /// One piece of a course. Boxes hang from pos (their top is at pos.y); size is width, height and depth.
    [Serializable]
    public class Piece
    {
        public Kind kind;
        public string model;
        public V3 pos, size;
        public float yaw, spin, period, phase, power;
        public V3 travel;
        public int index;

        public bool Moves => spin != 0f || period > 0f;
        public bool Solid => kind is Kind.Box or Kind.Disc or Kind.Wall or Kind.Crumble or Kind.Arm;

        float Wave(float t) => (float)Math.Sin((t / period + phase) * Math.PI * 2);
        public V3 At(float t) => period > 0f && kind != Kind.Hammer ? pos + travel * Wave(t) : pos;
        public float YawAt(float t) => yaw + spin * t;
        /// Degrees a hammer is away from hanging straight down.
        public float Swing(float t) => power * Wave(t);
        public const float Rod = 6.2f;

        public V3 Head(float t)
        {
            double a = Swing(t) * Math.PI / 180;
            return pos + new V3((float)Math.Sin(a) * Rod, -(float)Math.Cos(a) * Rod, 0f).Turn(yaw);
        }

        /// How fast the point of the piece that is at p moves.
        public V3 VelocityAt(V3 p, float t)
        {
            const float dt = 0.004f;
            var local = (p - At(t)).Turn(-YawAt(t));
            var before = local.Turn(YawAt(t - dt)) + At(t - dt);
            return (p - before) * (1f / dt);
        }

        /// The farthest it can get from pos, sideways.
        public float Reach => (kind == Kind.Hammer ? Rod + 1.5f : kind == Kind.Disc ? size.x * 0.5f : (float)Math.Sqrt(size.x * size.x + size.z * size.z) * 0.5f) + travel.Flat;
    }
}
