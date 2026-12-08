using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Jefe 4 — El Caballero Carmesí (duelista, 320 HP). Corre hacia el jugador y pelea con la espada.
/// Todos sus golpes avisan con una pose y una zona marcada en el suelo, y están pensados para el parry:
///   1. Tajo: levanta la espada 0.5 s y corta el área de enfrente (25 HP).
///   2. Estocada: se agacha 0.55 s y se lanza en línea recta (30 HP).
///   3. Salto con tajo: salta sobre el jugador y corta al caer (30 HP).
///   4. Dagas: lanza 3 dagas en abanico (12 HP c/u). Se pueden devolver con un parry.
///   5. Combo (fase 2): tres tajos seguidos que avanzan (15 HP c/u).
/// Fase 2 (al 50 % de vida): se enfurece (1.0 s invulnerable), es 30 % más rápido, ataca un 35 % más seguido
/// y desbloquea el combo.
/// Todos los valores son editables en el Inspector.
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class KnightBoss : MonoBehaviour, IStunnable
{
    private enum Attack { None, Slash, Thrust, Leap, Daggers, Combo, WaveSlash, Whirl, DaggerRain }

    [Header("Movimiento")]
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float stopDistance = 2.6f;
    [SerializeField] private float arenaMinX = -18f;
    [SerializeField] private float arenaMaxX = 18f;
    [Tooltip("El dibujo original del caballero mira hacia la derecha")]
    [SerializeField] private bool spriteFacesLeft = false;

    [Header("Ritmo")]
    [SerializeField] private float timeBetweenAttacks = 0.6f;
    [SerializeField] private float firstAttackDelay = 1.5f;

    [Header("Tajo")]
    [SerializeField] private float slashTelegraph = 0.38f;
    [SerializeField] private int slashDamage = 30;
    [SerializeField] private Vector2 slashBoxSize = new Vector2(4.2f, 3.4f);
    [SerializeField] private float slashBoxForward = 2.6f;

    [Header("Estocada")]
    [SerializeField] private float thrustTelegraph = 0.42f;
    [SerializeField] private float thrustDistance = 8f;
    [SerializeField] private float thrustDuration = 0.28f;
    [SerializeField] private int thrustDamage = 35;
    [SerializeField] private Vector2 thrustBoxSize = new Vector2(3.4f, 3f);

    [Header("Salto con tajo")]
    [SerializeField] private float leapTelegraph = 0.45f;
    [SerializeField] private float leapDuration = 0.75f;
    [SerializeField] private float leapHeight = 5.5f;
    [SerializeField] private int leapDamage = 35;
    [SerializeField] private Vector2 landingBoxSize = new Vector2(5f, 3.4f);

    [Header("Dagas")]
    [SerializeField] private float daggerTelegraph = 0.4f;
    [SerializeField] private int daggerCount = 5;
    [SerializeField] private float daggerSpreadDegrees = 14f;
    [SerializeField] private float daggerSpeed = 15f;
    [SerializeField] private int daggerDamage = 15;
    [SerializeField] private Vector2 daggerOrigin = new Vector2(1.2f, 2.4f);

    [Header("Combo (fase 2)")]
    [SerializeField] private float comboTelegraph = 0.35f;
    [SerializeField] private int comboHits = 4;
    [SerializeField] private float comboGap = 0.32f;
    [SerializeField] private int comboDamage = 18;
    [SerializeField] private float comboStep = 2.2f;

    [Header("Tajo de onda")]
    [SerializeField] private float waveTelegraph = 0.45f;
    [SerializeField] private float waveSpeed = 13f;
    [SerializeField] private int waveDamage = 22;

    [Header("Torbellino")]
    [SerializeField] private float whirlTelegraph = 0.55f;
    [SerializeField] private int whirlDamage = 28;
    [SerializeField] private Vector2 whirlBoxSize = new Vector2(8f, 3.6f);

    [Header("Lluvia de dagas")]
    [SerializeField] private float rainTelegraph = 0.7f;
    [SerializeField] private int rainDaggers = 5;
    [SerializeField] private float rainSpacing = 3.2f;
    [SerializeField] private float rainHeight = 15f;
    [SerializeField] private float rainSpeed = 17f;
    [SerializeField] private int rainDamage = 14;

    [Header("Fase 2 (al 50 % de vida)")]
    [SerializeField] private float phase2HealthFraction = 0.5f;
    [SerializeField] private float phase2SpeedMultiplier = 1.4f;
    [SerializeField] private float phase2CooldownMultiplier = 0.5f;
    [SerializeField] private float roarDuration = 1.0f;
    [SerializeField] private float roarPushSpeed = 12f;
    [SerializeField] private float roarShockwaveRadius = 8f;
    [SerializeField] private Color enragedTint = new Color(1f, 0.7f, 0.7f, 1f);

    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private BossProjectile daggerPrefab;
    [SerializeField] private Sprite warningSprite;

    [Header("Telegrafiado")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.8f, 0.5f, 1f);
    [SerializeField] private Color warningMarkerColor = new Color(1f, 0.2f, 0.1f, 0.8f);

    private Transform player;
    private EnemyHealth health;

    private bool busy;
    private bool phase2;
    private bool facingRight;
    private float groundY;
    private float nextAttackTime;
    private Attack lastAttack = Attack.None;
    private string currentAnim = "";
    private readonly List<GameObject> markers = new List<GameObject>();

    private float SpeedMultiplier => phase2 ? phase2SpeedMultiplier : 1f;
    private float Forward => facingRight ? 1f : -1f;
    private int SortingOrder => spriteRenderer != null ? spriteRenderer.sortingOrder : 3;

    private void Awake()
    {
        health = GetComponent<EnemyHealth>();
        if (animator == null) animator = GetComponent<Animator>();
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (rb == null) rb = GetComponent<Rigidbody2D>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();

        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        health.Died += _ =>
        {
            StopAllCoroutines();
            ClearMarkers();
            if (animator != null) animator.speed = 1f;
            ShowArenaMessage("");
            foreach (BossProjectile p in FindObjectsByType<BossProjectile>()) Destroy(p.gameObject);
        };
        health.Damaged += _ => CheckPhase2();
    }

    private void Start()
    {
        groundY = transform.position.y;
        nextAttackTime = Time.time + firstAttackDelay;
        FaceTarget();
        PlayAnim("Idle");
    }

    private void Update()
    {
        if (player == null || health.IsDead || busy) return;

        FaceTarget();
        float dx = player.position.x - transform.position.x;
        float distance = Mathf.Abs(dx);

        if (Time.time >= nextAttackTime)
        {
            StartCoroutine(RunAttack(ChooseAttack(distance)));
            return;
        }

        if (distance > stopDistance)
        {
            PlayAnim("Run");
            MoveX(Mathf.Sign(dx) * runSpeed * SpeedMultiplier * Time.deltaTime);
        }
        else
        {
            PlayAnim("Idle");
        }
    }

    // ---------------- Elección y ejecución ----------------

    private Attack ChooseAttack(float distance)
    {
        for (int i = 0; i < 10; i++)
        {
            float r = Random.value;
            Attack pick;
            if (distance <= 4.5f)
            {
                if (phase2 && r < 0.25f) pick = Attack.Combo;
                else if (r < 0.40f) pick = Attack.Slash;
                else if (r < 0.60f) pick = Attack.Whirl;
                else if (r < 0.75f) pick = Attack.Thrust;
                else if (r < 0.88f) pick = Attack.Leap;
                else pick = Attack.DaggerRain;
            }
            else if (distance <= 9f)
            {
                if (r < 0.2f) pick = Attack.Thrust;
                else if (r < 0.4f) pick = Attack.Leap;
                else if (r < 0.55f) pick = Attack.Daggers;
                else if (r < 0.75f) pick = Attack.WaveSlash;
                else if (r < 0.88f) pick = Attack.DaggerRain;
                else pick = phase2 ? Attack.Combo : Attack.Whirl;
            }
            else
            {
                if (r < 0.3f) pick = Attack.Daggers;
                else if (r < 0.55f) pick = Attack.WaveSlash;
                else if (r < 0.75f) pick = Attack.DaggerRain;
                else if (r < 0.9f) pick = Attack.Leap;
                else pick = Attack.Thrust;
            }
            if (pick != lastAttack) return pick;
        }
        return lastAttack == Attack.Daggers ? Attack.Thrust : Attack.Daggers;
    }

    private IEnumerator RunAttack(Attack attack)
    {
        busy = true;
        lastAttack = attack;

        switch (attack)
        {
            case Attack.Slash: yield return SlashRoutine(); break;
            case Attack.Thrust: yield return ThrustRoutine(); break;
            case Attack.Leap: yield return LeapRoutine(); break;
            case Attack.Daggers: yield return DaggersRoutine(); break;
            case Attack.Combo: yield return ComboRoutine(); break;
            case Attack.WaveSlash: yield return WaveSlashRoutine(); break;
            case Attack.Whirl: yield return WhirlRoutine(); break;
            case Attack.DaggerRain: yield return DaggerRainRoutine(); break;
        }

        if (animator != null) animator.speed = 1f;
        ClearMarkers();
        SetPos(transform.position.x, groundY);
        currentAnim = "";
        nextAttackTime = Time.time + timeBetweenAttacks * (phase2 ? phase2CooldownMultiplier : 1f);
        busy = false;
    }

    // 1. Tajo
    private IEnumerator SlashRoutine()
    {
        WarningSounds.Play(this, WarningKind.Melee);
        FaceTarget();
        Vector2 center = BoxAhead(slashBoxForward, slashBoxSize);
        SpawnMarker(center.x, slashBoxSize.x);

        FreezePose("Slash", 0.25f);            // espada atrás
        yield return Telegraph(slashTelegraph);

        PlaySound(attackSound);
        PlayFrom("Slash", 0.25f);
        yield return new WaitForSeconds(0.1f);
        DamageBox(center, slashBoxSize, slashDamage);
        Impact(0.35f);
        yield return new WaitForSeconds(0.35f);
    }

    // 2. Estocada
    private IEnumerator ThrustRoutine()
    {
        WarningSounds.Play(this, WarningKind.Rush);
        FaceTarget();
        float dir = Forward;
        float length = Mathf.Min(thrustDistance, Mathf.Abs((dir > 0f ? arenaMaxX : arenaMinX) - transform.position.x));
        SpawnMarker(transform.position.x + dir * length * 0.5f, Mathf.Max(2f, length + thrustBoxSize.x * 0.5f));

        FreezePose("Slash", 0.25f);
        yield return Telegraph(thrustTelegraph);

        PlaySound(attackSound);
        FreezePose("Slash", 0.58f);            // pose de estocada
        float startX = transform.position.x;
        bool hit = false;
        float t = 0f;
        while (t < thrustDuration)
        {
            t += Time.deltaTime;
            float x = Mathf.Clamp(startX + dir * length * Mathf.Clamp01(t / thrustDuration), arenaMinX, arenaMaxX);
            SetPos(x, groundY);
            if (!hit) hit = DamageBox(new Vector2(x + dir * 0.8f, groundY + thrustBoxSize.y * 0.5f), thrustBoxSize, thrustDamage);
            yield return null;
        }
        Impact(0.3f);
        yield return new WaitForSeconds(0.45f);
    }

    // 3. Salto con tajo
    private IEnumerator LeapRoutine()
    {
        WarningSounds.Play(this, WarningKind.Rush);
        float startX = transform.position.x;
        float targetX = Mathf.Clamp(player.position.x, arenaMinX, arenaMaxX);
        SpawnMarker(targetX, landingBoxSize.x);

        FreezePose("AirSlash", 0.08f);
        yield return Telegraph(leapTelegraph);

        FaceTowards(targetX > startX);
        PlaySound(attackSound);
        FreezePose("AirSlash", 0.42f);

        float t = 0f;
        while (t < leapDuration)
        {
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / leapDuration);
            if (k > 0.6f) FreezePose("AirSlash", 0.75f);   // tajo hacia abajo
            SetPos(Mathf.Lerp(startX, targetX, k), groundY + 4f * leapHeight * k * (1f - k));
            yield return null;
        }
        SetPos(targetX, groundY);
        Impact(0.6f);
        DamageBox(new Vector2(targetX, groundY + landingBoxSize.y * 0.5f), landingBoxSize, leapDamage);
        yield return new WaitForSeconds(0.5f);
    }

    // 4. Dagas
    private IEnumerator DaggersRoutine()
    {
        WarningSounds.Play(this, WarningKind.Ranged);
        FaceTarget();
        FreezePose("Slash", 0.25f);
        yield return Telegraph(daggerTelegraph);

        PlaySound(attackSound);
        PlayFrom("Slash", 0.42f);
        ThrowDaggers();
        yield return new WaitForSeconds(0.55f);
    }

    private void ThrowDaggers()
    {
        if (daggerPrefab == null || player == null) return;

        Vector2 origin = (Vector2)transform.position + new Vector2(daggerOrigin.x * Forward, daggerOrigin.y);
        Vector2 target = (Vector2)player.position + new Vector2(0f, 0.8f);
        float baseAngle = Mathf.Atan2(target.y - origin.y, target.x - origin.x) * Mathf.Rad2Deg;

        for (int i = 0; i < daggerCount; i++)
        {
            float offset = daggerCount > 1 ? Mathf.Lerp(-daggerSpreadDegrees, daggerSpreadDegrees, i / (float)(daggerCount - 1)) : 0f;
            float a = (baseAngle + offset) * Mathf.Deg2Rad;
            BossProjectile p = Instantiate(daggerPrefab, origin, Quaternion.identity);
            p.Launch(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), daggerSpeed, daggerDamage);
        }
    }

    // 5. Combo de tres tajos (fase 2)
    private IEnumerator ComboRoutine()
    {
        WarningSounds.Play(this, WarningKind.Melee);
        FaceTarget();
        FreezePose("Slash", 0.25f);
        yield return Telegraph(comboTelegraph);

        for (int i = 0; i < comboHits; i++)
        {
            FaceTarget();
            Vector2 center = BoxAhead(slashBoxForward, slashBoxSize);
            SpawnMarker(center.x, slashBoxSize.x);
            FreezePose("Slash", 0.25f);
            yield return new WaitForSeconds(comboGap * 0.55f);

            PlaySound(attackSound);
            PlayFrom("Slash", 0.25f);
            yield return new WaitForSeconds(0.1f);
            DamageBox(center, slashBoxSize, comboDamage);
            Impact(0.25f);
            ClearMarkers();

            // Avanza un poco hacia el jugador entre un tajo y otro
            float dir = Forward;
            float step = 0f;
            while (step < comboStep && Mathf.Abs(player.position.x - transform.position.x) > stopDistance)
            {
                float d = Mathf.Min(comboStep * Time.deltaTime / (comboGap * 0.45f), comboStep - step);
                MoveX(dir * d);
                step += d;
                yield return null;
            }
            yield return new WaitForSeconds(comboGap * 0.2f);
        }
        yield return new WaitForSeconds(0.35f);
    }

    // 6. Tajo de onda: un corte a ras de suelo que cruza la arena (se salta)
    private IEnumerator WaveSlashRoutine()
    {
        WarningSounds.Play(this, WarningKind.Ground);
        FaceTarget();
        FreezePose("Slash", 0.25f);
        yield return Telegraph(waveTelegraph);

        PlaySound(attackSound);
        PlayFrom("Slash", 0.25f);
        yield return new WaitForSeconds(0.1f);
        float dir = Forward;
        GroundWave.Spawn(new Vector2(transform.position.x + dir * 1.8f, groundY), dir, waveSpeed, waveDamage,
                         arenaMinX - 3f, arenaMaxX + 3f, SortingOrder + 1);
        Impact(0.3f);
        if (phase2)
        {
            // En fase 2 lanza una segunda onda hacia el otro lado
            GroundWave.Spawn(new Vector2(transform.position.x - dir * 1.8f, groundY), -dir, waveSpeed, waveDamage,
                             arenaMinX - 3f, arenaMaxX + 3f, SortingOrder + 1);
        }
        yield return new WaitForSeconds(0.45f);
    }

    // 7. Torbellino: gira y corta a ambos lados (hay que saltar o alejarse)
    private IEnumerator WhirlRoutine()
    {
        WarningSounds.Play(this, WarningKind.Melee);
        Vector2 center = new Vector2(transform.position.x, groundY + whirlBoxSize.y * 0.5f);
        SpawnMarker(center.x, whirlBoxSize.x);

        FreezePose("AirSlash", 0.08f);
        yield return Telegraph(whirlTelegraph);

        PlaySound(attackSound);
        PlayFrom("AirSlash", 0.4f);
        yield return new WaitForSeconds(0.12f);
        DamageBox(center, whirlBoxSize, whirlDamage);
        Impact(0.5f);
        yield return new WaitForSeconds(0.2f);
        // Un segundo giro rápido
        FaceTarget();
        PlayFrom("AirSlash", 0.4f);
        yield return new WaitForSeconds(0.12f);
        DamageBox(center, whirlBoxSize, whirlDamage);
        Impact(0.5f);
        yield return new WaitForSeconds(0.45f);
    }

    // 8. Lluvia de dagas: marca el suelo y deja caer dagas desde arriba
    private IEnumerator DaggerRainRoutine()
    {
        WarningSounds.Play(this, WarningKind.Ground);
        if (daggerPrefab == null) yield break;

        FaceTarget();
        FreezePose("AirSlash", 0.08f);
        float[] xs = new float[rainDaggers];
        for (int i = 0; i < rainDaggers; i++)
        {
            float x = player.position.x + (i - (rainDaggers - 1) * 0.5f) * rainSpacing + Random.Range(-0.5f, 0.5f);
            xs[i] = Mathf.Clamp(x, arenaMinX, arenaMaxX);
            SpawnMarker(xs[i], 1.6f);
        }
        yield return Telegraph(rainTelegraph);

        PlaySound(attackSound);
        PlayFrom("AirSlash", 0.42f);
        for (int i = 0; i < rainDaggers; i++)
        {
            BossProjectile p = Instantiate(daggerPrefab, new Vector2(xs[i], groundY + rainHeight), Quaternion.identity);
            p.Launch(Vector2.down, rainSpeed, rainDamage);
            yield return new WaitForSeconds(0.06f);
        }
        yield return new WaitForSeconds(0.9f);
    }

    // ---------------- Fase 2 ----------------

    private void CheckPhase2()
    {
        if (phase2 || health.IsDead || health.CurrentHealth <= 0) return;
        if (health.CurrentHealth > health.MaxHealth * phase2HealthFraction) return;

        phase2 = true;
        StopAllCoroutines();
        ClearMarkers();
        StartCoroutine(RoarRoutine());
    }

    private IEnumerator RoarRoutine()
    {
        busy = true;
        health.isInvulnerable = true;
        SetPos(transform.position.x, groundY);
        animator.speed = 1f;
        currentAnim = "";
        PlayAnim("Idle");

        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.PlayOneShot(ProceduralFx.GetRoarClip(), 1f);
        GameFeel.Shake(0.6f, roarDuration);
        ShowArenaMessage("¡El Caballero Carmesí se enfurece!");
        PushPlayerAway();

        Vector3 baseScale = transform.localScale;
        float t = 0f;
        while (t < roarDuration)
        {
            float k = t / roarDuration;
            transform.localScale = baseScale * (1f + 0.1f * Mathf.Sin(k * Mathf.PI));
            spriteRenderer.color = Mathf.Repeat(t * 10f, 1f) < 0.5f ? new Color(1f, 0.3f, 0.3f) : Color.white;
            t += Time.deltaTime;
            yield return null;
        }
        transform.localScale = baseScale;

        health.BaseColor = enragedTint;
        spriteRenderer.color = enragedTint;
        health.isInvulnerable = false;
        nextAttackTime = Time.time + 0.6f;
        busy = false;

        yield return new WaitForSeconds(1.5f);
        ShowArenaMessage("");
    }

    private void PushPlayerAway()
    {
        if (player == null) return;
        Vector2 d = player.position - transform.position;
        if (d.magnitude > roarShockwaveRadius) return;

        Vector2 push = new Vector2((d.x >= 0f ? 1f : -1f) * roarPushSpeed, 6f);
        PlayerMovement movement = player.GetComponent<PlayerMovement>();
        if (movement != null) movement.ApplyKnockback(push, 0.3f);
    }

    // ---------------- Aturdimiento (parry del jugador) ----------------

    public void Stun(float duration)
    {
        if (health.IsDead || health.isInvulnerable) return;

        StopAllCoroutines();
        ClearMarkers();
        ShowArenaMessage("");
        StartCoroutine(StunRoutine(duration));
    }

    private IEnumerator StunRoutine(float duration)
    {
        busy = true;
        animator.speed = 1f;
        SetPos(transform.position.x, groundY);
        currentAnim = "";
        PlayAnim("Idle");
        GameFeel.FloatingText(transform.position + new Vector3(0f, 5.5f, 0f), "¡ATURDIDO!", new Color(0.6f, 0.85f, 1f), 1.3f);

        float t = 0f;
        while (t < duration)
        {
            spriteRenderer.color = Mathf.Repeat(t * 8f, 1f) < 0.5f ? new Color(0.6f, 0.8f, 1f) : health.BaseColor;
            t += Time.deltaTime;
            yield return null;
        }

        spriteRenderer.color = health.BaseColor;
        nextAttackTime = Time.time + 0.5f;
        busy = false;
    }

    // ---------------- Utilidades ----------------

    private Vector2 BoxAhead(float forward, Vector2 size)
    {
        return new Vector2(transform.position.x + Forward * forward, groundY + size.y * 0.5f);
    }

    private IEnumerator Telegraph(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            spriteRenderer.color = Color.Lerp(health.BaseColor, telegraphColor, Mathf.PingPong(t * 8f, 1f));
            t += Time.deltaTime;
            yield return null;
        }
        spriteRenderer.color = health.BaseColor;
    }

    private bool DamageBox(Vector2 center, Vector2 size, int damage)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(damage);
                return true;
            }
        }
        return false;
    }

    private void Impact(float strength)
    {
        GameFeel.Shake(0.4f * strength + 0.1f, 0.25f);
        PlaySound(ProceduralFx.GetImpactClip());
    }

    private void SpawnMarker(float centerX, float width)
    {
        if (warningSprite == null) return;

        var go = new GameObject("KnightWarning");
        go.transform.position = new Vector3(centerX, groundY + 0.35f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = warningSprite;
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = new Vector2(width, 0.7f);
        sr.color = warningMarkerColor;
        sr.sortingOrder = SortingOrder + 1;
        go.AddComponent<WarningPulse>();
        markers.Add(go);
    }

    private void ClearMarkers()
    {
        foreach (GameObject go in markers)
            if (go != null) Destroy(go);
        markers.Clear();
    }

    private void PlayAnim(string clip)
    {
        if (animator == null || currentAnim == clip) return;
        currentAnim = clip;
        animator.speed = 1f;
        animator.Play("Knight_" + clip, 0, 0f);   // los estados del controlador se llaman Knight_<clip>
    }

    /// <summary>Reproduce una animación desde un punto (y a velocidad normal).</summary>
    private void PlayFrom(string clip, float normalizedTime)
    {
        animator.speed = 1f;
        animator.Play("Knight_" + clip, 0, normalizedTime);
        currentAnim = clip;
    }

    /// <summary>Congela una animación en un cuadro (para mantener la pose del aviso).</summary>
    private void FreezePose(string clip, float normalizedTime)
    {
        animator.speed = 0f;
        animator.Play("Knight_" + clip, 0, normalizedTime);
        animator.Update(0f);
        currentAnim = clip;
    }

    private void FaceTarget()
    {
        if (player != null) FaceTowards(player.position.x > transform.position.x);
    }

    private void FaceTowards(bool right)
    {
        facingRight = right;
        spriteRenderer.flipX = spriteFacesLeft ? right : !right;
    }

    private void MoveX(float delta)
    {
        if (delta == 0f) return;
        SetPos(Mathf.Clamp(transform.position.x + delta, arenaMinX, arenaMaxX), transform.position.y);
    }

    private void SetPos(float x, float y)
    {
        Vector2 p = new Vector2(x, y);
        if (rb != null) rb.position = p;
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    private void ShowArenaMessage(string text)
    {
        GameObject go = GameObject.Find("ArenaMessage");
        UnityEngine.UI.Text label = go != null ? go.GetComponent<UnityEngine.UI.Text>() : null;
        if (label != null) label.text = text;
    }

    /// <summary>Lo usa el constructor de la arena para ajustar los límites a las paredes.</summary>
    public void SetArenaBounds(float minX, float maxX)
    {
        arenaMinX = minX;
        arenaMaxX = maxX;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Vector3 p = transform.position;
        float fwd = Application.isPlaying ? Forward : 1f;
        Gizmos.DrawWireCube(p + new Vector3(fwd * slashBoxForward, slashBoxSize.y * 0.5f, 0f), slashBoxSize);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(new Vector3((arenaMinX + arenaMaxX) * 0.5f, p.y + 1f, 0f), new Vector3(arenaMaxX - arenaMinX, 2f, 0f));
    }
}
