using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class CourseGame : MonoBehaviour
{
    enum State { Menu, Countdown, Running, Paused, Finished }

    const string Key = "Spinwake.v2.";
    const int RouteCount = 3;

    public static CourseGame Instance { get; private set; }

    public Runner runner;
    public Transform[] spawns;
    public Camera menuCamera;
    public Transform finishFx;
    public float goldTime = 50f, silverTime = 75f, fallY = -3f;

    static readonly float[] Sensitivities = { 0.05f, 0.07f, 0.09f, 0.12f, 0.16f };

    State state;
    int checkpoint, checkpointsTotal, falls, routes, bestRoutes;
    float time, countdown, best, toastTimer, countPop, deltaTimer;
    float[] splits, bestSplits;
    Ui ui;
    RectTransform menu, hud, pause, results, splitRows;
    int shownCheckpoint = -1;
    Text timer, toast, count, cpLabel, splitLabel, deltaLabel, menuBest, resultTime, resultNote, resultRoutes, sensitivityLabel, volumeLabel;
    Image menuMedal, resultMedal;
    Image[] menuRoutes, hudRoutes, resultRouteIcons;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Sfx.Init();
        foreach (var cp in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            if (!cp.finish) checkpointsTotal++;
        splits = new float[checkpointsTotal + 1];
        bestSplits = new float[checkpointsTotal + 1];
        best = PlayerPrefs.GetFloat(Key + "Best", 0f);
        bestRoutes = PlayerPrefs.GetInt(Key + "Routes", 0);
        for (int i = 0; i < bestSplits.Length; i++) bestSplits[i] = PlayerPrefs.GetFloat(Key + "Split" + i, 0f);
        BuildUi();
        ShowMenu();
    }

    Image[] Diamonds(Transform parent, Vector2 anchor, Vector2 position, float size)
    {
        var icons = new Image[RouteCount];
        for (int i = 0; i < RouteCount; i++)
            icons[i] = ui.Image(parent, "route_off", anchor, position + new Vector2(i * size * 1.2f, 0f), Vector2.one * size);
        return icons;
    }

    void HudRoutes(int mask)
    {
        SetDiamonds(hudRoutes, 7);
        for (int i = 0; i < hudRoutes.Length; i++) hudRoutes[i].color = (mask & 1 << i) != 0 ? Color.white : new Color(1f, 1f, 1f, 0.35f);
    }

    static void SetDiamonds(Image[] icons, int mask)
    {
        for (int i = 0; i < icons.Length; i++) icons[i].sprite = Ui.Sprite((mask & (1 << i)) != 0 ? "route_on" : "route_off");
    }

    RectTransform Card(Transform parent, Vector2 anchor, Vector2 position, Vector2 size) =>
        ui.Image(parent, "card", anchor, position, size).rectTransform;

    void Dim(Transform parent)
    {
        var dim = ui.Image(parent, "white", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f), Ui.Dim);
        dim.rectTransform.SetAsFirstSibling();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);
        var top = new Vector2(0.5f, 1f);
        var topLeft = new Vector2(0f, 1f);

        menu = ui.Group(ui.Root);
        ui.Image(menu, "logo", topLeft, new Vector2(110f, -110f), new Vector2(900f, 151f));
        ui.Tag(menu, "WHITE COURSE  ·  TIME TRIAL", topLeft, new Vector2(130f, -282f));
        var card = Card(menu, topLeft, new Vector2(120f, -350f), new Vector2(560f, 600f));
        var play = ui.MakeButton(card, "RUN", top, new Vector2(0f, -44f), StartRun);
        sensitivityLabel = ui.MakeButton(card, "", top, new Vector2(0f, -148f), CycleSensitivity).GetComponentInChildren<Text>();
        volumeLabel = ui.MakeButton(card, "", top, new Vector2(0f, -252f), CycleVolume).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", top, new Vector2(0f, -356f), Quit);
        ui.Label(card, "BEST", 28, topLeft, new Vector2(42f, -466f), Ui.Ink, ui.Condensed, TextAnchor.UpperLeft, 200f).rectTransform.pivot = topLeft;
        menuBest = ui.Label(card, "", 58, topLeft, new Vector2(40f, -496f), Ui.Ink, ui.Title, TextAnchor.UpperLeft, 260f);
        menuBest.rectTransform.pivot = topLeft;
        menuMedal = ui.Image(card, "medal_gold", topLeft, new Vector2(232f, -486f), new Vector2(72f, 72f));
        menuRoutes = Diamonds(card, topLeft, new Vector2(330f, -500f), 44f);
        ui.Label(menu, "WASD move    MOUSE look    SPACE jump    SHIFT sprint    ESC pause    gamepad works too", 24,
            new Vector2(0f, 0f), new Vector2(120f, 40f), Ui.Ink, ui.Body, TextAnchor.LowerLeft).rectTransform.pivot = Vector2.zero;
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        timer = ui.Label(hud, "0:00.00", 120, top, new Vector2(0f, -18f), Ui.Ink, ui.Title);
        timer.rectTransform.pivot = top;
        ui.Outline(timer, new Color(1f, 1f, 1f, 0.6f), 2f);
        ui.Image(hud, "white", top, new Vector2(0f, -176f), new Vector2(200f, 12f), Ui.Red);
        var cpTag = ui.Image(hud, "tag", topLeft, new Vector2(60f, -50f), new Vector2(150f, 40f)).rectTransform;
        cpLabel = ui.Label(cpTag, "", 26, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), Ui.Paper, ui.Condensed, TextAnchor.MiddleCenter, 150f);
        splitLabel = ui.Outline(ui.Label(hud, "", 34, topLeft, new Vector2(60f, -100f), Ui.Paper, ui.Condensed, TextAnchor.UpperLeft, 500f), Ui.Ink, 2f);
        splitLabel.rectTransform.pivot = topLeft;
        deltaLabel = ui.Outline(ui.Label(hud, "", 54, topLeft, new Vector2(58f, -138f), Ui.Green, ui.Title, TextAnchor.UpperLeft, 500f), Ui.Ink, 2f);
        deltaLabel.rectTransform.pivot = topLeft;
        hudRoutes = Diamonds(hud, new Vector2(1f, 1f), new Vector2(-170f, -76f), 40f);
        ui.Outline(ui.Label(hud, "ROUTES", 26, new Vector2(1f, 1f), new Vector2(-122f, -116f), Ui.Paper, ui.Condensed, TextAnchor.MiddleCenter, 200f), Ui.Ink, 2f);
        toast = ui.Outline(ui.Label(hud, "", 64, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), Ui.Gold, ui.Title), Ui.Ink, 3f);
        count = ui.Outline(ui.Label(hud, "", 260, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), Ui.Ink, ui.Title), Ui.Paper, 4f);
        ui.Image(hud, "white", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), Ui.Ink);
        ui.Image(hud, "white", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f), Ui.Paper);
        ui.Label(hud, "R  back to checkpoint", 24, Vector2.zero, new Vector2(60f, 40f), Ui.Ink, ui.Body, TextAnchor.LowerLeft).rectTransform.pivot = Vector2.zero;

        pause = ui.Group(ui.Root);
        Dim(pause);
        var pc = Card(pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 560f));
        ui.Label(pc, "PAUSED", 100, top, new Vector2(0f, -100f), Ui.Ink, ui.Title);
        var resume = ui.MakeButton(pc, "RESUME", top, new Vector2(0f, -200f), Resume, 440f);
        ui.MakeButton(pc, "RESTART", top, new Vector2(0f, -304f), StartRun, 440f);
        ui.MakeButton(pc, "MENU", top, new Vector2(0f, -408f), ShowMenu, 440f);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        results = ui.Group(ui.Root);
        Dim(results);
        var rc = Card(results, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 940f));
        ui.Tag(rc, "FINISH", topLeft, new Vector2(40f, -40f)).pivot = topLeft;
        resultTime = ui.Label(rc, "", 150, top, new Vector2(0f, -84f), Ui.Ink, ui.Title);
        resultMedal = ui.Image(rc, "medal_gold", top, new Vector2(0f, -284f), new Vector2(120f, 120f));
        resultNote = ui.Label(rc, "", 38, top, new Vector2(0f, -418f), Ui.Red, ui.Condensed);
        splitRows = ui.Group(rc);
        resultRouteIcons = Diamonds(rc, topLeft, new Vector2(80f, -742f), 40f);
        resultRoutes = ui.Label(rc, "", 30, topLeft, new Vector2(240f, -762f), Ui.Ink, ui.Condensed, TextAnchor.MiddleLeft, 500f);
        resultRoutes.rectTransform.pivot = new Vector2(0f, 0.5f);
        var retry = ui.MakeButton(rc, "RETRY", new Vector2(0.5f, 0f), new Vector2(-185f, 50f), StartRun, 340f);
        ui.MakeButton(rc, "MENU", new Vector2(0.5f, 0f), new Vector2(185f, 50f), ShowMenu, 340f);
        results.gameObject.AddComponent<MenuFocus>().first = retry.gameObject;
    }

    void Show(RectTransform panel)
    {
        menu.gameObject.SetActive(panel == menu);
        hud.gameObject.SetActive(panel == hud || panel == pause);
        pause.gameObject.SetActive(panel == pause);
        results.gameObject.SetActive(panel == results);
        bool cursor = panel != hud;
        Cursor.lockState = cursor ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = cursor;
    }

    void SetMedal(Image image, float seconds) =>
        image.sprite = Ui.Sprite("medal_" + RaceClock.Medal(seconds, goldTime, silverTime).ToLower());

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        runner.InputEnabled = false;
        runner.gameObject.SetActive(false);
        menuCamera.gameObject.SetActive(true);
        menuBest.text = best > 0f ? RaceClock.Format(best) : "-:--.--";
        menuMedal.enabled = best > 0f;
        if (best > 0f) SetMedal(menuMedal, best);
        SetDiamonds(menuRoutes, bestRoutes);
        RefreshOptions();
        Show(menu);
    }

    void StartRun()
    {
        Time.timeScale = 1f;
        menuCamera.gameObject.SetActive(false);
        runner.gameObject.SetActive(true);
        runner.Place(spawns[0]);
        runner.InputEnabled = false;
        checkpoint = 0;
        falls = 0;
        routes = 0;
        time = 0f;
        countdown = 3.999f;
        countPop = 0f;
        deltaTimer = 0f;
        System.Array.Clear(splits, 0, splits.Length);
        toast.text = "";
        timer.text = RaceClock.Format(0f);
        HudRoutes(0);
        state = State.Countdown;
        Sfx.Beep();
        Show(hud);
    }

    void Resume()
    {
        Time.timeScale = 1f;
        state = State.Running;
        Show(hud);
    }

    void Split(int index)
    {
        splits[index] = time;
        splitLabel.text = $"SPLIT  {RaceClock.Format(time)}";
        if (bestSplits[index] > 0f)
        {
            float d = time - bestSplits[index];
            deltaLabel.text = RaceClock.Delta(d);
            deltaLabel.color = d <= 0f ? Ui.Green : Ui.Red;
        }
        else deltaLabel.text = "";
        deltaTimer = 4f;
    }

    public void Reached(Checkpoint cp)
    {
        if (state != State.Running) return;
        if (cp.finish)
        {
            Finish();
            return;
        }
        if (cp.index <= checkpoint) return;
        checkpoint = cp.index;
        Split(checkpoint - 1);
        Toast($"CHECKPOINT {checkpoint}/{checkpointsTotal}", Ui.Cyan);
        Sfx.Check();
        Fx.Puff(cp.transform.position + Vector3.up, 24);
    }

    public void RouteFound(int index, Vector3 at)
    {
        if (state != State.Running || (routes & (1 << index)) != 0) return;
        routes |= 1 << index;
        HudRoutes(routes);
        Toast("SHORTCUT FOUND", Ui.Gold);
        Sfx.Check();
        Fx.Puff(at, 20);
    }

    void Finish()
    {
        state = State.Finished;
        runner.InputEnabled = false;
        Split(checkpointsTotal);
        bool record = RaceClock.IsRecord(time, best);
        var previous = (float[])bestSplits.Clone();
        if (record)
        {
            best = time;
            PlayerPrefs.SetFloat(Key + "Best", best);
            for (int i = 0; i < splits.Length; i++)
            {
                bestSplits[i] = splits[i];
                PlayerPrefs.SetFloat(Key + "Split" + i, splits[i]);
            }
        }
        bestRoutes |= routes;
        PlayerPrefs.SetInt(Key + "Routes", bestRoutes);
        PlayerPrefs.Save();

        string medal = RaceClock.Medal(time, goldTime, silverTime);
        resultTime.text = RaceClock.Format(time);
        SetMedal(resultMedal, time);
        string next = medal == "Gold" ? "" : $"   ·   {(medal == "Silver" ? "GOLD" : "SILVER")} AT {RaceClock.Format(medal == "Silver" ? goldTime : silverTime)}";
        resultNote.text = (record ? "NEW PERSONAL BEST" : $"BEST {RaceClock.Format(best)}") + next;
        resultNote.color = record ? Ui.Red : Ui.Ink;

        foreach (Transform child in splitRows) Destroy(child.gameObject);
        for (int i = 0; i < splits.Length; i++)
        {
            float y = -510f - i * 42f;
            var anchor = new Vector2(0f, 1f);
            string name = i < checkpointsTotal ? $"CP {i + 1}" : "FINISH";
            ui.Label(splitRows, name, 30, anchor, new Vector2(80f, y), Ui.Ink, ui.Condensed, TextAnchor.MiddleLeft, 300f).rectTransform.pivot = new Vector2(0f, 0.5f);
            ui.Label(splitRows, splits[i] > 0f ? RaceClock.Format(splits[i]) : "-:--.--", 30, anchor, new Vector2(360f, y), Ui.Ink, ui.Condensed, TextAnchor.MiddleLeft, 300f).rectTransform.pivot = new Vector2(0f, 0.5f);
            if (previous[i] > 0f && splits[i] > 0f)
            {
                float d = splits[i] - previous[i];
                ui.Label(splitRows, RaceClock.Delta(d), 30, anchor, new Vector2(720f, y), d <= 0f ? Ui.Green : Ui.Red, ui.Condensed, TextAnchor.MiddleRight, 300f)
                    .rectTransform.pivot = new Vector2(1f, 0.5f);
            }
        }
        SetDiamonds(resultRouteIcons, routes);
        resultRoutes.text = $"ROUTES {RaceClock.Count(routes)}/{RouteCount}   ·   FALLS {falls}";

        Fx.Confetti(finishFx.position);
        Sfx.Finish();
        Show(results);
    }

    void Toast(string text, Color color)
    {
        toast.text = text;
        toast.color = color;
        toastTimer = 1.6f;
    }

    void Update()
    {
        var k = Keyboard.current;
        var pad = Gamepad.current;
        bool pausePressed = (k != null && k.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);

        switch (state)
        {
            case State.Countdown:
                int before = Mathf.CeilToInt(countdown - 1f);
                countdown -= Time.deltaTime;
                int now = Mathf.CeilToInt(countdown - 1f);
                if (now != before)
                {
                    countPop = 1f;
                    if (now > 0) Sfx.Beep();
                }
                count.text = now > 0 ? now.ToString() : "GO";
                if (now <= 0 && !runner.InputEnabled)
                {
                    runner.InputEnabled = true;
                    state = State.Running;
                    Sfx.Go();
                }
                break;
            case State.Running:
                time += Time.deltaTime;
                timer.text = RaceClock.Format(time);
                if (runner.transform.position.y < fallY) Respawn();
                if (pausePressed)
                {
                    state = State.Paused;
                    Time.timeScale = 0f;
                    Show(pause);
                }
                if ((k != null && k.rKey.wasPressedThisFrame) || (pad != null && pad.buttonNorth.wasPressedThisFrame)) Respawn();
#if UNITY_EDITOR
                if (k != null && k.f5Key.wasPressedThisFrame && checkpoint < checkpointsTotal) runner.Place(spawns[++checkpoint]);
                if (k != null && k.f6Key.wasPressedThisFrame) runner.Teleport(new Vector3(3f, 0.1f, 33f), 0f, Vector3.zero);
                if (k != null && k.f7Key.wasPressedThisFrame) runner.Teleport(new Vector3(6.6f, 0.6f, 63.5f), 0f, new Vector3(1.5f, 4f, 9f));
                if (k != null && k.f8Key.wasPressedThisFrame) runner.Teleport(new Vector3(-7.5f, 0.1f, 92.8f), 0f, Vector3.zero);
                if (k != null && k.f9Key.wasPressedThisFrame) runner.Teleport(new Vector3(0f, 6.1f, 160f), 0f, Vector3.zero);
#endif
                break;
            case State.Paused:
                if (pausePressed) Resume();
                break;
        }

        if (state == State.Running && countdown > -1f)
        {
            countdown -= Time.deltaTime;
            if (countdown <= -0.2f) count.text = "";
        }
        countPop = Mathf.MoveTowards(countPop, 0f, Time.deltaTime * 3f);
        count.rectTransform.localScale = Vector3.one * (1f + countPop * 0.3f);

        toastTimer -= Time.deltaTime;
        var c = toast.color;
        toast.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(toastTimer * 2f));
        deltaTimer -= Time.deltaTime;
        if (deltaTimer <= 0f) splitLabel.text = deltaLabel.text = "";
        if (shownCheckpoint != checkpoint) cpLabel.text = $"CP {shownCheckpoint = checkpoint} / {checkpointsTotal}";
    }

    void Respawn()
    {
        Vector3 at = runner.transform.position;
        if (at.y < fallY)
        {
            Fx.Splash(new Vector3(at.x, fallY - 1f, at.z));
            Sfx.Splash();
        }
        falls++;
        runner.Place(spawns[checkpoint]);
        Fx.Puff(spawns[checkpoint].position, 16);
    }

    void RefreshOptions()
    {
        int i = System.Array.IndexOf(Sensitivities, PlayerPrefs.GetFloat("Spinwake.Sensitivity", 0.09f));
        sensitivityLabel.text = $"LOOK SPEED  {Mathf.Max(0, i) + 1}/5";
        volumeLabel.text = $"VOLUME  {Mathf.RoundToInt(Sfx.Volume * 100f)}%";
    }

    void CycleSensitivity()
    {
        int i = System.Array.IndexOf(Sensitivities, PlayerPrefs.GetFloat("Spinwake.Sensitivity", 0.09f));
        float next = Sensitivities[(Mathf.Max(0, i) + 1) % Sensitivities.Length];
        PlayerPrefs.SetFloat("Spinwake.Sensitivity", next);
        runner.sensitivity = next;
        RefreshOptions();
    }

    void CycleVolume()
    {
        float next = Sfx.Volume + 0.2f;
        Sfx.Volume = next > 1.01f ? 0f : next;
        RefreshOptions();
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
