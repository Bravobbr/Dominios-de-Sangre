using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// Gestor de audio global y persistente.
/// - Separa música, ambiente y un pool de voces SFX.
/// - Controla volúmenes independientes y los persiste en PlayerPrefs.
/// - Usa PlayOneShot sobre un pool para no cortar sonidos ni compartir pitch.
/// - Puede usar un AudioMixer si se le asigna uno (opcional).
/// - Sintetiza clangs metálicos por capas y un ambiente de fortaleza, sin assets.
/// </summary>
[DefaultExecutionOrder(-1000)]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Música de fondo (medieval / asedio)")]
    [Tooltip("Pista real opcional. Si está vacía se usa la música procedural de asedio.")]
    [SerializeField] private AudioClip medievalBattleClip;
    [Tooltip("Pista heredada: se usa si no hay medievalBattleClip asignada.")]
    public AudioClip backgroundMusic;
    [Tooltip("Adopta una música en loop que ya exista en la escena (solo si no hay pista asignada).")]
    [SerializeField] private bool adoptSceneMusic = false;
    [Tooltip("Genera una atmósfera medieval/asedio procedural si no hay pista real.")]
    [SerializeField] private bool useProceduralMusicFallback = true;
    [Tooltip("Filtro paso-bajo para mantener la música en segundo plano (0 = sin filtro).")]
    [Range(0f, 12000f)] public float musicLowPassCutoff = 3400f;
    [SerializeField] private float musicFadeInTime = 1.4f;
    [SerializeField] private float musicFadeOutTime = 0.9f;

    [Header("Clips SFX (opcional)")]
    [Tooltip("Override opcional para el movimiento de torre.")]
    public AudioClip clangClip;
    [Tooltip("Override opcional para la captura con torre.")]
    public AudioClip heavyClangClip;
    [Tooltip("Override opcional para impactos/capturas del resto de piezas.")]
    public AudioClip impactClip;
    [Tooltip("Override opcional para el viento/pulso de la fortaleza.")]
    public AudioClip ambientFortressClip;

    [Header("AudioMixer (opcional)")]
    public AudioMixer mixer;
    public string musicVolumeParameter = "MusicVolume";
    public string sfxVolumeParameter = "SFXVolume";

    [Header("Volúmenes iniciales")]
    [Range(0f, 1f)] public float musicVolume = 0.24f;
    [Range(0f, 1f)] public float sfxVolume = 0.85f;
    [Range(0f, 1f)] public float ambientVolume = 0.5f;

    [Header("Ducking (la música cede ante los clangs)")]
    [Range(0f, 1f)] public float duckTowerMove = 0.80f;
    [Range(0f, 1f)] public float duckTowerCapture = 0.50f;
    [Range(0f, 1f)] public float duckImpact = 0.75f;
    [SerializeField] private float duckAttack = 0.05f;
    [SerializeField] private float duckRelease = 0.45f;

    [Header("Voces y variación de pitch")]
    [Range(1, 24)] public int sfxVoices = 8;
    [Range(0f, 0.3f)] public float towerMovePitchJitter = 0.09f;
    [Range(0f, 0.2f)] public float towerCapturePitchJitter = 0.055f;
    [Range(0f, 0.3f)] public float impactPitchJitter = 0.09f;

    [Header("Ambiente")]
    [SerializeField] private bool permitirAmbienteFortaleza = true;

    [Header("Capas de música procedural (debug)")]
    [Tooltip("Permite aislar capas para comprobar el arreglo.")]
    public bool musicaCapaPedal = true;
    public bool musicaCapaCuernos = true;
    public bool musicaCapaPercusion = true;

    [SerializeField] private bool reproducirMusicaAlIniciar = true;

    private const string PrefMusicVolume = "audio.musicVolume";
    private const string PrefSfxVolume = "audio.sfxVolume";

    private AudioSource musicSource;
    private AudioSource musicAlterno;
    private AudioLowPassFilter musicFiltroA;
    private AudioLowPassFilter musicFiltroB;
    private AudioSource ambientSource;
    private AudioSource[] sfxSources;
    private int sfxCursor;

    private Coroutine fadeMusica;
    private Coroutine fadeAmbiente;
    private Coroutine rutinaDuck;
    private float musicDuck = 1f;
    private bool musicaDeteniendose;

    private bool ambienteFortalezaActivo;

    private AudioClip clangLigeroProcedural;
    private AudioClip clangFuerteProcedural;
    private AudioClip impactoProcedural;
    private AudioClip impactoFuerteProcedural;
    private AudioClip ambienteProcedural;
    private AudioClip musicaProcedural;
    private bool musicaDebugActivo;

    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    /// <summary>Crea el AudioManager si no existe y lo devuelve.</summary>
    public static AudioManager EnsureExists()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("AudioManager");
        return go.AddComponent<AudioManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicVolume = PlayerPrefs.GetFloat(PrefMusicVolume, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(PrefSfxVolume, sfxVolume);

        ConfigurarFuentes();
        ProcesarAudioDeEscena();
        AplicarVolumenes();
        SceneManager.sceneLoaded += AlCargarEscena;

        if (reproducirMusicaAlIniciar)
        {
            var clip = ResolverMusicaDeFondo(null);
            if (clip != null)
            {
                PlayMusic(clip, true, musicFadeInTime);
                LogEstadoMusica();
            }
        }

        musicaDebugActivo = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-music-debug") >= 0;
        if (musicaDebugActivo)
            Debug.Log("[AudioManager] Debug de música activo: F8 regenera | F9 cuernos | F10 percusión | F11 pedal.");
    }

    private void Update()
    {
        if (!musicaDebugActivo) return;

        if (Input.GetKeyDown(KeyCode.F8)) RegenerarMusicaProcedural();
        if (Input.GetKeyDown(KeyCode.F9)) AlternarCapaCuernos();
        if (Input.GetKeyDown(KeyCode.F10)) AlternarCapaPercusion();
        if (Input.GetKeyDown(KeyCode.F11)) AlternarCapaPedal();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= AlCargarEscena;
        if (Instance == this) Instance = null;
    }

    private void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        ProcesarAudioDeEscena();
    }

    private void ConfigurarFuentes()
    {
        musicSource = CrearFuenteHija("MusicA", true, 64, true, out musicFiltroA);
        musicAlterno = CrearFuenteHija("MusicB", true, 64, true, out musicFiltroB);
        ambientSource = CrearFuenteHija("Ambient", true, 96, false, out _);

        int voces = Mathf.Clamp(sfxVoices, 1, 24);
        sfxSources = new AudioSource[voces];
        for (int i = 0; i < voces; i++)
            sfxSources[i] = CrearFuenteHija("SFX" + i, false, 32, false, out _);

        sfxCursor = 0;
        AplicarFiltroMusica();
    }

    private AudioSource CrearFuenteHija(string nombre, bool loop, int priority, bool conFiltro,
        out AudioLowPassFilter filtro)
    {
        var hijo = new GameObject(nombre);
        hijo.transform.SetParent(transform, false);

        var fuente = hijo.AddComponent<AudioSource>();
        fuente.playOnAwake = false;
        fuente.loop = loop;
        fuente.spatialBlend = 0f;
        fuente.priority = priority;
        fuente.volume = 0f;

        filtro = null;
        if (conFiltro)
        {
            filtro = hijo.AddComponent<AudioLowPassFilter>();
            filtro.lowpassResonanceQ = 1f;
        }

        return fuente;
    }

    private void AplicarFiltroMusica()
    {
        bool activo = musicLowPassCutoff > 0f;
        float corte = activo ? Mathf.Clamp(musicLowPassCutoff, 10f, 22000f) : 22000f;

        if (musicFiltroA != null)
        {
            musicFiltroA.enabled = activo;
            musicFiltroA.cutoffFrequency = corte;
        }

        if (musicFiltroB != null)
        {
            musicFiltroB.enabled = activo;
            musicFiltroB.cutoffFrequency = corte;
        }
    }

    /// <summary>
    /// Silencia cualquier música en loop que ya traiga la escena para evitar
    /// que se solape con la atmósfera medieval. Solo la adopta si se pide.
    /// </summary>
    private void ProcesarAudioDeEscena()
    {
        var fuentes = FindObjectsOfType<AudioSource>();
        foreach (var fuente in fuentes)
        {
            if (fuente == musicSource || fuente == musicAlterno || fuente == ambientSource) continue;
            if (EsFuenteSfx(fuente)) continue;
            if (fuente.clip == null || !fuente.loop) continue;

            if (adoptSceneMusic && medievalBattleClip == null && backgroundMusic == null)
                backgroundMusic = fuente.clip;

            fuente.Stop();
            fuente.playOnAwake = false;
            fuente.enabled = false;
        }
    }

    private bool EsFuenteSfx(AudioSource fuente)
    {
        if (sfxSources == null) return false;
        for (int i = 0; i < sfxSources.Length; i++)
            if (sfxSources[i] == fuente) return true;
        return false;
    }

    // ------------------------------------------------------------------
    // Música
    // ------------------------------------------------------------------

    /// <summary>Reproduce música con fundido. Si cambia la pista, hace crossfade.</summary>
    public void PlayMusic(AudioClip clip, bool loop = true, float fade = 0.4f)
    {
        if (clip == null) return;
        if (musicSource == null || musicAlterno == null) ConfigurarFuentes();

        if (musicSource.clip == clip && musicSource.isPlaying && !musicaDeteniendose) return;

        if (fadeMusica != null)
        {
            StopCoroutine(fadeMusica);
            fadeMusica = null;
            DetenerTodasLasMusicas();
        }

        musicaDeteniendose = false;
        ResetDuck();

        if (musicSource.isPlaying && musicSource.clip != null)
        {
            // Crossfade: la pista actual sale mientras entra la nueva.
            var saliente = musicSource;
            var entrante = musicAlterno;
            musicSource = entrante;
            musicAlterno = saliente;

            entrante.clip = clip;
            entrante.loop = loop;
            entrante.volume = 0f;
            entrante.Play();

            fadeMusica = StartCoroutine(FadeMusicaCruzada(saliente, entrante, fade));
        }
        else
        {
            musicSource.clip = clip;
            musicSource.loop = loop;
            musicSource.volume = 0f;
            musicSource.Play();
            fadeMusica = StartCoroutine(FadeMusicaHacia(musicVolume, fade));
        }

        // La música sustituye al ambiente de fortaleza.
        DetenerAmbiente(0.8f);
    }

    /// <summary>Carga la música del nivel con fundido (crossfade si la pista cambia).</summary>
    public void PlayLevelMusic(AudioClip nivelClip)
    {
        var clip = ResolverMusicaDeFondo(nivelClip);
        if (clip == null)
        {
            StopMusic(musicFadeOutTime);
            return;
        }

        PlayMusic(clip, true, musicFadeInTime);
    }

    private AudioClip ResolverMusicaDeFondo(AudioClip clipNivel)
    {
        if (clipNivel != null) return clipNivel;
        if (medievalBattleClip != null) return medievalBattleClip;
        if (backgroundMusic != null) return backgroundMusic;
        if (useProceduralMusicFallback) return ObtenerMusicaProcedural();
        return null;
    }

    private AudioClip ObtenerMusicaProcedural()
    {
        if (musicaProcedural == null) musicaProcedural = GenerarMusicaMedieval();
        return musicaProcedural;
    }

    /// <summary>Regenera la pista procedural con las capas actuales y la reproduce.</summary>
    public void RegenerarMusicaProcedural()
    {
        musicaProcedural = null;
        var clip = ObtenerMusicaProcedural();
        if (clip == null) return;
        PlayMusic(clip, true, 0.6f);
        LogEstadoMusica();
    }

    public void AlternarCapaCuernos()
    {
        musicaCapaCuernos = !musicaCapaCuernos;
        RegenerarMusicaProcedural();
    }

    public void AlternarCapaPercusion()
    {
        musicaCapaPercusion = !musicaCapaPercusion;
        RegenerarMusicaProcedural();
    }

    public void AlternarCapaPedal()
    {
        musicaCapaPedal = !musicaCapaPedal;
        RegenerarMusicaProcedural();
    }

    /// <summary>Vuelca al log el estado real de la música para verificar qué suena.</summary>
    public void LogEstadoMusica()
    {
        var clip = musicSource != null ? musicSource.clip : null;
        string nombre = clip != null ? clip.name : "ninguna";
        float dur = clip != null ? clip.length : 0f;
        int sr = clip != null ? clip.frequency : 0;
        int canales = clip != null ? clip.channels : 0;
        bool sonando = musicSource != null && musicSource.isPlaying;

        Debug.Log($"[AudioManager] Música='{nombre}' dur={dur:F1}s sr={sr}Hz canales={canales} " +
                  $"sonando={sonando} vol={musicVolume:F2} duck={musicDuck:F2} " +
                  $"filtro={musicLowPassCutoff:F0}Hz capas[pedal={musicaCapaPedal}, " +
                  $"cuernos={musicaCapaCuernos}, percusión={musicaCapaPercusion}]");
    }

    public void StopMusic(float fade = 0.4f)
    {
        if (musicSource == null) return;

        if (fadeMusica != null)
        {
            StopCoroutine(fadeMusica);
            fadeMusica = null;
        }

        ResetDuck();
        musicaDeteniendose = true;
        fadeMusica = StartCoroutine(FadeMusicaSalida(Mathf.Max(0.01f, fade)));
    }

    private IEnumerator FadeMusicaHacia(float objetivo, float duracion)
    {
        float inicio = musicSource.volume;
        float t = 0f;
        duracion = Mathf.Max(0.0001f, duracion);

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(inicio, objetivo, t / duracion);
            yield return null;
        }

        musicSource.volume = objetivo;
        fadeMusica = null;
    }

    private IEnumerator FadeMusicaCruzada(AudioSource saliente, AudioSource entrante, float duracion)
    {
        float volumenSaliente = saliente != null ? saliente.volume : 0f;
        float t = 0f;
        duracion = Mathf.Max(0.0001f, duracion);

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duracion);

            if (saliente != null) saliente.volume = Mathf.Lerp(volumenSaliente, 0f, k);
            if (entrante != null) entrante.volume = Mathf.Lerp(0f, musicVolume, k);

            yield return null;
        }

        if (saliente != null)
        {
            saliente.Stop();
            saliente.clip = null;
            saliente.volume = 0f;
        }

        if (entrante != null) entrante.volume = musicVolume;
        fadeMusica = null;
    }

    private IEnumerator FadeMusicaSalida(float duracion)
    {
        float volA = musicSource != null ? musicSource.volume : 0f;
        float volB = musicAlterno != null ? musicAlterno.volume : 0f;
        float t = 0f;

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / duracion);

            if (musicSource != null) musicSource.volume = Mathf.Lerp(volA, 0f, k);
            if (musicAlterno != null) musicAlterno.volume = Mathf.Lerp(volB, 0f, k);

            yield return null;
        }

        DetenerTodasLasMusicas();
        musicaDeteniendose = false;
        fadeMusica = null;
    }

    private void DetenerTodasLasMusicas()
    {
        if (musicSource != null)
        {
            musicSource.Stop();
            musicSource.clip = null;
            musicSource.volume = 0f;
        }

        if (musicAlterno != null)
        {
            musicAlterno.Stop();
            musicAlterno.clip = null;
            musicAlterno.volume = 0f;
        }
    }

    private void ResetDuck()
    {
        if (rutinaDuck != null)
        {
            StopCoroutine(rutinaDuck);
            rutinaDuck = null;
        }

        musicDuck = 1f;
    }

    /// <summary>Baja brevemente la música para que el clang o el impacto destaquen.</summary>
    public void DuckMusic(float factor, float hold = 0.10f)
    {
        if (musicSource == null || !musicSource.isPlaying) return;
        if (fadeMusica != null) return; // no pelear con el fundido de entrada/salida

        factor = Mathf.Clamp01(factor);
        if (rutinaDuck != null) StopCoroutine(rutinaDuck);
        rutinaDuck = StartCoroutine(RutinaDuck(factor, hold));
    }

    private IEnumerator RutinaDuck(float factor, float hold)
    {
        float ataque = Mathf.Max(0.01f, duckAttack);
        float inicio = musicDuck;
        float t = 0f;

        while (t < ataque)
        {
            t += Time.unscaledDeltaTime;
            musicDuck = Mathf.Lerp(inicio, factor, t / ataque);
            AplicarVolumenMusica();
            yield return null;
        }

        musicDuck = factor;
        AplicarVolumenMusica();

        if (hold > 0f) yield return new WaitForSecondsRealtime(hold);

        float liberacion = Mathf.Max(0.01f, duckRelease);
        t = 0f;
        while (t < liberacion)
        {
            t += Time.unscaledDeltaTime;
            musicDuck = Mathf.Lerp(factor, 1f, t / liberacion);
            AplicarVolumenMusica();
            yield return null;
        }

        musicDuck = 1f;
        AplicarVolumenMusica();
        rutinaDuck = null;
    }

    private void AplicarVolumenMusica()
    {
        if (musicSource != null && fadeMusica == null)
            musicSource.volume = musicVolume * musicDuck;
    }

    // ------------------------------------------------------------------
    // Ambiente de fortaleza
    // ------------------------------------------------------------------

    /// <summary>
    /// Activa/desactiva el ambiente grave/viento de la Fortaleza de Hierro.
    /// Solo suena si no hay música asignada (o si se quitó la música).
    /// </summary>
    public void SetFortressAmbient(bool activo)
    {
        ambienteFortalezaActivo = activo && permitirAmbienteFortaleza;
        ActualizarAmbiente();
    }

    private void ActualizarAmbiente()
    {
        if (ambientSource == null) return;

        bool deberiaSonar = ambienteFortalezaActivo && !HayMusicaDeFondo();

        if (deberiaSonar)
        {
            if (ambientSource.clip == null)
                ambientSource.clip = ambientFortressClip != null ? ambientFortressClip : ObtenerAmbiente();

            if (!ambientSource.isPlaying)
            {
                ambientSource.volume = 0f;
                ambientSource.Play();
            }

            if (fadeAmbiente != null) StopCoroutine(fadeAmbiente);
            fadeAmbiente = StartCoroutine(FadeAmbienteHacia(VolumenAmbienteObjetivo(), 1.4f));
        }
        else
        {
            DetenerAmbiente(0.7f);
        }
    }

    private float VolumenAmbienteObjetivo()
    {
        return ambientVolume * Mathf.Clamp01(musicVolume * 2f);
    }

    private bool HayMusicaDeFondo()
    {
        return (musicSource != null && musicSource.isPlaying && musicSource.clip != null)
            || (musicAlterno != null && musicAlterno.isPlaying && musicAlterno.clip != null);
    }

    private void DetenerAmbiente(float fade)
    {
        if (ambientSource == null || !ambientSource.isPlaying) return;
        if (fadeAmbiente != null) StopCoroutine(fadeAmbiente);
        fadeAmbiente = StartCoroutine(FadeAmbienteHacia(0f, fade, detener: true));
    }

    private IEnumerator FadeAmbienteHacia(float objetivo, float duracion, bool detener = false)
    {
        float inicio = ambientSource.volume;
        float t = 0f;
        duracion = Mathf.Max(0.0001f, duracion);

        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            ambientSource.volume = Mathf.Lerp(inicio, objetivo, t / duracion);
            yield return null;
        }

        ambientSource.volume = objetivo;
        if (detener) ambientSource.Stop();
        fadeAmbiente = null;
    }

    // ------------------------------------------------------------------
    // SFX
    // ------------------------------------------------------------------

    /// <summary>Reproduce un SFX en una voz libre sin cortar los que ya suenan.</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f, float pitchJitter = 0.04f)
    {
        if (clip == null) return;
        if (sfxSources == null || sfxSources.Length == 0) ConfigurarFuentes();

        var fuente = sfxSources[sfxCursor];
        sfxCursor = (sfxCursor + 1) % sfxSources.Length;

        fuente.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        fuente.volume = sfxVolume;
        fuente.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    /// <summary>Clang metálico de torre (compatibilidad). Usa captura si fuerte.</summary>
    public void PlayClang(bool fuerte)
    {
        if (fuerte) PlayTowerCapture();
        else PlayTowerMove();
    }

    /// <summary>Movimiento de torre: hierro arrastrándose, corto y seco.</summary>
    public void PlayTowerMove()
    {
        var clip = clangClip != null ? clangClip : ObtenerClangLigero();
        PlaySFX(clip, 0.8f, towerMovePitchJitter);
        DuckMusic(duckTowerMove, 0.06f);
    }

    /// <summary>Captura con torre: impacto pesado de acero con resonancia corta.</summary>
    public void PlayTowerCapture()
    {
        var clip = heavyClangClip != null ? heavyClangClip : ObtenerClangFuerte();
        PlaySFX(clip, 1f, towerCapturePitchJitter);
        DuckMusic(duckTowerCapture, 0.14f);
    }

    /// <summary>Impacto/captura general para el resto de piezas.</summary>
    public void PlayImpact(bool fuerte = false)
    {
        AudioClip clip = impactClip;
        if (clip == null) clip = fuerte ? ObtenerImpactoFuerte() : ObtenerImpacto();
        PlaySFX(clip, fuerte ? 0.9f : 0.6f, impactPitchJitter);
        DuckMusic(duckImpact, fuerte ? 0.09f : 0.04f);
    }

    private AudioClip ObtenerClangLigero()
    {
        if (clangLigeroProcedural == null) clangLigeroProcedural = GenerarClang(false);
        return clangLigeroProcedural;
    }

    private AudioClip ObtenerClangFuerte()
    {
        if (clangFuerteProcedural == null) clangFuerteProcedural = GenerarClang(true);
        return clangFuerteProcedural;
    }

    private AudioClip ObtenerImpacto()
    {
        if (impactoProcedural == null) impactoProcedural = GenerarImpacto(false);
        return impactoProcedural;
    }

    private AudioClip ObtenerImpactoFuerte()
    {
        if (impactoFuerteProcedural == null) impactoFuerteProcedural = GenerarImpacto(true);
        return impactoFuerteProcedural;
    }

    private AudioClip ObtenerAmbiente()
    {
        if (ambienteProcedural == null) ambienteProcedural = GenerarAmbienteFortaleza();
        return ambienteProcedural;
    }

    // ------------------------------------------------------------------
    // Síntesis procedural
    // ------------------------------------------------------------------

    /// <summary>
    /// Clang metálico por capas:
    /// transitorio agudo + parciales inarmónicos (campana/yunque) + sub-grave.
    /// El movimiento es corto y seco; la captura añade eco y más peso.
    /// </summary>
    private static AudioClip GenerarClang(bool captura)
    {
        const int sr = 44100;
        float duracion = captura ? 0.95f : 0.32f;
        int n = Mathf.CeilToInt(sr * duracion);
        var datos = new float[n];

        float f0 = captura ? 132f : 205f;

        float[] ratios = captura
            ? new[] { 1f, 2.35f, 3.91f, 5.73f, 7.92f, 10.4f, 13.1f }
            : new[] { 1f, 2.71f, 5.24f, 8.15f, 11.7f };
        float[] amps = captura
            ? new[] { 0.9f, 0.6f, 0.45f, 0.32f, 0.22f, 0.14f, 0.08f }
            : new[] { 0.8f, 0.5f, 0.32f, 0.2f, 0.12f };
        float[] decays = captura
            ? new[] { 2.8f, 3.6f, 4.8f, 6.2f, 8f, 10.5f, 13f }
            : new[] { 8.5f, 11f, 15f, 19f, 24f };

        for (int p = 0; p < ratios.Length; p++)
        {
            float freq = f0 * ratios[p] * (1f + Random.Range(-0.004f, 0.004f));
            AgregarParcial(datos, sr, freq, amps[p], decays[p], Random.Range(0f, Mathf.PI * 2f));
        }

        // Transitorio agudo: el golpe de acero.
        int trN = Mathf.Min(n, Mathf.CeilToInt(sr * (captura ? 0.05f : 0.035f)));
        for (int i = 0; i < trN; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * (captura ? 85f : 130f));
            float ruido = Random.value * 2f - 1f;
            float agudo = Mathf.Sin(2f * Mathf.PI * (captura ? 3200f : 4100f) * t + 0.7f);
            datos[i] += (ruido * 0.45f + agudo * 0.18f) * env;
        }

        // Sub-grave: peso del hierro.
        float subFreq = captura ? 46f : 72f;
        float subAmp = captura ? 0.42f : 0.16f;
        float subDec = captura ? 9f : 20f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            datos[i] += Mathf.Sin(2f * Mathf.PI * subFreq * t) * subAmp * Mathf.Exp(-t * subDec);
        }

        // Cuerpo / asentamiento con algo de rugosidad.
        int cuerpoN = Mathf.Min(n, Mathf.CeilToInt(sr * (captura ? 0.5f : 0.18f)));
        for (int i = 0; i < cuerpoN; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * (captura ? 7f : 18f));
            datos[i] += (Random.value * 2f - 1f) * env * (captura ? 0.12f : 0.18f);
        }

        // Roce/arrastre para el movimiento de torre.
        if (!captura)
        {
            int roceN = Mathf.Min(n, Mathf.CeilToInt(sr * 0.22f));
            for (int i = 0; i < roceN; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Exp(-t * 12f) * (0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 120f * t));
                datos[i] += (Random.value * 2f - 1f) * env * 0.1f;
            }
        }

        // Eco corto de acero para la captura.
        if (captura)
        {
            int eco1 = Mathf.CeilToInt(sr * 0.085f);
            int eco2 = Mathf.CeilToInt(sr * 0.17f);
            int largo = Mathf.Min(Mathf.CeilToInt(sr * 0.45f), n);
            var copia = new float[largo];
            System.Array.Copy(datos, 0, copia, 0, largo);
            for (int k = 0; k < largo; k++)
            {
                if (k + eco1 < n) datos[k + eco1] += copia[k] * 0.30f;
                if (k + eco2 < n) datos[k + eco2] += copia[k] * 0.12f;
            }
        }

        NormalizarYSuavizar(datos, sr);
        return CrearClip(captura ? "ClangTorreCapturaProc" : "ClangTorreMovimientoProc", datos, sr);
    }

    /// <summary>Impacto seco para capturas del resto de piezas.</summary>
    private static AudioClip GenerarImpacto(bool fuerte)
    {
        const int sr = 44100;
        float duracion = fuerte ? 0.42f : 0.22f;
        int n = Mathf.CeilToInt(sr * duracion);
        var datos = new float[n];

        float f0 = fuerte ? 78f : 118f;
        float[] ratios = { 1f, 1.61f, 2.43f, 3.18f };
        float[] amps = { 0.9f, 0.5f, 0.3f, 0.16f };
        float[] decays = fuerte ? new[] { 6f, 8f, 11f, 15f } : new[] { 14f, 18f, 24f, 30f };

        for (int p = 0; p < ratios.Length; p++)
            AgregarParcial(datos, sr, f0 * ratios[p], amps[p], decays[p], Random.Range(0f, Mathf.PI * 2f));

        int trN = Mathf.Min(n, Mathf.CeilToInt(sr * 0.04f));
        for (int i = 0; i < trN; i++)
        {
            float t = i / (float)sr;
            float env = Mathf.Exp(-t * 140f);
            datos[i] += (Random.value * 2f - 1f) * env * 0.4f;
            datos[i] += Mathf.Sin(2f * Mathf.PI * 950f * t) * Mathf.Exp(-t * 60f) * 0.12f;
        }

        float sub = fuerte ? 42f : 58f;
        float subAmp = fuerte ? 0.35f : 0.18f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            datos[i] += Mathf.Sin(2f * Mathf.PI * sub * t) * subAmp * Mathf.Exp(-t * (fuerte ? 8f : 16f));
        }

        NormalizarYSuavizar(datos, sr);
        return CrearClip(fuerte ? "ImpactoFuerteProc" : "ImpactoProc", datos, sr);
    }

    /// <summary>
    /// Viento grave de fortaleza en loop perfecto (crossfade) para cuando
    /// no hay música asignada. Incluye un pulso sub-grave lento.
    /// </summary>
    private static AudioClip GenerarAmbienteFortaleza()
    {
        const int sr = 22050;
        float duracion = 7f;
        int n = Mathf.CeilToInt(sr * duracion);
        int fade = Mathf.CeilToInt(sr * 1f);
        int total = n + fade;

        var bruto = new float[total];
        float lpRapido = 0f;
        float lpLento = 0f;

        for (int i = 0; i < total; i++)
        {
            float t = i / (float)sr;
            float blanco = Random.value * 2f - 1f;
            lpRapido += (blanco - lpRapido) * 0.012f;
            lpLento += (blanco - lpLento) * 0.0015f;

            float rafaga = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.07f * t + Mathf.Sin(2f * Mathf.PI * 0.013f * t) * 1.5f);
            float viento = (lpRapido * 0.5f + lpLento * 0.35f) * rafaga;
            float pulso = Mathf.Sin(2f * Mathf.PI * 52f * t) * 0.10f
                        + Mathf.Sin(2f * Mathf.PI * 78.5f * t + 1.1f) * 0.05f;

            bruto[i] = viento * 0.9f + pulso;
        }

        var datos = new float[n];
        for (int i = 0; i < n; i++)
        {
            if (i < fade)
            {
                float a = i / (float)fade;
                datos[i] = Mathf.Lerp(bruto[n + i], bruto[i], a);
            }
            else
            {
                datos[i] = bruto[i];
            }
        }

        NormalizarA(datos, 0.5f);
        return CrearClip("AmbienteFortalezaProc", datos, sr);
    }

    /// <summary>
    /// Atmósfera medieval/de asedio en loop largo (48 s) con progresión armónica
    /// real (Re menor - Sib - Sol menor - La menor). El pedal grave mantiene el
    /// peso, el pad define el acorde, los cuernos lo hacen protagonista por turnos
    /// y los tambores marcan cada sección. Todo periódico: loop sin cortes.
    /// </summary>
    private AudioClip GenerarMusicaMedieval()
    {
        var reloj = System.Diagnostics.Stopwatch.StartNew();

        const int sr = 12000;
        const float duracion = 48f;
        const int secciones = 4;
        int n = Mathf.CeilToInt(sr * duracion);
        var datos = new float[n];

        // Acordes cuantizados al loop completo (cada sección dura 12 s).
        var acordes = new float[secciones, 3];
        acordes[0, 0] = Cuantizar(146.83f, duracion); // Dm:  D3
        acordes[0, 1] = Cuantizar(174.61f, duracion); //      F3
        acordes[0, 2] = Cuantizar(220.00f, duracion); //      A3
        acordes[1, 0] = Cuantizar(116.54f, duracion); // Bb:  Bb2
        acordes[1, 1] = Cuantizar(146.83f, duracion); //      D3
        acordes[1, 2] = Cuantizar(174.61f, duracion); //      F3
        acordes[2, 0] = Cuantizar(98.00f, duracion);  // Gm:  G2
        acordes[2, 1] = Cuantizar(116.54f, duracion); //      Bb2
        acordes[2, 2] = Cuantizar(146.83f, duracion); //      D3
        acordes[3, 0] = Cuantizar(110.00f, duracion); // Am:  A2
        acordes[3, 1] = Cuantizar(130.81f, duracion); //      C3
        acordes[3, 2] = Cuantizar(164.81f, duracion); //      E3

        // Bajos de cada acorde (una octava bajo la fundamental) para que la
        // progresión se oiga con definición y no como un retumbo indistinto.
        var bajos = new float[secciones];
        bajos[0] = Cuantizar(73.42f, duracion);  // D2
        bajos[1] = Cuantizar(58.27f, duracion);  // Bb1
        bajos[2] = Cuantizar(49.00f, duracion);  // G1
        bajos[3] = Cuantizar(55.00f, duracion);  // A1

        float fD1 = Cuantizar(36.71f, duracion);
        float fA1 = Cuantizar(55.00f, duracion);
        float fD2 = Cuantizar(73.42f, duracion);

        // Los cuernos alternan protagonismo por sección para no fatigar.
        var gananciaCuerno = new float[secciones] { 1.00f, 0.55f, 0.85f, 0.60f };
        const float zonaFundido = 0.20f; // 2.4 s de crossfade al final de cada sección

        for (int i = 0; i < n; i++)
        {
            float t = i / (float)sr;
            float u = t / duracion;
            float fase = u * secciones;
            int idx = Mathf.Clamp((int)fase, 0, secciones - 1);
            float frac = fase - Mathf.Floor(fase);

            float k = 0f;
            if (frac > 1f - zonaFundido)
                k = Mathf.SmoothStep(0f, 1f, (frac - (1f - zonaFundido)) / zonaFundido);
            int sig = (idx + 1) % secciones;

            float lfo1 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * u);
            float lfo2 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 3f * u + 1.7f);
            float lfo3 = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 2f * u + 0.6f);

            float muestra = 0f;

            // Pedal grave constante: la base de asedio.
            if (musicaCapaPedal)
            {
                muestra += Mathf.Sin(2f * Mathf.PI * fD1 * t) * (0.30f + 0.05f * lfo1);
                muestra += Mathf.Sin(2f * Mathf.PI * fA1 * t) * (0.16f + 0.04f * lfo3);
                muestra += OsciladorCalido(fD2, t) * (0.20f + 0.05f * lfo2);
            }

            // Colchón armónico: acorde actual que se funde con el siguiente.
            float padActual = 0f;
            for (int c = 0; c < 3; c++)
            {
                float g = c == 0 ? 0.12f : (c == 1 ? 0.075f : 0.10f);
                padActual += OsciladorCalido(acordes[idx, c], t) * g;
            }

            if (k > 0f)
            {
                float padSiguiente = 0f;
                for (int c = 0; c < 3; c++)
                {
                    float g = c == 0 ? 0.12f : (c == 1 ? 0.075f : 0.10f);
                    padSiguiente += OsciladorCalido(acordes[sig, c], t) * g;
                }
                padActual = Mathf.Lerp(padActual, padSiguiente, k);
            }

            muestra += padActual;

            // Cuernos: swell por sección con ataque/caída suaves y bajo definido.
            if (musicaCapaCuernos)
            {
                float x = (frac - 0.06f) / 0.56f;
                if (x > 0f && x < 1f)
                {
                    float env = Mathf.Sin(Mathf.PI * x);
                    env *= env;

                    float root = acordes[idx, 0];
                    float cuernos = OsciladorCuerno(root, t) * 0.55f
                                  + OsciladorCuerno(acordes[idx, 1], t) * 0.30f
                                  + OsciladorCuerno(acordes[idx, 2], t) * 0.42f
                                  + OsciladorCuerno(bajos[idx], t) * 0.24f;

                    muestra += cuernos * env * gananciaCuerno[idx] * 0.20f;
                }
            }

            datos[i] = muestra;
        }

        if (musicaCapaPercusion)
            AgregarPercusionLejana(datos, sr, n, duracion, secciones);

        NormalizarA(datos, 0.66f);
        var clip = CrearClip("MusicaMedievalProc", datos, sr);

        reloj.Stop();
        Debug.Log($"[AudioManager] Música procedural generada: {duracion:F0}s @ {sr}Hz, " +
                  $"secciones={secciones} (Dm-Bb-Gm-Am), muestras={n}, {reloj.ElapsedMilliseconds} ms, " +
                  $"capas[pedal={musicaCapaPedal}, cuernos={musicaCapaCuernos}, percusión={musicaCapaPercusion}]");
        return clip;
    }

    private static float Cuantizar(float frecuencia, float duracion)
    {
        float ciclos = Mathf.Max(1f, Mathf.Round(frecuencia * duracion));
        return ciclos / duracion;
    }

    private static float OsciladorCalido(float frecuencia, float t)
    {
        float w = 2f * Mathf.PI * frecuencia * t;
        return Mathf.Sin(w) + 0.20f * Mathf.Sin(2f * w) + 0.05f * Mathf.Sin(3f * w);
    }

    private static float OsciladorCuerno(float frecuencia, float t)
    {
        float w = 2f * Mathf.PI * frecuencia * t;
        return Mathf.Sin(w) + 0.32f * Mathf.Sin(2f * w)
             + 0.12f * Mathf.Sin(3f * w) + 0.04f * Mathf.Sin(4f * w);
    }

    private static void AgregarPercusionLejana(float[] datos, int sr, int n, float duracion, int secciones)
    {
        // Un golpe grave por sección + eco lejano suave: asedio sin ritmo insistente.
        float duracionSeccion = duracion / secciones;
        for (int b = 0; b < secciones; b++)
        {
            float inicioSeg = b * duracionSeccion + 0.6f;
            AgregarGolpeGrave(datos, sr, n, inicioSeg, 1f);
            AgregarGolpeGrave(datos, sr, n, inicioSeg + 0.5f, 0.33f);
        }
    }

    private static void AgregarGolpeGrave(float[] datos, int sr, int n, float inicioSeg, float amplitud)
    {
        int inicio = Mathf.RoundToInt(inicioSeg * sr);
        int largo = Mathf.Min(Mathf.RoundToInt(1.8f * sr), n - inicio);
        if (largo <= 0) return;

        for (int k = 0; k < largo; k++)
        {
            float t = k / (float)sr;
            float ataque = 1f - Mathf.Exp(-t * 70f);
            float env = ataque * Mathf.Exp(-t * 3.2f);
            float golpe = Mathf.Sin(2f * Mathf.PI * 48f * t) * env * 0.10f
                        + Mathf.Sin(2f * Mathf.PI * 72f * t) * env * 0.045f
                        + Mathf.Sin(2f * Mathf.PI * 38f * t) * env * 0.06f;
            datos[inicio + k] += golpe * amplitud;
        }
    }

    private static void AgregarParcial(float[] datos, int sr, float freq, float amp, float decaimiento, float fase)
    {
        if (freq <= 0f || freq >= sr * 0.5f) return;

        float w = 2f * Mathf.PI * freq;
        for (int i = 0; i < datos.Length; i++)
        {
            float t = i / (float)sr;
            datos[i] += Mathf.Sin(w * t + fase) * amp * Mathf.Exp(-t * decaimiento);
        }
    }

    private static void NormalizarYSuavizar(float[] datos, int sr)
    {
        NormalizarA(datos, 0.92f);

        for (int i = 0; i < datos.Length; i++)
            datos[i] = (float)System.Math.Tanh(datos[i] * 1.15f) * 0.95f;

        int fadeIn = Mathf.Clamp(Mathf.CeilToInt(sr * 0.002f), 1, datos.Length);
        int fadeOut = Mathf.Clamp(Mathf.CeilToInt(sr * 0.03f), 1, datos.Length);

        for (int i = 0; i < fadeIn; i++)
            datos[i] *= i / (float)fadeIn;

        for (int i = 0; i < fadeOut; i++)
            datos[datos.Length - 1 - i] *= i / (float)fadeOut;
    }

    private static void NormalizarA(float[] datos, float objetivo)
    {
        float pico = 0f;
        for (int i = 0; i < datos.Length; i++)
        {
            float abs = Mathf.Abs(datos[i]);
            if (abs > pico) pico = abs;
        }

        if (pico <= 0.0001f) return;

        float ganancia = objetivo / pico;
        for (int i = 0; i < datos.Length; i++)
            datos[i] *= ganancia;
    }

    private static AudioClip CrearClip(string nombre, float[] datos, int sampleRate)
    {
        var clip = AudioClip.Create(nombre, datos.Length, 1, sampleRate, false);
        clip.SetData(datos, 0);
        return clip;
    }

    // ------------------------------------------------------------------
    // Volúmenes
    // ------------------------------------------------------------------

    public void SetMusicVolume(float valor)
    {
        musicVolume = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(PrefMusicVolume, musicVolume);
        PlayerPrefs.Save();
        AplicarVolumenes();
    }

    public void SetSfxVolume(float valor)
    {
        sfxVolume = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(PrefSfxVolume, sfxVolume);
        PlayerPrefs.Save();
        AplicarVolumenes();
    }

    private void AplicarVolumenes()
    {
        if (sfxSources != null)
            for (int i = 0; i < sfxSources.Length; i++)
                if (sfxSources[i] != null) sfxSources[i].volume = sfxVolume;

        if (musicSource != null && fadeMusica == null) musicSource.volume = musicVolume * musicDuck;
        if (musicAlterno != null && fadeMusica == null) musicAlterno.volume = 0f;
        if (ambientSource != null && fadeAmbiente == null) ambientSource.volume = VolumenAmbienteObjetivo();

        AplicarFiltroMusica();

        if (mixer != null)
        {
            if (!string.IsNullOrEmpty(musicVolumeParameter))
                mixer.SetFloat(musicVolumeParameter, LinealADecibelios(musicVolume));
            if (!string.IsNullOrEmpty(sfxVolumeParameter))
                mixer.SetFloat(sfxVolumeParameter, LinealADecibelios(sfxVolume));
        }
    }

    private static float LinealADecibelios(float lineal)
    {
        return Mathf.Log10(Mathf.Max(lineal, 0.0001f)) * 20f;
    }
}
