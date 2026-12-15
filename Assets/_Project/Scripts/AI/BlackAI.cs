using System.Collections.Generic;
using UnityEngine;

public enum BlackAIStrategy
{
    RandomCapture,
    Siege,
    AggressiveLongRange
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
/// - AggressiveLongRange: prioridad ofensiva y control de líneas/diagonales largas para el Nivel 4.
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

        if (estrategia == BlackAIStrategy.AggressiveLongRange)
        {
            var snapshot = BoardSnapshot.Capture();
            return ElegirAgresivoLargoAlcance(snapshot, movimientos);
        }

        return capturas.Count > 0
            ? capturas[Random.Range(0, capturas.Count)]
            : movimientos[Random.Range(0, movimientos.Count)];
    }

    private static MoveChoice ElegirAgresivoLargoAlcance(BoardSnapshot snapshot, List<MoveChoice> movimientos)
    {
        MoveChoice mejor = movimientos[0];
        float mejorPuntaje = float.NegativeInfinity;

        foreach (var mov in movimientos)
        {
            // Base del asedio + empuje ofensivo extra
            float puntaje = SiegeHeuristic.Evaluar(snapshot, mov) * 1.35f;

            var victima = snapshot.Get(mov.destino);
            if (victima != null && victima.esBlanca)
            {
                puntaje += ValorPieza(victima.tipoPieza) * 18f;
                if (victima.tipoPieza == PieceSelector.TipoPieza.Rey)
                    puntaje += 20000f;
            }

            // Avance hacia el campo blanco (y más bajo = más cerca de la fila 0)
            puntaje += Mathf.Max(0, 7 - mov.destino.y) * 1.4f;

            // Bonus de largo alcance para Reina, Torre y Alfil
            if (mov.pieza.tipoPieza == PieceSelector.TipoPieza.Reina ||
                mov.pieza.tipoPieza == PieceSelector.TipoPieza.Torre ||
                mov.pieza.tipoPieza == PieceSelector.TipoPieza.Alfil)
            {
                puntaje += ContarAmenazasEnLinea(snapshot, mov.pieza, mov.destino) * 4.5f;
            }

            puntaje += Random.Range(0f, 0.4f);

            if (puntaje > mejorPuntaje)
            {
                mejorPuntaje = puntaje;
                mejor = mov;
            }
        }

        return mejor;
    }

    private static int ContarAmenazasEnLinea(BoardSnapshot tablero, PieceSelector pieza, Vector2Int origen)
    {
        List<Vector2Int> dirs = new List<Vector2Int>();

        if (pieza.tipoPieza == PieceSelector.TipoPieza.Torre || pieza.tipoPieza == PieceSelector.TipoPieza.Reina)
        {
            dirs.Add(new Vector2Int(1, 0));
            dirs.Add(new Vector2Int(-1, 0));
            dirs.Add(new Vector2Int(0, 1));
            dirs.Add(new Vector2Int(0, -1));
        }

        if (pieza.tipoPieza == PieceSelector.TipoPieza.Alfil || pieza.tipoPieza == PieceSelector.TipoPieza.Reina)
        {
            dirs.Add(new Vector2Int(1, 1));
            dirs.Add(new Vector2Int(1, -1));
            dirs.Add(new Vector2Int(-1, 1));
            dirs.Add(new Vector2Int(-1, -1));
        }

        int amenazas = 0;
        foreach (var dir in dirs)
        {
            Vector2Int actual = origen + dir;
            while (actual.x >= 0 && actual.x <= 7 && actual.y >= 0 && actual.y <= 7)
            {
                var ocupante = tablero.Get(actual);
                if (ocupante != null)
                {
                    if (ocupante.esBlanca) amenazas++;
                    break;
                }
                actual += dir;
            }
        }

        return amenazas;
    }

    private static float ValorPieza(PieceSelector.TipoPieza tipo)
    {
        switch (tipo)
        {
            case PieceSelector.TipoPieza.Peon: return 1f;
            case PieceSelector.TipoPieza.Caballo: return 3f;
            case PieceSelector.TipoPieza.Alfil: return 3.5f;
            case PieceSelector.TipoPieza.Torre: return 5.5f;
            case PieceSelector.TipoPieza.Reina: return 9.5f;
            case PieceSelector.TipoPieza.Rey: return 1000f;
            default: return 0f;
        }
    }
}