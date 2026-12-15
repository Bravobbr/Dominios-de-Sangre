using UnityEngine;

/// <summary>
/// Chispa/brasa individual del VFX. Se mueve con velocidad inicial, arrastre
/// suave y gravedad, se estira en la dirección de avance, cambia de color
/// (blanco-amarillo -> naranja -> rojo oscuro) y se desvanece.
/// </summary>
public class Spark : MonoBehaviour
{
    private Vector2 velocidad;
    private float vida;
    private float vidaMaxima;
    private float escalaInicial;
    private SpriteRenderer renderer;
    private Color colorCaliente;
    private Color colorFrio;
    private float estiramiento;
    private float arrastre;
    private float gravedad;
    private float giro;
    private float velocidadInicial;
    private float semilla;

    /// <summary>Compatibilidad con llamadas antiguas.</summary>
    public void Init(Vector2 velocidadInicial, float tiempoDeVida, SpriteRenderer sr)
    {
        Init(velocidadInicial, tiempoDeVida, sr,
            sr != null ? sr.color : Color.white,
            new Color(0.35f, 0.06f, 0.03f, 1f),
            1.2f, 2f, -16f, 0f);
    }

    public void Init(Vector2 velocidadInicial, float tiempoDeVida, SpriteRenderer sr,
        Color caliente, Color frio,
        float estiramiento = 1.4f, float arrastre = 2f,
        float gravedad = -16f, float giro = 0f)
    {
        velocidad = velocidadInicial;
        vida = tiempoDeVida;
        vidaMaxima = Mathf.Max(0.0001f, tiempoDeVida);
        renderer = sr;
        colorCaliente = caliente;
        colorFrio = frio;
        this.estiramiento = Mathf.Max(0f, estiramiento);
        this.arrastre = Mathf.Max(0f, arrastre);
        this.gravedad = gravedad;
        this.giro = giro;
        escalaInicial = transform.localScale.x;
        this.velocidadInicial = Mathf.Max(0.0001f, velocidadInicial.magnitude);
        semilla = Random.value * 10f;

        AlinearConVelocidad();
        AplicarColor(1f);
    }

    private void Update()
    {
        vida -= Time.deltaTime;
        if (vida <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        velocidad.y += gravedad * Time.deltaTime;
        if (arrastre > 0f) velocidad *= Mathf.Exp(-arrastre * Time.deltaTime);

        transform.position += (Vector3)(velocidad * Time.deltaTime);

        float t = Mathf.Clamp01(vida / vidaMaxima);
        AplicarColor(t);

        float rapidez = velocidad.magnitude;
        float factor = Mathf.Clamp01(rapidez / velocidadInicial);
        float est = 1f + estiramiento * factor;
        float baseEscala = escalaInicial * Mathf.Lerp(0.25f, 1f, t);

        transform.localScale = new Vector3(
            baseEscala * est,
            baseEscala / Mathf.Sqrt(est),
            1f);

        AlinearConVelocidad();
    }

    private void AlinearConVelocidad()
    {
        if (velocidad.sqrMagnitude < 0.000001f) return;

        float angulo = Mathf.Atan2(velocidad.y, velocidad.x) * Mathf.Rad2Deg;
        if (giro != 0f)
            angulo += Mathf.Sin(Time.time * 22f + semilla) * giro;

        transform.localRotation = Quaternion.Euler(0f, 0f, angulo);
    }

    private void AplicarColor(float t)
    {
        if (renderer == null) return;

        Color c = Color.Lerp(colorFrio, colorCaliente, t);
        c.a = Mathf.Clamp01(t * 1.35f);
        renderer.color = c;
    }
}
