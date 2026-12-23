using System;

namespace Wake.Core
{
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static V3 Up => new V3(0f, 1f, 0f);
        public static V3 operator +(V3 a, V3 b) => new V3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static V3 operator -(V3 a, V3 b) => new V3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static V3 operator *(V3 a, float k) => new V3(a.x * k, a.y * k, a.z * k);
        public float Dot(V3 b) => x * b.x + y * b.y + z * b.z;
        public float Length => (float)Math.Sqrt(x * x + y * y + z * z);
        public float Flat => (float)Math.Sqrt(x * x + z * z);
        public V3 Level => new V3(x, 0f, z);
        public V3 Unit { get { float l = Length; return l < 1e-5f ? default : this * (1f / l); } }
        /// Heading in degrees, 0 looks along +z and 90 along +x, the same as Unity.
        public static V3 Ahead(float yaw) { double a = yaw * Math.PI / 180; return new V3((float)Math.Sin(a), 0f, (float)Math.Cos(a)); }
        public float Yaw => (float)(Math.Atan2(x, z) * 180 / Math.PI);
        /// Turned around the vertical axis.
        public V3 Turn(float yaw) { double a = yaw * Math.PI / 180; float s = (float)Math.Sin(a), c = (float)Math.Cos(a); return new V3(x * c + z * s, y, -x * s + z * c); }
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static float Toward(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
        public static V3 Toward(V3 a, V3 b, float d) { var v = b - a; float l = v.Length; return l <= d || l < 1e-6f ? b : a + v * (d / l); }
    }
}
