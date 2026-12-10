using UnityEngine;

/// <summary>
/// Pulso visual genérico: escala y desvanece un SpriteRenderer.
/// Se usa para el destello de impacto, la onda expansiva y la brasa de la casilla.
/// </summary>
public class PulseFade : MonoBehaviour
{
    private SpriteRenderer renderer;
    private Color color;
    private float duracion;
    private float transcurrido;
    private Vector2 escalaInicial;
    private Vector2 escalaFinal;
    private float alphaInicial;
    private float alphaFinal;
    private float giro;

    public void Init(SpriteRenderer sr, Color colorBase, float dur,
        Vector2 desde, Vector2 hasta, float alpha, float rotacion = 0f)
    {
        renderer = sr;
        color = colorBase;
        duracion = Mathf.Max(0.0001f, dur);
        escalaInicial = desde;
        escalaFinal = hasta;
        alphaInicial = Mathf.Clamp01(alpha);
        alphaFinal = 0f;
        giro = rotacion;

        transform.localScale = new Vector3(desde.x, desde.y, 1f);
        Aplicar(0f);
    }

    private void Update()
    {
        transcurrido += Time.deltaTime;
        float k = Mathf.Clamp01(transcurrido / duracion);
        Aplicar(k);

        if (k >= 1f) Destroy(gameObject);
    }

    private void Aplicar(float k)
    {
        float suave = 1f - Mathf.Pow(1f - k, 3f);

        transform.localScale = new Vector3(
            Mathf.LerpUnclamped(escalaInicial.x, escalaFinal.x, suave),
            Mathf.LerpUnclamped(escalaInicial.y, escalaFinal.y, suave),
            1f);

        if (giro != 0f)
            transform.localRotation = Quaternion.Euler(0f, 0f, giro * suave);

        if (renderer != null)
        {
            Color c = color;
            c.a = Mathf.LerpUnclamped(alphaInicial, alphaFinal, suave);
            renderer.color = c;
        }
    }
}
