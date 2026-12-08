using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menú de inicio: Jugar (empieza una partida nueva en la Arena 1), dificultad, personaje, tutorial, récords,
/// controles y salir. Los botones llaman a estos métodos desde su evento OnClick.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject controlsPanel;
    [Tooltip("Botón seleccionado al abrir el menú (para jugar con teclado)")]
    [SerializeField] private Button firstButton;
    [SerializeField] private Button controlsBackButton;

    [Header("Ajustes de la partida")]
    [SerializeField] private Text difficultyLabel;
    [SerializeField] private Text difficultyDescription;
    [SerializeField] private Text characterLabel;
    [SerializeField] private GameObject setupPanel;
    [SerializeField] private Button startButton;
    [SerializeField] private Image heroImage;
    [SerializeField] private Sprite heroSprite;
    [SerializeField] private Sprite heroineSprite;

    [Header("Tutorial")]
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private Text tutorialTitle;
    [SerializeField] private Text tutorialBody;
    [SerializeField] private Text tutorialPage;
    [SerializeField] private Button tutorialNextButton;

    [Header("Récords")]
    [SerializeField] private GameObject recordsPanel;
    [SerializeField] private Text recordsBody;
    [SerializeField] private Button recordsBackButton;

    private static readonly string[] TutorialTitles = { "EL OBJETIVO", "DEFENSA Y PARRY", "ESCUCHA LOS AVISOS", "TU BUILD" };

    private static readonly string[] TutorialPages =
    {
        "Vence a 5 jefes seguidos con UNA sola vida.\n\n" +
        "Cada jefe tiene ataques que avisan antes de golpear: una franja roja en el suelo, un destello o un sonido. " +
        "Aprende el patrón, esquiva y castiga cuando se cansa.\n\n" +
        "Al vencerlo recibes una nota (S, A, B o C) según tu tiempo, los golpes recibidos y tu precisión. " +
        "Mejor nota, más puntos.",

        "Mantén el CLIC DERECHO para cubrirte: recibes solo el 30 % del daño, pero te mueves lento.\n\n" +
        "Apriétalo JUSTO ANTES de que llegue el golpe para hacer un PARRY: anulas el daño y aturdes al jefe 1.5 s.\n" +
        "Contra proyectiles, el parry los devuelve; contra ondas y aliento de fuego solo anula el daño.\n\n" +
        "La ventana es muy corta (0.07 s). Si fallas, esperas un momento antes de intentarlo otra vez.",

        "Cada tipo de ataque suena distinto cuando empieza:\n\n" +
        "•  Dos pitidos agudos: golpe cuerpo a cuerpo (¡parry!)\n" +
        "•  Silbido que baja: proyectil o aliento\n" +
        "•  Pulsos graves: zona marcada en el suelo u onda (salta o sal de ahí)\n" +
        "•  Barrido que sube: embestida o salto (esquiva con dash)\n" +
        "•  Zumbido grave y largo: golpe devastador (cúbrete o haz parry)",

        "Tras cada jefe gastas puntos en atributos (Vida, Daño, Dash, Carga) y habilidades, y eliges una reliquia.\n\n" +
        "No hay dos partidas iguales: la tienda ofrece habilidades al azar y las reliquias cambian tu estilo.\n\n" +
        "Esc pausa el juego. R reinicia la partida. La dificultad se elige en el menú principal.",
    };

    private int tutorialIndex;

    private void Start()
    {
        Time.timeScale = 1f; // por si se volvió al menú durante un hitstop
        RefreshSettingsLabels();
        ShowMain();
    }

    private void Update()
    {
        // Esc cierra cualquier panel secundario
        if (Input.GetKeyDown(KeyCode.Escape) && !MainVisible) ShowMain();

        // Si un clic en una zona vacía quitó la selección, el teclado vuelve a seleccionar un botón
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null && KeyboardNavigationPressed())
        {
            if (controlsPanel != null && controlsPanel.activeSelf) Select(controlsBackButton);
            else if (recordsPanel != null && recordsPanel.activeSelf) Select(recordsBackButton);
            else if (setupPanel != null && setupPanel.activeSelf) Select(startButton);
            else if (tutorialPanel != null && tutorialPanel.activeSelf) Select(tutorialNextButton);
            else Select(firstButton);
        }
    }

    private bool MainVisible => mainPanel == null || mainPanel.activeSelf;

    private static bool KeyboardNavigationPressed()
    {
        return Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
               Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S) ||
               Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
               Input.GetKeyDown(KeyCode.Tab);
    }

    public void Play()
    {
        RunState.Reset();
        SceneManager.LoadScene(GameScenes.FirstArena);
    }

    // ---------------- Ajustes ----------------

    public void CycleDifficulty()
    {
        GameSettings.CycleDifficulty();
        RefreshSettingsLabels();
    }

    public void CycleCharacter()
    {
        GameSettings.Character = (GameSettings.Character + 1) % GameSettings.CharacterCount;
        RefreshSettingsLabels();
    }

    private void RefreshSettingsLabels()
    {
        if (difficultyLabel != null) difficultyLabel.text = "DIFICULTAD: " + GameSettings.DifficultyName(GameSettings.Difficulty);
        if (difficultyDescription != null)
            difficultyDescription.text = GameSettings.DifficultyDescription(GameSettings.Difficulty) + "\n" + CharacterCatalog.Description(GameSettings.Character);
        if (heroImage != null && heroSprite != null)
            heroImage.sprite = (GameSettings.Character == 1 && heroineSprite != null) ? heroineSprite : heroSprite;
        if (characterLabel != null) characterLabel.text = "PERSONAJE: " + CharacterCatalog.Name(GameSettings.Character).ToUpper();
    }

    // ---------------- Paneles ----------------

    private void HideAll()
    {
        if (mainPanel != null) mainPanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (tutorialPanel != null) tutorialPanel.SetActive(false);
        if (setupPanel != null) setupPanel.SetActive(false);
        if (recordsPanel != null) recordsPanel.SetActive(false);
    }

    public void ShowSetup()
    {
        HideAll();
        if (setupPanel != null) setupPanel.SetActive(true);
        RefreshSettingsLabels();
        Select(startButton);
    }

    public void ShowControls()
    {
        HideAll();
        if (controlsPanel != null) controlsPanel.SetActive(true);
        Select(controlsBackButton);
    }

    public void ShowMain()
    {
        HideAll();
        if (mainPanel != null) mainPanel.SetActive(true);
        Select(firstButton);
    }

    public void ShowTutorial()
    {
        HideAll();
        tutorialIndex = 0;
        if (tutorialPanel != null) tutorialPanel.SetActive(true);
        RefreshTutorial();
        Select(tutorialNextButton);
    }

    public void TutorialNext()
    {
        if (tutorialIndex >= TutorialPages.Length - 1) { ShowMain(); return; }
        tutorialIndex++;
        RefreshTutorial();
    }

    public void TutorialPrevious()
    {
        if (tutorialIndex <= 0) { ShowMain(); return; }
        tutorialIndex--;
        RefreshTutorial();
    }

    private void RefreshTutorial()
    {
        if (tutorialTitle != null) tutorialTitle.text = TutorialTitles[tutorialIndex];
        if (tutorialBody != null) tutorialBody.text = TutorialPages[tutorialIndex];
        if (tutorialPage != null) tutorialPage.text = $"{tutorialIndex + 1} / {TutorialPages.Length}";
        if (tutorialNextButton != null)
            UiKit.SetButtonLabel(tutorialNextButton, tutorialIndex >= TutorialPages.Length - 1 ? "LISTO" : "SIGUIENTE");
    }

    public void ShowRecords()
    {
        HideAll();
        if (recordsPanel != null) recordsPanel.SetActive(true);

        if (recordsBody != null)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < SaveData.BossCount; i++)
            {
                float t = SaveData.BestTime(i);
                string line = t < 0f
                    ? "sin vencer"
                    : $"{SaveData.FormatTime(t)}     nota {SaveData.RankName(SaveData.BestRank(i))}";
                sb.AppendLine($"{i + 1}. {SaveData.BossNames[i],-22}  {line}");
            }
            sb.AppendLine();
            sb.AppendLine($"Partidas ganadas: {SaveData.Clears}      en Difícil: {SaveData.HardClears}");
            recordsBody.text = sb.ToString();
        }
        Select(recordsBackButton);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private static void Select(Button button)
    {
        if (button != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
