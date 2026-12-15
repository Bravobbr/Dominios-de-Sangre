using UnityEngine;

/// <summary>
/// Balanceo muy leve de un estandarte colgado de un mástil. Rota el pivote
/// superior con Perlin para dar vida sin llamar demasiado la atención.
/// </summary>
public class BannerSway : MonoBehaviour
{
    private float semilla;
    private float amplitud;
    private float velocidad;
    private Quaternion rotacionBase;
    private Vector3 escalaBase;

    public void Init(float seed, float amplitudGrados = 4.5f, float speed = 0.7f)
    {
        semilla = seed;
        amplitud = Mathf.Max(0f, amplitudGrados);
        velocidad = Mathf.Max(0.05f, speed);
        rotacionBase = transform.localRotation;
        escalaBase = transform.localScale;
    }

    private void Update()
    {
        float n = Mathf.PerlinNoise(semilla, Time.time * velocidad) * 2f - 1f;
        float n2 = Mathf.PerlinNoise(semilla + 7.3f, Time.time * velocidad * 1.7f) * 2f - 1f;

        transform.localRotation = rotacionBase * Quaternion.Euler(0f, 0f, n * amplitud);

        Vector3 escala = escalaBase;
        escala.x *= 1f + n2 * 0.035f;
        transform.localScale = escala;
    }
}
