using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Arenas 4 y 5. Igual que la Arena 3, se generan desde la Arena 1 (sin plataformas ni calaveras), con paredes,
/// columnas y sombra en los límites, pero cada una con su jefe y su color de fondo:
///   • Arena 4 — El Caballero Carmesí: 40 u de ancho, fondo azulado.
///   • Arena 5 — El Dragón (jefe final): 48 u de ancho, fondo rojizo.
/// </summary>
public static partial class ArenaBuilder
{
    public const string Arena4ScenePath = "Assets/Scenes/Arena4_Caballero.unity";
    public const string Arena5ScenePath = "Assets/Scenes/Arena5_Dragon.unity";

    private const string KnightDir = "Assets/Characters/Boss/Knight";
    private const string DragonDir = "Assets/Characters/Boss/Dragon";
    private const string DaggerPrefabPath = "Assets/Prefabs/Dagger.prefab";
    private const string DaggerSpritePath = "Assets/Characters/Boss/Knight/Dagger/dagger.png";

    private const float KnightScale = 1.7f;
    private const float DragonScale = 2.6f;
    private const float Arena4HalfWidth = 20f;
    private const float Arena5HalfWidth = 24f;

    private static void ConfigureArena45Sprites()
    {
        foreach (string folder in new[] { "Idle", "Run", "Slash", "AirSlash", "Hurt" })
            ConfigureSprites(KnightDir + "/" + folder, SpriteAlignment.BottomCenter);
        foreach (string folder in new[] { "Idle", "Breath", "Tail" })
            ConfigureSprites(DragonDir + "/" + folder, SpriteAlignment.BottomCenter);
        ConfigureSingleSprite(DaggerSpritePath, Vector4.zero, SpriteAlignment.Center);
    }

    // ---------------- Arena 4: El Caballero Carmesí ----------------

    private static void BuildArena4()
    {
        AnimatorController controller = EnsureBossAnimator(KnightDir, "Knight", new[]
        {
            new ClipSpec("Idle", "Idle", 0.16f, true),
            new ClipSpec("Run", "Run", 0.06f, true),
            new ClipSpec("Slash", "Slash", 0.07f, false),
            new ClipSpec("AirSlash", "AirSlash", 0.09f, false),
        });
        BossProjectile dagger = BuildDaggerPrefab();

        UnityEngine.SceneManagement.Scene scene = CopyArena1To(Arena4ScenePath);
        RescueDemonSounds(out AudioClip deathSound, out AudioClip growlSound);
        DestroyIfExists("Enemy", "HazardSkullGroup", "FireWall_Left", "Platforms");

        float groundTop = GetColliderEdge("Suelo", top: true, fallback: -2.5f);
        int baseOrder = PlayerSortingOrder();
        FrameArena(groundTop, baseOrder, Arena4HalfWidth, 12.5f, 5f, -Arena4HalfWidth + 7f);
        TintBackground(new Color(0.72f, 0.82f, 1f, 1f));

        Slider slider = FindBossSlider(scene);
        Sprite first = LoadSprites(KnightDir + "/Idle")[0];

        var boss = new GameObject("ElCaballero") { layer = EnemyLayer };
        boss.transform.position = new Vector3(Arena4HalfWidth - 7f, groundTop, 0f);
        boss.transform.localScale = Vector3.one * KnightScale;
        var sr = boss.AddComponent<SpriteRenderer>();
        sr.sprite = first;
        sr.sortingOrder = baseOrder;
        boss.AddComponent<Animator>().runtimeAnimatorController = controller;
        SetupBossBody(boss, new Vector2(1.6f, 2.9f), new Vector2(0f, 1.5f), 320, slider, deathSound, 1f, 4.5f);

        var ai = boss.AddComponent<KnightBoss>();
        ai.SetArenaBounds(-Arena4HalfWidth + 1.5f, Arena4HalfWidth - 1.5f);
        var aso = new SerializedObject(ai);
        aso.FindProperty("attackSound").objectReferenceValue = growlSound;
        aso.FindProperty("daggerPrefab").objectReferenceValue = dagger;
        aso.FindProperty("warningSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TileSpritePath);
        aso.ApplyModifiedPropertiesWithoutUndo();
        if (slider != null) slider.gameObject.SetActive(true);

        SetupBossRushObjects(scene, boss.GetComponent<EnemyHealth>(), nextScene: "Arena5_Dragon", offerUpgrades: true,
                             showStartShop: false, bossName: "El Caballero Carmesí", fastTime: 60f, slowTime: 160f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------------- Arena 5: El Dragón ----------------

    private static void BuildArena5()
    {
        AnimatorController controller = EnsureBossAnimator(DragonDir, "Dragon", new[]
        {
            new ClipSpec("Idle", "Idle", 0.16f, true),
            new ClipSpec("Breath", "Breath", 0.14f, false),
            new ClipSpec("Tail", "Tail", 0.1f, false),
        });

        UnityEngine.SceneManagement.Scene scene = CopyArena1To(Arena5ScenePath);
        RescueDemonSounds(out AudioClip deathSound, out AudioClip growlSound);
        DestroyIfExists("Enemy", "HazardSkullGroup", "FireWall_Left", "Platforms");

        float groundTop = GetColliderEdge("Suelo", top: true, fallback: -2.5f);
        int baseOrder = PlayerSortingOrder();
        FrameArena(groundTop, baseOrder, Arena5HalfWidth, 14.5f, 6f, -Arena5HalfWidth + 7f);
        TintBackground(new Color(1f, 0.66f, 0.6f, 1f));

        Slider slider = FindBossSlider(scene);
        Sprite first = LoadSprites(DragonDir + "/Idle")[0];

        var boss = new GameObject("ElDragon") { layer = EnemyLayer };
        boss.transform.position = new Vector3(Arena5HalfWidth - 9f, groundTop, 0f);
        boss.transform.localScale = Vector3.one * DragonScale;
        var sr = boss.AddComponent<SpriteRenderer>();
        sr.sprite = first;
        sr.sortingOrder = baseOrder;
        boss.AddComponent<Animator>().runtimeAnimatorController = controller;
        SetupBossBody(boss, new Vector2(4.3f, 2.3f), new Vector2(0f, 1.2f), 600, slider, deathSound, 1.6f, 8f);

        var ai = boss.AddComponent<DragonBoss>();
        ai.SetArenaBounds(-Arena5HalfWidth + 3f, Arena5HalfWidth - 3f);
        var aso = new SerializedObject(ai);
        aso.FindProperty("attackSound").objectReferenceValue = growlSound;
        aso.FindProperty("fireballPrefab").objectReferenceValue = LoadFireballPrefab();
        aso.FindProperty("warningSprite").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Sprite>(TileSpritePath);
        aso.ApplyModifiedPropertiesWithoutUndo();
        if (slider != null) slider.gameObject.SetActive(true);

        // Es la última arena: muestra el resumen y la victoria, sin tienda ni puerta
        SetupBossRushObjects(scene, boss.GetComponent<EnemyHealth>(), nextScene: "", offerUpgrades: false,
                             showStartShop: false, bossName: "El Dragón", fastTime: 90f, slowTime: 220f);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // ---------------- Utilidades compartidas ----------------

    private struct ClipSpec
    {
        public string Name, Folder;
        public float FrameTime;
        public bool Loop;
        public ClipSpec(string name, string folder, float frameTime, bool loop) { Name = name; Folder = folder; FrameTime = frameTime; Loop = loop; }
    }

    /// <summary>Controlador con un estado "Prefijo_Nombre" por animación. Si ya existe se reutiliza.</summary>
    private static AnimatorController EnsureBossAnimator(string rootDir, string prefix, ClipSpec[] specs)
    {
        string dir = rootDir + "/Animations";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(rootDir, "Animations");

        string path = $"{dir}/{prefix}.controller";
        var existing = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
        if (existing != null) return existing;

        var clips = specs.Select(s => MakeBossClip(dir, prefix, s.Name, LoadSprites(rootDir + "/" + s.Folder), s.FrameTime, s.Loop)).ToArray();

        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        foreach (AnimationClip clip in clips)
        {
            AnimatorState state = sm.AddState(clip.name);
            state.motion = clip;
            if (clip.name == prefix + "_Idle") sm.defaultState = state;
        }
        return controller;
    }

    private static AnimationClip MakeBossClip(string dir, string prefix, string name, Sprite[] frames, float frameTime, bool loop)
    {
        string path = $"{dir}/{prefix}_{name}.anim";
        AssetDatabase.DeleteAsset(path);

        var clip = new AnimationClip { name = prefix + "_" + name, frameRate = 60f };
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        var keys = new ObjectReferenceKeyframe[frames.Length + 1];
        for (int i = 0; i < frames.Length; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i * frameTime, value = frames[i] };
        keys[frames.Length] = new ObjectReferenceKeyframe { time = frames.Length * frameTime, value = frames[frames.Length - 1] };
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, path);
        return clip;
    }

    /// <summary>Abre la Arena 1 y la guarda como copia en 'path' (conservando el GUID si ya existía), y abre esa copia.</summary>
    private static UnityEngine.SceneManagement.Scene CopyArena1To(string path)
    {
        var arena1 = EditorSceneManager.OpenScene(Arena1ScenePath, OpenSceneMode.Single);
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) != null)
        {
            if (!EditorSceneManager.SaveScene(arena1, path, true))
                Debug.LogError("[ArenaBuilder] No se pudo sobrescribir " + path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        else if (!AssetDatabase.CopyAsset(Arena1ScenePath, path))
        {
            Debug.LogError("[ArenaBuilder] No se pudo copiar " + Arena1ScenePath);
        }
        return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
    }

    /// <summary>Rescata el sonido de muerte y el gruñido del demonio de la Arena 1 antes de borrarlo.</summary>
    private static void RescueDemonSounds(out AudioClip deathSound, out AudioClip growlSound)
    {
        deathSound = null;
        growlSound = null;
        GameObject oldBoss = GameObject.Find("Enemy");
        if (oldBoss == null) return;

        var oldHealth = oldBoss.GetComponent<EnemyHealth>();
        if (oldHealth != null) deathSound = new SerializedObject(oldHealth).FindProperty("bossDeathSound").objectReferenceValue as AudioClip;
        var demon = oldBoss.GetComponent<DemonBoss>();
        if (demon != null) growlSound = new SerializedObject(demon).FindProperty("attackSound").objectReferenceValue as AudioClip;
    }

    private static Slider FindBossSlider(UnityEngine.SceneManagement.Scene scene)
    {
        return Resources.FindObjectsOfTypeAll<Slider>().FirstOrDefault(s => s.name == "BossHealthSlider" && s.gameObject.scene == scene);
    }

    /// <summary>Colorea el fondo para distinguir las arenas entre sí.</summary>
    private static void TintBackground(Color color)
    {
        GameObject bg = GameObject.Find("Background");
        SpriteRenderer sr = bg != null ? bg.GetComponent<SpriteRenderer>() : null;
        if (sr != null) sr.color = color;
    }

    /// <summary>Cuerpo del jefe: Rigidbody cinemático, hitbox trigger, audio y vida.</summary>
    private static void SetupBossBody(GameObject boss, Vector2 colSize, Vector2 colOffset, int maxHealth, Slider slider,
                                      AudioClip deathSound, float fadeDuration, float damageNumberHeight)
    {
        var rb = boss.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var col = boss.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = colSize;
        col.offset = colOffset;

        var audio = boss.AddComponent<AudioSource>();
        audio.playOnAwake = false;

        var health = boss.AddComponent<EnemyHealth>();
        var hso = new SerializedObject(health);
        hso.FindProperty("maxHealth").intValue = maxHealth;
        hso.FindProperty("bossHealthSlider").objectReferenceValue = slider;
        hso.FindProperty("bossDeathSound").objectReferenceValue = deathSound;
        hso.FindProperty("deathFadeDuration").floatValue = fadeDuration;
        hso.FindProperty("damageNumberHeight").floatValue = damageNumberHeight;
        hso.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Prefab de la daga del Caballero: un proyectil que se puede devolver con un parry.</summary>
    private static BossProjectile BuildDaggerPrefab()
    {
        var go = new GameObject("Dagger");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(DaggerSpritePath);
        sr.sortingOrder = 20;
        // El dibujo apunta a la derecha y BossProjectile supone que apunta a la izquierda: se gira 180°
        sr.flipX = true;
        sr.flipY = true;
        go.transform.localScale = Vector3.one * 1.8f;

        var proj = go.AddComponent<BossProjectile>();
        var pso = new SerializedObject(proj);
        pso.FindProperty("hitRadius").floatValue = 0.35f;
        pso.ApplyModifiedPropertiesWithoutUndo();

        if (!AssetDatabase.IsValidFolder("Assets/Prefabs")) AssetDatabase.CreateFolder("Assets", "Prefabs");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, DaggerPrefabPath);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<BossProjectile>();
    }
}
