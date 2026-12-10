using UnityEngine;

/// <summary>
/// Genera sprites 1x1 (cuadrado y círculo) en tiempo de ejecución.
/// Se usan para VFX y para la ambientación procedural de la fortaleza,
/// evitando depender de assets externos o de shaders que puedan quedar
/// fuera de la build.
/// </summary>
public static class RuntimeSpriteFactory
{
    private static Sprite cuadrado;
    private static Sprite circulo;
    private static Sprite anillo;
    private static Sprite vineta;
    private static Sprite triangulo;

    public static Sprite Cuadrado
    {
        get
        {
            if (cuadrado == null) cuadrado = ConstruirCuadrado(4);
            return cuadrado;
        }
    }

    public static Sprite Circulo
    {
        get
        {
            if (circulo == null) circulo = ConstruirCirculo(32);
            return circulo;
        }
    }

    /// <summary>Aro suave para ondas expansivas de impacto.</summary>
    public static Sprite Anillo
    {
        get
        {
            if (anillo == null) anillo = ConstruirAnillo(64);
            return anillo;
        }
    }

    /// <summary>Degradado radial opaco en los bordes y transparente en el centro (viñeta).</summary>
    public static Sprite Vineta
    {
        get
        {
            if (vineta == null) vineta = ConstruirVineta(128);
            return vineta;
        }
    }

    /// <summary>
    /// Estandarte triangular con el pivote en el centro superior (para colgarlo
    /// de un mástil y balancearlo). Ancho 1 unidad, alto 2 unidades de mundo.
    /// </summary>
    public static Sprite Triangulo
    {
        get
        {
            if (triangulo == null) triangulo = ConstruirTriangulo(32, 64);
            return triangulo;
        }
    }

    private static Sprite ConstruirTriangulo(int ancho, int alto)
    {
        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        tex.name = "RuntimeTriangle";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixeles = new Color32[ancho * alto];
        float centroX = (ancho - 1) * 0.5f;

        for (int y = 0; y < alto; y++)
        {
            float t = y / (float)(alto - 1); // 0 = punta inferior, 1 = borde superior
            float medio = t * (ancho * 0.5f);

            for (int x = 0; x < ancho; x++)
            {
                float dx = Mathf.Abs(x - centroX);
                float alpha = Mathf.Clamp01(medio - dx + 0.5f);
                pixeles[y * ancho + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, ancho, alto),
            new Vector2(0.5f, 1f), ancho);
        sprite.name = "RuntimeTriangleSprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite ConstruirCuadrado(int tamano)
    {
        var tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        tex.name = "RuntimeSquare";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixeles = new Color32[tamano * tamano];
        for (int i = 0; i < pixeles.Length; i++)
            pixeles[i] = new Color32(255, 255, 255, 255);

        tex.SetPixels32(pixeles);
        tex.Apply();

        // pixelsPerUnit = tamano => el sprite mide 1 unidad de mundo.
        var sprite = Sprite.Create(tex, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f), tamano);
        sprite.name = "RuntimeSquareSprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite ConstruirCirculo(int tamano)
    {
        var tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        tex.name = "RuntimeCircle";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixeles = new Color32[tamano * tamano];
        float radio = tamano * 0.5f;

        for (int y = 0; y < tamano; y++)
        {
            for (int x = 0; x < tamano; x++)
            {
                float dx = x - radio + 0.5f;
                float dy = y - radio + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.Clamp01((radio - dist) / 1.5f);
                pixeles[y * tamano + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f), tamano);
        sprite.name = "RuntimeCircleSprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite ConstruirAnillo(int tamano)
    {
        var tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        tex.name = "RuntimeRing";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixeles = new Color32[tamano * tamano];
        float radio = tamano * 0.5f;

        for (int y = 0; y < tamano; y++)
        {
            for (int x = 0; x < tamano; x++)
            {
                float dx = x - radio + 0.5f;
                float dy = y - radio + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / radio;
                float banda = Mathf.Clamp01(1f - Mathf.Abs(dist - 0.82f) / 0.16f);
                banda *= banda;
                pixeles[y * tamano + x] = new Color32(255, 255, 255, (byte)(banda * 255f));
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f), tamano);
        sprite.name = "RuntimeRingSprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    private static Sprite ConstruirVineta(int tamano)
    {
        var tex = new Texture2D(tamano, tamano, TextureFormat.RGBA32, false);
        tex.name = "RuntimeVignette";
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;

        var pixeles = new Color32[tamano * tamano];
        float radio = tamano * 0.5f;

        for (int y = 0; y < tamano; y++)
        {
            for (int x = 0; x < tamano; x++)
            {
                float dx = x - radio + 0.5f;
                float dy = y - radio + 0.5f;
                float dist = Mathf.Sqrt(dx * dx + dy * dy) / radio;
                float t = Mathf.Clamp01((dist - 0.26f) / 0.64f);
                float alpha = t * t;
                pixeles[y * tamano + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
            }
        }

        tex.SetPixels32(pixeles);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, tamano, tamano), new Vector2(0.5f, 0.5f), tamano);
        sprite.name = "RuntimeVignetteSprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
