using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public class CourseGame : MonoBehaviour
{
    enum State { Menu, Countdown, Running, Paused, Finished }

    public static CourseGame Instance { get; private set; }

    public Runner runner;
    public Transform[] spawns;
    public Camera menuCamera;
    public Transform finishFx;
    public float goldTime = 50f, silverTime = 75f, fallY = -3f;

    static readonly float[] Sensitivities = { 0.05f, 0.07f, 0.09f, 0.12f, 0.16f };

    State state;
    int checkpoint, checkpointsTotal, falls;
    float time, countdown, best;
    Ui ui;
    RectTransform menu, hud, pause, results;
    Text timer, toast, count, info, resultTime, resultMedal, resultNote, bestLabel, sensitivityLabel, volumeLabel;
    float toastTimer, countPop;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
        Sfx.Init();
        best = PlayerPrefs.GetFloat("Spinwake.Best", 0f);
        foreach (var cp in FindObjectsByType<Checkpoint>(FindObjectsSortMode.None))
            if (!cp.finish) checkpointsTotal++;
        BuildUi();
        ShowMenu();
    }

    void BuildUi()
    {
        if (!FindAnyObjectByType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ui = new Ui("UI", 10);

        menu = ui.Group(ui.Root);
        var logo = new GameObject("Logo", typeof(RectTransform), typeof(RawImage));
        Ui.Place(logo, menu, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1000f, 298f));
        logo.GetComponent<RawImage>().texture = Resources.Load<Texture2D>("UI/logo");
        logo.GetComponent<RawImage>().raycastTarget = false;
        logo.AddComponent<Bob>();
        var card = ui.Panel(menu, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(520f, 540f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.82f));
        var play = ui.MakeButton(card, "PLAY", new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Coral, StartRun, 440f);
        sensitivityLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -140f), Ui.Teal, CycleSensitivity, 440f).GetComponentInChildren<Text>();
        volumeLabel = ui.MakeButton(card, "", new Vector2(0.5f, 1f), new Vector2(0f, -240f), Ui.Teal, CycleVolume, 440f).GetComponentInChildren<Text>();
        ui.MakeButton(card, "QUIT", new Vector2(0.5f, 1f), new Vector2(0f, -340f), new Color(0.45f, 0.42f, 0.6f), Quit, 440f);
        bestLabel = ui.Label(card, "", 34, new Vector2(0.5f, 0f), new Vector2(0f, 46f), Ui.Sun, true);
        ui.Label(menu, "WASD move   MOUSE look   SPACE jump   SHIFT sprint   ESC pause   (gamepad works too)", 24,
            new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Color(1f, 1f, 1f, 0.85f));
        menu.gameObject.AddComponent<MenuFocus>().first = play.gameObject;

        hud = ui.Group(ui.Root);
        ui.Panel(hud, new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(330f, 92f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.7f));
        timer = ui.Label(hud, "00:00.00", 60, new Vector2(0.5f, 1f), new Vector2(0f, -30f), Color.white, true);
        info = ui.Label(hud, "", 28, new Vector2(0f, 1f), new Vector2(40f, -40f), Color.white, false, TextAnchor.UpperLeft);
        info.rectTransform.pivot = new Vector2(0f, 1f);
        toast = ui.Label(hud, "", 56, new Vector2(0.5f, 0.5f), new Vector2(0f, 220f), Ui.Sun, true);
        count = ui.Label(hud, "", 220, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), Color.white, true);
        var dot = ui.Panel(hud, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, 10f), new Color(1f, 1f, 1f, 0.8f));
        dot.name = "Crosshair";

        pause = ui.Group(ui.Root);
        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        var dimRect = Ui.Place(dim, pause, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000f, 4000f));
        dimRect.SetAsFirstSibling();
        dim.GetComponent<Image>().color = new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.55f);
        ui.Label(pause, "PAUSED", 120, new Vector2(0.5f, 0.5f), new Vector2(0f, 260f), Color.white, true);
        var resume = ui.MakeButton(pause, "RESUME", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), Ui.Coral, Resume);
        ui.MakeButton(pause, "RESTART", new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), Ui.Teal, StartRun);
        ui.MakeButton(pause, "MENU", new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Color(0.45f, 0.42f, 0.6f), ShowMenu);
        pause.gameObject.AddComponent<MenuFocus>().first = resume.gameObject;

        results = ui.Group(ui.Root);
        var rc = ui.Panel(results, new Vector2(0.5f, 0.5f), new Vector2(0f, 0f), new Vector2(640f, 600f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.88f));
        ui.Label(rc, "FINISH!", 96, new Vector2(0.5f, 1f), new Vector2(0f, -40f), Ui.Sun, true);
        resultTime = ui.Label(rc, "", 80, new Vector2(0.5f, 1f), new Vector2(0f, -160f), Color.white, true);
        resultMedal = ui.Label(rc, "", 44, new Vector2(0.5f, 1f), new Vector2(0f, -262f), Color.white, true);
        resultNote = ui.Label(rc, "", 28, new Vector2(0.5f, 1f), new Vector2(0f, -326f), new Color(1f, 1f, 1f, 0.8f));
        var retry = ui.MakeButton(rc, "RETRY", new Vector2(0.5f, 0f), new Vector2(-150f, 50f), Ui.Coral, StartRun, 260f);
        ui.MakeButton(rc, "MENU", new Vector2(0.5f, 0f), new Vector2(150f, 50f), Ui.Teal, ShowMenu, 260f);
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

    void ShowMenu()
    {
        Time.timeScale = 1f;
        state = State.Menu;
        runner.InputEnabled = false;
        runner.gameObject.SetActive(false);
        menuCamera.gameObject.SetActive(true);
        bestLabel.text = best > 0f ? $"BEST  {RaceClock.Format(best)}  ·  {RaceClock.Medal(best, goldTime, silverTime).ToUpper()}" : "NO BEST TIME YET";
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
        time = 0f;
        countdown = 3.999f;
        countPop = 0f;
        toast.text = "";
        timer.text = RaceClock.Format(0f);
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
        Toast($"CHECKPOINT {checkpoint}/{checkpointsTotal}");
        Sfx.Check();
        Fx.Puff(cp.transform.position + Vector3.up, 24);
    }

    void Finish()
    {
        state = State.Finished;
        runner.InputEnabled = false;
        bool record = RaceClock.IsRecord(time, best);
        if (record)
        {
            best = time;
            PlayerPrefs.SetFloat("Spinwake.Best", best);
            PlayerPrefs.Save();
        }
        string medal = RaceClock.Medal(time, goldTime, silverTime);
        resultTime.text = RaceClock.Format(time);
        resultMedal.text = medal.ToUpper() + " MEDAL";
        resultMedal.color = medal == "Gold" ? Ui.Sun : medal == "Silver" ? new Color(0.82f, 0.86f, 0.95f) : new Color(0.9f, 0.6f, 0.4f);
        string next = medal == "Gold" ? "" : $"   ·   {(medal == "Silver" ? "gold" : "silver")} at {RaceClock.Format(medal == "Silver" ? goldTime : silverTime)}";
        resultNote.text = (record ? "NEW PERSONAL BEST" : $"best {RaceClock.Format(best)}") + $"   ·   falls {falls}" + next;
        Fx.Confetti(finishFx.position);
        Sfx.Finish();
        Show(results);
    }

    void Toast(string text)
    {
        toast.text = text;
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
                count.text = now > 0 ? now.ToString() : "GO!";
                if (now <= 0 && runner.InputEnabled == false)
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
                if (k != null && k.rKey.wasPressedThisFrame) Respawn();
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
        count.rectTransform.localScale = Vector3.one * (1f + countPop * 0.35f);
        count.color = new Color(1f, 1f, 1f, 0.4f + countPop * 0.6f);

        toastTimer -= Time.deltaTime;
        toast.color = new Color(Ui.Sun.r, Ui.Sun.g, Ui.Sun.b, Mathf.Clamp01(toastTimer * 2f));
        info.text = state is State.Running or State.Countdown or State.Paused
            ? $"CHECKPOINT  {checkpoint}/{checkpointsTotal}\nFALLS  {falls}\n<size=22>R  back to checkpoint</size>"
            : "";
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
