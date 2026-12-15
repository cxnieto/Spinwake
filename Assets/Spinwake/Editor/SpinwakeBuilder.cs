using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;
using Random = System.Random;

public static class SpinwakeBuilder
{
    const string Root = "Assets/Spinwake", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Course.unity";
    const float WaterY = -5f;

    static readonly Color Coral = new(1f, 0.42f, 0.42f), Sun = new(1f, 0.82f, 0.4f), Teal = new(0.18f, 0.77f, 0.71f),
        Violet = new(0.56f, 0.49f, 1f), Sky = new(0.36f, 0.7f, 0.98f), Cream = new(1f, 0.97f, 0.9f), Ink = new(0.13f, 0.11f, 0.24f);

    static Shader lit;
    static Material tile, stripes, checker, pillar, water, cloud, white, ink, glass;
    static readonly Dictionary<Color, Material> solids = new();
    static Mesh cylinder;
    static Transform course;
    static readonly List<Transform> spawns = new();
    static readonly Random rng = new(21);

    [MenuItem("Spinwake/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Folder(Root);
        AssetDatabase.DeleteAsset(Gen);
        Folder(Gen);
        Folder(Root + "/Scenes");
        ImportArt();
        lit = Shader.Find("Universal Render Pipeline/Lit");
        solids.Clear();
        spawns.Clear();
        cylinder = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateMaterials();
        ParticleMaterials();
        Environment();
        course = new GameObject("Course").transform;
        var finish = BuildCourse();
        Decorate();

        var runner = BuildRunner();
        var menuCam = Cam("Menu Camera");
        var orbit = menuCam.gameObject.AddComponent<Orbit>();
        orbit.center = new Vector3(0f, 3f, 82f);
        orbit.radius = 78f;
        orbit.height = 30f;

        var game = new GameObject("Spinwake").AddComponent<CourseGame>();
        game.runner = runner;
        game.spawns = spawns.ToArray();
        game.menuCamera = menuCam;
        game.finishFx = finish;
        game.fallY = WaterY + 1.5f;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Spinwake";
        PlayerSettings.bundleVersion = "1.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Spinwake: course built. Press Play.");
    }

    [MenuItem("Spinwake/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Spinwake.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Spinwake build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        int i = path.LastIndexOf('/');
        AssetDatabase.CreateFolder(path[..i], path[(i + 1)..]);
    }

    static void ImportArt()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Resources" }))
        {
            if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) is not TextureImporter importer) continue;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
    }

    static Texture2D Tex(string name, int w, int h, Func<int, int, Color> f, FilterMode filter = FilterMode.Trilinear)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = filter, anisoLevel = 8 };
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x, y);
        t.SetPixels(px);
        t.Apply(true);
        AssetDatabase.CreateAsset(t, $"{Gen}/{name}.asset");
        return t;
    }

    static Material Mat(string name, Color color, float smooth = 0.25f, Texture2D tex = null, Vector2? tiling = null, Color? emission = null)
    {
        var m = new Material(lit) { name = name };
        m.SetColor("_BaseColor", color);
        m.SetFloat("_Smoothness", smooth);
        if (tex)
        {
            m.SetTexture("_BaseMap", tex);
            if (tiling.HasValue) m.SetTextureScale("_BaseMap", tiling.Value);
        }
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        AssetDatabase.CreateAsset(m, $"{Gen}/{name}.mat");
        return m;
    }

    static Material Solid(Color c)
    {
        if (!solids.TryGetValue(c, out var m))
            solids[c] = m = Mat($"M_Solid_{ColorUtility.ToHtmlStringRGB(c)}", c, 0.35f);
        return m;
    }

    static void CreateMaterials()
    {
        var tileTex = Tex("T_Tile", 128, 128, (x, y) =>
        {
            bool grout = x % 64 < 3 || y % 64 < 3;
            float n = Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.04f;
            return grout ? new Color(0.86f, 0.82f, 0.78f) : new Color(1f - n, 0.97f - n, 0.92f - n);
        });
        var stripeTex = Tex("T_Stripes", 64, 64, (x, y) => ((x + y) / 16) % 2 == 0 ? Coral : Cream);
        var checkTex = Tex("T_Checker", 8, 2, (x, y) => (x + y) % 2 == 0 ? Color.white : Ink, FilterMode.Point);
        var waterTex = Tex("T_Water", 128, 128, (x, y) =>
        {
            float a = Mathf.Sin((x + Mathf.Sin(y * 0.098f) * 6f) * 0.098f) * Mathf.Sin((y + Mathf.Sin(x * 0.049f) * 9f) * 0.098f);
            float crest = Mathf.SmoothStep(0.55f, 0.9f, a);
            return Color.Lerp(new Color(0.16f, 0.62f, 0.86f), new Color(0.85f, 0.97f, 1f), crest * 0.7f);
        });

        tile = Mat("M_Tile", Color.white, 0.3f, tileTex, new Vector2(1f, 1f));
        stripes = Mat("M_Stripes", Color.white, 0.35f, stripeTex);
        checker = Mat("M_Checker", Color.white, 0.3f, checkTex);
        pillar = Mat("M_Pillar", new Color(0.52f, 0.6f, 0.78f), 0.15f);
        water = Mat("M_Water", Color.white, 0.92f, waterTex, new Vector2(40f, 40f));
        cloud = Mat("M_Cloud", Color.white, 0f, null, null, new Color(0.35f, 0.38f, 0.45f));
        white = Mat("M_White", Cream, 0.4f);
        ink = Mat("M_Ink", Ink, 0.5f);
        glass = Mat("M_Glow", Sun, 0.8f, null, null, Sun * 1.6f);
    }

    static void ParticleMaterials()
    {
        Folder(Root + "/Resources/FX");
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        var soft = new Material(shader) { name = "M_Soft" };
        soft.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Resources/FX/soft_dot.png"));
        soft.SetFloat("_Surface", 1f);
        soft.SetFloat("_Blend", 0f);
        soft.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        soft.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        soft.SetFloat("_ZWrite", 0f);
        soft.SetOverrideTag("RenderType", "Transparent");
        soft.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        soft.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.DeleteAsset(Root + "/Resources/FX/M_Soft.mat");
        AssetDatabase.CreateAsset(soft, Root + "/Resources/FX/M_Soft.mat");
        var confetti = new Material(shader) { name = "M_Confetti" };
        AssetDatabase.DeleteAsset(Root + "/Resources/FX/M_Confetti.mat");
        AssetDatabase.CreateAsset(confetti, Root + "/Resources/FX/M_Confetti.mat");
    }

    static void Environment()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.95f, 0.86f);
        sun.intensity = 1.35f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.75f;
        sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        RenderSettings.sun = sun;

        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "M_Sky" };
        sky.SetFloat("_SunSize", 0.035f);
        sky.SetFloat("_AtmosphereThickness", 0.55f);
        sky.SetColor("_SkyTint", new Color(0.55f, 0.72f, 1f));
        sky.SetColor("_GroundColor", new Color(0.55f, 0.75f, 0.9f));
        sky.SetFloat("_Exposure", 1.25f);
        AssetDatabase.CreateAsset(sky, $"{Gen}/M_Sky.mat");
        RenderSettings.skybox = sky;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.66f, 0.76f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.78f, 0.74f, 0.82f);
        RenderSettings.ambientGroundColor = new Color(0.42f, 0.5f, 0.58f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 90f;
        RenderSettings.fogEndDistance = 330f;
        RenderSettings.fogColor = new Color(0.74f, 0.86f, 0.97f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = Profile();

        var sea = GameObject.CreatePrimitive(PrimitiveType.Plane);
        sea.name = "Sea";
        Object.DestroyImmediate(sea.GetComponent<Collider>());
        sea.transform.position = new Vector3(0f, WaterY, 70f);
        sea.transform.localScale = new Vector3(80f, 1f, 80f);
        sea.GetComponent<Renderer>().sharedMaterial = water;
        sea.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        sea.AddComponent<Drift>().speed = new Vector2(0.004f, 0.0025f);
    }

    static VolumeProfile Profile()
    {
        string path = Gen + "/SpinwakeProfile.asset";
        AssetDatabase.DeleteAsset(path);
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.05f);
        bloom.intensity.Override(0.45f);
        bloom.scatter.Override(0.6f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(0.15f);
        color.saturation.Override(14f);
        color.contrast.Override(8f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.18f);
        vignette.smoothness.Override(0.5f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    static GameObject Part(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        var col = go.GetComponent<Collider>();
        if (type == PrimitiveType.Cylinder)
        {
            Object.DestroyImmediate(col);
            if (collider) go.AddComponent<MeshCollider>().sharedMesh = cylinder;
        }
        else if (!collider) Object.DestroyImmediate(col);
        return go;
    }

    static Transform Group(string name, Vector3 pos, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent ? parent : course, false);
        t.localPosition = pos;
        return t;
    }

    static void Pillar(Vector3 top, float radius)
    {
        float h = top.y - WaterY + 1f;
        Part(PrimitiveType.Cylinder, "Pillar", course, new Vector3(top.x, top.y - h * 0.5f, top.z), new Vector3(radius * 2f, h * 0.5f, radius * 2f), pillar, false);
    }

    static Transform Block(string name, Vector3 center, Vector3 size, Color rim, bool pillars = true)
    {
        var g = Group(name, center);
        Part(PrimitiveType.Cube, "Base", g, new Vector3(0f, -size.y * 0.5f, 0f), size, Solid(rim));
        var cap = Part(PrimitiveType.Cube, "Top", g, new Vector3(0f, -0.06f, 0f), new Vector3(size.x - 0.4f, 0.2f, size.z - 0.4f), tile, false);
        var mat = new Material(tile) { name = $"M_Tile_{name}" };
        mat.SetTextureScale("_BaseMap", new Vector2((size.x - 0.4f) / 2f, (size.z - 0.4f) / 2f));
        AssetDatabase.CreateAsset(mat, $"{Gen}/{mat.name}.mat");
        cap.GetComponent<Renderer>().sharedMaterial = mat;
        if (pillars)
        {
            float r = Mathf.Min(size.x, size.z) * 0.22f;
            Pillar(center - Vector3.up * size.y, r);
        }
        return g;
    }

    static Transform Disc(string name, Transform parent, Vector3 pos, float radius, Color rim, Material top, float thick = 0.8f)
    {
        var g = Group(name, pos, parent);
        Part(PrimitiveType.Cylinder, "Base", g, new Vector3(0f, -thick * 0.5f, 0f), new Vector3(radius * 2f, thick * 0.5f, radius * 2f), Solid(rim));
        Part(PrimitiveType.Cylinder, "Top", g, new Vector3(0f, -0.06f, 0f), new Vector3(radius * 2f - 0.4f, 0.1f, radius * 2f - 0.4f), top, false);
        return g;
    }

    static Rigidbody Kinematic(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        return rb;
    }

    static void Checkpoint(int index, Vector3 center, Vector3 size, Color rim)
    {
        Block($"Checkpoint {index}", center, size, rim);
        var spawn = Group($"Spawn {index}", center + new Vector3(0f, 0.05f, -size.z * 0.25f));
        spawns.Add(spawn);
        Gate($"Gate {index}", center + new Vector3(0f, 0f, -size.z * 0.5f + 0.6f), size.x - 1f, 4.2f, rim, false);
        var trigger = Group($"Trigger {index}", center + new Vector3(0f, 2f, 0f));
        var box = trigger.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(size.x, 4f, size.z);
        trigger.gameObject.AddComponent<global::Checkpoint>().index = index;
    }

    static Transform Gate(string name, Vector3 at, float width, float height, Color color, bool finish)
    {
        var g = Group(name, at);
        foreach (float side in new[] { -1f, 1f })
        {
            Part(PrimitiveType.Cylinder, "Post", g, new Vector3(side * width * 0.5f, height * 0.5f, 0f), new Vector3(0.5f, height * 0.5f, 0.5f), Solid(color));
            Part(PrimitiveType.Sphere, "Knob", g, new Vector3(side * width * 0.5f, height + 0.2f, 0f), Vector3.one * 0.8f, glass, false);
        }
        var beam = Part(PrimitiveType.Cube, "Beam", g, new Vector3(0f, height, 0f), new Vector3(width, finish ? 1.4f : 0.5f, 0.4f), finish ? checker : white, false);
        if (finish)
        {
            var m = new Material(checker) { name = "M_FinishBanner" };
            m.SetTextureScale("_BaseMap", new Vector2(width / 1.4f, 1f));
            AssetDatabase.CreateAsset(m, $"{Gen}/{m.name}.mat");
            beam.GetComponent<Renderer>().sharedMaterial = m;
        }
        return g;
    }

    static Transform BuildCourse()
    {
        Block("Start", new Vector3(0f, 0f, 0f), new Vector3(10f, 1.2f, 12f), Teal);
        spawns.Add(Group("Spawn 0", new Vector3(0f, 0.05f, -3.5f)));
        Gate("Start Gate", new Vector3(0f, 0f, 5.4f), 9f, 4.6f, Teal, false);

        float[] padX = { -1.8f, 1.6f, -1.2f, 1.9f };
        for (int i = 0; i < padX.Length; i++)
        {
            var pos = new Vector3(padX[i], 0f, 10.5f + i * 5f);
            Disc($"Hop {i + 1}", course, pos, 1.7f, i % 2 == 0 ? Sun : Coral, tile, 1f);
            Pillar(pos - Vector3.up, 0.6f);
        }

        Checkpoint(1, new Vector3(0f, 0f, 32f), new Vector3(9f, 1.2f, 7f), Coral);

        var arena = new Vector3(0f, 0f, 45.5f);
        Disc("Sweeper Arena", course, arena, 8f, Violet, tile, 1.2f);
        Pillar(arena - Vector3.up * 1.2f, 3f);
        Sweeper("Low Sweeper", arena + Vector3.up * 0.55f, 15f, 0.7f, 75f, Coral, 9f);
        Sweeper("High Sweeper", arena + Vector3.up * 2.3f, 13f, 0.55f, -48f, Sun, 9f);

        Checkpoint(2, new Vector3(0f, 0f, 59f), new Vector3(9f, 1.2f, 7f), Violet);

        float[] periods = { 2.8f, 3.4f, 2.4f };
        for (int i = 0; i < 3; i++)
        {
            var g = Group($"Slider {i + 1}", new Vector3(0f, 0f, 66.5f + i * 5f));
            Part(PrimitiveType.Cube, "Base", g, new Vector3(0f, -0.35f, 0f), new Vector3(3.2f, 0.7f, 3.2f), Solid(Teal));
            Part(PrimitiveType.Cube, "Top", g, new Vector3(0f, -0.04f, 0f), new Vector3(2.8f, 0.15f, 2.8f), stripes, false);
            Kinematic(g.gameObject);
            var s = g.gameObject.AddComponent<Slider>();
            s.offset = new Vector3(3.6f, 0f, 0f);
            s.period = periods[i];
            s.phase = i * 0.37f;
        }

        Checkpoint(3, new Vector3(0f, 0f, 84f), new Vector3(9f, 1.2f, 7f), Teal);

        var bridge = Group("Bridge", new Vector3(0f, 0f, 99.5f));
        Part(PrimitiveType.Cube, "Deck", bridge, new Vector3(0f, -0.4f, 0f), new Vector3(2.6f, 0.8f, 24f), Solid(Sun));
        var deckTop = Part(PrimitiveType.Cube, "Top", bridge, new Vector3(0f, -0.05f, 0f), new Vector3(2.2f, 0.15f, 23.6f), stripes, false);
        var deckMat = new Material(stripes) { name = "M_BridgeStripes" };
        deckMat.SetTextureScale("_BaseMap", new Vector2(1f, 10f));
        AssetDatabase.CreateAsset(deckMat, $"{Gen}/{deckMat.name}.mat");
        deckTop.GetComponent<Renderer>().sharedMaterial = deckMat;
        for (int i = 0; i < 4; i++) Pillar(new Vector3(0f, -0.8f, 90f + i * 6.3f), 0.6f);
        float[] hammerPhase = { 0f, 0.33f, 0.66f };
        for (int i = 0; i < 3; i++) Hammer(new Vector3(0f, 7.4f, 93.5f + i * 6f), hammerPhase[i], i % 2 == 0 ? Coral : Violet);

        Checkpoint(4, new Vector3(0f, 0f, 116f), new Vector3(9f, 1.2f, 7f), Sun);
        var padRoot = Group("Bounce Pad", new Vector3(0f, 0f, 118.4f));
        var visual = Group("Visual", Vector3.zero, padRoot);
        Part(PrimitiveType.Cylinder, "Ring", visual, new Vector3(0f, 0.08f, 0f), new Vector3(2.6f, 0.08f, 2.6f), Solid(Coral), false);
        Part(PrimitiveType.Cylinder, "Spring", visual, new Vector3(0f, 0.2f, 0f), new Vector3(2f, 0.05f, 2f), glass, false);
        var padTrigger = padRoot.gameObject.AddComponent<BoxCollider>();
        padTrigger.isTrigger = true;
        padTrigger.center = new Vector3(0f, 0.5f, 0f);
        padTrigger.size = new Vector3(2.2f, 1f, 2.2f);
        var pad = padRoot.gameObject.AddComponent<BouncePad>();
        pad.visual = visual;
        pad.launch = 13.5f;

        const float upper = 6f;
        Block("Upper Landing", new Vector3(0f, upper, 126f), new Vector3(9f, 1.2f, 7f), Coral);
        Color[] discColors = { Teal, Violet, Coral };
        float[] discSpeed = { 40f, -55f, 70f };
        for (int i = 0; i < 3; i++)
        {
            var pos = new Vector3(i == 1 ? 1.2f : -0.6f, upper, 136f + i * 8.6f);
            var pivot = Group($"Spinning Disc {i + 1}", pos);
            Kinematic(pivot.gameObject);
            pivot.gameObject.AddComponent<Spinner>().degreesPerSecond = discSpeed[i];
            Disc("Disc", pivot, Vector3.zero, 3.3f, discColors[i], stripes, 0.9f);
            Part(PrimitiveType.Cylinder, "Hub", pivot, new Vector3(0f, 0.12f, 0f), new Vector3(1.1f, 0.12f, 1.1f), glass, false);
            Pillar(pos - Vector3.up * 1.4f, 0.7f);
            Part(PrimitiveType.Cylinder, "Axle", course, pos - Vector3.up * 1.1f, new Vector3(1.4f, 0.3f, 1.4f), ink, false);
        }

        Block("Finish", new Vector3(0f, upper, 166f), new Vector3(12f, 1.2f, 14f), Sun);
        Gate("Finish Arch", new Vector3(0f, upper, 162.6f), 10f, 5.2f, Coral, true);
        var finishTrigger = Group("Finish Trigger", new Vector3(0f, upper + 2f, 163.6f));
        var ft = finishTrigger.gameObject.AddComponent<BoxCollider>();
        ft.isTrigger = true;
        ft.size = new Vector3(10f, 4f, 2f);
        finishTrigger.gameObject.AddComponent<global::Checkpoint>().finish = true;
        return Group("Finish FX", new Vector3(0f, upper + 0.2f, 166f));
    }

    static void Sweeper(string name, Vector3 at, float length, float thick, float speed, Color color, float knock)
    {
        var pivot = Group(name, at);
        Kinematic(pivot.gameObject);
        var spinner = pivot.gameObject.AddComponent<Spinner>();
        spinner.degreesPerSecond = speed;
        spinner.knock = knock;
        Part(PrimitiveType.Cube, "Arm", pivot, Vector3.zero, new Vector3(length, thick, thick), stripes);
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Sphere, "Cap", pivot, new Vector3(side * length * 0.5f, 0f, 0f), Vector3.one * (thick * 1.5f), Solid(color));
        if (at.y < 1f)
            Part(PrimitiveType.Cylinder, "Hub", pivot, new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 1.2f, 1.6f), Solid(color));
    }

    static void Hammer(Vector3 pivotPos, float phase, Color color)
    {
        var frame = Group("Hammer Frame", new Vector3(0f, 0f, pivotPos.z));
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cylinder, "Leg", frame, new Vector3(side * 6.4f, pivotPos.y * 0.5f - 2.5f, 0f), new Vector3(0.45f, pivotPos.y * 0.5f + 2.5f, 0.45f), white, false);
        Part(PrimitiveType.Cylinder, "Top", frame, new Vector3(0f, pivotPos.y, 0f), new Vector3(0.45f, 6.4f, 0.45f), white, false).transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

        var pivot = Group("Hammer", pivotPos);
        Kinematic(pivot.gameObject);
        var p = pivot.gameObject.AddComponent<Pendulum>();
        p.amplitude = 62f;
        p.period = 2.6f;
        p.phase = phase;
        Part(PrimitiveType.Cylinder, "Rope", pivot, new Vector3(0f, -3f, 0f), new Vector3(0.18f, 3f, 0.18f), ink, false);
        var head = Part(PrimitiveType.Cylinder, "Head", pivot, new Vector3(0f, -6.2f, 0f), new Vector3(1.7f, 1.2f, 1.7f), Solid(color));
        head.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Object.DestroyImmediate(head.GetComponent<MeshCollider>());
        var c = head.AddComponent<CapsuleCollider>();
        c.direction = 1;
        c.height = 2f;
        c.radius = 0.5f;
        foreach (float side in new[] { -1f, 1f })
            Part(PrimitiveType.Cylinder, "Band", pivot, new Vector3(0f, -6.2f, side * 0.95f), new Vector3(1.8f, 0.1f, 1.8f), white, false)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
    }

    static void Decorate()
    {
        var clouds = Group("Clouds", Vector3.zero);
        for (int i = 0; i < 26; i++)
        {
            double a = rng.NextDouble() * Math.PI * 2.0;
            float r = 90f + (float)rng.NextDouble() * 110f;
            var c = Group($"Cloud {i}", new Vector3(Mathf.Cos((float)a) * r, 6f + (float)rng.NextDouble() * 30f, 80f + Mathf.Sin((float)a) * r), clouds);
            int puffs = 4 + rng.Next(4);
            float scale = 6f + (float)rng.NextDouble() * 8f;
            for (int k = 0; k < puffs; k++)
            {
                float t = k / (float)(puffs - 1) - 0.5f;
                float s = scale * (1f - Mathf.Abs(t) * 0.9f) * (0.8f + (float)rng.NextDouble() * 0.4f);
                var puff = Part(PrimitiveType.Sphere, "Puff", c, new Vector3(t * scale * 2.4f, s * 0.15f, (float)rng.NextDouble() * 3f), new Vector3(s * 1.3f, s, s), cloud, false);
                puff.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            c.gameObject.AddComponent<Drift>().speed = Vector2.zero;
            c.GetComponent<Drift>().bob = 1.2f;
            c.GetComponent<Drift>().bobSpeed = 0.2f + (float)rng.NextDouble() * 0.2f;
        }

        Color[] balloonColors = { Coral, Sun, Teal, Violet, Sky };
        var balloons = Group("Balloons", Vector3.zero);
        for (int i = 0; i < 14; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var b = Group($"Balloon {i}", new Vector3(side * (7f + (float)rng.NextDouble() * 5f), 9f + (float)rng.NextDouble() * 6f, 150f + i * 2.4f), balloons);
            Part(PrimitiveType.Sphere, "Body", b, Vector3.zero, new Vector3(1.4f, 1.7f, 1.4f), Mat($"M_Balloon_{i}", balloonColors[i % balloonColors.Length], 0.85f), false);
            Part(PrimitiveType.Cylinder, "String", b, new Vector3(0f, -2.3f, 0f), new Vector3(0.04f, 1.5f, 0.04f), ink, false);
            var d = b.gameObject.AddComponent<Drift>();
            d.speed = Vector2.zero;
            d.bob = 0.6f;
            d.bobSpeed = 0.8f + (float)rng.NextDouble() * 0.6f;
        }

        var buoys = Group("Buoys", Vector3.zero);
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            var b = Group($"Buoy {i}", new Vector3(side * (12f + (float)rng.NextDouble() * 14f), WaterY + 0.3f, i * 10f), buoys);
            Part(PrimitiveType.Sphere, "Float", b, Vector3.zero, new Vector3(1.6f, 1.2f, 1.6f), i % 3 == 0 ? stripes : Solid(balloonColors[i % 5]), false);
            var d = b.gameObject.AddComponent<Drift>();
            d.speed = Vector2.zero;
            d.bob = 0.25f;
            d.bobSpeed = 1.1f;
        }
    }

    static Runner BuildRunner()
    {
        var go = new GameObject("Runner");
        go.transform.position = spawns[0].position;
        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = 0.4f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        string matPath = $"{Gen}/PM_Runner.physicMaterial";
        var pm = new PhysicsMaterial("Runner") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f };
        AssetDatabase.CreateAsset(pm, matPath);
        capsule.sharedMaterial = pm;
        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 1f;
        var eye = new GameObject("Eye").transform;
        eye.SetParent(go.transform, false);
        eye.localPosition = new Vector3(0f, 1.6f, 0f);
        var cam = Cam("Player Camera");
        cam.transform.SetParent(eye, false);
        cam.nearClipPlane = 0.05f;
        var runner = go.AddComponent<Runner>();
        go.SetActive(false);
        return runner;
    }

    static Camera Cam(string name)
    {
        var cam = new GameObject(name) { tag = "MainCamera" }.AddComponent<Camera>();
        cam.fieldOfView = 75f;
        cam.farClipPlane = 600f;
        cam.gameObject.AddComponent<AudioListener>();
        var data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;
        data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
        return cam;
    }
}
