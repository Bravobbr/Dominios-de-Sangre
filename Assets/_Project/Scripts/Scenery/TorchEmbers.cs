using UnityEngine;

/// <summary>
/// Emite brasas procedurales que ascienden desde una antorcha.
/// Reutiliza <see cref="Spark"/> para el movimiento y el desvanecido.
/// </summary>
public class TorchEmbers : MonoBehaviour
{
    private Color colorCaliente;
    private Color colorFrio;
    private float semilla;
    private float acumulado;
    private float intervalo = 0.11f;

    public void Init(Color caliente, Color frio, float seed)
    {
        colorCaliente = caliente;
        colorFrio = frio;
        semilla = seed;
        intervalo = Random.Range(0.08f, 0.16f);
    }

    private void Update()
    {
        acumulado += Time.deltaTime;
        if (acumulado < intervalo) return;

        acumulado = 0f;
        intervalo = Random.Range(0.08f, 0.16f);
        if (Random.value < 0.45f) return;

        LanzarBrasa();
    }

    private void LanzarBrasa()
    {
        var go = new GameObject("Brasa");
        Transform padre = transform.parent;
        if (padre != null) go.transform.SetParent(padre, true);

        Vector2 desvio = Random.insideUnitCircle * 0.22f;
        go.transform.position = transform.position + new Vector3(desvio.x, 0.16f + desvio.y, 0f);

        float tam = Random.Range(0.025f, 0.065f);
        go.transform.localScale = Vector3.one * tam;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSpriteFactory.Circulo;
        sr.sortingOrder = 12;
        sr.color = colorCaliente;

        Vector2 velocidad = new Vector2(Random.Range(-0.18f, 0.18f), Random.Range(0.55f, 1.15f));

        var brasa = go.AddComponent<Spark>();
        brasa.Init(
            velocidad,
            Random.Range(0.7f, 1.3f),
            sr,
            colorCaliente,
            colorFrio,
            Random.Range(0.2f, 0.6f),
            Random.Range(0.2f, 0.6f),
            -0.8f,
            0f);
    }
}
