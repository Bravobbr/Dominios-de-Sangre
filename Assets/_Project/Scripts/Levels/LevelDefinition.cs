using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Definición configurable de un nivel. Permite describir el ejército negro,
/// el comportamiento de la IA y la ambientación de la fortaleza desde el
/// Inspector (ScriptableObject), sin tocar código.
/// </summary>
[CreateAssetMenu(menuName = "Dominios de Sangre/Level Definition", fileName = "LevelDefinition")]
public class LevelDefinition : ScriptableObject
{
    [Header("Identidad")]
    public string levelId = "nivel1";
    public string displayName = "Nivel 1";
    [Tooltip("Orden de aparición al cargar los niveles desde Resources.")]
    public int order = 1;

    [Header("Ejército negro (posición inicial)")]
    [Tooltip("Si está vacío se usa el ejército estándar de ajedrez.")]
    public List<PiecePlacement> blackPieces = new List<PiecePlacement>();

    [Header("Comportamiento")]
    [Tooltip("Activa la heurística de asedio (control de líneas y coordinación de torres).")]
    public bool useSiegeAI = false;
    [Tooltip("Activa la IA agresiva y de largo alcance para el asalto final.")]
    public bool useAggressiveAI = false;
    [Tooltip("Activa la ambientación de la Fortaleza de Hierro.")]
    public bool enableFortress = false;

    [Header("Fortaleza de Hierro")]
    public FortressStyle fortress = new FortressStyle();

    [Header("Música de fondo (opcional)")]
    [Tooltip("Pista real para este nivel. Si está vacía se usa la atmósfera medieval procedural.")]
    public AudioClip music;

    /// <summary>Devuelve el ejército negro definido o el estándar si no hay datos.</summary>
    public List<PiecePlacement> GetBlackArmy()
    {
        if (blackPieces != null && blackPieces.Count > 0) return blackPieces;
        return StandardBlackArmy();
    }

    /// <summary>Ejército negro estándar de ajedrez (fila y=7) + peones (fila y=6).</summary>
    public static List<PiecePlacement> StandardBlackArmy()
    {
        var lista = new List<PiecePlacement>
        {
            new PiecePlacement(PieceSelector.TipoPieza.Torre, 0, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Caballo, 1, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Alfil, 2, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Reina, 3, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Rey, 4, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Alfil, 5, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Caballo, 6, 7),
            new PiecePlacement(PieceSelector.TipoPieza.Torre, 7, 7)
        };

        for (int x = 0; x < 8; x++)
            lista.Add(new PiecePlacement(PieceSelector.TipoPieza.Peon, x, 6));

        return lista;
    }
}

/// <summary>Colocación de una pieza en el tablero (coordenadas de grid).</summary>
[Serializable]
public struct PiecePlacement
{
    public PieceSelector.TipoPieza tipo;
    public int x;
    public int y;

    public PiecePlacement(PieceSelector.TipoPieza tipo, int x, int y)
    {
        this.tipo = tipo;
        this.x = x;
        this.y = y;
    }
}

/// <summary>Parámetros visuales de la Fortaleza de Hierro (editables por nivel).</summary>
[Serializable]
public class FortressStyle
{
    [Header("Piedra y hierro")]
    public Color wallColor = new Color(0.16f, 0.17f, 0.21f, 1f);
    public Color battlementColor = new Color(0.22f, 0.23f, 0.28f, 1f);
    public Color frameColor = new Color(0.62f, 0.50f, 0.28f, 1f);
    public Color stoneShadowColor = new Color(0.05f, 0.06f, 0.08f, 0.95f);
    public Color bevelHighlightColor = new Color(0.42f, 0.45f, 0.52f, 1f);
    public Color bevelShadowColor = new Color(0.06f, 0.07f, 0.10f, 1f);
    public Color rivetColor = new Color(0.80f, 0.70f, 0.48f, 1f);
    public Color ironBandColor = new Color(0.30f, 0.32f, 0.38f, 1f);

    [Header("Antorchas")]
    public Color torchColor = new Color(1f, 0.62f, 0.18f, 1f);
    public Color torchCoreColor = new Color(1f, 0.96f, 0.74f, 1f);
    public Color torchHaloColor = new Color(1f, 0.55f, 0.15f, 0.22f);
    public bool embers = true;

    [Header("Guardia y asedio")]
    public bool banners = true;
    public Color bannerColor = new Color(0.38f, 0.08f, 0.10f, 1f);
    public Color bannerAccentColor = new Color(0.80f, 0.66f, 0.30f, 1f);
    public bool gate = true;
    public bool weaponRacks = true;
    public bool braziers = true;

    [Header("Ambiente")]
    public bool ambientMotes = true;
    [Range(0.05f, 1f)] public float ambientMoteInterval = 0.32f;
    [Range(0f, 0.6f)] public float ambientMoteAlpha = 0.22f;

    [Header("Atmósfera")]
    public Color vignetteColor = new Color(0.02f, 0.01f, 0.03f, 1f);
    [Range(0f, 1f)] public float vignetteIntensity = 0.7f;

    [Header("Geometría")]
    [Tooltip("Separación de los muros respecto al borde del tablero.")]
    public float wallInset = 1.1f;
    [Tooltip("Grosor de los muros.")]
    public float wallThickness = 0.9f;
    [Range(4, 24)] public int battlements = 9;
    public bool torches = true;
    public bool cornerTowers = true;
    [Range(0.2f, 3f)] public float torchGlow = 1f;
}