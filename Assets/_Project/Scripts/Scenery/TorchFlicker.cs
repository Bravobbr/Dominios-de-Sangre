using UnityEngine;

/// <summary>
/// Parpadeo procedural de una antorcha: pulsa color y escala con Perlin.
/// Permite ajustar intensidad, velocidad y rango de escala por capa.
/// </summary>
public class TorchFlicker : MonoBehaviour
{
    private SpriteRenderer renderer;
    private Color colorBase;
    private Vector3 escalaBase;
    private float semilla;
    private float velocidad = 6f;
    private float intensidad = 0.35f;
    private float escalaMin = 0.9f;
    private float escalaMax = 1.12f;

    public void Init(SpriteRenderer sr, Color color, float seed)
    {
        Init(sr, color, seed, 0.35f, 6f, 0.9f, 1.12f);
    }

    public void Init(SpriteRenderer sr, Color color, float seed, float intensidad, float velocidad,
        float escalaMin, float escalaMax)
    {
        renderer = sr;
        colorBase = color;
        escalaBase = transform.localScale;
        semilla = seed;
        this.intensidad = Mathf.Clamp01(intensidad);
        this.velocidad = Mathf.Max(0.1f, velocidad);
        this.escalaMin = escalaMin;
        this.escalaMax = escalaMax;
    }

    private void Update()
    {
        if (renderer == null) return;

        float n = Mathf.PerlinNoise(semilla, Time.time * velocidad);
        float factor = Mathf.Lerp(1f - intensidad, 1f + intensidad, n);

        Color c = colorBase;
        c.r = Mathf.Clamp01(colorBase.r * factor);
        c.g = Mathf.Clamp01(colorBase.g * factor);
        c.b = Mathf.Clamp01(colorBase.b * factor);
        renderer.color = c;

        transform.localScale = escalaBase * Mathf.Lerp(escalaMin, escalaMax, n);
    }
}
