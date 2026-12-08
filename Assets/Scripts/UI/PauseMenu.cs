using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de pausa de las arenas: Esc pausa el juego y ofrece Continuar, Reiniciar la partida, ajustar el volumen
/// y volver al menú principal. Se crea solo al cargar cualquier escena que no sea el menú.
/// </summary>
public class PauseMenu : MonoBehaviour
{
    private const string VolumeKey = "colossus_volume";

    public static PauseMenu Instance { get; private set; }

    private Canvas canvas;
    private Text volumeText;
    private Button resumeButton;
    private bool open;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplySavedVolume()
    {
        AudioListener.volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create() => EnsureExists();

    /// <summary>Crea el menú de pausa (persistente entre escenas) si todavía no existe.</summary>
    public static void EnsureExists()
    {
        if (FindFirstObjectByType<PauseMenu>() != null) return;
        var go = new GameObject("PauseMenu");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<PauseMenu>();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;
        if (SceneManager.GetActiveScene().name == GameScenes.MainMenu) return;   // en el menú Esc no pausa

        if (open) { Close(); return; }
        if (RunPanels.Paused) return;                       // ya hay un panel (resumen o tienda) abierto

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
        if (health != null && health.IsDead) return;
        Open();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Open()
    {
        open = true;
        RunPanels.SetPaused(true);
        Build();
    }

    private void Close()
    {
        open = false;
        if (canvas != null) Destroy(canvas.gameObject);
        RunPanels.SetPaused(false);
    }

    private void Build()
    {
        canvas = UiKit.CreateCanvas("PausaCanvas", 400, transform);
        Transform root = canvas.transform;
        Color gold = new Color(1f, 0.78f, 0.25f);
        Color buttonColor = new Color(0.36f, 0.16f, 0.5f, 1f);

        UiKit.MakeImage("Fondo", root, new Color(0f, 0f, 0f, 0.7f), UiKit.Center, Vector2.zero, new Vector2(2400f, 1400f));
        UiKit.MakeImage("Panel", root, new Color(0.07f, 0.03f, 0.12f, 0.98f), UiKit.Center, Vector2.zero, new Vector2(820f, 760f));
        UiKit.MakeText(root, "Titulo", "PAUSA", 80, gold, UiKit.Center, new Vector2(0f, 290f), new Vector2(700f, 110f),
                       TextAnchor.MiddleCenter, FontStyle.Bold);
        UiKit.MakeText(root, "Dificultad", "Dificultad: " + GameSettings.DifficultyName(GameSettings.Difficulty), 32,
                       new Color(0.78f, 0.76f, 0.86f), UiKit.Center, new Vector2(0f, 215f), new Vector2(700f, 50f));

        resumeButton = UiKit.MakeButton(root, "Continuar", "CONTINUAR", 44, UiKit.Center, new Vector2(0f, 120f),
                                        new Vector2(560f, 90f), buttonColor, Close);
        UiKit.MakeButton(root, "Reiniciar", "REINICIAR PARTIDA", 40, UiKit.Center, new Vector2(0f, 10f),
                         new Vector2(560f, 90f), buttonColor, Restart);

        // Volumen: [-]  VOLUMEN 80 %  [+]
        UiKit.MakeButton(root, "VolMenos", "-", 54, UiKit.Center, new Vector2(-250f, -100f), new Vector2(90f, 90f), buttonColor,
                         () => ChangeVolume(-0.1f));
        volumeText = UiKit.MakeText(root, "Volumen", "", 38, Color.white, UiKit.Center, new Vector2(0f, -100f), new Vector2(400f, 90f),
                                    TextAnchor.MiddleCenter, FontStyle.Bold);
        UiKit.MakeButton(root, "VolMas", "+", 54, UiKit.Center, new Vector2(250f, -100f), new Vector2(90f, 90f), buttonColor,
                         () => ChangeVolume(0.1f));
        RefreshVolume();

        UiKit.MakeButton(root, "Menu", "VOLVER AL MENÚ", 40, UiKit.Center, new Vector2(0f, -230f),
                         new Vector2(560f, 90f), new Color(0.5f, 0.15f, 0.15f, 1f), BackToMenu);
        UiKit.MakeText(root, "Pista", "Esc: continuar", 28, new Color(0.78f, 0.76f, 0.86f), UiKit.Center,
                       new Vector2(0f, -325f), new Vector2(600f, 50f));

        UiKit.SelectDefault(resumeButton);
    }

    private void ChangeVolume(float delta)
    {
        float v = Mathf.Clamp(Mathf.Round((AudioListener.volume + delta) * 10f) / 10f, 0f, 1f);
        AudioListener.volume = v;
        PlayerPrefs.SetFloat(VolumeKey, v);
        PlayerPrefs.Save();
        RefreshVolume();
    }

    private void RefreshVolume()
    {
        if (volumeText != null) volumeText.text = $"VOLUMEN  {Mathf.RoundToInt(AudioListener.volume * 100f)} %";
    }

    private void Restart()
    {
        open = false;
        if (canvas != null) Destroy(canvas.gameObject);
        Time.timeScale = 1f;
        RunPanels.SetPaused(false);
        RunState.Reset();
        SceneManager.LoadScene(GameScenes.FirstArena);
    }

    private void BackToMenu()
    {
        open = false;
        if (canvas != null) Destroy(canvas.gameObject);
        Time.timeScale = 1f;
        RunPanels.SetPaused(false);
        RunState.Reset();
        SceneManager.LoadScene(GameScenes.MainMenu);
    }
}
