using System.IO;
using Wake.Core;
using UnityEngine;

public static class Save
{
    const string Key = "Spinwake.Profile";
    static Profile me;

    public static Profile Me
    {
        get
        {
            if (me != null) return me;
            if (PlayerPrefs.HasKey(Key)) return me = JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key));
            me = new Profile();
            // version 2 had one course, and it is still the first one
            float old = PlayerPrefs.GetFloat("Spinwake.v2.Best", 0f);
            if (old > 0f) { me.best[0] = old; me.finishes = me.runs = 1; me.rings[0] = PlayerPrefs.GetInt("Spinwake.v2.Routes", 0); }
            return me;
        }
    }

    public static float Look { get => PlayerPrefs.GetFloat("Spinwake.Sensitivity", 0.09f); set => PlayerPrefs.SetFloat("Spinwake.Sensitivity", value); }
    public static bool Invert { get => PlayerPrefs.GetInt("Spinwake.Invert", 0) == 1; set => PlayerPrefs.SetInt("Spinwake.Invert", value ? 1 : 0); }
    public static float View { get => PlayerPrefs.GetFloat("Spinwake.View", 75f); set => PlayerPrefs.SetFloat("Spinwake.View", value); }
    public static bool Sway { get => PlayerPrefs.GetInt("Spinwake.Sway", 1) == 1; set => PlayerPrefs.SetInt("Spinwake.Sway", value ? 1 : 0); }
    public static bool Rumble { get => PlayerPrefs.GetInt("Spinwake.Rumble", 1) == 1; set => PlayerPrefs.SetInt("Spinwake.Rumble", value ? 1 : 0); }
    public static bool Rush { get => PlayerPrefs.GetInt("Spinwake.Rush", 1) == 1; set => PlayerPrefs.SetInt("Spinwake.Rush", value ? 1 : 0); }
    public static bool Sync { get => PlayerPrefs.GetInt("Spinwake.Sync", 1) == 1; set { PlayerPrefs.SetInt("Spinwake.Sync", value ? 1 : 0); QualitySettings.vSyncCount = value ? 1 : 0; } }
    /// 0 none, 1 your best, 2 gold, 3 par.
    public static int Ghost { get => PlayerPrefs.GetInt("Spinwake.Ghost", 1); set => PlayerPrefs.SetInt("Spinwake.Ghost", value); }

    public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Me)); PlayerPrefs.Save(); }

    public static void Clear()
    {
        me = new Profile();
        for (int i = 0; i < Profile.Courses; i++) if (File.Exists(Path(i))) File.Delete(Path(i));
        Write();
    }

    static string Path(int course) => System.IO.Path.Combine(Application.persistentDataPath, $"ghost{course}.bin");
    public static void KeepGhost(int course, byte[] run) { try { File.WriteAllBytes(Path(course), run); } catch (IOException e) { Debug.LogWarning("The ghost was not saved: " + e.Message); } }
    public static byte[] LoadGhost(int course) => File.Exists(Path(course)) ? File.ReadAllBytes(Path(course)) : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => me = null;
}
