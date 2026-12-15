using UnityEngine;

/// <summary>
/// Construcción procedural de la "Fortaleza de Hierro" para el Nivel 3.
/// Murallas por capas (zócalo, cuerpo, cornisas metálicas y almenas en todo el
/// perímetro), bastiones de esquina con coronas y anclajes, puerta con reja,
/// estandartes con balanceo, soportes de armas, antorchas/braseros con brazos de
/// hierro, motas de brasa lentas y viñeta. Todo se calcula desde los límites del
/// tablero y se destruye con la raíz al salir del nivel.
/// </summary>
public class FortressBuilder : MonoBehaviour
{
    public static FortressBuilder Instance { get; private set; }

    [Header("Estilo (se puede sobrescribir desde LevelDefinition)")]
    public FortressStyle style = new FortressStyle();

    private GameObject raiz;

    // El fondo de la escena usa sortingOrder 0; desplazamos las capas negativas
    // de la fortaleza para que las murallas/bastiones queden visibles por encima
    // del fondo y por debajo de las capas de primer plano.
    private const int OrdenDesfase = 35;

    public static FortressBuilder EnsureExists()
    {
        if (Instance != null) return Instance;

        var go = new GameObject("FortressBuilder");
        return go.AddComponent<FortressBuilder>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Configure(FortressStyle nuevoEstilo)
    {
        style = nuevoEstilo ?? new FortressStyle();
    }

    /// <summary>Elimina la fortaleza actual.</summary>
    public void Clear()
    {
        if (raiz != null)
        {
            raiz.SetActive(false);
            Destroy(raiz);
            raiz = null;
        }
    }

    /// <summary>Construye la fortaleza alrededor del tablero actual.</summary>
    public void Build()
    {
        Clear();

        raiz = new GameObject("FortalezaDeHierro");
        raiz.transform.SetParent(transform, false);

        float tile = 1f;
        Vector2 origen = new Vector2(0.5f, 0.5f);

        if (ChessBoardManager.Instance != null)
        {
            tile = ChessBoardManager.Instance.tamañoCasilla;
            origen = ChessBoardManager.Instance.esquinaInferiorIzquierda;
        }

        float minX = origen.x - tile * 0.5f;
        float maxX = origen.x + tile * 7.5f;
        float minY = origen.y - tile * 0.5f;
        float maxY = origen.y + tile * 7.5f;

        float centroX = (minX + maxX) * 0.5f;
        float centroY = (minY + maxY) * 0.5f;
        float anchoTablero = maxX - minX;
        float altoTablero = maxY - minY;

        float t = Mathf.Max(0.1f, style.wallThickness);
        float inset = Mathf.Max(0f, style.wallInset);

        float largoV = altoTablero + (inset + t) * 2f;
        float largoH = anchoTablero + (inset + t) * 2f;

        float paredIzq = minX - inset - t * 0.5f;
        float paredDer = maxX + inset + t * 0.5f;
        float paredSup = maxY + inset + t * 0.5f;
        float paredInf = minY - inset - t * 0.5f;

        CrearMuros(centroX, centroY, paredIzq, paredDer, paredSup, paredInf, largoV, largoH, t);
        CrearAlmenas(centroX, centroY, anchoTablero, largoV, paredIzq, paredDer, paredSup, paredInf, t);

        if (style.cornerTowers)
            CrearTorresEsquina(minX, maxX, minY, maxY, t, inset);

        CrearMarcos(centroX, centroY, minX, maxX, minY, maxY, anchoTablero, altoTablero, tile);

        if (style.gate)
            CrearPuerta(centroX, paredSup, t);

        if (style.banners)
            CrearEstandartes(paredIzq, paredDer, centroY, t);

        if (style.weaponRacks)
            CrearRacksArmas(centroX, paredInf, t);

        if (style.torches)
            CrearAntorchas(centroY, paredIzq, paredDer, t);

        if (style.braziers)
            CrearBraseros(centroX, paredSup, paredInf, t);

        if (style.ambientMotes)
            CrearMotesAmbientales(minX, maxX, minY, maxY, t, inset);

        CrearVineta(centroX, centroY);
    }

    // ------------------------------------------------------------------
    // Muros
    // ------------------------------------------------------------------

    private void CrearMuros(float centroX, float centroY,
        float paredIzq, float paredDer, float paredSup, float paredInf,
        float largoV, float largoH, float t)
    {
        Vector2 tamV = new Vector2(t, largoV);
        Vector2 tamH = new Vector2(largoH, t);

        // Sombras para separar los muros del tablero.
        CrearRect("SombraMuroIzq", new Vector3(paredIzq + 0.14f, centroY - 0.14f), tamV * 1.05f, style.stoneShadowColor, -34);
        CrearRect("SombraMuroDer", new Vector3(paredDer + 0.14f, centroY - 0.14f), tamV * 1.05f, style.stoneShadowColor, -34);
        CrearRect("SombraMuroSup", new Vector3(centroX, paredSup + 0.14f), tamH * 1.03f, style.stoneShadowColor, -34);
        CrearRect("SombraMuroInf", new Vector3(centroX, paredInf - 0.14f), tamH * 1.03f, style.stoneShadowColor, -34);

        // Piedra base.
        CrearRect("MuroIzquierdo", new Vector3(paredIzq, centroY), tamV, style.wallColor, -30);
        CrearRect("MuroDerecho", new Vector3(paredDer, centroY), tamV, style.wallColor, -30);
        CrearRect("MuroSuperior", new Vector3(centroX, paredSup), tamH, style.wallColor, -30);
        CrearRect("MuroInferior", new Vector3(centroX, paredInf), tamH, style.wallColor, -30);

        DetallarMuro(new Vector3(paredIzq, centroY), tamV, false, +1);
        DetallarMuro(new Vector3(paredDer, centroY), tamV, false, -1);
        DetallarMuro(new Vector3(centroX, paredSup), tamH, true, -1);
        DetallarMuro(new Vector3(centroX, paredInf), tamH, true, +1);
    }

    private void DetallarMuro(Vector3 centro, Vector2 tamano, bool horizontal, int ladoInterior)
    {
        CrearBiselMuro(centro, tamano, horizontal, -29);
        CrearBandasHierro(centro, tamano, horizontal);

        float ancho = tamano.x;
        float alto = tamano.y;

        // Zócalo sombreado en la cara interior.
        Vector3 zocalo = horizontal
            ? new Vector3(centro.x, centro.y + ladoInterior * (alto * 0.5f - alto * 0.14f))
            : new Vector3(centro.x + ladoInterior * (ancho * 0.5f - ancho * 0.14f), centro.y);
        Vector2 tamZocalo = horizontal
            ? new Vector2(ancho * 0.99f, alto * 0.26f)
            : new Vector2(ancho * 0.26f, alto * 0.99f);
        CrearRect("ZocaloMuro", zocalo, tamZocalo, ConAlfa(style.stoneShadowColor, 0.85f), -29);

        // Cornisas metálicas longitudinales en ambos bordes.
        CrearCornisaMuro(centro, tamano, horizontal, +1);
        CrearCornisaMuro(centro, tamano, horizontal, -1);

        // Sillares: juntas sutiles y desconchones claros.
        float largo = horizontal ? ancho : alto;
        int juntas = Mathf.Max(2, Mathf.RoundToInt(largo / 1.35f));
        float paso = largo / juntas;

        for (int i = 1; i < juntas; i++)
        {
            float p = -largo * 0.5f + paso * i;
            float variacion = Ruido(i * 17 + (horizontal ? 3 : 9));
            Vector3 pos = horizontal
                ? new Vector3(centro.x + p, centro.y + (variacion - 0.5f) * alto * 0.08f)
                : new Vector3(centro.x + (variacion - 0.5f) * ancho * 0.08f, centro.y + p);
            Vector2 tam = horizontal
                ? new Vector2(0.035f, alto * 0.70f)
                : new Vector2(ancho * 0.70f, 0.035f);
            CrearRect("JuntaSillar", pos, tam, ConAlfa(style.stoneShadowColor, 0.55f), -28);

            if (i % 3 == 0)
            {
                Vector3 posChip = horizontal
                    ? new Vector3(centro.x + p + paso * 0.32f, centro.y + ladoInterior * alto * 0.20f)
                    : new Vector3(centro.x + ladoInterior * ancho * 0.20f, centro.y + p + paso * 0.32f);
                Vector2 tamChip = horizontal
                    ? new Vector2(0.11f, 0.05f)
                    : new Vector2(0.05f, 0.11f);
                CrearRect("Desconchon", posChip, tamChip, ConAlfa(style.bevelHighlightColor, 0.42f), -28);
            }
        }

        CrearSaeterasMuro(centro, tamano, horizontal, ladoInterior);
    }

    private void CrearCornisaMuro(Vector3 centro, Vector2 tamano, bool horizontal, int lado)
    {
        float ancho = tamano.x;
        float alto = tamano.y;
        float grosor = (horizontal ? alto : ancho) * 0.14f;
        float desplazamiento = (horizontal ? alto : ancho) * 0.40f;

        Vector3 pos = horizontal
            ? new Vector3(centro.x, centro.y + lado * desplazamiento)
            : new Vector3(centro.x + lado * desplazamiento, centro.y);
        Vector2 tam = horizontal
            ? new Vector2(ancho * 0.985f, grosor)
            : new Vector2(grosor, alto * 0.985f);

        CrearRect("CornisaHierro", pos, tam, style.ironBandColor, -27);

        Vector3 posBrilo = horizontal
            ? new Vector3(pos.x, pos.y + lado * grosor * 0.34f)
            : new Vector3(pos.x + lado * grosor * 0.34f, pos.y);
        Vector2 tamBrilo = horizontal
            ? new Vector2(tam.x * 0.995f, grosor * 0.30f)
            : new Vector2(grosor * 0.30f, tam.y * 0.995f);
        CrearRect("BrilloCornisa", posBrilo, tamBrilo, ConAlfa(style.bevelHighlightColor, 0.70f), -26);

        float largo = horizontal ? tam.x : tam.y;
        int remaches = Mathf.Max(2, Mathf.RoundToInt(largo / 1.25f));
        float paso = largo / remaches;

        for (int i = 0; i < remaches; i++)
        {
            float p = -largo * 0.5f + paso * (i + 0.5f);
            Vector3 posRemache = horizontal
                ? new Vector3(centro.x + p, pos.y)
                : new Vector3(pos.x, centro.y + p);
            CrearRect("RemacheCornisa", posRemache, new Vector2(0.09f, 0.09f),
                style.rivetColor, -25, RuntimeSpriteFactory.Circulo);
        }
    }

    private void CrearSaeterasMuro(Vector3 centro, Vector2 tamano, bool horizontal, int ladoInterior)
    {
        float largo = horizontal ? tamano.x : tamano.y;
        float t = horizontal ? tamano.y : tamano.x;
        float[] posiciones = { -0.34f, -0.12f, 0.12f, 0.34f };

        for (int i = 0; i < posiciones.Length; i++)
        {
            float p = largo * posiciones[i];
            float cerca = Mathf.Abs(p) < Mathf.Max(1.2f, t * 1.3f) ? 0.75f : 1f;

            Vector3 pos = horizontal
                ? new Vector3(centro.x + p, centro.y + ladoInterior * t * 0.14f)
                : new Vector3(centro.x + ladoInterior * t * 0.14f, centro.y + p);

            Vector2 marco = horizontal
                ? new Vector2(0.20f, t * 0.62f)
                : new Vector2(t * 0.62f, 0.20f);
            Vector2 ranura = horizontal
                ? new Vector2(0.075f, t * 0.42f)
                : new Vector2(t * 0.42f, 0.075f);

            CrearRect("MarcoSaetera", pos, marco, ConAlfa(style.bevelHighlightColor, 0.55f * cerca), -27);
            CrearRect("Saetera", pos, ranura, ConAlfa(style.bevelShadowColor, 0.95f), -26);
        }
    }

    private void CrearBiselMuro(Vector3 centro, Vector2 tamano, bool horizontal, int orden)
    {
        if (horizontal)
        {
            CrearRect("BiselClaro", new Vector3(centro.x, centro.y + tamano.y * 0.30f),
                new Vector2(tamano.x * 0.985f, tamano.y * 0.18f), style.bevelHighlightColor, orden);
            CrearRect("BiselOscuro", new Vector3(centro.x, centro.y - tamano.y * 0.30f),
                new Vector2(tamano.x * 0.985f, tamano.y * 0.20f), style.bevelShadowColor, orden);
        }
        else
        {
            CrearRect("BiselClaro", new Vector3(centro.x - tamano.x * 0.30f, centro.y),
                new Vector2(tamano.x * 0.18f, tamano.y * 0.985f), style.bevelHighlightColor, orden);
            CrearRect("BiselOscuro", new Vector3(centro.x + tamano.x * 0.30f, centro.y),
                new Vector2(tamano.x * 0.20f, tamano.y * 0.985f), style.bevelShadowColor, orden);
        }

        CrearRemaches(centro, tamano, horizontal, orden + 1);
    }

    private void CrearRemaches(Vector3 centro, Vector2 tamano, bool horizontal, int orden)
    {
        float largo = horizontal ? tamano.x : tamano.y;
        int n = Mathf.Max(2, Mathf.RoundToInt(largo / 1.0f));
        float paso = largo / n;
        float diam = Mathf.Min(tamano.x, tamano.y) * 0.16f;

        for (int i = 0; i < n; i++)
        {
            float p = -largo * 0.5f + paso * (i + 0.5f);
            Vector3 pos = horizontal
                ? new Vector3(centro.x + p, centro.y)
                : new Vector3(centro.x, centro.y + p);
            CrearRect("Remache", pos, new Vector2(diam, diam), style.rivetColor, orden, RuntimeSpriteFactory.Circulo);
        }
    }

    private void CrearBandasHierro(Vector3 centro, Vector2 tamano, bool horizontal)
    {
        float largo = horizontal ? tamano.x : tamano.y;
        int n = Mathf.Max(2, Mathf.RoundToInt(largo / 1.4f));
        float paso = largo / n;

        for (int i = 0; i < n; i++)
        {
            float p = -largo * 0.5f + paso * (i + 0.5f);
            if (horizontal)
            {
                CrearRect("BandaHierro", new Vector3(centro.x + p, centro.y),
                    new Vector2(0.13f, tamano.y * 1.05f), style.ironBandColor, -27);
                CrearRect("RemacheBanda", new Vector3(centro.x + p, centro.y + tamano.y * 0.30f),
                    new Vector2(0.08f, 0.08f), style.rivetColor, -26, RuntimeSpriteFactory.Circulo);
            }
            else
            {
                CrearRect("BandaHierro", new Vector3(centro.x, centro.y + p),
                    new Vector2(tamano.x * 1.05f, 0.13f), style.ironBandColor, -27);
                CrearRect("RemacheBanda", new Vector3(centro.x - tamano.x * 0.30f, centro.y + p),
                    new Vector2(0.08f, 0.08f), style.rivetColor, -26, RuntimeSpriteFactory.Circulo);
            }
        }
    }

    // ------------------------------------------------------------------
    // Almenas
    // ------------------------------------------------------------------

    private void CrearAlmenas(float centroX, float centroY, float anchoTablero, float largoV,
        float paredIzq, float paredDer, float paredSup, float paredInf, float t)
    {
        int almenasH = Mathf.Max(4, style.battlements);
        float minX = centroX - anchoTablero * 0.5f;
        float pasoH = anchoTablero / almenasH;
        float anchoH = Mathf.Min(pasoH * 0.56f, t * 0.55f);
        float altoBase = t * 0.72f;

        for (int i = 0; i < almenasH; i++)
        {
            float x = minX + pasoH * (i + 0.5f);
            float alto = altoBase * (i % 4 == 1 ? 1.18f : 1f);

            float ySup = paredSup + t * 0.5f + alto * 0.42f;
            float yInf = paredInf - t * 0.5f - alto * 0.42f;

            CrearAlmena(new Vector3(x, ySup), new Vector2(anchoH, alto), true, +1, i);
            CrearAlmena(new Vector3(x, yInf), new Vector2(anchoH, alto), true, -1, i + 7);
        }

        int almenasV = Mathf.Max(4, style.battlements - 1);
        float minY = centroY - largoV * 0.5f;
        float pasoV = largoV / almenasV;
        float anchoV = Mathf.Min(pasoV * 0.56f, t * 0.55f);

        for (int i = 0; i < almenasV; i++)
        {
            float y = minY + pasoV * (i + 0.5f);
            float alto = altoBase * (i % 3 == 1 ? 1.15f : 1f);

            float xIzq = paredIzq - t * 0.5f - alto * 0.42f;
            float xDer = paredDer + t * 0.5f + alto * 0.42f;

            CrearAlmena(new Vector3(xIzq, y), new Vector2(alto, anchoV), false, -1, i + 3);
            CrearAlmena(new Vector3(xDer, y), new Vector2(alto, anchoV), false, +1, i + 11);
        }
    }

    private void CrearAlmena(Vector3 centro, Vector2 tamano, bool horizontal, int dirFuera, int indice)
    {
        CrearRect("SombraAlmena", centro + new Vector3(0.05f, -0.05f),
            tamano * 1.06f, style.stoneShadowColor, -31);

        CrearRect("Almena", centro, tamano, style.battlementColor, -28);

        if (horizontal)
        {
            CrearRect("TapaAlmena", new Vector3(centro.x, centro.y + dirFuera * tamano.y * 0.42f),
                new Vector2(tamano.x * 1.08f, tamano.y * 0.20f), style.bevelHighlightColor, -27);
            CrearRect("SaeteraAlmena", new Vector3(centro.x, centro.y + dirFuera * tamano.y * 0.02f),
                new Vector2(tamano.x * 0.16f, tamano.y * 0.42f), style.bevelShadowColor, -26);
        }
        else
        {
            CrearRect("TapaAlmena", new Vector3(centro.x + dirFuera * tamano.x * 0.42f, centro.y),
                new Vector2(tamano.x * 0.20f, tamano.y * 1.08f), style.bevelHighlightColor, -27);
            CrearRect("SaeteraAlmena", new Vector3(centro.x + dirFuera * tamano.x * 0.02f, centro.y),
                new Vector2(tamano.x * 0.42f, tamano.y * 0.16f), style.bevelShadowColor, -26);
        }

        if (indice % 3 == 0)
        {
            Vector3 pos = horizontal
                ? new Vector3(centro.x, centro.y + dirFuera * tamano.y * 0.30f)
                : new Vector3(centro.x + dirFuera * tamano.x * 0.30f, centro.y);
            CrearRect("RemacheAlmena", pos, new Vector2(0.075f, 0.075f),
                style.rivetColor, -25, RuntimeSpriteFactory.Circulo);
        }
    }

    // ------------------------------------------------------------------
    // Torres de esquina
    // ------------------------------------------------------------------

    private void CrearTorresEsquina(float minX, float maxX, float minY, float maxY, float t, float inset)
    {
        float cx0 = minX - inset - t + 0.35f;
        float cx1 = maxX + inset + t - 0.35f;
        float cy0 = minY - inset - t + 0.35f;
        float cy1 = maxY + inset + t - 0.35f;

        CrearTorreEsquina(new Vector2(cx0, cy0), t, 0.4f);
        CrearTorreEsquina(new Vector2(cx1, cy0), t, 2.1f);
        CrearTorreEsquina(new Vector2(cx0, cy1), t, 4.7f);
        CrearTorreEsquina(new Vector2(cx1, cy1), t, 7.3f);
    }

    private void CrearTorreEsquina(Vector2 pos, float t, float semilla)
    {
        float d = t * 2.0f;
        float glow = Mathf.Max(0.2f, style.torchGlow);

        CrearRect("SombraTorre", new Vector3(pos.x + 0.18f, pos.y - 0.18f),
            new Vector2(d * 1.10f, d * 1.10f), style.stoneShadowColor, -34, RuntimeSpriteFactory.Circulo);

        // Volumen base y cuerpo escalonado.
        CrearRect("TorreBase", new Vector3(pos.x, pos.y),
            new Vector2(d, d), style.wallColor, -27, RuntimeSpriteFactory.Circulo);
        CrearRect("TorreAroBase", new Vector3(pos.x, pos.y),
            new Vector2(d * 1.03f, d * 1.03f), style.ironBandColor, -26, RuntimeSpriteFactory.Anillo);
        CrearRect("TorreCuerpo", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.88f, d * 0.88f), style.battlementColor, -25, RuntimeSpriteFactory.Circulo);
        CrearRect("TorreAroBisel", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.74f, d * 0.74f),
            ConAlfa(style.bevelHighlightColor, 0.55f), -24, RuntimeSpriteFactory.Anillo);
        CrearRect("TorreNucleo", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.56f, d * 0.56f), style.wallColor, -24, RuntimeSpriteFactory.Circulo);
        CrearRect("TorreCorona", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.40f, d * 0.40f), style.frameColor, -23, RuntimeSpriteFactory.Anillo);
        CrearRect("TorreBoss", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.13f, d * 0.13f), style.rivetColor, -22, RuntimeSpriteFactory.Circulo);

        // Refuerzos en cruz y anclajes diagonales.
        CrearRectRotado("TorreRefuerzoH", new Vector3(pos.x, pos.y),
            new Vector2(d * 0.88f, 0.09f), 0f, ConAlfa(style.ironBandColor, 0.92f), -24);
        CrearRectRotado("TorreRefuerzoV", new Vector3(pos.x, pos.y),
            new Vector2(0.09f, d * 0.88f), 0f, ConAlfa(style.ironBandColor, 0.92f), -24);

        for (int i = 0; i < 4; i++)
        {
            float ang = (45f + i * 90f) * Mathf.Deg2Rad;
            Vector3 p = new Vector3(
                pos.x + Mathf.Cos(ang) * d * 0.36f,
                pos.y + Mathf.Sin(ang) * d * 0.36f,
                0f);
            CrearRect("RemacheTorre", p, new Vector2(0.12f, 0.12f),
                style.rivetColor, -22, RuntimeSpriteFactory.Circulo);
        }

        // Corona de merlones alrededor de todo el bastión.
        for (int i = 0; i < 8; i++)
        {
            float ang = (i * 45f + 22.5f) * Mathf.Deg2Rad;
            float rx = pos.x + Mathf.Cos(ang) * d * 0.48f;
            float ry = pos.y + Mathf.Sin(ang) * d * 0.48f;
            float rot = ang * Mathf.Rad2Deg - 90f;

            CrearRectRotado("MerlonCorona", new Vector3(rx, ry),
                new Vector2(t * 0.24f, t * 0.34f), rot, style.battlementColor, -23);
            CrearRectRotado("TapaMerlonCorona", new Vector3(
                    rx + Mathf.Cos(ang) * t * 0.10f,
                    ry + Mathf.Sin(ang) * t * 0.10f),
                new Vector2(t * 0.28f, t * 0.10f), rot, style.bevelHighlightColor, -22);
        }

        // Garras/contrafuertes en las diagonales.
        for (int i = 0; i < 4; i++)
        {
            float ang = 45f + i * 90f;
            float rad = ang * Mathf.Deg2Rad;
            Vector3 p = new Vector3(
                pos.x + Mathf.Cos(rad) * d * 0.33f,
                pos.y + Mathf.Sin(rad) * d * 0.33f,
                0f);
            CrearRectRotado("GarraTorre", p,
                new Vector2(0.11f, d * 0.32f), ang - 90f,
                ConAlfa(style.stoneShadowColor, 0.85f), -22);
        }

        // Brasa/antorcha de corona con luz cálida tenue.
        var halo = CrearRect("HaloTorre", new Vector3(pos.x, pos.y + 0.05f),
            new Vector2(d * 1.2f, d * 1.2f) * glow,
            ConAlfa(style.torchHaloColor, style.torchHaloColor.a * 0.8f),
            -25, RuntimeSpriteFactory.Circulo);
        var nucleo = CrearRect("BrasaTorre", new Vector3(pos.x, pos.y + 0.02f),
            new Vector2(d * 0.16f, d * 0.20f), style.torchCoreColor, -21, RuntimeSpriteFactory.Circulo);
        var lengua = CrearRect("LlamaTorre", new Vector3(pos.x, pos.y + 0.10f),
            new Vector2(d * 0.10f, d * 0.16f), style.torchColor, -21, RuntimeSpriteFactory.Circulo);

        AgregarFlicker(halo, halo.GetComponent<SpriteRenderer>(), style.torchHaloColor,
            semilla, 0.12f, 0.7f, 0.96f, 1.05f);
        AgregarFlicker(nucleo, nucleo.GetComponent<SpriteRenderer>(), style.torchCoreColor,
            semilla + 2.1f, 0.20f, 5.0f, 0.90f, 1.10f);
        AgregarFlicker(lengua, lengua.GetComponent<SpriteRenderer>(), style.torchColor,
            semilla + 4.3f, 0.35f, 7.5f, 0.80f, 1.15f);
    }

    // ------------------------------------------------------------------
    // Marcos metálicos del tablero
    // ------------------------------------------------------------------

    private void CrearMarcos(float centroX, float centroY, float minX, float maxX,
        float minY, float maxY, float anchoTablero, float altoTablero, float tile)
    {
        float grosor = tile * 0.12f;
        float separacion = tile * 0.04f;

        Vector2 tamH = new Vector2(anchoTablero + grosor * 2f, grosor);
        Vector2 tamV = new Vector2(grosor, altoTablero);

        CrearMarco("MarcoArriba", new Vector3(centroX, maxY + separacion + grosor * 0.5f), tamH, true);
        CrearMarco("MarcoAbajo", new Vector3(centroX, minY - separacion - grosor * 0.5f), tamH, true);
        CrearMarco("MarcoIzquierda", new Vector3(minX - separacion - grosor * 0.5f, centroY), tamV, false);
        CrearMarco("MarcoDerecha", new Vector3(maxX + separacion + grosor * 0.5f, centroY), tamV, false);
    }

    private void CrearMarco(string nombre, Vector3 centro, Vector2 tamano, bool horizontal)
    {
        CrearRect("SombraMarco", centro + new Vector3(0.05f, -0.05f, 0f),
            tamano * 1.02f, style.stoneShadowColor, 4);
        CrearRect(nombre, centro, tamano, style.frameColor, 5);

        Vector3 bisel = horizontal
            ? new Vector3(centro.x, centro.y - tamano.y * 0.26f)
            : new Vector3(centro.x - tamano.x * 0.26f, centro.y);
        Vector2 tamBisel = horizontal
            ? new Vector2(tamano.x * 0.985f, tamano.y * 0.22f)
            : new Vector2(tamano.x * 0.22f, tamano.y * 0.985f);
        CrearRect("BiselMarco", bisel, tamBisel, style.bevelHighlightColor, 6);

        float largo = horizontal ? tamano.x : tamano.y;
        for (int i = 0; i < 2; i++)
        {
            float p = (i == 0 ? -1f : 1f) * largo * 0.45f;
            Vector3 pos = horizontal
                ? new Vector3(centro.x + p, centro.y)
                : new Vector3(centro.x, centro.y + p);
            CrearRect("RemacheMarco", pos, new Vector2(0.14f, 0.14f), style.rivetColor, 7, RuntimeSpriteFactory.Circulo);
        }
    }

    // ------------------------------------------------------------------
    // Puerta / reja
    // ------------------------------------------------------------------

    private void CrearPuerta(float centroX, float paredSup, float t)
    {
        float ancho = 2.6f * t;
        float alto = t * 1.55f;

        CrearRect("PuertaSombra", new Vector3(centroX, paredSup),
            new Vector2(ancho * 1.06f, alto * 1.08f), style.stoneShadowColor, -27);

        // Hueco oscuro y jambas de piedra.
        CrearRect("PuertaHueco", new Vector3(centroX, paredSup),
            new Vector2(ancho * 0.78f, alto * 0.74f), new Color(0.025f, 0.028f, 0.035f, 1f), -26);

        CrearRect("JambaIzq", new Vector3(centroX - ancho * 0.46f, paredSup),
            new Vector2(t * 0.22f, alto * 0.92f), style.battlementColor, -25);
        CrearRect("JambaDer", new Vector3(centroX + ancho * 0.46f, paredSup),
            new Vector2(t * 0.22f, alto * 0.92f), style.battlementColor, -25);
        CrearRect("DintelPuerta", new Vector3(centroX, paredSup + alto * 0.44f),
            new Vector2(ancho * 1.02f, t * 0.22f), style.battlementColor, -24);
        CrearRect("BiselDintel", new Vector3(centroX, paredSup + alto * 0.50f),
            new Vector2(ancho * 0.98f, t * 0.08f), style.bevelHighlightColor, -23);

        // Pilares flanqueantes con remate.
        for (int i = -1; i <= 1; i += 2)
        {
            float x = centroX + i * ancho * 0.70f;
            CrearRect("PilarPuerta", new Vector3(x, paredSup),
                new Vector2(t * 0.34f, alto * 1.18f), style.wallColor, -24);
            CrearRect("RematePilar", new Vector3(x, paredSup + alto * 0.58f),
                new Vector2(t * 0.42f, t * 0.16f), style.battlementColor, -23);
            CrearRect("RemachePilar", new Vector3(x, paredSup + alto * 0.10f),
                new Vector2(0.11f, 0.11f), style.rivetColor, -22, RuntimeSpriteFactory.Circulo);
        }

        // Reja/rastrillo con barras verticales, travesaños y puntas.
        int barras = 6;
        for (int i = 0; i < barras; i++)
        {
            float x = centroX + Mathf.Lerp(-ancho * 0.32f, ancho * 0.32f, i / (float)(barras - 1));
            CrearRect("BarraReja", new Vector3(x, paredSup),
                new Vector2(0.075f * t, alto * 0.66f), style.ironBandColor, -24);
            CrearRect("PuntaReja", new Vector3(x, paredSup - alto * 0.36f),
                new Vector2(0.11f * t, 0.14f * t), style.bevelHighlightColor, -23);
        }

        for (int j = -1; j <= 1; j++)
        {
            CrearRect("TravesañoReja", new Vector3(centroX, paredSup + j * alto * 0.20f),
                new Vector2(ancho * 0.70f, 0.065f * t), style.ironBandColor, -23);
        }

        for (int i = 0; i < barras; i += 2)
        {
            float x = centroX + Mathf.Lerp(-ancho * 0.32f, ancho * 0.32f, i / (float)(barras - 1));
            CrearRect("RemacheReja", new Vector3(x, paredSup + alto * 0.20f),
                new Vector2(0.075f, 0.075f), style.rivetColor, -22, RuntimeSpriteFactory.Circulo);
        }
    }
    // ------------------------------------------------------------------
    // Estandartes
    // ------------------------------------------------------------------

    private void CrearEstandartes(float paredIzq, float paredDer, float centroY, float t)
    {
        float xIzq = paredIzq + t * 0.18f;
        float xDer = paredDer - t * 0.18f;
        float[] alturas = { centroY + 2.6f, centroY - 2.6f };

        CrearEstandarte(new Vector2(xIzq, alturas[0]), 0.4f);
        CrearEstandarte(new Vector2(xDer, alturas[0]), 2.7f);
        CrearEstandarte(new Vector2(xIzq, alturas[1]), 5.1f);
        CrearEstandarte(new Vector2(xDer, alturas[1]), 7.6f);
    }

    private void CrearEstandarte(Vector2 pos, float semilla)
    {
        // Anclaje al muro.
        CrearRect("PlacaEstandarte", new Vector3(pos.x, pos.y - 0.02f),
            new Vector2(0.30f, 0.20f), style.ironBandColor, 10, RuntimeSpriteFactory.Circulo);
        CrearRect("RemacheEstandarte", new Vector3(pos.x, pos.y - 0.02f),
            new Vector2(0.10f, 0.10f), style.rivetColor, 11, RuntimeSpriteFactory.Circulo);

        // Asta, remate y travesaño.
        CrearRect("AstaEstandarte", new Vector3(pos.x, pos.y + 0.50f),
            new Vector2(0.07f, 1.18f), ConAlfa(style.ironBandColor, 0.95f), 11);
        CrearRect("TravesanoEstandarte", new Vector3(pos.x, pos.y + 1.02f),
            new Vector2(0.64f, 0.06f), style.ironBandColor, 11);
        CrearRect("RemateEstandarte", new Vector3(pos.x, pos.y + 1.10f),
            new Vector2(0.13f, 0.13f), style.rivetColor, 12, RuntimeSpriteFactory.Circulo);
        CrearRectRotado("PuntaEstandarte", new Vector3(pos.x, pos.y + 1.16f),
            new Vector2(0.10f, 0.18f), 180f, style.rivetColor, 12, RuntimeSpriteFactory.Triangulo);

        // Tela y emblema sobre un pivote para que se balanceen juntos.
        var pivote = new GameObject("EstandartePivote");
        pivote.transform.SetParent(raiz.transform, false);
        pivote.transform.position = new Vector3(pos.x, pos.y + 1.00f, 0f);

        var tela = new GameObject("EstandarteTela");
        tela.transform.SetParent(pivote.transform, false);
        tela.transform.localPosition = Vector3.zero;
        tela.transform.localScale = new Vector3(0.58f, 0.46f, 1f);

        var srTela = tela.AddComponent<SpriteRenderer>();
        srTela.sprite = RuntimeSpriteFactory.Triangulo;
        srTela.color = style.bannerColor;
        srTela.sortingOrder = 12;

        var franja = new GameObject("FranjaEstandarte");
        franja.transform.SetParent(pivote.transform, false);
        franja.transform.localPosition = new Vector3(0f, -0.20f, 0f);
        franja.transform.localScale = new Vector3(0.40f, 0.08f, 1f);
        var srFranja = franja.AddComponent<SpriteRenderer>();
        srFranja.sprite = RuntimeSpriteFactory.Cuadrado;
        srFranja.color = style.bannerAccentColor;
        srFranja.sortingOrder = 13;

        var emblema = new GameObject("EmblemaEstandarte");
        emblema.transform.SetParent(pivote.transform, false);
        emblema.transform.localPosition = new Vector3(0f, -0.27f, 0f);
        emblema.transform.localScale = new Vector3(0.11f, 0.11f, 1f);
        var srEmblema = emblema.AddComponent<SpriteRenderer>();
        srEmblema.sprite = RuntimeSpriteFactory.Circulo;
        srEmblema.color = style.bannerAccentColor;
        srEmblema.sortingOrder = 13;

        var sway = pivote.AddComponent<BannerSway>();
        sway.Init(semilla, 4.5f, 0.65f);
    }

    // ------------------------------------------------------------------
    // Soportes de armas
    // ------------------------------------------------------------------

    private void CrearRacksArmas(float centroX, float paredInf, float t)
    {
        CrearRackArmas(new Vector2(centroX - 2.4f * t, paredInf), 0.6f);
        CrearRackArmas(new Vector2(centroX + 2.4f * t, paredInf), 3.9f);
    }

    private void CrearRackArmas(Vector2 pos, float semilla)
    {
        float ancho = 1.35f;

        // Soportes y travesaño del armero.
        CrearRect("PosteArmeroIzq", new Vector3(pos.x - ancho * 0.5f, pos.y),
            new Vector2(0.08f, 0.55f), style.ironBandColor, 11);
        CrearRect("PosteArmeroDer", new Vector3(pos.x + ancho * 0.5f, pos.y),
            new Vector2(0.08f, 0.55f), style.ironBandColor, 11);
        CrearRect("BarraArmero", new Vector3(pos.x, pos.y + 0.22f),
            new Vector2(ancho, 0.08f), style.ironBandColor, 12);

        // Lanzas inclinadas.
        Color madera = new Color(0.24f, 0.16f, 0.10f, 1f);
        float inclinacion = Mathf.Sin(semilla * 2.3f) * 2.5f;
        for (int i = -1; i <= 1; i++)
        {
            float angulo = i * 11f + inclinacion;
            float rad = angulo * Mathf.Deg2Rad;
            Vector3 baseLanza = new Vector3(pos.x + i * 0.22f, pos.y - 0.42f, 0f);
            Vector3 dir = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f);
            float largo = 1.30f;

            CrearRectRotado("AstaLanza", baseLanza + dir * (largo * 0.5f),
                new Vector2(0.045f, largo), -angulo, madera, 11);
            CrearRectRotado("PuntaLanza", baseLanza + dir * (largo + 0.06f),
                new Vector2(0.10f, 0.20f), -angulo, style.bevelHighlightColor, 12);
        }

        // Escudo con refuerzo, jefe y cruz.
        Vector3 centroEscudo = new Vector3(pos.x + 0.10f, pos.y + 0.16f, 0f);
        CrearRect("Escudo", centroEscudo, new Vector2(0.56f, 0.62f),
            style.battlementColor, 13, RuntimeSpriteFactory.Circulo);
        CrearRect("AroEscudo", centroEscudo, new Vector2(0.58f, 0.64f),
            style.ironBandColor, 13, RuntimeSpriteFactory.Anillo);
        CrearRect("CruzEscudoV", centroEscudo, new Vector2(0.07f, 0.46f),
            style.bannerAccentColor, 14);
        CrearRect("CruzEscudoH", centroEscudo, new Vector2(0.42f, 0.07f),
            style.bannerAccentColor, 14);
        CrearRect("JefeEscudo", centroEscudo, new Vector2(0.16f, 0.16f),
            style.rivetColor, 15, RuntimeSpriteFactory.Circulo);

        CrearRect("RemacheArmero", new Vector3(pos.x - ancho * 0.5f, pos.y + 0.22f),
            new Vector2(0.08f, 0.08f), style.rivetColor, 13, RuntimeSpriteFactory.Circulo);
        CrearRect("RemacheArmero2", new Vector3(pos.x + ancho * 0.5f, pos.y + 0.22f),
            new Vector2(0.08f, 0.08f), style.rivetColor, 13, RuntimeSpriteFactory.Circulo);
    }

    // ------------------------------------------------------------------
    // Antorchas y braseros
    // ------------------------------------------------------------------

    private void CrearAntorchas(float centroY,
        float paredIzq, float paredDer, float t)
    {
        float fuera = t * 1.7f;

        CrearAntorcha(new Vector2(paredIzq - fuera, centroY), new Vector2(-1f, 0f), 0.1f);
        CrearAntorcha(new Vector2(paredDer + fuera, centroY), new Vector2(1f, 0f), 0.6f);
    }

    private void CrearAntorcha(Vector2 posicion, Vector2 haciaFuera, float semilla)
    {
        float glow = Mathf.Max(0.2f, style.torchGlow);

        CrearBrazoAntorcha(posicion, haciaFuera);

        // Poste y abrazaderas de hierro.
        CrearRect("PosteAntorcha", new Vector3(posicion.x, posicion.y - 0.55f),
            new Vector2(0.15f, 1.05f), style.ironBandColor, 8);
        CrearRect("AbrazaderaA", new Vector3(posicion.x, posicion.y - 0.25f),
            new Vector2(0.23f, 0.09f), style.rivetColor, 9);
        CrearRect("AbrazaderaB", new Vector3(posicion.x, posicion.y - 0.78f),
            new Vector2(0.23f, 0.09f), style.rivetColor, 9);

        // Copa metálica.
        CrearRect("CopaAntorcha", new Vector3(posicion.x, posicion.y + 0.02f),
            new Vector2(0.42f, 0.20f), style.frameColor, 9);
        CrearRect("BordeCopa", new Vector3(posicion.x, posicion.y + 0.11f),
            new Vector2(0.46f, 0.06f), style.bevelHighlightColor, 9);

        // Luz de entorno amplia (por detrás de piezas/tablero).
        var luzEntorno = CrearRect("LuzEntornoAntorcha", new Vector3(posicion.x, posicion.y + 0.15f),
            new Vector2(2.8f, 2.8f) * glow, ConAlfa(style.torchHaloColor, 0.10f),
            -25, RuntimeSpriteFactory.Circulo);
        AgregarFlicker(luzEntorno, luzEntorno.GetComponent<SpriteRenderer>(),
            ConAlfa(style.torchHaloColor, 0.10f), semilla + 9.1f, 0.28f, 0.45f, 0.95f, 1.05f);

        // Halo cálido grande.
        var halo = CrearRect("HaloAntorcha", new Vector3(posicion.x, posicion.y + 0.22f),
            new Vector2(2.6f, 2.6f) * glow, style.torchHaloColor, 6, RuntimeSpriteFactory.Circulo);

        // Brillo medio.
        Color medioColor = style.torchColor;
        medioColor.a = 0.32f;
        var medio = CrearRect("BrilloAntorcha", new Vector3(posicion.x, posicion.y + 0.18f),
            new Vector2(1.15f, 1.15f) * glow, medioColor, 7, RuntimeSpriteFactory.Circulo);

        // Núcleo brillante y lenguas de llama.
        var nucleo = CrearRect("NucleoAntorcha", new Vector3(posicion.x, posicion.y + 0.20f),
            new Vector2(0.42f, 0.55f), style.torchCoreColor, 10, RuntimeSpriteFactory.Circulo);
        var lengua = CrearRect("LlamaAlta", new Vector3(posicion.x, posicion.y + 0.34f),
            new Vector2(0.22f, 0.34f), style.torchColor, 9, RuntimeSpriteFactory.Circulo);
        var lengua2 = CrearRect("LlamaLateral", new Vector3(posicion.x + 0.10f, posicion.y + 0.26f),
            new Vector2(0.13f, 0.24f), style.torchColor, 9, RuntimeSpriteFactory.Circulo);

        AgregarFlicker(halo, halo.GetComponent<SpriteRenderer>(), style.torchHaloColor, semilla, 0.18f, 2.2f, 0.92f, 1.10f);
        AgregarFlicker(medio, medio.GetComponent<SpriteRenderer>(), medioColor, semilla + 3.1f, 0.30f, 5.5f, 0.88f, 1.12f);
        AgregarFlicker(nucleo, nucleo.GetComponent<SpriteRenderer>(), style.torchCoreColor, semilla + 5.7f, 0.22f, 8f, 0.90f, 1.10f);
        AgregarFlicker(lengua, lengua.GetComponent<SpriteRenderer>(), style.torchColor, semilla + 8.3f, 0.40f, 10f, 0.70f, 1.15f);
        AgregarFlicker(lengua2, lengua2.GetComponent<SpriteRenderer>(), style.torchColor, semilla + 11.6f, 0.45f, 12f, 0.65f, 1.18f);

        if (style.embers)
        {
            var brasas = nucleo.AddComponent<TorchEmbers>();
            brasas.Init(style.torchCoreColor, new Color(0.5f, 0.12f, 0.03f, 1f), semilla);
        }
    }

    private void CrearBrazoAntorcha(Vector2 posTorch, Vector2 haciaFuera)
    {
        float largo = 1.20f;
        Vector3 pared = new Vector3(posTorch.x - haciaFuera.x * largo,
            posTorch.y - haciaFuera.y * largo, 0f);
        Vector3 centro = new Vector3(posTorch.x - haciaFuera.x * largo * 0.5f,
            posTorch.y - haciaFuera.y * largo * 0.5f, 0f);

        Vector2 brazo = Mathf.Abs(haciaFuera.x) > 0.5f
            ? new Vector2(largo, 0.09f)
            : new Vector2(0.09f, largo);
        CrearRect("BrazoAntorcha", centro, brazo, style.ironBandColor, 10);

        CrearRect("PlacaMuroAntorcha", pared,
            Mathf.Abs(haciaFuera.x) > 0.5f ? new Vector2(0.14f, 0.34f) : new Vector2(0.34f, 0.14f),
            style.ironBandColor, 10);
        CrearRect("RemachePlacaAntorcha", pared,
            new Vector2(0.10f, 0.10f), style.rivetColor, 11, RuntimeSpriteFactory.Circulo);

        // Escuadra diagonal bajo el brazo.
        CrearRectRotado("EscuadraAntorcha", centro + new Vector3(0f, -0.14f, 0f),
            new Vector2(0.06f, largo * 0.75f),
            Mathf.Abs(haciaFuera.x) > 0.5f ? 42f : 48f,
            ConAlfa(style.ironBandColor, 0.85f), 9);
    }

    private void CrearBraseros(float centroX, float paredSup, float paredInf, float t)
    {
        CrearBrasero(new Vector2(centroX - 3.9f * t, paredSup), 1.3f);
        CrearBrasero(new Vector2(centroX + 3.9f * t, paredSup), 4.2f);
        CrearBrasero(new Vector2(centroX - 3.9f * t, paredInf), 6.8f);
        CrearBrasero(new Vector2(centroX + 3.9f * t, paredInf), 9.4f);
    }

    private void CrearBrasero(Vector2 pos, float semilla)
    {
        float glow = Mathf.Max(0.2f, style.torchGlow);

        CrearRect("SombraBrasero", new Vector3(pos.x + 0.08f, pos.y - 0.08f),
            new Vector2(0.85f, 0.85f), style.stoneShadowColor, 7, RuntimeSpriteFactory.Circulo);

        // Patas del trípode.
        for (int i = -1; i <= 1; i++)
        {
            CrearRectRotado("PataBrasero", new Vector3(pos.x + i * 0.16f, pos.y - 0.38f),
                new Vector2(0.06f, 0.52f), i * 16f, style.ironBandColor, 8);
        }

        // Copa y asas.
        CrearRect("CopaBrasero", new Vector3(pos.x, pos.y - 0.05f),
            new Vector2(0.66f, 0.62f), style.ironBandColor, 9, RuntimeSpriteFactory.Circulo);
        CrearRect("AroBrasero", new Vector3(pos.x, pos.y - 0.02f),
            new Vector2(0.70f, 0.66f), style.frameColor, 10, RuntimeSpriteFactory.Anillo);
        CrearRect("BrasasBrasero", new Vector3(pos.x, pos.y + 0.02f),
            new Vector2(0.42f, 0.38f), new Color(0.32f, 0.08f, 0.03f, 1f), 10, RuntimeSpriteFactory.Circulo);

        for (int i = -1; i <= 1; i += 2)
        {
            CrearRectRotado("AsaBrasero", new Vector3(pos.x + i * 0.38f, pos.y - 0.04f),
                new Vector2(0.14f, 0.05f), i * 20f, style.frameColor, 10);
        }

        // Luz de entorno y halo.
        var luzEntorno = CrearRect("LuzEntornoBrasero", new Vector3(pos.x, pos.y + 0.10f),
            new Vector2(2.2f, 2.2f) * glow, ConAlfa(style.torchHaloColor, 0.09f),
            -24, RuntimeSpriteFactory.Circulo);
        AgregarFlicker(luzEntorno, luzEntorno.GetComponent<SpriteRenderer>(),
            ConAlfa(style.torchHaloColor, 0.09f), semilla + 2.4f, 0.20f, 0.55f, 0.95f, 1.05f);

        var halo = CrearRect("HaloBrasero", new Vector3(pos.x, pos.y + 0.18f),
            new Vector2(2.3f, 2.3f) * glow, style.torchHaloColor, 6, RuntimeSpriteFactory.Circulo);
        Color medioColor = style.torchColor;
        medioColor.a = 0.30f;
        var medio = CrearRect("BrilloBrasero", new Vector3(pos.x, pos.y + 0.16f),
            new Vector2(1.0f, 1.0f) * glow, medioColor, 7, RuntimeSpriteFactory.Circulo);

        var nucleo = CrearRect("NucleoBrasero", new Vector3(pos.x, pos.y + 0.22f),
            new Vector2(0.34f, 0.46f), style.torchCoreColor, 10, RuntimeSpriteFactory.Circulo);
        var lengua = CrearRect("LlamaBrasero", new Vector3(pos.x, pos.y + 0.36f),
            new Vector2(0.18f, 0.30f), style.torchColor, 9, RuntimeSpriteFactory.Circulo);
        var lengua2 = CrearRect("LlamaBrasero2", new Vector3(pos.x - 0.09f, pos.y + 0.30f),
            new Vector2(0.11f, 0.22f), style.torchColor, 9, RuntimeSpriteFactory.Circulo);

        AgregarFlicker(halo, halo.GetComponent<SpriteRenderer>(), style.torchHaloColor, semilla, 0.20f, 2.0f, 0.92f, 1.10f);
        AgregarFlicker(medio, medio.GetComponent<SpriteRenderer>(), medioColor, semilla + 1.7f, 0.32f, 5.0f, 0.88f, 1.12f);
        AgregarFlicker(nucleo, nucleo.GetComponent<SpriteRenderer>(), style.torchCoreColor, semilla + 3.9f, 0.24f, 8.5f, 0.90f, 1.10f);
        AgregarFlicker(lengua, lengua.GetComponent<SpriteRenderer>(), style.torchColor, semilla + 6.2f, 0.42f, 10.5f, 0.70f, 1.15f);
        AgregarFlicker(lengua2, lengua2.GetComponent<SpriteRenderer>(), style.torchColor, semilla + 8.7f, 0.46f, 12.5f, 0.65f, 1.18f);

        if (style.embers)
        {
            var brasas = nucleo.AddComponent<TorchEmbers>();
            brasas.Init(style.torchCoreColor, new Color(0.5f, 0.12f, 0.03f, 1f), semilla);
        }
    }

    // ------------------------------------------------------------------
    // Atmósfera
    // ------------------------------------------------------------------

    private void CrearMotesAmbientales(float minX, float maxX, float minY, float maxY,
        float t, float inset)
    {
        var go = new GameObject("MotesFortaleza");
        go.transform.SetParent(raiz.transform, false);

        float exterior = Mathf.Max(maxX - minX, maxY - minY) * 0.5f + inset + t * 1.1f;
        float interior = Mathf.Max(maxX - minX, maxY - minY) * 0.5f + 0.55f;

        var motes = go.AddComponent<AmbientMotes>();
        motes.Init(-exterior, exterior, -exterior, exterior, interior,
            style.torchCoreColor, new Color(0.55f, 0.16f, 0.04f, 1f),
            style.ambientMoteInterval, style.ambientMoteAlpha, 12.7f);
    }

    private void CrearVineta(float centroX, float centroY)
    {
        var go = new GameObject("VinetaFortaleza");
        go.transform.SetParent(raiz.transform, false);
        go.transform.position = new Vector3(centroX, centroY, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = RuntimeSpriteFactory.Vineta;

        Color color = style.vignetteColor;
        color.a = Mathf.Clamp01(style.vignetteIntensity);
        sr.color = color;
        sr.sortingOrder = 200;

        var camara = Camera.main;
        float alto = camara != null && camara.orthographic ? camara.orthographicSize * 2f : 16f;
        float ancho = camara != null ? alto * camara.aspect : 28f;
        float escala = Mathf.Max(ancho, alto) * 1.15f;

        go.transform.localScale = new Vector3(escala, escala, 1f);
    }

    // ------------------------------------------------------------------
    // Utilidades
    // ------------------------------------------------------------------

    private static void AgregarFlicker(GameObject go, SpriteRenderer sr, Color color, float semilla,
        float intensidad, float velocidad, float escalaMin, float escalaMax)
    {
        if (go == null || sr == null) return;
        var flicker = go.AddComponent<TorchFlicker>();
        flicker.Init(sr, color, semilla, intensidad, velocidad, escalaMin, escalaMax);
    }

    private static Color ConAlfa(Color color, float alpha)
    {
        color.a = Mathf.Clamp01(alpha);
        return color;
    }

    private static float Ruido(int n)
    {
        return Mathf.Repeat(Mathf.Sin(n * 12.9898f) * 43758.5453f, 1f);
    }

    private GameObject CrearRect(string nombre, Vector3 centro, Vector2 tamano, Color color,
        int sortingOrder, Sprite sprite = null)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(raiz.transform, false);
        go.transform.position = centro;
        go.transform.localScale = new Vector3(tamano.x, tamano.y, 1f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : RuntimeSpriteFactory.Cuadrado;
        sr.color = color;
        sr.sortingOrder = sortingOrder < 0 ? sortingOrder + OrdenDesfase : sortingOrder;
        return go;
    }

    private GameObject CrearRectRotado(string nombre, Vector3 centro, Vector2 tamano,
        float angulo, Color color, int sortingOrder, Sprite sprite = null)
    {
        var go = CrearRect(nombre, centro, tamano, color, sortingOrder, sprite);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, angulo);
        return go;
    }
}
