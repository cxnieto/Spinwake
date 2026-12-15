using UnityEngine;

public static class RaceClock
{
    public static string Format(float seconds)
    {
        if (seconds < 0f || float.IsInfinity(seconds) || seconds >= 6000f) return "--:--.--";
        int minutes = (int)(seconds / 60f);
        float rest = seconds - minutes * 60;
        int hundredths = Mathf.Min(99, Mathf.FloorToInt((rest - Mathf.Floor(rest)) * 100f));
        return $"{minutes:00}:{(int)rest:00}.{hundredths:00}";
    }

    public static bool IsRecord(float time, float best) => time > 0f && (best <= 0f || time < best);

    public static string Medal(float seconds, float gold, float silver) =>
        seconds <= gold ? "Gold" : seconds <= silver ? "Silver" : "Bronze";
}
