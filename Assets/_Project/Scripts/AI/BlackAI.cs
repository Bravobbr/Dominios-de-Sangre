using System.Collections.Generic;
using UnityEngine;

public enum BlackAIStrategy
{
    RandomCapture,
    Siege
}

/// <summary>Movimiento candidato de la IA.</summary>
public struct MoveChoice
{
    public PieceSelector pieza;
    public Vector2Int destino;

    public MoveChoice(PieceSelector pieza, Vector2Int destino)
    {
        this.pieza = pieza;
        this.destino = destino;
    }
}

/// <summary>
/// IA de las negras desacoplada de BoardInputManager.
/// - RandomCapture: comportamiento clásico (aleatorio con prioridad de captura).
/// - Siege: heurística de asedio para el Nivel 3.
/// </summary>
public static class BlackAI
{
    public static MoveChoice? ElegirMovimiento(BlackAIStrategy estrategia, BoardHighlighter highlighter)
    {
        if (highlighter == null) return null;

        var piezas = BoardHighlighter.ObtenerTodasLasPiezas();
        var movimientos = new List<MoveChoice>();
        var capturas = new List<MoveChoice>();

        foreach (var pieza in piezas)
        {
            if (pieza == null || pieza.esBlanca) continue;

            var movs = highlighter.ObtenerListaMovimientos(pieza);
            foreach (var destino in movs)
            {
                var movimiento = new MoveChoice(pieza, destino);
                movimientos.Add(movimiento);

                var enemigo = BoardHighlighter.ObtenerPiezaEnGrid(destino);
                if (enemigo != null && enemigo.esBlanca)
                    capturas.Add(movimiento);
            }
        }

        if (movimientos.Count == 0) return null;

        if (estrategia == BlackAIStrategy.Siege)
        {
            var snapshot = BoardSnapshot.Capture();
            return SiegeHeuristic.Elegir(snapshot, movimientos);
        }

        return capturas.Count > 0
            ? capturas[Random.Range(0, capturas.Count)]
            : movimientos[Random.Range(0, movimientos.Count)];
    }
}
