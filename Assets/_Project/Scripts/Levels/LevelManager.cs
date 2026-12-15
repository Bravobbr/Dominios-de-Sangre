using UnityEngine;

/// <summary>
/// Gestiona el nivel activo y orquesta el rebuild de piezas/fortaleza/IA.
/// Se inicializa antes de que ChessGameManager haga el spawn (ver GameBootstrap
/// y ChessGameManager.Start). Si no hay niveles asignados en el Inspector,
/// los carga automáticamente desde Resources/Levels.
/// </summary>
[DefaultExecutionOrder(-200)]
public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Niveles (si está vacío se cargan de Resources/Levels)")]
    public LevelDefinition[] levels;

    [Header("Nivel inicial")]
    [SerializeField] private int initialLevelIndex = 0;

    [Header("Pruebas")]
    [Tooltip("Permite cambiar de nivel con las teclas 1, 2, 3 y N (siguiente).")]
    [SerializeField] private bool enableDebugHotkeys = true;

    public LevelDefinition CurrentLevel { get; private set; }
    public int CurrentIndex { get; private set; }
    public int LevelCount => levels != null ? levels.Length : 0;

    private ChessGameManager gameManager;
    private BoardInputManager inputManager;

    private const string PrefCurrentIndex = "level.currentIndex";

    public static LevelManager EnsureExists()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("LevelManager");
        return go.AddComponent<LevelManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CargarDefinicionesSiHacenFalta();

        int nivelDesdeArgumentos = LeerNivelDesdeArgumentos();
        if (nivelDesdeArgumentos >= 0)
            initialLevelIndex = nivelDesdeArgumentos;

        CurrentIndex = Mathf.Clamp(initialLevelIndex, 0, Mathf.Max(0, LevelCount - 1));
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void CargarDefinicionesSiHacenFalta()
    {
        if (levels != null && levels.Length > 0) return;

        var cargados = Resources.LoadAll<LevelDefinition>("Levels");
        if (cargados != null && cargados.Length > 0)
        {
            System.Array.Sort(cargados, (a, b) => a.order.CompareTo(b.order));
            levels = cargados;
        }
        else
        {
            levels = new LevelDefinition[0];
        }
    }

    /// <summary>Lo llama ChessGameManager en su Start para aplicar el nivel inicial.</summary>
    public void RegisterGameManager(ChessGameManager gm)
    {
        gameManager = gm;

        if (LevelCount == 0)
        {
            // Sin niveles definidos: dejamos que ChessGameManager use su fallback.
            return;
        }

        int index = Mathf.Clamp(initialLevelIndex, 0, LevelCount - 1);
        ApplyLevel(index);
    }

    /// <summary>Carga un nivel por índice (0-based).</summary>
    public void LoadLevel(int index)
    {
        if (LevelCount == 0)
        {
            Debug.LogWarning("[LevelManager] No hay niveles definidos.");
            return;
        }

        ApplyLevel(Mathf.Clamp(index, 0, LevelCount - 1));
    }

    /// <summary>Avanza al siguiente nivel (con vuelta al primero).</summary>
    public void NextLevel()
    {
        if (LevelCount == 0) return;
        ApplyLevel((CurrentIndex + 1) % LevelCount);
    }

    /// <summary>Reaplica el nivel activo (útil tras cambios en el Inspector).</summary>
    public void ReloadCurrentLevel()
    {
        if (LevelCount == 0) return;
        ApplyLevel(CurrentIndex);
    }

    private void ApplyLevel(int index)
    {
        if (LevelCount == 0) return;

        CurrentIndex = index;
        CurrentLevel = levels[index];
        PlayerPrefs.SetInt(PrefCurrentIndex, index);

        if (gameManager == null) gameManager = FindObjectOfType<ChessGameManager>();
        if (gameManager == null) return;

        gameManager.RebuildForLevel(CurrentLevel);

        if (inputManager == null) inputManager = FindObjectOfType<BoardInputManager>();
        if (inputManager != null) inputManager.ResetState();

        var audio = AudioManager.Instance;
        if (audio != null)
        {
            audio.PlayLevelMusic(CurrentLevel.music);
            audio.SetFortressAmbient(CurrentLevel.enableFortress);
        }

        var fortaleza = FortressBuilder.EnsureExists();
        if (fortaleza != null)
        {
            if (CurrentLevel.enableFortress)
            {
                fortaleza.Configure(CurrentLevel.fortress);
                fortaleza.Build();
            }
            else
            {
                fortaleza.Clear();
            }
        }

        Debug.Log($"[LevelManager] Nivel activo: {CurrentLevel.displayName} (índice {index}).");
    }

    private void Update()
    {
        if (!enableDebugHotkeys || LevelCount == 0) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) LoadLevel(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) LoadLevel(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) LoadLevel(2);
        else if (Input.GetKeyDown(KeyCode.N)) NextLevel();
    }

    /// <summary>
    /// Hook de pruebas: permite arrancar un nivel desde línea de comandos,
    /// por ejemplo `DominiosDeSangre.exe -level 3` (1-based).
    /// Devuelve -1 si no se especifica.
    /// </summary>
    private static int LeerNivelDesdeArgumentos()
    {
        var args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-level" && int.TryParse(args[i + 1], out int nivel))
                return Mathf.Max(0, nivel - 1);
        }

        return -1;
    }
}
