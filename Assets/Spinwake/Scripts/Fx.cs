using UnityEngine;

public static class Fx
{
    static ParticleSystem puff, splash, confetti, sparks, rush;
    static float rushed;

    static ParticleSystem Make(string name, Color a, Color b, float size, float speed, float life, float gravity, bool cubes)
    {
        var go = new GameObject(name);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.6f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravity;
        main.maxParticles = 400;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        if (cubes) main.startRotation3D = false;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.3f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size01 = ps.sizeOverLifetime;
        size01.enabled = true;
        size01.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        if (cubes)
        {
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }
        ps.Play();
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Resources.Load<Material>(cubes ? "FX/M_Confetti" : "FX/M_Soft");
        return ps;
    }

    static void Ensure()
    {
        if (puff) return;
        puff = Make("FX Puff", new Color(0.72f, 0.75f, 0.82f, 0.8f), new Color(0.85f, 0.87f, 0.92f, 0.5f), 0.45f, 2.2f, 0.5f, -0.05f, false);
        splash = Make("FX Splash", new Color(1f, 1f, 1f, 0.9f), new Color(0.82f, 0.86f, 0.93f, 0.8f), 0.9f, 7f, 1.4f, 0.3f, false);
        confetti = Make("FX Confetti", new Color(1f, 0.231f, 0.188f), new Color(0.07f, 0.76f, 0.91f), 0.22f, 12f, 3f, 0.6f, true);
        sparks = Make("FX Sparks", new Color(1f, 0.9f, 0.55f), new Color(1f, 0.55f, 0.1f), 0.09f, 5f, 0.35f, 1.4f, true);
        Stretch(sparks, 0.06f, 1.5f);
        rush = Make("FX Rush", Color.white, Color.white, 0.05f, 0f, 0.35f, 0f, false);
        Stretch(rush, 0.09f, 1f);
        var main = confetti.main;
        main.startColor = new ParticleSystem.MinMaxGradient(Palette()) { mode = ParticleSystemGradientMode.RandomColor };
        var shape = confetti.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 30f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
    }

    /// Draws each speck as a line along the way it flies.
    static void Stretch(ParticleSystem ps, float bySpeed, float length)
    {
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        (r.velocityScale, r.lengthScale) = (bySpeed, length);
    }

    static Gradient Palette()
    {
        var g = new Gradient();
        g.SetKeys(new[]
        {
            new GradientColorKey(new Color(1f, 0.231f, 0.188f), 0f), new GradientColorKey(new Color(1f, 0.702f, 0f), 0.33f),
            new GradientColorKey(new Color(0.07f, 0.76f, 0.91f), 0.66f), new GradientColorKey(new Color(0.106f, 0.118f, 0.165f), 1f)
        }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        g.mode = GradientMode.Fixed;
        return g;
    }

    static void Emit(ParticleSystem ps, Vector3 at, int count)
    {
        ps.transform.position = at;
        ps.Emit(count);
    }

    public static void Puff(Vector3 at, int count)
    {
        Ensure();
        Emit(puff, at, count);
    }

    public static void Splash(Vector3 at)
    {
        Ensure();
        Emit(splash, at, 60);
    }

    public static void Sparks(Vector3 at, Vector3 way, int count)
    {
        Ensure();
        sparks.transform.position = at;
        for (int i = 0; i < count; i++) sparks.Emit(new ParticleSystem.EmitParams { velocity = way * Random.Range(0.1f, 0.5f) + Random.insideUnitSphere * 2.5f + Vector3.up * 2f }, 1);
    }

    /// Lines of air past the eyes, more of them the faster it goes. how is from 0 to 1.
    public static void Rush(Transform eye, Vector3 way, float how, Color color)
    {
        Ensure();
        if (how <= 0f) { rushed = 0f; return; }
        color.a = 0.18f + 0.32f * how;
        for (rushed += how * 110f * Time.deltaTime; rushed >= 1f; rushed--)
        {
            // never in the middle, where somebody is looking for the next step
            var side = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, Random.value * 360f) * Vector3.up;
            rush.Emit(new ParticleSystem.EmitParams { position = eye.position + way * Random.Range(5f, 11f) + side * Random.Range(2.2f, 5f), velocity = way * -22f, startColor = color }, 1);
        }
    }

    public static void Confetti(Vector3 at)
    {
        Ensure();
        Emit(confetti, at, 160);
    }
}
