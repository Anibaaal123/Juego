using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Jefe 5 — El Dragón (jefe final, 600 HP). Enorme y lento: se arrastra hacia el jugador y castiga tanto la
/// cercanía como la distancia.
///   1. Aliento de fuego: se alza 1.1 s y quema una franja larga de suelo (30 HP). Se esquiva saltando o con dash.
///   2. Azote de cola: gira 0.8 s y barre todo el suelo a su alrededor (30 HP). Hay que saltar o estar lejos.
///   3. Lluvia de meteoros: marca columnas en el suelo y deja caer bolas de fuego del cielo (15 HP c/u).
/// Fase 2 (al 50 % de vida): ruge (1.0 s invulnerable), es 30 % más rápido, ataca un 30 % más seguido,
/// respira fuego dos veces seguidas y la lluvia tiene más columnas.
/// Todos los valores son editables en el Inspector.
/// </summary>
[RequireComponent(typeof(EnemyHealth))]
public class DragonBoss : MonoBehaviour, IStunnable
{
    private enum Attack { None, Breath, Tail, Rain }

    [Header("Movimiento")]
    [SerializeField] private float crawlSpeed = 2.4f;
    [SerializeField] private float stopDistance = 7f;
    [SerializeField] private float arenaMinX = -20f;
    [SerializeField] private float arenaMaxX = 20f;
    [Tooltip("El dibujo original del dragón mira hacia la izquierda")]
    [SerializeField] private bool spriteFacesLeft = true;

    [Header("Ritmo")]
    [SerializeField] private float timeBetweenAttacks = 1.6f;
    [SerializeField] private float firstAttackDelay = 2f;

    [Header("Aliento de fuego")]
    [SerializeField] private float breathTelegraph = 1.1f;
    [SerializeField] private int breathDamage = 30;
    [SerializeField] private Vector2 breathBoxSize = new Vector2(8f, 4.6f);
    [SerializeField] private float breathBoxForward = 8.4f;
    [SerializeField] private float breathSecondDelay = 0.5f;

    [Header("Azote de cola")]
    [SerializeField] private float tailTelegraph = 0.8f;
    [SerializeField] private int tailDamage = 30;
    [SerializeField] private Vector2 tailBoxSize = new Vector2(17f, 3f);

    [Header("Lluvia de meteoros")]
    [SerializeField] private int rainColumns = 5;
    [SerializeField] private int phase2RainColumns = 8;
    [SerializeField] private float rainSpacing = 4f;
    [SerializeField] private float rainWarning = 0.9f;
    [SerializeField] private float rainHeight = 18f;
    [SerializeField] private float rainFallSpeed = 13f;
    [SerializeField] private int rainDamage = 15;

    [Header("Fase 2 (al 50 % de vida)")]
    [SerializeField] private float phase2HealthFraction = 0.5f;
    [SerializeField] private float phase2SpeedMultiplier = 1.3f;
    [SerializeField] private float phase2CooldownMultiplier = 0.7f;
    [SerializeField] private float roarDuration = 1.2f;
    [SerializeField] private float roarShockwaveRadius = 14f;
    [SerializeField] private float roarPushSpeed = 14f;
    [SerializeField] private Color enragedTint = new Color(1f, 0.65f, 0.55f, 1f);

    [Header("Referencias")]
    [SerializeField] private Animator animator;
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip attackSound;
    [SerializeField] private BossProjectile fireballPrefab;
    [SerializeField] private Sprite warningSprite;

    [Header("Telegrafiado")]
    [SerializeField] private Color telegraphColor = new Color(1f, 0.75f, 0.45f, 1f);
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

        if (Time.time >= nextAttackTime)
        {
            StartCoroutine(RunAttack(ChooseAttack(Mathf.Abs(dx))));
            return;
        }

        PlayAnim("Idle");
        if (Mathf.Abs(dx) > stopDistance)
            MoveX(Mathf.Sign(dx) * crawlSpeed * SpeedMultiplier * Time.deltaTime);
    }

    // ---------------- Elección y ejecución ----------------

    private Attack ChooseAttack(float distance)
    {
        for (int i = 0; i < 10; i++)
        {
            float r = Random.value;
            Attack pick;
            if (distance <= 9f) pick = r < 0.4f ? Attack.Tail : (r < 0.75f ? Attack.Breath : Attack.Rain);
            else pick = r < 0.45f ? Attack.Breath : Attack.Rain;
            if (pick != lastAttack) return pick;
        }
        return lastAttack == Attack.Breath ? Attack.Rain : Attack.Breath;
    }

    private IEnumerator RunAttack(Attack attack)
    {
        busy = true;
        lastAttack = attack;

        switch (attack)
        {
            case Attack.Breath: yield return BreathRoutine(); break;
            case Attack.Tail: yield return TailRoutine(); break;
            case Attack.Rain: yield return RainRoutine(); break;
        }

        if (animator != null) animator.speed = 1f;
        ClearMarkers();
        currentAnim = "";
        nextAttackTime = Time.time + timeBetweenAttacks * (phase2 ? phase2CooldownMultiplier : 1f);
        busy = false;
    }

    // 1. Aliento de fuego
    private IEnumerator BreathRoutine()
    {
        int breaths = phase2 ? 2 : 1;
        for (int i = 0; i < breaths; i++)
        {
            FaceTarget();
            Vector2 center = BoxAhead(breathBoxForward, breathBoxSize);
            SpawnMarker(center.x, breathBoxSize.x);
            PlaySound(attackSound);

            FreezePose("Breath", 0.3f);           // se alza
            yield return Telegraph(i == 0 ? breathTelegraph : breathTelegraph * 0.6f);

            PlayFrom("Breath", 0.3f);             // las llamas salen
            yield return new WaitForSeconds(0.25f);
            // Es un ataque a distancia: el parry lo anula pero no aturde
            DamageBox(center, breathBoxSize, breathDamage, ranged: true);
            GameFeel.Shake(0.3f, 0.45f);
            yield return new WaitForSeconds(0.5f);
            ClearMarkers();
            if (i < breaths - 1) yield return new WaitForSeconds(breathSecondDelay);
        }
        yield return new WaitForSeconds(0.3f);
    }

    // 2. Azote de cola
    private IEnumerator TailRoutine()
    {
        FaceTarget();
        Vector2 center = new Vector2(transform.position.x, groundY + tailBoxSize.y * 0.5f);
        SpawnMarker(center.x, tailBoxSize.x);
        PlaySound(attackSound);

        FreezePose("Tail", 0.4f);
        yield return Telegraph(tailTelegraph);

        PlayFrom("Tail", 0.4f);
        yield return new WaitForSeconds(0.25f);
        DamageBox(center, tailBoxSize, tailDamage);
        GameFeel.Shake(0.5f, 0.35f);
        PlaySound(ProceduralFx.GetImpactClip());
        yield return new WaitForSeconds(0.6f);
    }

    // 3. Lluvia de meteoros
    private IEnumerator RainRoutine()
    {
        FaceTarget();
        PlaySound(attackSound);
        ShowArenaMessage("¡LLUVIA DE FUEGO!");
        FreezePose("Breath", 0.3f);

        int columns = phase2 ? phase2RainColumns : rainColumns;
        float spacing = phase2 ? rainSpacing * 0.8f : rainSpacing;
        float[] xs = new float[columns];
        for (int i = 0; i < columns; i++)
        {
            float x = player.position.x + (i - (columns - 1) * 0.5f) * spacing + Random.Range(-0.6f, 0.6f);
            xs[i] = Mathf.Clamp(x, arenaMinX, arenaMaxX);
            SpawnMarker(xs[i], 2.2f);
        }

        yield return Telegraph(rainWarning);

        PlayFrom("Breath", 0.3f);
        if (fireballPrefab != null)
        {
            for (int i = 0; i < columns; i++)
            {
                Vector2 spawn = new Vector2(xs[i], groundY + rainHeight);
                BossProjectile p = Instantiate(fireballPrefab, spawn, Quaternion.identity);
                p.Launch(Vector2.down, rainFallSpeed, rainDamage);
                yield return new WaitForSeconds(0.07f);
            }
        }
        ShowArenaMessage("");
        yield return new WaitForSeconds(1.0f);
        ClearMarkers();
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
        animator.speed = 1f;
        currentAnim = "";
        PlayAnim("Idle");

        if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.PlayOneShot(ProceduralFx.GetRoarClip(), 1f);
        GameFeel.Shake(0.8f, roarDuration);
        ShowArenaMessage("¡El Dragón se enfurece!");
        PushPlayerAway();

        Vector3 baseScale = transform.localScale;
        float t = 0f;
        while (t < roarDuration)
        {
            float k = t / roarDuration;
            transform.localScale = baseScale * (1f + 0.08f * Mathf.Sin(k * Mathf.PI));
            spriteRenderer.color = Mathf.Repeat(t * 10f, 1f) < 0.5f ? new Color(1f, 0.3f, 0.3f) : Color.white;
            t += Time.deltaTime;
            yield return null;
        }
        transform.localScale = baseScale;

        health.BaseColor = enragedTint;
        spriteRenderer.color = enragedTint;
        health.isInvulnerable = false;
        nextAttackTime = Time.time + 0.8f;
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
        currentAnim = "";
        PlayAnim("Idle");
        GameFeel.FloatingText(transform.position + new Vector3(0f, 9f, 0f), "¡ATURDIDO!", new Color(0.6f, 0.85f, 1f), 1.3f);

        float t = 0f;
        while (t < duration)
        {
            spriteRenderer.color = Mathf.Repeat(t * 8f, 1f) < 0.5f ? new Color(0.6f, 0.8f, 1f) : health.BaseColor;
            t += Time.deltaTime;
            yield return null;
        }

        spriteRenderer.color = health.BaseColor;
        nextAttackTime = Time.time + 0.6f;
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

    private bool DamageBox(Vector2 center, Vector2 size, int damage, bool ranged = false)
    {
        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            PlayerHealth ph = hit.GetComponentInParent<PlayerHealth>();
            if (ph != null)
            {
                ph.TakeDamage(damage, false, ranged);
                return true;
            }
        }
        return false;
    }

    private void SpawnMarker(float centerX, float width)
    {
        if (warningSprite == null) return;

        var go = new GameObject("DragonWarning");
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
        animator.Play("Dragon_" + clip, 0, 0f);   // los estados del controlador se llaman Dragon_<clip>
    }

    private void PlayFrom(string clip, float normalizedTime)
    {
        animator.speed = 1f;
        animator.Play("Dragon_" + clip, 0, normalizedTime);
        currentAnim = clip;
    }

    private void FreezePose(string clip, float normalizedTime)
    {
        animator.speed = 0f;
        animator.Play("Dragon_" + clip, 0, normalizedTime);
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
        Vector3 p = transform.position;
        float fwd = Application.isPlaying ? Forward : -1f;
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(p + new Vector3(fwd * breathBoxForward, breathBoxSize.y * 0.5f, 0f), breathBoxSize);
        Gizmos.color = new Color(1f, 0.4f, 0f);
        Gizmos.DrawWireCube(p + new Vector3(0f, tailBoxSize.y * 0.5f, 0f), tailBoxSize);
    }
}
