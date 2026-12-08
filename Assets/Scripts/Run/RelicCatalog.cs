using System.Linq;

public enum RelicType { CorazonDePiedra, FiloArdiente, BotasDeViento, SedDeSangre, RelojRoto, PactoDeSangre }

/// <summary>
/// Reliquias: mejoras que se eligen entre jefes (1 de 3 al azar) y cambian el estilo de la partida.
/// A diferencia de las habilidades no cuestan puntos, pero solo se elige una por jefe.
/// </summary>
public static class RelicCatalog
{
    public const int HeartHealth = 30;
    public const float BladeDamage = 1.15f;
    public const float BootsSpeed = 1.12f;
    public const int ThirstHeal = 10;
    public const float ClockWindowBonus = 0.03f;
    public const float PactDamage = 1.35f;
    public const float PactDamageTaken = 1.2f;

    public static readonly RelicType[] All = ((RelicType[])System.Enum.GetValues(typeof(RelicType))).ToArray();

    public static string Name(RelicType r)
    {
        switch (r)
        {
            case RelicType.CorazonDePiedra: return "Corazón de piedra";
            case RelicType.FiloArdiente: return "Filo ardiente";
            case RelicType.BotasDeViento: return "Botas de viento";
            case RelicType.SedDeSangre: return "Sed de sangre";
            case RelicType.RelojRoto: return "Reloj roto";
            default: return "Pacto de sangre";
        }
    }

    public static string Description(RelicType r)
    {
        switch (r)
        {
            case RelicType.CorazonDePiedra: return $"+{HeartHealth} HP máximos.";
            case RelicType.FiloArdiente: return $"+{(BladeDamage - 1f) * 100f:0}% de daño en todos tus golpes.";
            case RelicType.BotasDeViento: return $"+{(BootsSpeed - 1f) * 100f:0}% de velocidad de movimiento.";
            case RelicType.SedDeSangre: return $"Cada parry exitoso te cura {ThirstHeal} HP.";
            case RelicType.RelojRoto: return $"La ventana del parry dura {ClockWindowBonus:0.00} s más.";
            default: return $"+{(PactDamage - 1f) * 100f:0}% de daño, pero recibes +{(PactDamageTaken - 1f) * 100f:0}% de daño.";
        }
    }
}
