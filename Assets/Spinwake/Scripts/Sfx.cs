using UnityEngine;

public static class Sfx
{
    const int Rate = 44100;
    static AudioSource source, music, loop;
    static readonly AudioSource[] voices = new AudioSource[8];
    static int voice;
    static float quiet = 1f, loopUp;
    static AudioClip jump, land, bounce, hit, splash, check, beep, go, finish, click, slide, rail, hook, boost, crumble, step, ring, caught, grind, scrape;
    public static float Volume
    {
        get => PlayerPrefs.GetFloat("Spinwake.Volume", 0.8f);
        set { PlayerPrefs.SetFloat("Spinwake.Volume", value); foreach (var v in voices) v.volume = value; }
    }

    public static float Music
    {
        get => PlayerPrefs.GetFloat("Spinwake.Music", 0.6f);
        set { PlayerPrefs.SetFloat("Spinwake.Music", value); music.volume = value * 0.6f * quiet; }
    }

    static float Tone(float t, float f) => Mathf.Sin(t * Mathf.PI * 2f * f);

    static void Ensure()
    {
        if (source) return;
        var holder = new GameObject("Sfx");
        Object.DontDestroyOnLoad(holder);
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = holder.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].volume = Volume;
        }
        source = voices[0];
        loop = holder.AddComponent<AudioSource>();
        loop.loop = true;
        loop.playOnAwake = false;
        loop.volume = 0f;
        music = holder.AddComponent<AudioSource>();
        music.loop = true;
        music.volume = Music * 0.6f;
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
        slide = Make(0.45f, (t, k) => Noise() * Mathf.Sin(k * Mathf.PI) * (0.5f + 0.5f * Tone(t, 31f)) * 0.14f);
        rail = Make(0.5f, (t, k) => (Tone(t, 1240f + 60f * Tone(t, 37f)) * 0.4f + Noise() * 0.5f) * Mathf.Exp(-k * 3f) * 0.16f);
        hook = Make(0.22f, (t, k) => Tone(t, Mathf.Lerp(420f, 1500f, k)) * (1f - k) * 0.2f);
        boost = Make(0.6f, (t, k) => (Tone(t, Mathf.Lerp(140f, 620f, k)) + Noise() * 0.4f) * (1f - k) * 0.24f);
        crumble = Make(0.4f, (t, k) => Noise() * Mathf.Exp(-k * 5f) * (Tone(t, 23f) > 0f ? 1f : 0.3f) * 0.24f);
        step = Make(0.07f, (t, k) => (Tone(t, 150f) * 0.6f + Noise() * 0.4f) * (1f - k) * (1f - k) * 0.09f);
        ring = Make(0.8f, (t, k) => (Tone(t, 1046.5f) + Tone(t, k < 0.2f ? 1318.5f : 1568f) + 0.4f * Tone(t, 3136f)) * Mathf.Exp(-k * 5f) * 0.14f);
        caught = Make(1.1f, (t, k) => (Tone(t, Mathf.Lerp(130f, 38f, k)) + Noise() * 0.35f) * Mathf.Exp(-k * 2.5f) * 0.4f);
        // whole numbers of turns in one second, so the end meets the start
        float soft = 0f;
        grind = Make(1f, (t, k) => ((soft += (Noise() - soft) * 0.35f) * 0.7f + Tone(t, 880f) * (0.5f + 0.5f * Tone(t, 26f)) * 0.16f + Tone(t, 1320f) * 0.06f) * 0.3f);
        scrape = Make(1f, (t, k) => (soft += (Noise() - soft) * 0.12f) * (0.75f + 0.25f * Tone(t, 9f)) * 0.6f);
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
        // a voice each, because changing the pitch of a source bends what it is still playing
        source = voices[voice = (voice + 1) % voices.Length];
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
    public static void Slide() { Ensure(); Play(slide, 0.08f); }
    public static void Rail() { Ensure(); Play(rail, 0.05f); }
    public static void Hook() { Ensure(); Play(hook, 0.05f); }
    public static void Boost() { Ensure(); Play(boost); }
    public static void Crumble() { Ensure(); Play(crumble, 0.1f); }
    public static void Step() { Ensure(); Play(step, 0.2f); }
    public static void Ring() { Ensure(); Play(ring); }
    public static void Caught() { Ensure(); Play(caught); }

    /// What keeps sounding while somebody grinds or slides. The faster, the higher.
    public static void Keep(bool rail, bool slide, float speed)
    {
        var clip = rail ? grind : slide ? scrape : null;
        if (clip && loop.clip != clip) { loop.clip = clip; loop.Play(); }
        loopUp = Mathf.MoveTowards(loopUp, clip ? 1f : 0f, Time.deltaTime * 9f);
        loop.volume = loopUp * Volume * 0.5f;
        if (clip) loop.pitch = 0.75f + speed * 0.03f;
        if (loopUp <= 0f && loop.isPlaying) { loop.Stop(); loop.clip = null; }
    }

    /// The music steps back while the game is stopped.
    public static void Hush(bool on)
    {
        quiet = on ? 0.35f : 1f;
        music.volume = Music * 0.6f * quiet;
        if (on) loop.Pause(); else loop.UnPause();
    }

    public static void Song(AudioClip clip)
    {
        Ensure();
        if (music.clip == clip && music.isPlaying) return;
        music.clip = clip;
        music.Play();
    }
}
