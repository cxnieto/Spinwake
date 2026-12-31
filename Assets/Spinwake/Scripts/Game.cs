using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Wake.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

public enum Mode { Trial, Cup, Daily, NoFalls, Built }

/// Runs a course from the countdown to the clock.
public class Game : MonoBehaviour
{
    enum State { Loading, Menu, Countdown, Running, Paused, Finishing, Results }

    [SerializeField] Catalog catalog;
    [SerializeField] Runner runner;
    [SerializeField] Orbit orbit;
    [SerializeField] WakeWall wake;
    [SerializeField, Tooltip("One of yours and five rivals")] Ghost[] ghosts;

    State state;
    Screens ui;
    World world;
    Track track, built;
    Tape tape;
    readonly List<float> splits = new();
    float clock, along, countdown;
    int falls, beeps, day;
    bool moving;

    public Catalog Catalog => catalog;
    public Mode Mode { get; private set; }
    public int Index { get; private set; }
    public Cup Cup { get; private set; }
    public string Line { get; private set; }
    public int Streak { get; private set; }
    public float Total { get; private set; }
    public Track Track => track;
    public Runner Runner => runner;
    public CourseCard Card => track.Card;
    public bool Chased => Mode == Mode.Trial && Card && Card.chase > 0f;
    public static int Today => System.DateTime.Now.Year * 10000 + System.DateTime.Now.Month * 100 + System.DateTime.Now.Day;

    /// Pressing Play with a world open brings the rest of the game along.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (!FindAnyObjectByType<Game>() && FindAnyObjectByType<World>()) SceneManager.LoadScene("Game", LoadSceneMode.Additive); }

    void Awake()
    {
        Time.timeScale = 1f;
        Sfx.Init();
        Sfx.Hush(false);
        Save.Sync = Save.Sync;
        Feats.Par = catalog.Pars();
        Feats.AllRings = catalog.Rings();
        if (!FindAnyObjectByType<EventSystem>()) new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Screens(this, new Ui("UI", 10));
        foreach (var g in ghosts) g.Stop();
        wake.gameObject.SetActive(false);
        runner.gameObject.SetActive(false);
    }

    IEnumerator Start()
    {
        SceneManager.SetActiveScene(gameObject.scene);
        world = FindAnyObjectByType<World>();
        if (world) world.Light(); else yield return Travel(Mathf.Min(Profile.Worlds - 1, Save.Me.Done / Profile.PerWorld));
        Menu();
    }

    IEnumerator Travel(int to)
    {
        state = State.Loading;
        ui.Veil(true);
        if (world) { var old = world.gameObject.scene; world = null; yield return SceneManager.UnloadSceneAsync(old); }
        yield return SceneManager.LoadSceneAsync(catalog.worlds[to].scene, LoadSceneMode.Additive);
        world = FindAnyObjectByType<World>();
        world.Light();
        ui.Veil(false);
    }

    // ---- choosing -----------------------------------------------------------------------------------

    public void Menu()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        Sfx.Hush(false);
        Sfx.Keep(false, false, 0f);
        Controls.Still();
        state = State.Menu;
        ui.Veil(false);
        Cup = null;
        runner.Free = false;
        runner.gameObject.SetActive(false);
        orbit.gameObject.SetActive(true);
        wake.gameObject.SetActive(false);
        foreach (var g in ghosts) g.Stop();
        Clear();
        track = world.Only(world.Card.courses[Index % Profile.PerWorld]);
        View();
        Pointer(true);
        Sfx.Song(catalog.menuSong);
        ui.Title();
    }

    void View()
    {
        orbit.center = Middle();
        orbit.radius = Mathf.Clamp(track.Course.length * 0.32f, 60f, 120f);
        world.Center(orbit.center);
    }

    Vector3 Middle() { var _ = track.Course; return track.Middle; }

    void Clear() { if (!built) return; Destroy(built.gameObject); built = null; }

    static void Pointer(bool on)
    {
        Cursor.lockState = on ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = on;
    }

    public void Trial(int course) { Mode = Mode.Trial; Go(course, null); }

    public void StartCup(int w, int level)
    {
        Mode = Mode.Cup;
        day = Today;
        Cup = new Cup(w, level);
        Go(w * Profile.PerWorld, null);
    }

    public void NextRace() => Go(Cup.world * Profile.PerWorld + Cup.race, null);

    public void NoFalls()
    {
        Mode = Mode.NoFalls;
        Streak = 0;
        Total = 0f;
        Go(0, null);
    }

    /// The day is the one it started on, also when midnight goes by before the finish.
    public void Daily() { Mode = Mode.Daily; day = Today; Go(day % Profile.Worlds * Profile.PerWorld, Wake.Core.Today.Line(day)); }
    public void Try(string line, int w) { Mode = Mode.Built; Go(w * Profile.PerWorld, line); }

    public void Again()
    {
        if (Mode == Mode.NoFalls) NoFalls();
        else if (Mode == Mode.Cup && state == State.Results) StartCup(Cup.world, Cup.level);
        else Begin();
    }

    public void Next() => Trial((Index + 1) % Profile.Courses);

    void Go(int course, string line)
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        Index = course;
        Line = line;
        StartCoroutine(Load());

        IEnumerator Load()
        {
            if (!world || world.Card != catalog.worlds[course / Profile.PerWorld]) yield return Travel(course / Profile.PerWorld);
            Clear();
            if (line == null) track = world.Only(catalog.Course(course));
            else
            {
                world.Only(null);
                track = built = Track.Raise(Weave.Make(line), catalog.kit, world.transform, null, null, world.Card.pillars);
                foreach (var r in built.GetComponentsInChildren<Renderer>(true)) if (r.sharedMaterial == catalog.worlds[0].palette) r.sharedMaterial = world.Card.palette;
            }
            world.Center(Middle());
            Begin();
        }
    }

    // ---- running ------------------------------------------------------------------------------------

    void Begin()
    {
        Time.timeScale = 1f;
        Sfx.Hush(false);
        orbit.gameObject.SetActive(false);
        runner.gameObject.SetActive(true);
        runner.Enter(track);
        runner.Air = world.Card.fog.grayscale > 0.5f ? Ui.Ink : Color.white;
        runner.Free = false;
        runner.Place(0, 0f, 0);
        tape = new Tape();
        splits.Clear();
        clock = along = 0f;
        falls = 0;
        countdown = 3f;
        beeps = 4;
        moving = false;
        state = State.Countdown;
        if (Chased) wake.Begin(); else wake.gameObject.SetActive(false);
        Rivals();
        Pointer(false);
        Sfx.Song(Chased ? catalog.chaseSong : world.Card.song);
        ui.StartHud();
        Show();
    }

    static readonly Color[] colors = { new(0.07f, 0.76f, 0.91f, 0.45f), new(1f, 0.231f, 0.188f, 0.45f), new(1f, 0.702f, 0f, 0.45f), new(0.11f, 0.75f, 0.43f, 0.45f), new(0.62f, 0.4f, 1f, 0.45f), new(0.9f, 0.9f, 1f, 0.45f) };

    void Rivals()
    {
        foreach (var g in ghosts) g.Stop();
        if (Mode == Mode.Cup)
        {
            // the same dice the score uses, so each rival runs the time it is going to be given
            var peek = new Cup(Cup.world, Cup.level) { race = Cup.race };
            peek.Score(0f, Card.par, Seed);
            for (int i = 1; i < 6; i++) ghosts[i].Play(new Tape(Card.ghost.bytes), peek.last[i] / Card.par, colors[i], Wake.Core.Cup.Rivals[i - 1]);
            return;
        }
        if (Mode != Mode.Trial || Save.Ghost == 0) return;
        var mine = Save.LoadGhost(Index);
        if (Save.Ghost == 1) { if (mine != null) ghosts[0].Play(new Tape(mine), 1f, colors[0], L.T("Your best")); }
        else ghosts[0].Play(new Tape(Card.ghost.bytes), Save.Ghost == 2 ? 1.35f : 1.12f, colors[Save.Ghost == 2 ? 2 : 0], L.T(Save.Ghost == 2 ? "Gold" : "Wake"));
    }

    uint Seed => (uint)(day + Cup.world * 13 + Cup.level * 131);

    void Update()
    {
        float dt = Time.deltaTime;
        ui.Tick(Time.unscaledDeltaTime);
        Controls.Rest(Time.unscaledDeltaTime);
        switch (state)
        {
            case State.Menu:
                track.Show(default, Time.time);
                if (Controls.Leave) ui.OnBack?.Invoke();
                break;
            case State.Finishing: runner.Advance(dt); break;
            case State.Results:
                if (Controls.Leave) ui.OnBack?.Invoke();
                else if (Controls.Again && Mode is Mode.Trial or Mode.Daily or Mode.Built) Begin();
                break;
            case State.Paused: if (Controls.Pause) ui.OnBack?.Invoke(); break;
            case State.Countdown:
                countdown -= dt;
                int n = Mathf.CeilToInt(countdown);
                if (n != beeps && n > 0) Sfx.Beep();
                beeps = n;
                ui.Count(n > 0 ? n.ToString() : L.T("GO"));
                track.Show(runner.Body, -Mathf.Max(0f, countdown));
                foreach (var g in ghosts) g.Show(0f, runner.Eye);
                if (Controls.Pause) { Pause(); break; }
                if (countdown > 0f) break;
                Sfx.Go();
                runner.Free = moving = true;
                state = State.Running;
                break;
            case State.Running: Run(dt); break;
        }
    }

    void Run(float dt)
    {
        if (Controls.Pause) { Pause(); return; }
        if (Controls.Again && Mode is Mode.Trial or Mode.Daily or Mode.Built) { Begin(); return; }
        runner.Advance(dt);
        ref var b = ref runner.Body;
        clock = b.time;
        Save.Me.metres += runner.Speed * dt;
        Save.Me.seconds += dt;
        tape.Write(b, clock, runner.Yaw);
        along = Mathf.Max(along, track.Course.Along(b.pos, along));
        var news = runner.News;
        if (news.HasFlag(Happened.Ring)) { Sfx.Ring(); Fx.Puff(b.pos.U() + Vector3.up, 20); ui.Toast(L.F("HIDDEN RING {0}/{1}", Profile.Bits(b.rings), track.Course.rings), Ui.Gold); }
        if (news.HasFlag(Happened.Check))
        {
            Split();
            Sfx.Check();
            ui.Toast(L.F("CHECKPOINT {0}/{1}", b.check, track.Course.spawns.Count - 1), Ui.Cyan);
        }
        if (news.HasFlag(Happened.Finish)) { Finish(true); return; }
        if (b.pos.y < track.Course.Low(b.check) || Controls.Back && Mode != Mode.NoFalls) { if (!Fall()) return; }
        if (Chased && wake.Tick(track.Course, Card.chase, clock, along)) { Save.Me.caught++; Sfx.Caught(); Finish(false); return; }
        Show();
    }

    void Show()
    {
        track.Show(runner.Body, moving ? clock : -countdown);
        foreach (var g in ghosts) g.Show(clock, runner.Eye);
        ui.Hud(clock, runner, Chased ? along - wake.At : -1f);
    }

    float Old(int i) => Mode == Mode.Trial && Save.Me.best[Index] > 0f ? Save.Me.splits[Index * 10 + i] : 0f;

    void Split()
    {
        int i = splits.Count;
        splits.Add(clock);
        ui.Split(clock, i < 10 ? Old(i) : 0f);
    }

    bool Fall()
    {
        ref var b = ref runner.Body;
        falls++;
        Save.Me.falls++;
        Fx.Splash(b.pos.U());
        Sfx.Splash();
        Controls.Rumble(0.5f, 0.2f, 0.2f);
        if (Mode == Mode.NoFalls) { Finish(false); return false; }
        runner.Place(b.check, b.time, b.rings);
        along = track.Course.Along(runner.Body.pos, 0f, 1e6f);
        if (Chased) wake.Yield(clock, Card.chase, along);
        Fx.Puff(runner.Body.pos.U(), 16);
        ui.Flash();
        return true;
    }

    public void Pause()
    {
        Time.timeScale = 0f;
        state = State.Paused;
        Controls.Still();
        Sfx.Hush(true);
        Pointer(true);
        ui.Pause();
    }

    public void Resume()
    {
        Time.timeScale = 1f;
        state = moving ? State.Running : State.Countdown;
        Sfx.Hush(false);
        Pointer(false);
        ui.Close();
    }

    // ---- the end ------------------------------------------------------------------------------------

    void Finish(bool made)
    {
        var me = Save.Me;
        state = State.Finishing;
        runner.Free = false;
        runner.Advance(0f);
        me.runs++;
        var r = new Screens.Result { made = made, time = clock, falls = falls, rings = runner.Body.rings, splits = splits, reached = runner.Body.check };
        if (made)
        {
            Split();
            me.finishes++;
            if (falls == 0) me.clean++;
            // to both sides of the way out, never in the face of whoever arrives
            var on = Quaternion.Euler(0f, runner.Yaw, 0f);
            foreach (float side in new[] { -3.5f, 3.5f }) Fx.Confetti(runner.Body.pos.U() + on * new Vector3(side, 0.2f, 7f));
            Sfx.Finish();
        }
        switch (Mode)
        {
            case Mode.Trial:
                r.before = me.best[Index];
                r.old = Enumerable.Range(0, 10).Select(i => me.best[Index] > 0f ? me.splits[Index * 10 + i] : 0f).ToArray();
                if (!made) { me.rings[Index] |= r.rings; break; }
                if (Chased) me.escapes++;
                r.record = me.Keep(Index, clock, r.rings, splits);
                if (r.record) Save.KeepGhost(Index, tape.Bytes());
                break;
            case Mode.Cup:
                r.order = Cup.Score(clock, Card.par, Seed);
                if (!Cup.Over) break;
                int place = System.Array.IndexOf(Cup.Table(), 0);
                me.cups[Cup.world] = Mathf.Max(me.cups[Cup.world], place > 2 ? 0 : 3 - place);
                break;
            case Mode.Daily:
                if (!made) break;
                if (me.dailyDay != day) { me.dailyDay = day; me.dailyBest = 0f; me.dailies++; }
                r.before = me.dailyBest;
                r.record = me.dailyBest <= 0f || clock < me.dailyBest;
                if (r.record) me.dailyBest = clock;
                break;
            case Mode.NoFalls:
                if (!made) break;
                Streak++;
                Total += clock;
                r.record = Streak > me.flawless;
                me.flawless = Mathf.Max(me.flawless, Streak);
                break;
            case Mode.Built: if (made) me.built++; break;
        }
        r.feats = Feats.Check(me).ToArray();
        Save.Write();
        if (Mode == Mode.NoFalls && made && Index + 1 < Profile.Courses && r.feats.Length == 0) { StartCoroutine(Onward()); return; }
        StartCoroutine(Close());

        // the last step hangs in the air for a moment before the numbers come
        IEnumerator Close()
        {
            Time.timeScale = made ? 0.3f : 0.5f;
            yield return new WaitForSecondsRealtime(0.55f);
            Time.timeScale = 1f;
            state = State.Results;
            Pointer(true);
            ui.Results(r);
        }

        IEnumerator Onward()
        {
            ui.Toast(L.F("{0} IN A ROW", Streak), Ui.Gold);
            yield return new WaitForSeconds(1.2f);
            Go(Index + 1, null);
        }
    }

    public void Onwards() => Go(Index + 1, null);

    public void Quit()
    {
        Save.Write();
        Controls.Still();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

#if UNITY_EDITOR
    // ---- shortcuts for testing ------------------------------------------------------------------------

    public void TestCourse(int i) => Trial(i);
    public void TestPage(string p) => ui.Test(p);
    public void TestSkip() { ref var b = ref runner.Body; if (b.check + 1 < track.Course.spawns.Count) runner.Place(b.check + 1, b.time, b.rings); else runner.Body.pos = (track.End + Vector3.up).V(); }
    public void TestStars(float over) { for (int i = 0; i < Profile.Courses; i++) { Save.Me.best[i] = catalog.Course(i).par * over; Save.Me.rings[i] = 1; } }
    public void TestPhoto(bool on) => ui.Photo(on);
    public string TestState() => $"{state} {Mode} {Index} clock {clock:0.0} along {along:0} of {(track ? track.Course.length : 0):0} check {runner.Body.check} falls {falls} at {runner.Body.pos.x:0.0},{runner.Body.pos.y:0.0},{runner.Body.pos.z:0.0}";
#endif
}
