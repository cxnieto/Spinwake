using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = System.Random;

public static class SpinwakeBuilder
{
    const string Root = "Assets/Spinwake", Gen = Root + "/Generated", ScenePath = Root + "/Scenes/Course.unity";
    const float CloudY = -9f, Upper = 6f;

    static Material palette, cloud;
    static Transform course;
    static readonly List<Transform> spawns = new();
    static readonly Random rng = new(21);

    [MenuItem("Spinwake/Build Scene", priority = 0)]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        AssetDatabase.DeleteAsset(Gen);
        AssetDatabase.CreateFolder(Root, "Generated");
        spawns.Clear();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateMaterials();
        ParticleMaterials();
        Environment();
        course = new GameObject("Course").transform;
        var finish = BuildCourse();
        BuildShortcuts();
        Backdrop();

        var runner = BuildRunner();
        var menuCam = Cam("Menu Camera");
        var orbit = menuCam.gameObject.AddComponent<Orbit>();
        orbit.center = new Vector3(0f, 3f, 82f);
        orbit.radius = 74f;
        orbit.height = 26f;

        var game = new GameObject("Spinwake").AddComponent<CourseGame>();
        game.runner = runner;
        game.spawns = spawns.ToArray();
        game.menuCamera = menuCam;
        game.finishFx = finish;
        game.fallY = -3f;
        game.goldTime = 45f;
        game.silverTime = 68f;

        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/icon.png");
        if (icon) PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        PlayerSettings.companyName = "Christian Nieto";
        PlayerSettings.productName = "Spinwake";
        PlayerSettings.bundleVersion = "2.0.0";

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Spinwake: course built. Press Play.");
    }

    [MenuItem("Spinwake/Clear Records", priority = 40)]
    public static void ClearRecords()
    {
        foreach (string key in new[] { "Best", "Routes", "Split0", "Split1", "Split2", "Split3", "Split4" })
            PlayerPrefs.DeleteKey("Spinwake.v2." + key);
        PlayerPrefs.Save();
        Debug.Log("Spinwake: records cleared.");
    }

    [MenuItem("Spinwake/Build Windows", priority = 20)]
    public static void BuildWindows()
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(scenes, Path.Combine("Builds", "Windows", "Spinwake.exe"), BuildTarget.StandaloneWindows64, BuildOptions.None);
        BuildSummary s = report.summary;
        Debug.Log($"Spinwake build: {s.result}, errors={s.totalErrors}, warnings={s.totalWarnings}, size={s.totalSize / (1024 * 1024)} MB");
    }

    static Material Save(Material m)
    {
        AssetDatabase.CreateAsset(m, $"{Gen}/{m.name}.mat");
        return m;
    }

    static void CreateMaterials()
    {
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        palette = new Material(lit) { name = "M_Palette" };
        palette.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/palette.png"));
        palette.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Art/palette_glow.png"));
        palette.SetColor("_EmissionColor", Color.white * 1.6f);
        palette.EnableKeyword("_EMISSION");
        palette.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        palette.SetFloat("_Smoothness", 0.35f);
        palette.enableInstancing = true;
        Save(palette);

        cloud = new Material(lit) { name = "M_Cloud" };
        cloud.SetColor("_BaseColor", Color.white);
        cloud.SetFloat("_Smoothness", 0f);
        cloud.EnableKeyword("_EMISSION");
        cloud.SetColor("_EmissionColor", new Color(0.55f, 0.6f, 0.68f));
        cloud.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        Save(cloud);
    }

    static void ParticleMaterials()
    {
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
        AssetDatabase.DeleteAsset(Root + "/Resources/FX/M_Confetti.mat");
        AssetDatabase.CreateAsset(new Material(shader) { name = "M_Confetti" }, Root + "/Resources/FX/M_Confetti.mat");
    }

    static void Environment()
    {
        var sun = new GameObject("Sun").AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.97f, 0.92f);
        sun.intensity = 1.5f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sun.transform.rotation = Quaternion.Euler(52f, -40f, 0f);
        RenderSettings.sun = sun;

        var sky = new Material(Shader.Find("Skybox/Procedural")) { name = "M_Sky" };
        sky.SetFloat("_SunSize", 0.02f);
        sky.SetFloat("_AtmosphereThickness", 0.4f);
        sky.SetColor("_SkyTint", new Color(0.72f, 0.82f, 1f));
        sky.SetColor("_GroundColor", new Color(0.93f, 0.95f, 0.98f));
        sky.SetFloat("_Exposure", 1.35f);
        RenderSettings.skybox = Save(sky);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.78f, 0.84f, 0.95f);
        RenderSettings.ambientEquatorColor = new Color(0.86f, 0.88f, 0.92f);
        RenderSettings.ambientGroundColor = new Color(0.7f, 0.72f, 0.78f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogStartDistance = 70f;
        RenderSettings.fogEndDistance = 300f;
        RenderSettings.fogColor = new Color(0.9f, 0.93f, 0.98f);

        var vol = new GameObject("Global Volume").AddComponent<Volume>();
        vol.isGlobal = true;
        vol.sharedProfile = Profile();

        var sea = Model("CloudSea", null, new Vector3(0f, CloudY, 80f), Quaternion.identity, Collide.None);
        sea.GetComponent<MeshRenderer>().sharedMaterial = cloud;
        sea.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static VolumeProfile Profile()
    {
        string path = Gen + "/SpinwakeProfile.asset";
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(profile, path);
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.7f);
        bloom.scatter.Override(0.55f);
        profile.Add<Tonemapping>(true).mode.Override(TonemappingMode.Neutral);
        var color = profile.Add<ColorAdjustments>(true);
        color.postExposure.Override(-0.1f);
        color.contrast.Override(14f);
        color.saturation.Override(6f);
        var vignette = profile.Add<Vignette>(true);
        vignette.intensity.Override(0.16f);
        vignette.smoothness.Override(0.5f);
        foreach (var component in profile.components) AssetDatabase.AddObjectToAsset(component, profile);
        EditorUtility.SetDirty(profile);
        return profile;
    }

    enum Collide { None, Box, Mesh }

    static Mesh MeshOf(string name) =>
        AssetDatabase.LoadAllAssetsAtPath($"{Root}/Models/{name}.fbx").OfType<Mesh>().First();

    static GameObject Model(string name, Transform parent, Vector3 pos, Quaternion rot, Collide collide, Vector3? scale = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent ? parent : course, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = rot;
        go.transform.localScale = scale ?? Vector3.one;
        var mesh = MeshOf(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = palette;
        if (collide == Collide.Box)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
        }
        else if (collide == Collide.Mesh) go.AddComponent<MeshCollider>().sharedMesh = mesh;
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
        float h = top.y - CloudY + 2f;
        var p = Model("Pillar", null, top, Quaternion.identity, Collide.None, new Vector3(radius * 2f, h, radius * 2f));
        p.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
    }

    static Rigidbody Kinematic(GameObject go)
    {
        var rb = go.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        return rb;
    }

    static void Slab(string model, Vector3 center, float pillarRadius)
    {
        Model(model, null, center, Quaternion.identity, Collide.Box);
        if (pillarRadius > 0f) Pillar(center - Vector3.up * 1.2f, pillarRadius);
    }

    static void Checkpoint(int index, Vector3 center, string model = "Checkpoint")
    {
        Slab(model, center, 1.6f);
        spawns.Add(Group($"Spawn {index}", center + new Vector3(0f, 0.05f, -1.75f)));
        Model("Gate", null, center + new Vector3(0f, 0f, -2.9f), Quaternion.identity, Collide.Mesh);
        var trigger = Group($"Trigger {index}", center + new Vector3(0f, 2f, 0f));
        var box = trigger.gameObject.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(9f, 4f, 7f);
        trigger.gameObject.AddComponent<global::Checkpoint>().index = index;
    }

    static void Pad(string model, Vector3 at, float launch)
    {
        var root = Group(model, at);
        var visual = Group("Visual", Vector3.zero, root);
        Model(model, visual, Vector3.zero, Quaternion.identity, Collide.None);
        var trigger = root.gameObject.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0f, 0.5f, 0f);
        float size = model == "BouncePad" ? 2.2f : 1.6f;
        trigger.size = new Vector3(size, 1f, size);
        var pad = root.gameObject.AddComponent<BouncePad>();
        pad.visual = visual;
        pad.launch = launch;
    }

    static Transform BuildCourse()
    {
        Slab("Start", Vector3.zero, 2.2f);
        spawns.Add(Group("Spawn 0", new Vector3(0f, 0.05f, -3.5f)));
        Model("StartGate", null, new Vector3(0f, 0f, 5.4f), Quaternion.identity, Collide.Mesh);

        float[] padX = { -1.8f, 1.6f, -1.2f, 1.9f };
        for (int i = 0; i < padX.Length; i++)
        {
            var pos = new Vector3(padX[i], 0f, 10.5f + i * 5f);
            Model("Hop", null, pos, Quaternion.identity, Collide.Mesh);
            Pillar(pos - Vector3.up, 0.5f);
        }

        Checkpoint(1, new Vector3(0f, 0f, 32f));

        var arena = new Vector3(0f, 0f, 45.5f);
        Model("Arena", null, arena, Quaternion.identity, Collide.Mesh);
        Pillar(arena - Vector3.up * 1.2f, 2.6f);
        Sweeper("SweeperLow", arena + Vector3.up * 0.55f, 75f, 9f);
        Sweeper("SweeperHigh", arena + Vector3.up * 2.3f, -48f, 9f);

        Checkpoint(2, new Vector3(0f, 0f, 59f));

        float[] periods = { 2.8f, 3.4f, 2.4f };
        for (int i = 0; i < 3; i++)
        {
            var g = Group($"Slider {i + 1}", new Vector3(0f, 0f, 66.5f + i * 5f));
            Model("Slider", g, Vector3.zero, Quaternion.identity, Collide.Box);
            Kinematic(g.gameObject);
            var s = g.gameObject.AddComponent<Slider>();
            s.offset = new Vector3(3.6f, 0f, 0f);
            s.period = periods[i];
            s.phase = i * 0.37f;
        }

        Checkpoint(3, new Vector3(0f, 0f, 84f));

        Model("Bridge", null, new Vector3(0f, 0f, 99.5f), Quaternion.identity, Collide.Box);
        for (int i = 0; i < 4; i++) Pillar(new Vector3(0f, -0.8f, 90f + i * 6.3f), 0.5f);
        float[] hammerPhase = { 0f, 0.33f, 0.66f };
        for (int i = 0; i < 3; i++)
        {
            float z = 93.5f + i * 6f;
            Model("Gantry", null, new Vector3(0f, 0f, z), Quaternion.identity, Collide.Mesh);
            var pivot = Group("Hammer", new Vector3(0f, 7.4f, z));
            Model("Hammer", pivot, Vector3.zero, Quaternion.identity, Collide.None);
            var head = pivot.gameObject.AddComponent<CapsuleCollider>();
            head.direction = 0;
            head.center = new Vector3(0f, -6.2f, 0f);
            head.height = 2f;
            head.radius = 0.85f;
            Kinematic(pivot.gameObject);
            var p = pivot.gameObject.AddComponent<Pendulum>();
            p.amplitude = 62f;
            p.period = 2.6f;
            p.phase = hammerPhase[i];
        }

        Checkpoint(4, new Vector3(0f, 0f, 116f));
        Pad("BouncePad", new Vector3(0f, 0f, 118.4f), 13.5f);

        Slab("Landing", new Vector3(0f, Upper, 126f), 1.6f);
        float[] discSpeed = { 40f, -55f, 70f };
        for (int i = 0; i < 3; i++)
        {
            var pos = new Vector3(i == 1 ? 1.2f : -0.6f, Upper, 136f + i * 8.6f);
            var pivot = Group($"Spinning Disc {i + 1}", pos);
            Kinematic(pivot.gameObject);
            pivot.gameObject.AddComponent<Spinner>().degreesPerSecond = discSpeed[i];
            Model("SpinDisc", pivot, Vector3.zero, Quaternion.identity, Collide.Mesh);
            Pillar(pos - Vector3.up * 1.4f, 0.6f);
        }

        Slab("Finish", new Vector3(0f, Upper, 166f), 2.4f);
        Model("FinishArch", null, new Vector3(0f, Upper, 162.6f), Quaternion.identity, Collide.Mesh);
        var finishTrigger = Group("Finish Trigger", new Vector3(0f, Upper + 2f, 163.6f));
        var ft = finishTrigger.gameObject.AddComponent<BoxCollider>();
        ft.isTrigger = true;
        ft.size = new Vector3(10f, 4f, 2f);
        finishTrigger.gameObject.AddComponent<global::Checkpoint>().finish = true;
        return Group("Finish FX", new Vector3(0f, Upper + 0.2f, 166f));
    }

    static void Sweeper(string model, Vector3 at, float speed, float knock)
    {
        var pivot = Group(model, at);
        Kinematic(pivot.gameObject);
        var spinner = pivot.gameObject.AddComponent<Spinner>();
        spinner.degreesPerSecond = speed;
        spinner.knock = knock;
        Model(model, pivot, Vector3.zero, Quaternion.identity, Collide.Mesh);
    }

    static void Beam(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float length = new Vector2(d.x, d.z).magnitude;
        var rot = Quaternion.Euler(0f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
        Model("Beam", null, (from + to) * 0.5f, rot, Collide.Box, new Vector3(1f, 1f, length));
    }

    static void Ring(int index, Vector3 at)
    {
        var root = Group($"Route {index + 1}", at);
        Model("RouteRing", root, Vector3.zero, Quaternion.identity, Collide.None);
        var trigger = root.gameObject.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 1.5f;
        root.gameObject.AddComponent<RouteRing>().index = index;
    }

    static void BuildShortcuts()
    {
        Pad("Launcher", new Vector3(3f, 0f, 34f), 11f);
        Beam(new Vector3(3f, 4.6f, 37.5f), new Vector3(3f, 4.6f, 56f));
        Ring(0, new Vector3(3f, 6f, 46f));

        var wall = Model("RunWall", null, new Vector3(7.6f, -1.2f, 71f), Quaternion.identity, Collide.Box);
        wall.AddComponent<RunWall>();
        Ring(1, new Vector3(6.6f, 1.8f, 71f));

        Beam(new Vector3(-3.4f, 0f, 87f), new Vector3(-7.5f, 0f, 92.4f));
        Beam(new Vector3(-7.5f, 0f, 92.2f), new Vector3(-7.5f, 0f, 98.4f));
        Beam(new Vector3(-7.5f, 0f, 100.2f), new Vector3(-7.5f, 0f, 106.2f));
        Beam(new Vector3(-7.5f, 0f, 108f), new Vector3(-7.5f, 0f, 112.2f));
        Beam(new Vector3(-7.5f, 0f, 112f), new Vector3(-3.4f, 0f, 113.4f));
        Ring(2, new Vector3(-7.5f, 1.6f, 99.3f));
    }

    static void Backdrop()
    {
        var root = Group("Backdrop", Vector3.zero);
        var center = new Vector3(0f, 0f, 85f);
        for (int i = 0; i < 44; i++)
        {
            float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float r = 92f + (float)rng.NextDouble() * 110f;
            float w = 4f + (float)rng.NextDouble() * 10f, h = 25f + (float)rng.NextDouble() * 70f;
            var pos = center + new Vector3(Mathf.Cos(a) * r, CloudY - 20f, Mathf.Sin(a) * r);
            if (Mathf.Abs(pos.x) < 34f && pos.z > -30f && pos.z < 200f) pos.x = Mathf.Sign(pos.x + 0.01f) * (34f + w);
            var t = Model("Tower", root, pos, Quaternion.Euler(0f, (float)rng.NextDouble() * 90f, 0f), Collide.None, new Vector3(w, h, w * (0.6f + (float)rng.NextDouble() * 0.8f)));
            t.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        for (int i = 0; i < 30; i++)
        {
            float a = (float)(rng.NextDouble() * Mathf.PI * 2f);
            float r = 26f + (float)rng.NextDouble() * 50f;
            float s = 1f + (float)rng.NextDouble() * 3f;
            var pos = center + new Vector3(Mathf.Cos(a) * r, 4f + (float)rng.NextDouble() * 28f, Mathf.Sin(a) * r * 1.6f);
            var c = Model("Cube", root, pos, RandomRotation(), Collide.None, Vector3.one * s);
            c.AddComponent<Turn>().degreesPerSecond = new Vector3((float)rng.NextDouble() * 10f, 6f + (float)rng.NextDouble() * 12f, 0f);
            var d = c.AddComponent<Drift>();
            d.speed = Vector2.zero;
            d.bob = 0.6f;
            d.bobSpeed = 0.3f + (float)rng.NextDouble() * 0.3f;
        }
    }

    static Quaternion RandomRotation() => Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f);

    static Runner BuildRunner()
    {
        var go = new GameObject("Runner");
        go.transform.position = spawns[0].position;
        var capsule = go.AddComponent<CapsuleCollider>();
        capsule.height = 1.8f;
        capsule.radius = 0.4f;
        capsule.center = new Vector3(0f, 0.9f, 0f);
        var pm = new PhysicsMaterial("Runner") { dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum, bounciness = 0f };
        AssetDatabase.CreateAsset(pm, $"{Gen}/PM_Runner.physicMaterial");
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
