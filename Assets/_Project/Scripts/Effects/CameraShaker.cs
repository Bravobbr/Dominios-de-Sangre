using System.Collections;
using UnityEngine;

/// <summary>
/// Screen shake para la cámara. Guarda la posición local original y aplica
/// una vibración con caída exponencial (ease-out) más un retroceso direccional
/// (kick) para dar peso al impacto. Incluye un micro-hitstop opcional.
/// </summary>
[DefaultExecutionOrder(-500)]
public class CameraShaker : MonoBehaviour
{
    public static CameraShaker Instance { get; private set; }

    [Header("Hitstop (congelado visual breve)")]
    public bool enableHitStop = true;
    [Range(0.01f, 0.12f)] public float hitStopDuration = 0.04f;

    private Vector3 posicionBase;
    private Coroutine rutina;
    private Coroutine rutinaHitStop;
    private float magnitudActual;
    private float timeScalePrevio = 1f;
    private bool hitStopActivo;

    /// <summary>Garantiza que exista una instancia (se engancha a la cámara principal).</summary>
    public static CameraShaker EnsureExists()
    {
        if (Instance != null) return Instance;

        var camara = Camera.main;
        if (camara == null) return null;

        var existente = camara.GetComponent<CameraShaker>();
        if (existente != null) return existente;

        return camara.gameObject.AddComponent<CameraShaker>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        posicionBase = transform.localPosition;
    }

    /// <summary>Agita la cámara sin dirección preferente.</summary>
    public void Shake(float duracion = 0.35f, float magnitud = 0.35f)
    {
        Shake(duracion, magnitud, Vector2.zero, 0f);
    }

    /// <summary>
    /// Agita la cámara con un retroceso direccional. Si ya hay un shake activo
    /// más fuerte, lo ignora.
    /// </summary>
    public void Shake(float duracion, float magnitud, Vector2 direccion, float retroceso)
    {
        if (rutina != null && magnitud < magnitudActual && retroceso <= 0f) return;

        if (rutina != null)
        {
            StopCoroutine(rutina);
            transform.localPosition = posicionBase;
        }

        rutina = StartCoroutine(RutinaShake(duracion, magnitud, direccion, retroceso));
    }

    /// <summary>
    /// Congela el tiempo de juego durante un instante para reforzar el impacto.
    /// Seguro para las corrutinas: restaura el timeScale previo.
    /// </summary>
    public void HitStop(float duracion = -1f)
    {
        if (!enableHitStop) return;
        if (duracion < 0f) duracion = hitStopDuration;
        if (duracion <= 0f) return;
        if (rutinaHitStop != null) return;

        rutinaHitStop = StartCoroutine(RutinaHitStop(duracion));
    }

    private IEnumerator RutinaShake(float duracion, float magnitud, Vector2 direccion, float retroceso)
    {
        magnitudActual = magnitud;
        duracion = Mathf.Max(0.0001f, duracion);

        Vector2 dir = direccion.sqrMagnitude > 0.0001f ? direccion.normalized : Vector2.zero;
        float semilla = Random.value * 100f;
        float transcurrido = 0f;

        while (transcurrido < duracion)
        {
            transcurrido += Time.deltaTime;

            float k = Mathf.Clamp01(transcurrido / duracion);
            float caida = Mathf.Pow(1f - k, 2.2f);
            float kick = retroceso * Mathf.Exp(-9f * k) * (1f - k);

            Vector2 ruido = new Vector2(
                Mathf.PerlinNoise(semilla, transcurrido * 38f) - 0.5f,
                Mathf.PerlinNoise(semilla + 13f, transcurrido * 38f) - 0.5f) * 2f;

            Vector2 offset = ruido * magnitud * caida + dir * kick;
            transform.localPosition = posicionBase + new Vector3(offset.x, offset.y, 0f);

            yield return null;
        }

        transform.localPosition = posicionBase;
        magnitudActual = 0f;
        rutina = null;
    }

    private IEnumerator RutinaHitStop(float duracion)
    {
        timeScalePrevio = Time.timeScale;
        hitStopActivo = true;
        Time.timeScale = 0f;

        float t = 0f;
        while (t < duracion)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        Time.timeScale = timeScalePrevio;
        hitStopActivo = false;
        rutinaHitStop = null;
    }

    private void OnDisable()
    {
        if (rutina != null)
        {
            StopCoroutine(rutina);
            rutina = null;
        }

        if (rutinaHitStop != null)
        {
            StopCoroutine(rutinaHitStop);
            rutinaHitStop = null;
        }

        if (hitStopActivo)
        {
            Time.timeScale = timeScalePrevio;
            hitStopActivo = false;
        }

        transform.localPosition = posicionBase;
        magnitudActual = 0f;
    }
}
