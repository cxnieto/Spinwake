using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// The game is written in English; Resources/es.txt has the other half.
public static class L
{
    static Dictionary<string, string> words;
    public static bool Spanish { get => PlayerPrefs.GetInt("Spinwake.Spanish", Application.systemLanguage == SystemLanguage.Spanish ? 1 : 0) == 1; set => PlayerPrefs.SetInt("Spinwake.Spanish", value ? 1 : 0); }

    public static string T(string s)
    {
        if (string.IsNullOrEmpty(s) || !Spanish) return s;
        if (words == null)
        {
            words = new Dictionary<string, string>();
            foreach (string line in Resources.Load<TextAsset>("es").text.Split('\n'))
            {
                int i = line.IndexOf(" = ");
                if (i > 0) words[line[..i]] = line[(i + 3)..].Trim();
            }
        }
        return words.TryGetValue(s, out string t) ? t : s;
    }

    public static string F(string s, params object[] a) => string.Format(CultureInfo.InvariantCulture, T(s), a);
}
