using System;
using System.Collections.Generic;

namespace Wake.Core
{
    public enum Stance { Run, Air, Slide, Wall }

    /// A recorded run: where it was twenty times a second.
    public sealed class Tape
    {
        public const float Rate = 20f;
        readonly List<short> data = new List<short>();
        V3 origin;

        public int Count => data.Count / 5;
        public float Length => Count / Rate;

        public Tape() { }

        public Tape(byte[] bytes)
        {
            origin = new V3(BitConverter.ToSingle(bytes, 0), BitConverter.ToSingle(bytes, 4), BitConverter.ToSingle(bytes, 8));
            for (int i = 12; i + 1 < bytes.Length; i += 2) data.Add(BitConverter.ToInt16(bytes, i));
        }

        public byte[] Bytes()
        {
            var b = new List<byte>();
            b.AddRange(BitConverter.GetBytes(origin.x));
            b.AddRange(BitConverter.GetBytes(origin.y));
            b.AddRange(BitConverter.GetBytes(origin.z));
            foreach (short s in data) b.AddRange(BitConverter.GetBytes(s));
            return b.ToArray();
        }

        public static Stance Of(in Body b) => b.sliding ? Stance.Slide : b.OnWall ? Stance.Wall : b.grounded || b.OnRail ? Stance.Run : Stance.Air;

        /// Call it as often as you like: it only writes when it is time to.
        public void Write(in Body b, float time, float yaw)
        {
            if (Count == 0) origin = b.pos;
            if (time * Rate < Count) return;
            var d = b.pos - origin;
            data.Add((short)(d.x * 40f));
            data.Add((short)(d.y * 40f));
            data.Add((short)(d.z * 40f));
            data.Add((short)(yaw % 360f * 10f));
            data.Add((short)Of(b));
        }

        /// Where the run was; false when it is already over.
        public bool Read(float time, out V3 pos, out float yaw, out Stance pose)
        {
            float f = Math.Max(0f, time * Rate);
            int i = Math.Min((int)f, Count - 1), j = Math.Min(i + 1, Count - 1);
            float k = Math.Min(1f, f - i);
            V3 P(int n) => origin + new V3(data[n * 5], data[n * 5 + 1], data[n * 5 + 2]) * (1f / 40f);
            pos = P(i) + (P(j) - P(i)) * k;
            float a = data[i * 5 + 3] / 10f, turn = ((data[j * 5 + 3] / 10f - a) % 360f + 540f) % 360f - 180f;
            yaw = a + turn * k;
            pose = (Stance)data[i * 5 + 4];
            return time < Length;
        }
    }
}
