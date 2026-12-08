using UnityEngine;

public enum Difficulty { Facil, Normal, Dificil }

/// <summary>
/// Ajustes que se conservan entre partidas (se guardan en PlayerPrefs): dificultad y personaje elegido.
///   Fácil:   jefes con 80 % de vida, recibes 70 % del daño.
///   Normal:  valores base.
///   Difícil: jefes con 135 % de vida, recibes 130 % del daño, y cada jefe da +1 punto de mejora.
/// </summary>
public static class GameSettings
{
    private const string DifficultyKey = "colossus_difficulty";
    private const string CharacterKey = "colossus_character";

    public static Difficulty Difficulty
    {
        get => (Difficulty)Mathf.Clamp(PlayerPrefs.GetInt(DifficultyKey, (int)Difficulty.Normal), 0, 2);
        set { PlayerPrefs.SetInt(DifficultyKey, (int)value); PlayerPrefs.Save(); }
    }

    /// <summary>0 = el Cazador (original), 1 = la Heroína.</summary>
    public static int Character
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(CharacterKey, 0), 0, CharacterCount - 1);
        set { PlayerPrefs.SetInt(CharacterKey, Mathf.Clamp(value, 0, CharacterCount - 1)); PlayerPrefs.Save(); }
    }

    public const int CharacterCount = 2;

    public static float BossHealthMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case Difficulty.Facil: return 0.8f;
                case Difficulty.Dificil: return 1.35f;
                default: return 1f;
            }
        }
    }

    public static float DamageTakenMultiplier
    {
        get
        {
            switch (Difficulty)
            {
                case Difficulty.Facil: return 0.7f;
                case Difficulty.Dificil: return 1.3f;
                default: return 1f;
            }
        }
    }

    /// <summary>Puntos de mejora extra por cada jefe vencido.</summary>
    public static int BonusPoints => Difficulty == Difficulty.Dificil ? 1 : 0;

    public static string DifficultyName(Difficulty d)
    {
        switch (d)
        {
            case Difficulty.Facil: return "FÁCIL";
            case Difficulty.Dificil: return "DIFÍCIL";
            default: return "NORMAL";
        }
    }

    public static string DifficultyDescription(Difficulty d)
    {
        switch (d)
        {
            case Difficulty.Facil: return "Jefes con 80 % de vida · recibes 70 % del daño";
            case Difficulty.Dificil: return "Jefes con 135 % de vida · recibes 130 % del daño · +1 punto por jefe";
            default: return "La experiencia original";
        }
    }

    public static void CycleDifficulty()
    {
        Difficulty = (Difficulty)(((int)Difficulty + 1) % 3);
    }
}
