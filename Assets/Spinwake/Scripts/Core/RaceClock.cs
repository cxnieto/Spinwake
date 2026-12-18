using UnityEngine;

public static class RaceClock
{
    public static string Format(float seconds)
    {
        if (seconds < 0f || float.IsInfinity(seconds) || float.IsNaN(seconds) || seconds >= 6000f) return "-:--.--";
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60;
        int hundredths = Mathf.Min(99, Mathf.FloorToInt((rest - Mathf.Floor(rest)) * 100f));
        return $"{minutes}:{(int)rest:00}.{hundredths:00}";
    }

    public static string Delta(float seconds)
    {
        float a = Mathf.Abs(seconds);
        string body = a >= 60f ? Format(a) : $"{(int)a}.{Mathf.Min(99, Mathf.FloorToInt((a - Mathf.Floor(a)) * 100f)):00}";
        return (seconds < 0f ? "-" : "+") + body;
    }

    public static bool IsRecord(float time, float best) => time > 0f && (best <= 0f || time < best);

    public static string Medal(float seconds, float gold, float silver) =>
        seconds <= gold ? "Gold" : seconds <= silver ? "Silver" : "Bronze";

    public static int Count(int mask)
    {
        int n = 0;
        for (; mask != 0; mask &= mask - 1) n++;
        return n;
    }
}
