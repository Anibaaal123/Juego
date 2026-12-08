/// <summary>Personajes jugables y sus diferencias de juego (el aspecto lo aplica CharacterApplier).</summary>
public static class CharacterCatalog
{
    public static string Name(int index) => index == 1 ? "Heroína" : "Cazador";

    public static string Description(int index)
    {
        return index == 1
            ? "Más rápida y ágil, con Onda de espada de inicio; menos vida (-15 HP) y golpes algo más débiles."
            : "El cazador original: equilibrado, con Combo de 3 golpes de inicio.";
    }

    /// <summary>Habilidad con la que empieza cada personaje (no se ofrece en la tienda).</summary>
    public static SkillType InnateSkill(int index) => index == 1 ? SkillType.OndaEspada : SkillType.Combo;

    /// <summary>Multiplicador de velocidad de movimiento.</summary>
    public static float Speed(int index) => index == 1 ? 1.15f : 1f;

    /// <summary>Multiplicador de daño de los golpes.</summary>
    public static float Damage(int index) => index == 1 ? 0.9f : 1f;

    /// <summary>Vida máxima extra (puede ser negativa).</summary>
    public static int Health(int index) => index == 1 ? -15 : 0;
}
