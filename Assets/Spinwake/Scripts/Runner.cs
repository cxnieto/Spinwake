using Wake.Core;
using UnityEngine;

/// The eyes of whoever runs: feeds the keys to the rules a fixed number of times per second and shows what comes out.
public class Runner : MonoBehaviour
{
    [SerializeField] Camera eye;
    [SerializeField, Tooltip("From the hand to the hook")] LineRenderer rope;
    [SerializeField] AudioSource wind;

    Track track;
    Wake.Core.Physics rules;
    Body body, before;
    float left, yaw, pitch, height = 1.6f, tilt, bob, kick, steps;
    bool jump;

    public ref Body Body => ref body;
    public Vector3 Eye => eye.transform.position;
    public float Yaw => yaw;
    public float Speed => new Vector2(body.vel.x, body.vel.z).magnitude;
    public Happened News { get; private set; }
    public bool Free { get; set; }
    public int Aim { get; private set; } = -1;
    public Vector3 AimAt => rules[Aim].pos.U();
#if UNITY_EDITOR
    /// The bot of the tests at the wheel.
    public System.Func<Body, Keys> Auto { get; set; }
#endif

    public void Enter(Track t)
    {
        track = t;
        rules = new Wake.Core.Physics(t.Course);
        enabled = true;
    }

    public void Place(int check, float time, int rings)
    {
        body = before = rules.Start(check, time, rings);
        yaw = track.Course.yaws[check];
        pitch = 0f;
        left = 0f;
        jump = false;
        height = 1.6f;
        Aim = -1;
        rope.enabled = false;
        News = Happened.None;
        LateUpdate();
    }

    public void Advance(float dt)
    {
        News = Happened.None;
        if (Free)
        {
            var look = Controls.Look(dt);
            yaw = Mathf.Repeat(yaw + look.x, 360f);
            pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            jump |= Controls.Jump;
        }
        var keys = Free ? Controls.Read(yaw) : new Keys { yaw = yaw };
        left += dt;
        while (left >= Wake.Core.Physics.Step)
        {
            left -= Wake.Core.Physics.Step;
            before = body;
            if (body.OnRail && !before.OnRail) yaw = body.vel.Yaw;
            keys.jump = jump;
#if UNITY_EDITOR
            if (Auto != null) { keys = Auto(body); if (keys.move.Length > 0.1f) yaw = Mathf.LerpAngle(yaw, keys.yaw, 0.08f); }
#endif
            jump = false;
            News |= rules.Tick(ref body, keys);
        }
        Aim = body.Hooked ? body.hook : Free ? rules.BestHook(body, yaw) : -1;
        Sounds();
    }

    void Sounds()
    {
        var at = body.pos.U();
        var me = Save.Me;
        if (News.HasFlag(Happened.Jump)) { Sfx.Jump(); me.jumps++; }
        if (News.HasFlag(Happened.Land)) { Sfx.Land(); Fx.Puff(at, 10); kick = 0.14f; }
        if (News.HasFlag(Happened.Bounce)) { Sfx.Bounce(); Fx.Puff(at, 14); me.bounces++; }
        if (News.HasFlag(Happened.Hit)) { Sfx.Hit(); kick = 0.3f; me.hits++; }
        if (News.HasFlag(Happened.Wall)) { Sfx.Land(); me.walls++; }
        if (News.HasFlag(Happened.Slide)) { Sfx.Slide(); me.slides++; }
        if (News.HasFlag(Happened.Rail)) { Sfx.Rail(); me.rails++; }
        if (News.HasFlag(Happened.Hook)) { Sfx.Hook(); me.hooks++; }
        if (News.HasFlag(Happened.Boost)) Sfx.Boost();
        if (News.HasFlag(Happened.Crumble)) { Sfx.Crumble(); Fx.Puff(at, 6); }
        float v = Speed;
        wind.volume = Mathf.Lerp(wind.volume, Free ? Mathf.Clamp01((v - 6f) / 12f) * 0.35f * Sfx.Volume : 0f, Time.deltaTime * 5f);
        wind.pitch = 0.8f + v * 0.03f;
        if (body.grounded && !body.sliding && v > 2f && (steps += v * Time.deltaTime) > 2.4f) { steps = 0f; Sfx.Step(); }
    }

    void LateUpdate()
    {
        if (rules == null) return;
        float dt = Time.deltaTime, k = left / Wake.Core.Physics.Step, v = Speed;
        var at = Vector3.Lerp(before.pos.U(), body.pos.U(), k);
        height = Mathf.Lerp(height, body.sliding ? 0.65f : 1.6f, 1f - Mathf.Exp(-dt * 14f));
        float lean = 0f;
        if (body.OnWall)
        {
            var side = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            var wall = rules[body.wall].pos.U() - at;
            var across = Quaternion.Euler(0f, rules[body.wall].yaw, 0f) * Vector3.right;
            float s = Mathf.Sign(Vector3.Dot(wall, across));
            lean = Vector3.Dot(across * s, side) > 0f ? 11f : -11f;
        }
        if (body.sliding) lean = 4f;
        bool sway = Save.Sway;
        tilt = Mathf.Lerp(tilt, sway ? lean : 0f, 1f - Mathf.Exp(-dt * 10f));
        bob = body.grounded && !body.sliding ? bob + v * dt * 1.8f : Mathf.Lerp(bob, 0f, dt * 4f);
        kick = Mathf.MoveTowards(kick, 0f, dt * 1.2f);
        float up = height + (sway ? Mathf.Sin(bob) * 0.04f * Mathf.Clamp01(v / 7f) - kick * 0.8f : 0f);
        eye.transform.SetPositionAndRotation(at + Vector3.up * up, Quaternion.Euler(pitch, yaw, tilt));
        float view = Save.View;
        eye.fieldOfView = Mathf.Lerp(eye.fieldOfView, view + (sway ? Mathf.Clamp((v - 9f) / 9f, 0f, 1f) * 14f : 0f), 1f - Mathf.Exp(-dt * 6f));
        rope.enabled = body.Hooked;
        if (!body.Hooked) return;
        rope.SetPosition(0, eye.transform.TransformPoint(new Vector3(0.35f, -0.35f, 0.7f)));
        rope.SetPosition(1, rules[body.hook].pos.U());
    }
}
