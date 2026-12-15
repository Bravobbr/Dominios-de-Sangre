using UnityEngine;

/// <summary>
/// Genera un estallido corto de humo oscuro y ceniza al capturar una pieza.
/// </summary>
public class SmokeAshVFX : MonoBehaviour
{
    private static Sprite _particulaSprite;

    private struct Particula
    {
        public Transform tr;
        public SpriteRenderer sr;
        public Vector3 vel;
        public float edad;
        public float vida;
        public float escalaInicial;
        public float escalaFinal;
        public Color colorBase;
    }

    private Particula[] _particulas;
    private int _activas;

    public static void Spawn(Vector3 posicion, int cantidad = 14, float velocidadMax = 2.4f, float duracion = 0.65f, float escalaMax = 0.34f)
    {
        GameObject go = new GameObject("SmokeAshVFX");
        go.transform.position = new Vector3(posicion.x, posicion.y, -0.2f);
        var vfx = go.AddComponent<SmokeAshVFX>();
        vfx.Inicializar(cantidad, velocidadMax, duracion, escalaMax);
    }

    private void Inicializar(int cantidad, float velocidadMax, float duracion, float escalaMax)
    {
        _activas = Mathf.Clamp(cantidad, 4, 40);
        _particulas = new Particula[_activas];
        Sprite sprite = ObtenerSpriteSuave();

        for (int i = 0; i < _activas; i++)
        {
            GameObject pGo = new GameObject($"Ash_{i}");
            pGo.transform.SetParent(transform, false);
            pGo.transform.localPosition = new Vector3(
                Random.Range(-0.14f, 0.14f),
                Random.Range(-0.14f, 0.14f),
                0f
            );

            var sr = pGo.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 15;

            // Alterna entre humo oscuro/ceniza y carbón apagado
            bool esCenizaClara = i % 3 == 0;
            Color col = esCenizaClara
                ? new Color(0.32f, 0.30f, 0.34f, 0.75f)
                : new Color(0.08f, 0.08f, 0.10f, 0.85f);
            sr.color = col;

            float angulo = Random.Range(0f, Mathf.PI * 2f);
            float rapidez = Random.Range(velocidadMax * 0.25f, velocidadMax);
            Vector3 vel = new Vector3(
                Mathf.Cos(angulo) * rapidez,
                Mathf.Sin(angulo) * rapidez + Random.Range(0.4f, 1.1f),
                0f
            );

            float escalaIni = Random.Range(escalaMax * 0.35f, escalaMax * 0.65f);
            float escalaFin = escalaIni * Random.Range(1.6f, 2.4f);
            pGo.transform.localScale = Vector3.one * escalaIni;

            _particulas[i] = new Particula
            {
                tr = pGo.transform,
                sr = sr,
                vel = vel,
                edad = 0f,
                vida = duracion * Random.Range(0.75f, 1.25f),
                escalaInicial = escalaIni,
                escalaFinal = escalaFin,
                colorBase = col
            };
        }
    }

    private void Update()
    {
        bool quedaAlguna = false;

        for (int i = 0; i < _activas; i++)
        {
            var p = _particulas[i];
            if (p.edad >= p.vida || p.tr == null) continue;

            quedaAlguna = true;
            p.edad += Time.deltaTime;
            float t = Mathf.Clamp01(p.edad / p.vida);

            // Frenado suave y flotación hacia arriba como humo/ceniza
            p.vel = Vector3.Lerp(p.vel, new Vector3(0f, 0.45f, 0f), Time.deltaTime * 4.5f);
            p.tr.localPosition += p.vel * Time.deltaTime;
            p.tr.Rotate(0f, 0f, (i % 2 == 0 ? 45f : -45f) * Time.deltaTime);

            float escalaActual = Mathf.Lerp(p.escalaInicial, p.escalaFinal, t);
            p.tr.localScale = Vector3.one * escalaActual;

            Color c = p.colorBase;
            c.a = Mathf.Lerp(p.colorBase.a, 0f, t * t);
            p.sr.color = c;

            if (p.edad >= p.vida)
            {
                p.tr.gameObject.SetActive(false);
            }

            _particulas[i] = p;
        }

        if (!quedaAlguna)
        {
            Destroy(gameObject);
        }
    }

    private static Sprite ObtenerSpriteSuave()
    {
        if (_particulaSprite != null) return _particulaSprite;

        int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        Vector2 centro = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
        float radioMax = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x, y), centro);
                float alfa = Mathf.Clamp01(1f - (dist / radioMax));
                alfa = alfa * alfa;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alfa));
            }
        }

        tex.Apply();
        _particulaSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
        return _particulaSprite;
    }
}