using UnityEngine;

/// <summary>
/// Récords guardados en el disco (PlayerPrefs): mejor tiempo y mejor nota contra cada jefe, y partidas ganadas.
/// </summary>
public static class SaveData
{
    public const int BossCount = 5;

    public static readonly string[] BossNames =
    {
        "El Demonio", "El Centinela", "El Guardián", "El Caballero Carmesí", "El Dragón",
    };

    private static string TimeKey(int boss) => "rec_time_" + boss;
    private static string RankKey(int boss) => "rec_rank_" + boss;

    /// <summary>Mejor tiempo (s) contra el jefe, o -1 si aún no lo has vencido.</summary>
    public static float BestTime(int boss) => PlayerPrefs.GetFloat(TimeKey(boss), -1f);

    /// <summary>Mejor nota contra el jefe, o -1 si aún no lo has vencido.</summary>
    public static int BestRank(int boss) => PlayerPrefs.GetInt(RankKey(boss), -1);

    public static int Clears => PlayerPrefs.GetInt("rec_clears", 0);
    public static int HardClears => PlayerPrefs.GetInt("rec_hard_clears", 0);

    /// <summary>Guarda el resultado de un combate. Devuelve true si es un nuevo récord (tiempo o nota).</summary>
    public static bool RegisterBoss(int boss, float seconds, Rank rank)
    {
        if (boss < 0 || boss >= BossCount) return false;

        bool record = false;
        float best = BestTime(boss);
        if (best < 0f || seconds < best)
        {
            PlayerPrefs.SetFloat(TimeKey(boss), seconds);
            record = true;
        }
        if ((int)rank > BestRank(boss))
        {
            PlayerPrefs.SetInt(RankKey(boss), (int)rank);
            record = true;
        }
        PlayerPrefs.Save();
        return record;
    }

    public static void RegisterVictory()
    {
        PlayerPrefs.SetInt("rec_clears", Clears + 1);
        if (GameSettings.Difficulty == Difficulty.Dificil) PlayerPrefs.SetInt("rec_hard_clears", HardClears + 1);
        PlayerPrefs.Save();
    }

    public static string FormatTime(float seconds)
    {
        if (seconds < 0f) return "--:--";
        int total = Mathf.RoundToInt(seconds);
        return $"{total / 60}:{total % 60:00}";
    }

    public static string RankName(int rank) => rank < 0 ? "-" : ((Rank)rank).ToString();
}
