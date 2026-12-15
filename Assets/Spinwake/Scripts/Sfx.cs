using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source;
    static AudioClip jump, land, bounce, hit, splash, check, beep, go, finish, click;
    static float volume = 1f;

    public static float Volume
    {
        get => volume;
        set
        {
            volume = Mathf.Clamp01(value);
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("Spinwake.Volume", volume);
        }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        source = holder.AddComponent<AudioSource>();
        source.playOnAwake = false;
        volume = PlayerPrefs.GetFloat("Spinwake.Volume", 0.8f);
        AudioListener.volume = volume;
        var rng = new System.Random(11);
        float Noise() => (float)rng.NextDouble() * 2f - 1f;

        jump = Make(0.18f, (t, k) => Tone(t, Mathf.Lerp(260f, 520f, k)) * (1f - k) * 0.25f);
        land = Make(0.16f, (t, k) => (Noise() * 0.5f + Tone(t, 90f)) * Mathf.Exp(-k * 9f) * 0.35f);
        bounce = Make(0.42f, (t, k) => Tone(t, Mathf.Lerp(180f, 720f, Mathf.Sqrt(k)) + 14f * Tone(t, 9f)) * (1f - k) * 0.3f);
        hit = Make(0.35f, (t, k) => (Tone(t, Mathf.Lerp(160f, 60f, k)) * 0.8f + Noise() * Mathf.Exp(-k * 20f) * 0.5f) * Mathf.Exp(-k * 6f) * 0.5f);
        splash = Make(0.8f, (t, k) => Noise() * Mathf.Exp(-k * 4f) * (0.6f - 0.4f * Tone(t, 7f)) * 0.3f);
        check = Make(0.5f, (t, k) => (Tone(t, k < 0.3f ? 659.3f : 987.8f) + 0.25f * Tone(t, k < 0.3f ? 1318.5f : 1975.5f)) * Mathf.Exp(-k * 4f) * 0.22f);
        beep = Make(0.2f, (t, k) => Tone(t, 587.3f) * (1f - k) * 0.25f);
        go = Make(0.5f, (t, k) => (Tone(t, 1174.7f) + 0.4f * Tone(t, 880f)) * (1f - k) * 0.22f);
        finish = Make(1.4f, (t, k) =>
        {
            float[] notes = { 523.3f, 659.3f, 784f, 1046.5f };
            int i = Mathf.Min(3, (int)(k * 6f));
            float local = k * 6f - i;
            float env = i == 3 ? Mathf.Exp(-(k - 0.5f) * 4f) : Mathf.Exp(-local * 3f);
            return (Tone(t, notes[i]) + 0.3f * Tone(t, notes[i] * 2f)) * env * 0.22f;
        });
        click = Make(0.05f, (t, k) => Tone(t, 1400f) * (1f - k) * 0.15f);
    }

    static AudioClip Make(float seconds, System.Func<float, float, float> f)
    {
        int n = Mathf.CeilToInt(seconds * Rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = f(i / (float)Rate, i / (float)n);
        var clip = AudioClip.Create("sfx", n, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static void Play(AudioClip clip, float jitter = 0f)
    {
        source.pitch = 1f + Random.Range(-jitter, jitter);
        source.PlayOneShot(clip);
    }

    public static void Init() => Ensure();
    public static void Jump() { Ensure(); Play(jump, 0.06f); }
    public static void Land() { Ensure(); Play(land, 0.1f); }
    public static void Bounce() { Ensure(); Play(bounce, 0.05f); }
    public static void Hit() { Ensure(); Play(hit, 0.08f); }
    public static void Splash() { Ensure(); Play(splash, 0.1f); }
    public static void Check() { Ensure(); Play(check); }
    public static void Beep() { Ensure(); Play(beep); }
    public static void Go() { Ensure(); Play(go); }
    public static void Finish() { Ensure(); Play(finish); }
    public static void Click() { Ensure(); Play(click); }
}
