using System;
using System.Collections.Generic;
using System.Linq;
using Wake.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// Every menu and what is on screen during a run. Pages are drawn again each time they open, so they are always up to date and in the right language.
public class Screens
{
    public class Result { public bool made, record; public float time, before; public int falls, rings, reached; public List<float> splits; public float[] old; public int[] order; public Feat[] feats; }

    static readonly Vector2 TopLeft = new(0f, 1f), Top = new(0.5f, 1f), TopRight = new(1f, 1f), Mid = new(0.5f, 0.5f), Low = new(0.5f, 0f), LowLeft = Vector2.zero, LowRight = new(1f, 0f);

    readonly Game game;
    readonly Ui ui;
    readonly RectTransform veil;
    RectTransform page, hud, over, aim, wakeMark, youMark;
    Text timer, count, toast, check, splitText, delta, speed, tip, gap;
    Image[] rings;
    Image speedBar;
    GameObject chase;
    float toastFor, deltaFor, tipFor, pop, flash;
    Image light;
    Act? asking;
    int shown = -1, shownRings = -1, world = -1, level = 1, slot;
    bool sure;

    public Action OnBack { get; private set; }

    public Screens(Game game, Ui ui)
    {
        (this.game, this.ui) = (game, ui);
        veil = ui.Group(ui.Root);
        ui.Image(veil, "white", Mid, Vector2.zero, new Vector2(4000f, 4000f), Ui.Paper);
        ui.Label(veil, "...", 90, Mid, Vector2.zero, Ui.Red, ui.Title);
        light = ui.Image(ui.Root, "white", Mid, Vector2.zero, new Vector2(4000f, 4000f), Color.clear);
        light.gameObject.SetActive(false);
    }

    static Profile Me => Save.Me;
    static Color Soft => new(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.6f);

    public void Veil(bool on) { veil.gameObject.SetActive(on); veil.SetAsLastSibling(); }
    /// Covers the jump back to the checkpoint.
    public void Flash() { flash = 1f; light.gameObject.SetActive(true); light.transform.SetAsLastSibling(); }
    public void Photo(bool on) => ui.Root.GetComponent<Canvas>().enabled = !on;

    static void Drop(ref RectTransform r) { if (r) { r.gameObject.SetActive(false); Object.Destroy(r.gameObject); } r = null; }

    string shownTitle;

    /// title tells a new page from the same one drawn again, which does not come in twice.
    RectTransform Open(Action back, string title)
    {
        Drop(ref page);
        Drop(ref over);
        OnBack = back;
        asking = null;
        page = ui.Group(ui.Root);
        page.gameObject.AddComponent<PageIn>().Fresh = title != shownTitle;
        shownTitle = title;
        return page;
    }

    static void Focus(RectTransform on, Component first) => on.gameObject.AddComponent<MenuFocus>().Look(first.gameObject);

    void Dim(Transform parent) => ui.Image(parent, "white", Mid, Vector2.zero, new Vector2(4000f, 4000f), Ui.Dim).raycastTarget = true;

    Text Put(Transform parent, string text, int size, float x, float y, Color c, Font f = null, float width = 600f, TextAnchor align = TextAnchor.MiddleLeft)
    {
        var l = ui.Fit(parent, text, size, TopLeft, new Vector2(x, -y), c, width, f ? f : ui.Condensed, align);
        return l;
    }

    /// A page of the menu: title, what you have and the way back.
    RectTransform Sheet(string title, Action back)
    {
        var p = Open(back, title);
        Dim(p);
        var desk = Ui.Place(new GameObject("Sheet", typeof(RectTransform)), p, Mid, Vector2.zero, new Vector2(1920f, 1080f));
        ui.Outline(Put(desk, title, 96, 84f, 40f, Ui.Paper, ui.Title, 1100f), Ui.Ink, 2f);
        Purse(desk);
        ui.MakeButton(desk, "BACK", LowLeft, new Vector2(80f, 40f), () => back(), 280f, 70f);
        return desk;
    }

    void Purse(Transform parent)
    {
        var card = ui.Image(parent, "tag", TopRight, new Vector2(-70f, -56f), new Vector2(420f, 64f)).rectTransform;
        int gold = Me.Medals(Medal.Gold, Feats.Par);
        ui.Image(card, "medal_gold", TopLeft, new Vector2(24f, -8f), new Vector2(48f, 48f));
        ui.Label(card, $"{gold}/{Profile.Courses}", 38, TopLeft, new Vector2(84f, -7f), Ui.Paper, ui.Condensed, TextAnchor.MiddleLeft, 140f);
        ui.Image(card, "route_on", TopLeft, new Vector2(226f, -10f), new Vector2(44f, 44f));
        ui.Label(card, Me.Rings.ToString(), 38, TopLeft, new Vector2(284f, -7f), Ui.Paper, ui.Condensed, TextAnchor.MiddleLeft, 120f);
    }

    // ---- menus --------------------------------------------------------------------------------------

    public void Title()
    {
        Drop(ref hud);
        var p = Open(null, "");
        sure = false;
        ui.Image(p, "slab", TopLeft, Vector2.zero, new Vector2(1200f, 1080f)).raycastTarget = false;
        ui.Image(p, "logo", TopLeft, new Vector2(110f, -80f), new Vector2(860f, 144f));
        ui.Tag(p, "FIVE WORLDS. ONE LINE.", TopLeft, new Vector2(130f, -242f));
        var card = ui.Image(p, "card", TopLeft, new Vector2(120f, -310f), new Vector2(660f, 640f)).rectTransform;
        var run = ui.MakeButton(card, "RUN", Top, new Vector2(0f, -44f), () => { world = -1; Worlds(); }, 572f, 96f);
        void Small(string text, int i, Action go) => ui.MakeButton(card, text, TopLeft, new Vector2(44f + i % 2 * 292f, -164f - i / 2 * 92f), () => go(), 280f, 78f);
        Small("CUPS", 0, () => { world = Mathf.Max(0, world); Cups(); });
        Small("NO FALLS", 1, NoFalls);
        Small("COURSE OF THE DAY", 2, Daily);
        Small("BUILD", 3, Build);
        Small("TROPHIES", 4, Trophies);
        Small("OPTIONS", 5, () => Options(0));
        Small("QUIT", 6, game.Quit);
        ui.Lines(card, L.F("{0} of {1} courses done", Me.Done, Profile.Courses), 30, TopLeft, new Vector2(350f, -454f), Soft, new Vector2(264f, 60f), TextAnchor.MiddleLeft, ui.Condensed);
        ui.Lines(p, L.F("{0} move    MOUSE look    {1} jump    {2} slide    {3} or CLICK hook    {4} back    {5} restart. A gamepad works too.",
            Controls.Name(Act.Forward) + Controls.Name(Act.Left) + Controls.Name(Act.Back) + Controls.Name(Act.Right), Controls.Name(Act.Jump), Controls.Name(Act.Slide), Controls.Name(Act.Hook), Controls.Name(Act.Return), Controls.Name(Act.Restart)), 26, LowLeft, new Vector2(122f, 40f), Ui.Ink, new Vector2(760f, 96f), TextAnchor.LowerLeft);
        ui.Tag(p, "A game by Christian Xavier Nieto", LowRight, new Vector2(-70f, 40f));
        Purse(p);
        Focus(p, run);
    }

    bool WorldOpen(int w) => Me.Open(w * Profile.PerWorld);

    Button[] Tabs(Transform desk, Func<int, bool> open, Func<int, string> line, Action again)
    {
        var all = new Button[Profile.Worlds];
        for (int i = 0; i < Profile.Worlds; i++)
        {
            int w = i;
            var card = game.Catalog.worlds[w];
            bool on = open(w);
            var t = ui.Tile(desk, TopLeft, new Vector2(80f + w * 354f, -190f), new Vector2(338f, 200f), w == world, () => { world = w; again(); });
            t.interactable = on;
            var pic = ui.Image(t.transform, "white", TopLeft, new Vector2(10f, -10f), new Vector2(318f, 110f));
            pic.sprite = Ui.Of(card.picture);
            if (!on) pic.color = new Color(0.35f, 0.38f, 0.48f);
            Put(t.transform, card.title, 34, 20f, 122f, on ? Ui.Ink : Soft, ui.Title, 300f);
            Put(t.transform, on ? line(w) : "Finish the world before", 25, 20f, 160f, Soft, ui.Condensed, 300f);
            all[w] = t;
        }
        return all;
    }

    void Worlds()
    {
        if (world < 0) { world = 0; for (int i = 1; i < Profile.Worlds; i++) if (WorldOpen(i)) world = i; }
        var desk = Sheet("WORLDS", Title);
        Tabs(desk, WorldOpen, w => L.F("{0} of 4 courses", Enumerable.Range(w * 4, 4).Count(i => Me.best[i] > 0f)), Worlds);
        ui.Lines(desk, game.Catalog.worlds[world].text, 30, TopLeft, new Vector2(84f, -410f), Ui.Paper, new Vector2(1740f, 44f));
        Button first = null;
        for (int k = 0; k < Profile.PerWorld; k++)
        {
            int i = world * Profile.PerWorld + k;
            var card = game.Catalog.Course(i);
            bool open = Me.Open(i);
            var t = ui.Tile(desk, TopLeft, new Vector2(80f + k * 443f, -470f), new Vector2(424f, 470f), false, () => game.Trial(i));
            t.interactable = open;
            var ink = open ? Ui.Ink : Soft;
            Put(t.transform, $"{world + 1}-{k + 1}", 30, 24f, 18f, card.chase > 0f ? Ui.Red : Soft, ui.Condensed, 80f);
            Put(t.transform, card.title, 42, 24f, 50f, ink, ui.Title, 376f);
            Map(t.transform, Weave.Make(card.line), new Vector2(24f, 112f), new Vector2(376f, 176f), open ? Ui.Ink : Soft);
            if (card.chase > 0f) ui.Tag(t.transform, "CHASE", TopRight, new Vector2(-20f, -16f));
            var medal = Clock.For(Me.best[i], card.par);
            if (medal != Medal.None) ui.Image(t.transform, "medal_" + medal.ToString().ToLower(), TopRight, new Vector2(-24f, -300f), new Vector2(84f, 84f));
            Put(t.transform, Clock.Text(Me.best[i]), 56, 24f, 300f, ink, ui.Title, 260f);
            Put(t.transform, Goal(medal, card.par), 26, 24f, 374f, Soft, ui.Condensed, 376f);
            int all = Weave.Make(card.line).rings;
            for (int r = 0; r < all; r++) ui.Image(t.transform, (Me.rings[i] >> r & 1) == 1 ? "route_on" : "route_off", TopLeft, new Vector2(24f + r * 48f, -412f), new Vector2(40f, 40f));
            if (open) first = t;
        }
        Focus(page, first ? first : desk.GetComponentInChildren<Button>());
    }

    static string Goal(Medal m, float par) => m switch
    {
        Medal.Wake => L.T("Nothing left to win here"),
        Medal.Gold => L.F("Wake medal at {0}", Clock.Text(Clock.Need(Medal.Wake, par))),
        Medal.Silver => L.F("Gold at {0}", Clock.Text(Clock.Need(Medal.Gold, par))),
        Medal.Bronze => L.F("Silver at {0}", Clock.Text(Clock.Need(Medal.Silver, par))),
        _ => L.F("Gold at {0}", Clock.Text(Clock.Need(Medal.Gold, par)))
    };

    /// The course seen from above.
    void Map(Transform parent, Course c, Vector2 at, Vector2 size, Color ink)
    {
        var box = Ui.Place(new GameObject("Map", typeof(RectTransform)), parent, TopLeft, new Vector2(at.x, -at.y), size);
        float x0 = c.path.Min(p => p.x), x1 = c.path.Max(p => p.x), z0 = c.path.Min(p => p.z), z1 = c.path.Max(p => p.z);
        // courses are long, so they lie on their side
        float k = Mathf.Min((size.x - 20f) / Mathf.Max(1f, z1 - z0), (size.y - 20f) / Mathf.Max(1f, x1 - x0));
        Vector2 To(V3 p) => new((p.z - (z0 + z1) * 0.5f) * k, -(p.x - (x0 + x1) * 0.5f) * k);
        for (int i = 0; i + 1 < c.path.Count; i++)
        {
            Vector2 a = To(c.path[i]), b = To(c.path[i + 1]), d = b - a;
            if (d.magnitude < 0.5f) continue;
            var line = ui.Image(box, "white", Mid, (a + b) * 0.5f, new Vector2(d.magnitude + 3f, 5f), ink).rectTransform;
            line.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        }
        foreach (int i in c.cuts) ui.Image(box, "white", Mid, To(c.path[i]), new Vector2(14f, 14f), Ui.Cyan);
        foreach (var p in c.pieces) if (p.kind == Kind.Ring) ui.Image(box, "route_on", Mid, To(p.pos), new Vector2(20f, 20f));
        ui.Image(box, "white", Mid, To(c.path[0]), new Vector2(16f, 16f), Ui.Green);
        ui.Image(box, "white", Mid, To(c.path[^1]), new Vector2(18f, 18f), Ui.Red);
    }

    void Cups()
    {
        var desk = Sheet("CUPS", Title);
        Tabs(desk, Me.CupOpen, w => Me.cups[w] switch { 3 => L.T("Won"), 2 => L.T("Second place"), 1 => L.T("Third place"), _ => L.T("Not won yet") }, Cups);
        if (!Me.CupOpen(world))
        {
            var no = ui.Image(desk, "card", TopLeft, new Vector2(80f, -430f), new Vector2(1754f, 300f)).rectTransform;
            ui.Lines(no, "Finish the four courses of a world to open its cup.", 44, Mid, Vector2.zero, Ui.Ink, new Vector2(1500f, 120f), TextAnchor.MiddleCenter, ui.Condensed);
            Focus(page, desk.GetComponentsInChildren<Button>().Last());
            return;
        }
        var card = ui.Image(desk, "card", TopLeft, new Vector2(80f, -430f), new Vector2(1754f, 500f)).rectTransform;
        Put(card, L.F("{0} cup", L.T(game.Catalog.worlds[world].title)), 64, 48f, 36f, Ui.Ink, ui.Title, 900f);
        ui.Lines(card, "The four courses in a row against five rivals. First place gives 10 points, then 8, 6, 4, 2 and 1. The wake stays at home.", 32, TopLeft, new Vector2(48f, -126f), Ui.Ink, new Vector2(820f, 130f));
        for (int i = 0; i < 5; i++) Put(card, Cup.Rivals[i], 36, 1000f, 50f + i * 56f, Ui.Ink, ui.Condensed, 300f);
        string[] names = { "RELAXED", "FAIR", "FIERCE" };
        for (int i = 0; i < 3; i++)
        {
            int l = i;
            ui.MakeButton(card, (l == level ? "> " : "") + L.T(names[l]), TopLeft, new Vector2(1300f, -50f - i * 92f), () => { level = l; Cups(); }, 400f, 76f);
        }
        var go = ui.MakeButton(card, "START THE CUP", LowLeft, new Vector2(48f, 48f), () => game.StartCup(world, level), 520f, 96f);
        Focus(page, go);
    }

    void NoFalls()
    {
        var desk = Sheet("NO FALLS", Title);
        var card = ui.Image(desk, "card", Mid, new Vector2(0f, 0f), new Vector2(1100f, 560f)).rectTransform;
        ui.Lines(card, "The twenty courses, one after another. You can touch the clouds once, and that is the end.", 40, TopLeft, new Vector2(60f, -60f), Ui.Ink, new Vector2(960f, 150f));
        Put(card, "Best", 40, 60f, 230f, Soft);
        Put(card, L.F("{0} in a row", Me.flawless), 84, 60f, 274f, Ui.Ink, ui.Title, 960f);
        var go = ui.MakeButton(card, "START", LowLeft, new Vector2(60f, 54f), game.NoFalls, 520f, 96f);
        Focus(page, go);
    }

    void Daily()
    {
        var desk = Sheet("COURSE OF THE DAY", Title);
        var card = ui.Image(desk, "card", Mid, Vector2.zero, new Vector2(1500f, 640f)).rectTransform;
        var c = Weave.Make(Today.Line(Game.Today));
        Map(card, c, new Vector2(60f, 60f), new Vector2(860f, 400f), Ui.Ink);
        Put(card, game.Catalog.worlds[Game.Today % Profile.Worlds].title, 56, 980f, 60f, Ui.Ink, ui.Title, 460f);
        Put(card, L.F("{0} metres, {1} checkpoints", Mathf.RoundToInt(c.length), c.cuts.Count), 34, 980f, 140f, Soft, ui.Condensed, 460f);
        Put(card, "Best today", 34, 980f, 230f, Soft, ui.Condensed, 460f);
        Put(card, Clock.Text(Me.dailyDay == Game.Today ? Me.dailyBest : 0f), 80, 980f, 268f, Ui.Ink, ui.Title, 460f);
        ui.Lines(card, "Tomorrow there is another one, the same for everybody.", 30, TopLeft, new Vector2(980f, -380f), Soft, new Vector2(460f, 90f));
        var go = ui.MakeButton(card, "START", LowLeft, new Vector2(60f, 54f), game.Daily, 520f, 96f);
        Focus(page, go);
    }

    // ---- building -----------------------------------------------------------------------------------

    static readonly string[] names = { "Pads", "Beams", "Sweepers", "Sliders", "Lifts", "Hammers", "Discs", "Bounce", "Walls", "Low bars", "Rails", "Hooks", "Loose tiles", "Pistons", "Boost", "Fan", "Steps", "Drop", "Checkpoint" };
    static readonly int[] normal = { 4, 2, 0, 3, 2, 2, 3, 0, 2, 3, 2, 2, 4, 2, 1, 0, 3, 0, 0 };
    const int Longest = 24;

    static List<string> Words(int slot) => (Me.tracks[slot] ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => Weave.Read(w, out _, out _, out _, out _)).Take(Longest).ToList();
    static string Name(string word)
    {
        Weave.Read(word, out string name, out int n, out bool route, out int turn);
        return L.T(names[Array.IndexOf(Weave.Words, name)]) + (n > 0 ? " " + n : "") + (turn < 0 ? " <" : turn > 0 ? " >" : "") + (route ? " *" : "");
    }

    int chosen = -1;

    void Build()
    {
        world = Mathf.Max(0, world);
        var desk = Sheet("BUILD", Title);
        var list = Words(slot);
        chosen = Mathf.Clamp(chosen, -1, list.Count - 1);
        void Keep() { Me.tracks[slot] = string.Join(" ", list); Save.Write(); Build(); }

        for (int i = 0; i < 6; i++) { int s = i; ui.MakeButton(desk, s == slot ? $"> {s + 1}" : $"{s + 1}", TopLeft, new Vector2(620f + i * 110f, -72f), () => { slot = s; chosen = -1; Build(); }, 100f, 60f); }

        var left = ui.Image(desk, "card", TopLeft, new Vector2(80f, -190f), new Vector2(560f, 760f)).rectTransform;
        Put(left, "Add", 34, 40f, 22f, Soft);
        for (int i = 0; i < Weave.Words.Length; i++)
        {
            int w = i;
            ui.MakeButton(left, names[w], TopLeft, new Vector2(30f + w % 2 * 254f, -72f - w / 2 * 66f), () =>
            {
                if (list.Count >= Longest) { Sfx.Hit(); return; }
                list.Insert(chosen < 0 ? list.Count : chosen + 1, Weave.Words[w] + (normal[w] > 0 ? normal[w].ToString() : ""));
                chosen = chosen < 0 ? -1 : chosen + 1;
                Keep();
            }, 246f, 58f);
        }

        var right = ui.Image(desk, "card", TopLeft, new Vector2(664f, -190f), new Vector2(1172f, 430f)).rectTransform;
        if (list.Count == 0) ui.Lines(right, "Add stretches from the left. They are laid one after another, and a checkpoint can turn the way.", 34, Mid, Vector2.zero, Soft, new Vector2(900f, 140f), TextAnchor.MiddleCenter);
        for (int i = 0; i < list.Count; i++)
        {
            int k = i;
            var b = ui.Tile(right, TopLeft, new Vector2(30f + k % 6 * 186f, -34f - k / 6 * 94f), new Vector2(178f, 84f), k == chosen, () => { chosen = chosen == k ? -1 : k; Build(); });
            ui.Fit(b.transform, Name(list[k]), 28, Mid, Vector2.zero, Ui.Ink, 156f, ui.Condensed);
        }

        void Edit(string text, float x, bool on, Action go) { var b = ui.MakeButton(desk, text, TopLeft, new Vector2(664f + x, -634f), () => { go(); Keep(); }, 188f, 62f); b.interactable = on; }
        string word = chosen >= 0 ? list[chosen] : "";
        Weave.Read(word, out string name, out int n, out bool route, out int turn);
        bool any = chosen >= 0, cp = name == "cp";
        void Write() => list[chosen] = name + (n > 0 ? n.ToString() : "") + (route ? "r" : "") + new string(turn < 0 ? '<' : '>', Mathf.Abs(turn));
        Edit("SHORTER", 0f, any && n > 1, () => { n--; Write(); });
        Edit("LONGER", 196f, any && n > 0 && n < 6, () => { n++; Write(); });
        Edit(cp ? "TURN LEFT" : "HIDDEN RING", 392f, any, () => { if (cp) turn = Mathf.Max(-1, turn - 1); else route = !route; Write(); });
        Edit("TURN RIGHT", 588f, cp, () => { turn = Mathf.Min(1, turn + 1); Write(); });
        Edit("REMOVE", 784f, any, () => { list.RemoveAt(chosen); chosen = -1; });
        Edit("CLEAR", 980f, list.Count > 0, () => { list.Clear(); chosen = -1; });

        var map = ui.Image(desk, "card", TopLeft, new Vector2(664f, -712f), new Vector2(700f, 238f)).rectTransform;
        var c = Weave.Make(string.Join(" ", list) + " end");
        Map(map, c, new Vector2(20f, 14f), new Vector2(660f, 210f), Ui.Ink);
        ui.MakeButton(desk, L.T(game.Catalog.worlds[world].title), TopLeft, new Vector2(1390f, -712f), () => { world = (world + 1) % Profile.Worlds; Build(); }, 446f, 66f);
        ui.MakeButton(desk, "COPY", TopLeft, new Vector2(1390f, -790f), () => { GUIUtility.systemCopyBuffer = string.Join(" ", list); Toasted("COPIED"); }, 218f, 60f);
        ui.MakeButton(desk, "PASTE", TopLeft, new Vector2(1618f, -790f), () =>
        {
            var words = (GUIUtility.systemCopyBuffer ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => Weave.Read(w, out _, out _, out _, out _)).Take(Longest).ToList();
            if (words.Count == 0) { Sfx.Hit(); return; }
            Me.tracks[slot] = string.Join(" ", words);
            chosen = -1;
            Save.Write();
            Build();
        }, 218f, 60f);
        var run = ui.MakeButton(desk, "RUN IT", TopLeft, new Vector2(1390f, -862f), () => game.Try(string.Join(" ", list) + " end", world), 446f, 88f);
        Focus(page, list.Count > 0 ? run : left.GetComponentInChildren<Button>());
    }

    void Toasted(string text)
    {
        var t = ui.Outline(ui.Label(page, text, 60, Low, new Vector2(0f, 60f), Ui.Gold, ui.Title), Ui.Ink, 3f);
        Object.Destroy(t.gameObject, 1.2f);
    }

    // ---- trophies and options -----------------------------------------------------------------------

    void Trophies()
    {
        var desk = Sheet("TROPHIES", Title);
        ui.Outline(Put(desk, $"{Me.feats.Count}/{Feats.All.Length}", 60, 620f, 64f, Ui.Gold, ui.Title, 300f), Ui.Ink, 2f);
        for (int i = 0; i < Feats.All.Length; i++)
        {
            var f = Feats.All[i];
            var (have, need) = f.Look(Me);
            bool won = Me.feats.Contains(f.Name);
            var b = ui.Image(desk, won ? "tile_on" : "tile", TopLeft, new Vector2(80f + i % 3 * 592f, -186f - i / 3 * 76f), new Vector2(572f, 68f)).rectTransform;
            ui.Image(b, won ? "route_on" : "route_off", TopLeft, new Vector2(14f, -14f), new Vector2(40f, 40f));
            Put(b, f.Name, 29, 68f, 4f, Ui.Ink, ui.Condensed, 380f);
            Put(b, f.Text, 22, 68f, 36f, Soft, ui.Body, 480f);
            if (!won) Put(b, $"{have}/{need}", 26, 450f, 4f, Ui.Red, ui.Condensed, 104f, TextAnchor.MiddleRight);
        }
        ui.Lines(desk, L.F("{0} runs, {1} falls, {2} jumps and {3:0.0} km.", Me.runs, Me.falls, Me.jumps, Me.metres / 1000f), 32, LowRight, new Vector2(-84f, 48f), Ui.Paper, new Vector2(1200f, 56f), TextAnchor.MiddleRight, ui.Condensed);
        Focus(page, desk.GetComponentInChildren<Button>());
    }

    static readonly float[] looks = { 0.04f, 0.055f, 0.07f, 0.09f, 0.11f, 0.14f, 0.18f, 0.23f }, views = { 65f, 75f, 85f, 95f, 105f };
    static float After(float[] from, float now) { int i = 0; for (int k = 1; k < from.Length; k++) if (Mathf.Abs(from[k] - now) < Mathf.Abs(from[i] - now)) i = k; return from[(i + 1) % from.Length]; }

    /// Also opened from the pause, where the run waits behind.
    void Options(int keep)
    {
        bool stopped = over;
        asking = null;
        var desk = stopped ? Over("OPTIONS", Pause) : Sheet("OPTIONS", Title);
        Button first = null;
        int n = 0;
        void Row(string text, string value, Action go)
        {
            int k = n++;
            var t = ui.Tile(desk, TopLeft, new Vector2(80f + k / 7 * 890f, -200f - k % 7 * 92f), new Vector2(870f, 80f), false, () => { if (text != "Erase progress") sure = false; go(); if (text != "Keys") Options(k); });
            Put(t.transform, text, 36, 34f, 17f, Ui.Ink, ui.Condensed, 520f);
            Put(t.transform, value, 36, 560f, 17f, Ui.Red, ui.Condensed, 276f, TextAnchor.MiddleRight);
            if (k == keep) first = t;
        }
        static float Turn(float v) => v >= 0.99f ? 0f : Mathf.Round(v * 5f + 1f) / 5f;
        string On(bool b) => b ? "On" : "Off";
        Row("Music", $"{Mathf.RoundToInt(Sfx.Music * 100f)}%", () => Sfx.Music = Turn(Sfx.Music));
        Row("Sound", $"{Mathf.RoundToInt(Sfx.Volume * 100f)}%", () => Sfx.Volume = Turn(Sfx.Volume));
        Row("Look speed", (Array.FindIndex(looks, x => Mathf.Abs(x - Save.Look) < 0.004f) + 1).ToString(), () => Save.Look = After(looks, Save.Look));
        Row("Turn the camera up and down backwards", On(Save.Invert), () => Save.Invert = !Save.Invert);
        Row("Keys", ">", () => KeysPage(0));
        Row("Gamepad rumble", On(Save.Rumble), () => { Save.Rumble = !Save.Rumble; Controls.Rumble(0.4f, 0.4f, 0.2f); });
        Row("Ghost", Save.Ghost switch { 0 => "Off", 1 => "Your best", 2 => "Gold", _ => "Wake" }, () => Save.Ghost = (Save.Ghost + 1) % 4);
        Row("Field of view", Mathf.RoundToInt(Save.View) + "°", () => Save.View = After(views, Save.View));
        Row("Camera tilt and bob", On(Save.Sway), () => Save.Sway = !Save.Sway);
        Row("Speed lines", On(Save.Rush), () => Save.Rush = !Save.Rush);
        Row("Full screen", On(Screen.fullScreen), () => Screen.fullScreen = !Screen.fullScreen);
        Row("Match the screen's rhythm (VSync)", On(Save.Sync), () => Save.Sync = !Save.Sync);
        Row("Language", L.Spanish ? "Español" : "English", () => L.Spanish = !L.Spanish);
        if (!stopped) Row("Erase progress", sure ? "Sure?" : " ", () => { if (sure) { Save.Clear(); sure = false; } else sure = true; });
        Focus(stopped ? over : page, first);
    }

    static readonly string[] acts = { "Forward", "Left", "Backward", "Right", "Jump", "Slide", "Hook", "Walk", "Back to the checkpoint", "Start again" };

    void KeysPage(int keep)
    {
        bool stopped = over;
        var desk = stopped ? Over("KEYS", () => Options(4)) : Sheet("KEYS", () => Options(4));
        Button first = null;
        for (int i = 0; i < acts.Length; i++)
        {
            int k = i;
            var act = (Act)k;
            var t = ui.Tile(desk, TopLeft, new Vector2(80f + k / 5 * 890f, -200f - k % 5 * 92f), new Vector2(870f, 80f), asking == act, () => { if (Time.unscaledTime < keyAt + 0.2f) return; asking = act; KeysPage(k); });
            Put(t.transform, acts[k], 36, 34f, 17f, Ui.Ink, ui.Condensed, 480f);
            Put(t.transform, asking == act ? "Press a key" : Controls.Name(act), 36, 520f, 17f, Ui.Red, ui.Condensed, 316f, TextAnchor.MiddleRight);
            if (k == keep) first = t;
        }
        ui.Lines(desk, "The arrows, the mouse and a gamepad always work as well.", 30, TopLeft, new Vector2(84f, -690f), Ui.Paper, new Vector2(1000f, 44f));
        ui.MakeButton(desk, "AS THEY WERE", LowLeft, new Vector2(384f, 40f), () => { asking = null; Controls.Usual(); KeysPage(0); }, 360f, 70f);
        Focus(stopped ? over : page, first);
        chosenKey = keep;
        waited = 0;
    }

    int chosenKey, waited;
    float keyAt = -1f;

    void Listen()
    {
        // the press that chose the row is still going on in the first frames
        if (asking == null || ++waited < 3) return;
        var k = Controls.Pressed();
        if (k == UnityEngine.InputSystem.Key.None) return;
        Controls.Set(asking.Value, k);
        keyAt = Time.unscaledTime; // Space and Enter also press the row
        asking = null;
        KeysPage(chosenKey);
    }

    /// A page over a run that is stopped.
    RectTransform Over(string title, Action back)
    {
        bool same = over && over.name == title;
        Drop(ref over);
        over = ui.Group(ui.Root);
        over.name = title;
        OnBack = back;
        Dim(over);
        over.gameObject.AddComponent<PageIn>().Fresh = !same;
        var desk = Ui.Place(new GameObject("Sheet", typeof(RectTransform)), over, Mid, Vector2.zero, new Vector2(1920f, 1080f));
        ui.Outline(Put(desk, title, 96, 84f, 40f, Ui.Paper, ui.Title, 1100f), Ui.Ink, 2f);
        ui.MakeButton(desk, "BACK", LowLeft, new Vector2(80f, 40f), () => back(), 280f, 70f);
        return desk;
    }

    // ---- during the run -----------------------------------------------------------------------------

    public void StartHud()
    {
        Drop(ref page);
        Drop(ref over);
        Drop(ref hud);
        OnBack = null;
        hud = ui.Group(ui.Root);
        shown = shownRings = -1;
        toastFor = deltaFor = 0f;
        timer = ui.Outline(ui.Label(hud, "0:00.00", 110, Top, new Vector2(0f, -16f), Ui.Paper, ui.Title), Ui.Ink, 4f);
        ui.Image(hud, "white", Top, new Vector2(0f, -164f), new Vector2(200f, 10f), Ui.Red);
        var tag = ui.Image(hud, "tag", TopLeft, new Vector2(60f, -50f), new Vector2(170f, 44f)).rectTransform;
        check = ui.Label(tag, "", 28, Mid, new Vector2(0f, 1f), Ui.Paper, ui.Condensed, TextAnchor.MiddleCenter, 170f);
        splitText = ui.Outline(ui.Label(hud, "", 36, TopLeft, new Vector2(60f, -106f), Ui.Paper, ui.Condensed, TextAnchor.MiddleLeft, 500f), Ui.Ink, 2f);
        delta = ui.Outline(ui.Label(hud, "", 56, TopLeft, new Vector2(58f, -146f), Ui.Green, ui.Title, TextAnchor.MiddleLeft, 500f), Ui.Ink, 2f);
        string where = game.Mode switch
        {
            Mode.Cup => L.F("RACE {0}/4", game.Cup.race + 1),
            Mode.NoFalls => L.F("{0} IN A ROW", game.Streak),
            Mode.Daily => L.T("COURSE OF THE DAY"),
            Mode.Built => L.T("YOUR COURSE"),
            _ => $"{game.Index / 4 + 1}-{game.Index % 4 + 1}  {L.T(game.Card.title)}"
        };
        ui.Outline(ui.Label(hud, where, 36, TopRight, new Vector2(-60f, -46f), Ui.Paper, ui.Condensed, TextAnchor.MiddleRight, 700f), Ui.Ink, 2f);
        int all = game.Track.Course.rings;
        rings = new Image[all];
        for (int i = 0; i < all; i++) rings[i] = ui.Image(hud, "route_off", TopRight, new Vector2(-60f - (all - 1 - i) * 50f, -98f), new Vector2(42f, 42f));

        speed = ui.Outline(ui.Label(hud, "", 64, LowRight, new Vector2(-60f, 64f), Ui.Paper, ui.Title, TextAnchor.MiddleRight, 300f), Ui.Ink, 3f);
        ui.Image(hud, "white", LowRight, new Vector2(-60f, 48f), new Vector2(240f, 12f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.5f));
        speedBar = ui.Image(hud, "white", LowRight, new Vector2(-60f, 48f), new Vector2(0f, 12f), Ui.Cyan);

        ui.Image(hud, "white", Mid, Vector2.zero, new Vector2(10f, 10f), Ui.Ink);
        ui.Image(hud, "white", Mid, Vector2.zero, new Vector2(4f, 4f), Ui.Paper);
        aim = ui.Image(hud, "aim", LowLeft, Vector2.zero, new Vector2(84f, 84f)).rectTransform;
        aim.pivot = Mid;

        chase = ui.Group(hud).gameObject;
        ui.Image(chase.transform, "white", Low, new Vector2(0f, 60f), new Vector2(700f, 10f), new Color(Ui.Ink.r, Ui.Ink.g, Ui.Ink.b, 0.6f));
        wakeMark = ui.Image(chase.transform, "white", Low, new Vector2(-350f, 45f), new Vector2(26f, 40f), Ui.Red).rectTransform;
        youMark = ui.Image(chase.transform, "route_on", Low, new Vector2(0f, 43f), new Vector2(44f, 44f)).rectTransform;
        gap = ui.Outline(ui.Label(chase.transform, "", 34, Low, new Vector2(0f, 96f), Ui.Paper, ui.Condensed), Ui.Ink, 2f);

        toast = ui.Outline(ui.Label(hud, "", 64, Mid, new Vector2(0f, 220f), Ui.Gold, ui.Title), Ui.Ink, 3f);
        count = ui.Outline(ui.Label(hud, "", 260, Mid, new Vector2(0f, 40f), Ui.Paper, ui.Title), Ui.Ink, 6f);
        string say = game.Card && game.Mode is Mode.Trial && Me.best[game.Index] <= 0f ? Controls.Told(L.T(game.Card.tip)) : "";
        tip = ui.Lines(hud, say, 38, Low, new Vector2(0f, 150f), Ui.Paper, new Vector2(1200f, 110f), TextAnchor.MiddleCenter, ui.Condensed);
        ui.Outline(tip, Ui.Ink, 3f);
        tipFor = 9f;
        veil.SetAsLastSibling();
    }

    public void Hud(float time, Runner r, float lead)
    {
        if (!hud) return;
        ref var b = ref r.Body;
        timer.text = time > 0f ? Clock.Text(time) : "0:00.00";
        if (shown != b.check) { shown = b.check; check.text = $"{shown}/{game.Track.Course.spawns.Count - 1}"; }
        if (shownRings != b.rings) { shownRings = b.rings; for (int i = 0; i < rings.Length; i++) rings[i].sprite = Ui.Sprite((b.rings >> i & 1) == 1 ? "route_on" : "route_off"); }
        float v = r.Speed;
        speed.text = v.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        speedBar.rectTransform.sizeDelta = new Vector2(Mathf.Clamp01(v / 19f) * 240f, 12f);
        speedBar.color = v > 14f ? Ui.Gold : Ui.Cyan;
        bool on = false;
        if (r.Aim >= 0 && Camera.main)
        {
            var at = Camera.main.WorldToScreenPoint(r.AimAt);
            on = at.z > 0f;
            aim.position = new Vector3(at.x, at.y, 0f);
            aim.localScale = Vector3.one * (b.Hooked ? 0.7f : 1f + Mathf.Sin(Time.time * 6f) * 0.08f);
        }
        if (aim.gameObject.activeSelf != on) aim.gameObject.SetActive(on);
        if (chase.activeSelf != lead >= 0f) chase.SetActive(lead >= 0f);
        if (lead < 0f) return;
        float k = Mathf.Clamp01(lead / 50f);
        youMark.anchoredPosition = new Vector2(-350f + k * 700f, 43f);
        gap.text = L.F("{0} m ahead", Mathf.Max(0, Mathf.RoundToInt(lead)));
        gap.color = lead < 10f ? Ui.Red : Ui.Paper;
    }

    public void Count(string text)
    {
        if (!count || count.text == text) return;
        count.text = text;
        pop = 1f;
    }

    public void Toast(string text, Color color) { if (!toast) return; toast.text = text; toast.color = color; toastFor = 1.7f; }

    public void Split(float time, float old)
    {
        splitText.text = Clock.Text(time);
        delta.text = old > 0f ? Clock.Delta(time - old) : "";
        delta.color = time <= old ? Ui.Green : Ui.Red;
        deltaFor = 4f;
    }

    public void Tick(float dt)
    {
        Listen();
        if (flash > 0f)
        {
            flash = Mathf.MoveTowards(flash, 0f, dt * 3.5f);
            light.color = new Color(Ui.Paper.r, Ui.Paper.g, Ui.Paper.b, flash * flash * 0.9f);
            if (flash <= 0f) light.gameObject.SetActive(false);
        }
        if (!hud) return;
        pop = Mathf.MoveTowards(pop, 0f, dt * 3f);
        count.rectTransform.localScale = Vector3.one * (1f + pop * 0.3f);
        if (count.text != "" && !char.IsDigit(count.text[0]) && pop <= 0f) count.text = "";
        if ((toastFor -= dt) <= 0f && toast.text != "") toast.text = "";
        if ((deltaFor -= dt) <= 0f && splitText.text != "") splitText.text = delta.text = "";
        if ((tipFor -= dt) <= 0f && tip.text != "") tip.text = "";
    }

    public void Pause()
    {
        Drop(ref over);
        over = ui.Group(ui.Root);
        over.gameObject.AddComponent<PageIn>().Fresh = true;
        OnBack = game.Resume;
        asking = null;
        Dim(over);
        var card = ui.Image(over, "card", Mid, Vector2.zero, new Vector2(560f, 684f)).rectTransform;
        ui.Fit(card, "PAUSED", 96, Top, new Vector2(0f, -36f), Ui.Ink, 500f, ui.Title);
        var resume = ui.MakeButton(card, "RESUME", Top, new Vector2(0f, -196f), game.Resume, 460f);
        ui.MakeButton(card, "RESTART", Top, new Vector2(0f, -300f), game.Again, 460f);
        ui.MakeButton(card, "OPTIONS", Top, new Vector2(0f, -404f), () => Options(0), 460f);
        ui.MakeButton(card, "MENU", Top, new Vector2(0f, -508f), game.Menu, 460f);
        Focus(over, resume);
    }

    public void Close() { Drop(ref over); OnBack = null; }

    // ---- results ------------------------------------------------------------------------------------

    public void Results(Result r)
    {
        Drop(ref hud);
        var p = Open(game.Menu, "RESULTS");
        Dim(p);
        bool cup = game.Mode == Mode.Cup;
        var card = ui.Image(p, "card", Mid, new Vector2(-240f, 0f), new Vector2(980f, 980f)).rectTransform;
        string head = game.Mode switch
        {
            Mode.NoFalls => r.made ? "STILL UP" : "DOWN YOU GO",
            Mode.Cup => game.Cup.Over ? "CUP OVER" : L.F("RACE {0}/4", game.Cup.race),
            _ => r.made ? "FINISH" : "THE WAKE GOT YOU"
        };
        ui.Tag(card, head, TopLeft, new Vector2(44f, -40f));
        if (cup) Table(card, r); else Sums(card, r);

        var side = Ui.Place(new GameObject("Side", typeof(RectTransform)), p, Mid, new Vector2(560f, 0f), new Vector2(480f, 900f));
        Button first = null;
        int n = 0;
        void Add(string text, Action go) { var b = ui.MakeButton(side, text, Top, new Vector2(0f, -40f - n++ * 108f), () => go(), 480f, 92f); if (!first) first = b; }
        bool next = game.Mode == Mode.Trial && game.Index + 1 < Profile.Courses && Me.Open(game.Index + 1);
        if (cup && !game.Cup.Over) Add("NEXT RACE", game.NextRace);
        else if (game.Mode == Mode.NoFalls && r.made && game.Index + 1 < Profile.Courses) Add("KEEP GOING", game.Onwards);
        else
        {
            if (next && r.made) Add("NEXT COURSE", game.Next);
            Add("AGAIN", game.Again);
        }
        if (game.Mode == Mode.Trial) Add("WORLDS", () => { game.Menu(); world = game.Index / Profile.PerWorld; Worlds(); });
        if (game.Mode == Mode.Built) Add("BUILD", () => { game.Menu(); Build(); });
        Add("MENU", game.Menu);
        float y = -60f - n * 108f;
        foreach (var f in r.feats.Take(4))
        {
            var b = ui.Image(side, "tile_on", Top, new Vector2(0f, y), new Vector2(480f, 76f)).rectTransform;
            ui.Image(b, "route_on", TopLeft, new Vector2(16f, -16f), new Vector2(44f, 44f));
            Put(b, f.Name, 32, 74f, 16f, Ui.Ink, ui.Condensed, 390f);
            y -= 84f;
        }
        Focus(p, first);
    }

    void Sums(Transform card, Result r)
    {
        bool falls = game.Mode == Mode.NoFalls;
        float par = game.Mode == Mode.Trial ? game.Card.par : 0f;
        ui.Fit(card, falls ? game.Streak.ToString() : r.made ? Clock.Text(r.time) : L.F("{0} m", Mathf.RoundToInt(game.Track.Course.AlongAt(Mathf.Max(0, r.reached == 0 ? 0 : game.Track.Course.cuts[r.reached - 1])))), 150, Top, new Vector2(0f, -84f), Ui.Ink, 860f, ui.Title);
        string note = falls ? r.record ? "NEW BEST" : L.F("BEST {0}", Me.flawless) : !r.made ? "Run, do not look back" : r.record ? "NEW BEST" : r.before > 0f ? L.F("BEST {0}", Clock.Text(r.before)) : " ";
        ui.Fit(card, note, 40, Top, new Vector2(0f, -286f), r.record ? Ui.Red : Ui.Ink, 860f, ui.Condensed);
        if (par > 0f && r.made)
        {
            var m = Clock.For(r.time, par);
            var all = new[] { Medal.Bronze, Medal.Silver, Medal.Gold, Medal.Wake };
            for (int i = 0; i < 4; i++)
            {
                var img = ui.Image(card, "medal_" + all[i].ToString().ToLower(), Top, new Vector2(-270f + i * 180f, -352f), Vector2.one * (all[i] == m ? 124f : 96f));
                if (all[i] > m) img.color = new Color(1f, 1f, 1f, 0.22f);
                ui.Fit(card, all[i] == Medal.Bronze ? " " : Clock.Text(Clock.Need(all[i], par)), 28, Top, new Vector2(-270f + i * 180f, -482f), Soft, 170f, ui.Condensed);
            }
        }
        for (int i = 0; i < r.splits.Count && i < 9; i++)
        {
            float y = 540f + i * 38f;
            Put(card, r.made && i == r.splits.Count - 1 ? L.T("FINISH") : L.F("CHECKPOINT {0}", i + 1), 30, 90f, y, Ui.Ink, ui.Condensed, 340f);
            Put(card, Clock.Text(r.splits[i]), 30, 460f, y, Ui.Ink, ui.Condensed, 200f);
            float old = r.old != null ? r.old[i] : 0f;
            if (old > 0f) Put(card, Clock.Delta(r.splits[i] - old), 30, 690f, y, r.splits[i] <= old ? Ui.Green : Ui.Red, ui.Condensed, 200f, TextAnchor.MiddleRight);
        }
        int rings = game.Track.Course.rings;
        for (int i = 0; i < rings; i++) ui.Image(card, (r.rings >> i & 1) == 1 ? "route_on" : "route_off", LowLeft, new Vector2(90f + i * 50f, 36f), new Vector2(42f, 42f));
        ui.Fit(card, falls ? L.F("Total time {0}", Clock.Text(game.Total)) : L.F("Falls {0}", r.falls), 34, LowRight, new Vector2(-90f, 36f), Ui.Ink, 420f, ui.Condensed, TextAnchor.MiddleRight);
    }

    void Table(Transform card, Result r)
    {
        string Who(int i) => i == 0 ? L.T("You") : Cup.Rivals[i - 1];
        var cup = game.Cup;
        Put(card, "This race", 34, 60f, 110f, Soft);
        for (int i = 0; i < 6; i++)
        {
            int who = r.order[i];
            Put(card, $"{i + 1}", 38, 60f, 158f + i * 50f, Soft, ui.Condensed, 50f);
            Put(card, Who(who), 38, 116f, 158f + i * 50f, who == 0 ? Ui.Red : Ui.Ink, ui.Condensed, 400f);
            Put(card, Clock.Text(cup.last[who]), 38, 560f, 158f + i * 50f, Ui.Ink, ui.Condensed, 200f, TextAnchor.MiddleRight);
            Put(card, "+" + Cup.Prize[i], 38, 800f, 158f + i * 50f, Ui.Green, ui.Condensed, 110f, TextAnchor.MiddleRight);
        }
        ui.Image(card, "white", Top, new Vector2(0f, -482f), new Vector2(860f, 4f), Soft);
        Put(card, "The cup", 34, 60f, 504f, Soft);
        var table = cup.Table();
        for (int i = 0; i < 6; i++)
        {
            int who = table[i];
            Put(card, $"{i + 1}", 44, 60f, 556f + i * 58f, Soft, ui.Title, 50f);
            Put(card, Who(who), 44, 116f, 556f + i * 58f, who == 0 ? Ui.Red : Ui.Ink, ui.Title, 460f);
            Put(card, cup.points[who].ToString(), 44, 800f, 556f + i * 58f, Ui.Ink, ui.Title, 110f, TextAnchor.MiddleRight);
            if (cup.Over && i < 3) ui.Image(card, "medal_" + new[] { "gold", "silver", "bronze" }[i], TopLeft, new Vector2(620f, -556f - i * 58f), new Vector2(52f, 52f));
        }
    }

#if UNITY_EDITOR
    public void Test(string name)
    {
        switch (name)
        {
            case "title": Title(); break;
            case "worlds": Worlds(); break;
            case "cups": Cups(); break;
            case "nofalls": NoFalls(); break;
            case "daily": Daily(); break;
            case "build": Build(); break;
            case "trophies": Trophies(); break;
            case "options": Options(0); break;
            case "keys": KeysPage(0); break;
            default: if (int.TryParse(name, out int w)) { world = w; Worlds(); } break;
        }
    }
#endif
}
