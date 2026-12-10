using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Motas de brasa/dust lentas que flotan en el perímetro de la fortaleza
/// (nunca sobre las casillas) para dar atmósfera sin tapar la legibilidad.
/// </summary>
public class AmbientMotes : MonoBehaviour
{
    private class Mota
    {
        public GameObject go;
        public SpriteRenderer sr;
        public Vector2 velocidad;
        public float vida;
        public float vidaMaxima;
        public float alpha;
        public float tamano;
        public float semilla;
    }

    private readonly List<Mota> motas = new List<Mota>();

    private float minX, maxX, minY, maxY;
    private float interior;
    private Color colorCalido;
    private Color colorFrio;
    private float intervalo = 0.32f;
    private float alphaBase = 0.22f;
    private float acumulado;
    private float semilla;
    private int maxMotes = 28;

    public void Init(float minX, float maxX, float minY, float maxY, float interior,
        Color calido, Color frio, float intervalo, float alphaBase, float seed)
    {
        this.minX = minX;
        this.maxX = maxX;
        this.minY = minY;
        this.maxY = maxY;
        this.interior = Mathf.Max(0f, interior);
        colorCalido = calido;
        colorFrio = frio;
        this.intervalo = Mathf.Max(0.05f, intervalo);
        this.alphaBase = Mathf.Clamp01(alphaBase);
        semilla = seed;
        acumulado = this.intervalo;
    }

    private void Update()
    {
        ActualizarMotas();

        acumulado += Time.deltaTime;
        if (acumulado < intervalo) return;
        acumulado = 0f;
        intervalo = Random.Range(0.18f, 0.55f);

        if (motas.Count >= maxMotes) return;
        if (Random.value < 0.25f) return;

        CrearMota();
    }

    private void CrearMota()
    {
        Vector2 pos = PuntoEnPerimetro();

        var go = new GameObject("MotaFortaleza");
        go.transform.SetParent(transform, false);
        go.transform.position = new Vector3(pos.x, pos.y, 0f);

        float tam = Random.Range(0.025f, 0.065f);
        go.transform.localScale = new Vector3(tam, tam, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSpriteFactory.Circulo;
        sr.sortingOrder = 14;
        sr.color = colorCalido;

        var mota = new Mota
        {
            go = go,
            sr = sr,
            velocidad = new Vector2(Random.Range(-0.08f, 0.08f), Random.Range(0.06f, 0.24f)),
            vida = Random.Range(4f, 7f),
            alpha = alphaBase * Random.Range(0.55f, 1.15f),
            tamano = tam,
            semilla = Random.value * 10f
        };
        mota.vidaMaxima = mota.vida;

        motas.Add(mota);
    }

    private Vector2 PuntoEnPerimetro()
    {
        int lado = Random.Range(0, 4);

        switch (lado)
        {
            case 0: // arriba
                return new Vector2(Random.Range(minX, maxX), Random.Range(Mathf.Max(interior, minY), maxY));
            case 1: // abajo
                return new Vector2(Random.Range(minX, maxX), Random.Range(minY, Mathf.Min(-interior, maxY)));
            case 2: // izquierda
                return new Vector2(Random.Range(minX, Mathf.Min(-interior, maxX)), Random.Range(minY, maxY));
            default: // derecha
                return new Vector2(Random.Range(Mathf.Max(interior, minX), maxX), Random.Range(minY, maxY));
        }
    }

    private void ActualizarMotas()
    {
        for (int i = motas.Count - 1; i >= 0; i--)
        {
            var m = motas[i];
            if (m.go == null)
            {
                motas.RemoveAt(i);
                continue;
            }

            m.vida -= Time.deltaTime;
            if (m.vida <= 0f)
            {
                Destroy(m.go);
                motas.RemoveAt(i);
                continue;
            }

            float vidaT = Mathf.Clamp01(m.vida / m.vidaMaxima);
            float entrada = Mathf.Clamp01((1f - vidaT) * m.vidaMaxima / 0.7f);
            float salida = Mathf.Clamp01(vidaT * m.vidaMaxima / 1.4f);
            float parpadeo = 0.75f + 0.25f * Mathf.PerlinNoise(m.semilla, Time.time * 1.6f);
            float alpha = m.alpha * Mathf.Clamp01(entrada * salida) * parpadeo;

            m.velocidad.x += Mathf.Sin(Time.time * 0.9f + m.semilla) * 0.012f * Time.deltaTime;
            m.velocidad.y += 0.01f * Time.deltaTime;
            m.velocidad *= Mathf.Exp(-0.12f * Time.deltaTime);

            m.go.transform.position += (Vector3)(m.velocidad * Time.deltaTime);

            Color c = Color.Lerp(colorFrio, colorCalido, vidaT);
            c.a = Mathf.Clamp01(alpha);
            m.sr.color = c;

            float escala = m.tamano * Mathf.Lerp(0.55f, 1.15f, vidaT);
            m.go.transform.localScale = new Vector3(escala, escala, 1f);
        }
    }
}
