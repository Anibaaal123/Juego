using UnityEngine;

/// <summary>
/// Aplica al jugador su build (atributos y habilidades de RunState) al entrar a cada arena y cada vez que compra algo,
/// y guarda su vida actual antes de pasar a la siguiente arena.
/// Va en el mismo objeto que PlayerAttack, PlayerMovement y PlayerHealth.
/// </summary>
public class PlayerRunStats : MonoBehaviour
{
    private PlayerAttack attack;
    private PlayerMovement movement;
    private PlayerHealth health;

    private int baseDamage;
    private float baseDashCooldown;
    private float baseChargeTime;
    private int baseMaxHealth;

    private void Awake()
    {
        attack = GetComponent<PlayerAttack>();
        movement = GetComponent<PlayerMovement>();
        health = GetComponent<PlayerHealth>();

        // La defensa (cubrirse y parry) vive en un componente propio; se agrega solo para no tener que tocar las escenas
        if (GetComponent<PlayerGuard>() == null) gameObject.AddComponent<PlayerGuard>();

        // Segundo personaje: cambia las animaciones del jugador por las de la Heroína
        if (GameSettings.Character == 1)
        {
            var animator = GetComponent<Animator>();
            var heroine = Resources.Load<RuntimeAnimatorController>("HeroineAnimator");
            if (animator != null && heroine != null) animator.runtimeAnimatorController = heroine;
        }

        // Valores base de la escena, antes de cualquier mejora
        if (attack != null)
        {
            baseDamage = attack.AttackDamage;
            baseChargeTime = attack.ChargeTime;
        }
        if (movement != null) baseDashCooldown = movement.DashCooldown;
        if (health != null) baseMaxHealth = health.MaxHealth;
    }

    private void Start()
    {
        ApplyStats();

        if (health != null)
        {
            int max = MaxHealth();
            int current = RunState.CarriedHealth >= 0 ? Mathf.Min(RunState.CarriedHealth, max) : max;
            health.SetHealth(max, current);
        }

        if (movement != null) movement.RefillDashCharges();
        SkillHud.Create(gameObject);
    }

    private int MaxHealth()
    {
        int max = baseMaxHealth + BuildCatalog.HealthPerLevel * RunState.StatLevel(StatType.Vida) + CharacterCatalog.Health(GameSettings.Character);
        if (RunState.HasRelic(RelicType.CorazonDePiedra)) max += RelicCatalog.HeartHealth;
        return Mathf.Max(20, max);
    }

    /// <summary>Sube la vida máxima si una reliquia la aumentó (y cura esa diferencia).</summary>
    public void RefreshHealthCap()
    {
        if (health == null) return;
        int max = MaxHealth();
        int diff = max - health.MaxHealth;
        if (diff != 0) health.SetHealth(max, health.CurrentHealth + Mathf.Max(0, diff));
    }

    /// <summary>Recalcula daño, espera del dash y tiempo de carga a partir de los niveles de atributos.</summary>
    public void ApplyStats()
    {
        if (attack != null)
        {
            float damage = baseDamage * (1f + BuildCatalog.DamagePerLevel * RunState.StatLevel(StatType.Dano));
            damage *= CharacterCatalog.Damage(GameSettings.Character);
            if (RunState.HasRelic(RelicType.FiloArdiente)) damage *= RelicCatalog.BladeDamage;
            if (RunState.HasRelic(RelicType.PactoDeSangre)) damage *= RelicCatalog.PactDamage;
            attack.AttackDamage = Mathf.Max(1, Mathf.RoundToInt(damage));
            attack.ChargeTime = baseChargeTime - BuildCatalog.ChargeReductionPerLevel * RunState.StatLevel(StatType.Carga);
        }

        if (movement != null)
        {
            movement.BaseSpeedMultiplier = CharacterCatalog.Speed(GameSettings.Character) *
                                           (RunState.HasRelic(RelicType.BotasDeViento) ? RelicCatalog.BootsSpeed : 1f);
            float reduction = BuildCatalog.DashReductionPerLevel * RunState.StatLevel(StatType.Dash);
            movement.DashCooldown = baseDashCooldown * Mathf.Max(0.2f, 1f - reduction);
        }
    }

    /// <summary>Se llama al comprar un nivel de atributo en la tienda.</summary>
    public void OnStatBought(StatType stat)
    {
        ApplyStats();

        // Cada nivel de vida también recupera esos HP
        if (stat == StatType.Vida && health != null)
            health.SetHealth(MaxHealth(), health.CurrentHealth + BuildCatalog.HealthPerLevel);
    }

    /// <summary>Se llama al comprar una habilidad en la tienda.</summary>
    public void OnSkillBought(SkillType skill)
    {
        ApplyStats();
        if (skill == SkillType.DashDoble && movement != null) movement.RefillDashCharges();
    }

    /// <summary>Guarda la vida actual para la siguiente arena.</summary>
    public void SaveForNextArena()
    {
        if (health != null) RunState.CarriedHealth = health.CurrentHealth;
    }
}
