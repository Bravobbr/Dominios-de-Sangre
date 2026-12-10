using UnityEngine;

/// <summary>
/// VFX de impacto procedurales para capturas. No depende de ParticleSystem
/// ni de materiales extra: dibuja chispas con estela, destello, onda expansiva
/// y una brasa breve en la casilla, todo con SpriteRenderer.
/// </summary>
public static class SparkBurstVFX
{
    /// <summary>Ráfaga estándar con destello, anillo y brasa.</summary>
    public static void Spawn(Vector3 posicion, Color color, int cantidad = 18, float velocidad = 6f)
    {
        Spawn(posicion, color, cantidad, velocidad, 1f, true, true, true);
    }

    public static void Spawn(Vector3 posicion, Color color, int cantidad, float velocidad,
        float escala, bool destello, bool anillo, bool marca)
    {
        var padre = new GameObject("SparkBurst");
        padre.transform.position = posicion;

        Color caliente = Color.Lerp(Color.white, color, 0.32f);
        Color frio = new Color(color.r * 0.42f, color.g * 0.12f, color.b * 0.06f, 1f);

        for (int i = 0; i < cantidad; i++)
        {
            var go = new GameObject("Spark");
            go.transform.SetParent(padre.transform, false);
            go.transform.position = posicion + (Vector3)(Random.insideUnitCircle * 0.14f);

            float tam = Random.Range(0.07f, 0.16f) * escala;
            go.transform.localScale = Vector3.one * tam;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = RuntimeSpriteFactory.Circulo;
            sr.sortingOrder = 60;

            var chispa = go.AddComponent<Spark>();

            Vector2 direccion = Random.insideUnitCircle;
            if (direccion.sqrMagnitude < 0.0001f) direccion = Vector2.up;
            direccion.Normalize();

            float rapidez = Random.Range(velocidad * 0.35f, velocidad);
            chispa.Init(
                direccion * rapidez,
                Random.Range(0.28f, 0.62f),
                sr,
                caliente,
                frio,
                Random.Range(1.4f, 2.6f),
                Random.Range(1.6f, 3.2f),
                Random.Range(-18f, -10f),
                0f);
        }

        if (destello)
        {
            CrearPulso(padre.transform, posicion, RuntimeSpriteFactory.Circulo,
                Color.Lerp(Color.white, color, 0.15f), 0.12f,
                new Vector2(0.35f, 0.35f), new Vector2(1.7f, 1.7f), 0.95f, 72, 0f);
        }

        if (anillo)
        {
            CrearPulso(padre.transform, posicion, RuntimeSpriteFactory.Anillo,
                color, 0.4f,
                new Vector2(0.3f, 0.3f), new Vector2(2.4f, 2.4f), 0.75f, 70, Random.Range(0f, 360f));
        }

        if (marca)
        {
            CrearPulso(padre.transform, posicion, RuntimeSpriteFactory.Circulo,
                new Color(1f, 0.35f, 0.08f, 1f), 0.95f,
                new Vector2(0.55f, 0.55f), new Vector2(0.82f, 0.82f), 0.5f, 3, 0f);
        }

        Object.Destroy(padre, 1.6f);
    }

    private static void CrearPulso(Transform padre, Vector3 posicion, Sprite sprite, Color color,
        float duracion, Vector2 desde, Vector2 hasta, float alpha, int sortingOrder, float giro)
    {
        var go = new GameObject("Impacto");
        go.transform.SetParent(padre, false);
        go.transform.position = posicion;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        var pulso = go.AddComponent<PulseFade>();
        pulso.Init(sr, color, duracion, desde, hasta, alpha, giro);
    }
}
