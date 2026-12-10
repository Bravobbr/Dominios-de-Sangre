using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Heurística de asedio para el Nivel 3: prioriza el control de filas y
/// columnas (líneas abiertas/semiabiertas), la presión de las torres y la
/// coordinación entre torres, además del material capturado.
/// </summary>
public static class SiegeHeuristic
{
    // Pesos ajustables
    private const float PesoCaptura = 10f;
    private const float PesoRey = 10000f;
    private const float PesoCentral = 1.2f;
    private const float PesoFilaCentral = 0.8f;

    private const float BonusLineaAbierta = 4f;
    private const float BonusLineaSemiabierta = 3f;
    private const float PesoPresion = 1.6f;
    private const float PesoPresionRey = 8f;
    private const float PesoCoordinacionTorres = 2.8f;
    private const float BonusFILAClave = 1.2f;

    public static MoveChoice Elegir(BoardSnapshot snapshot, List<MoveChoice> movimientos)
    {
        MoveChoice mejor = movimientos[0];
        float mejorPuntaje = float.NegativeInfinity;

        foreach (var movimiento in movimientos)
        {
            float puntaje = Evaluar(snapshot, movimiento) + Random.Range(0f, 0.35f);
            if (puntaje > mejorPuntaje)
            {
                mejorPuntaje = puntaje;
                mejor = movimiento;
            }
        }

        return mejor;
    }

    public static float Evaluar(BoardSnapshot snapshot, MoveChoice movimiento)
    {
        Vector2Int desde = ChessGridUtility.PosicionAGrid(movimiento.pieza.transform.position);
        var simulacion = snapshot.ClonarConMovimiento(desde, movimiento.destino, movimiento.pieza);

        float puntaje = 0.15f; // pequeño sesgo para desempatar

        // 1) Material capturado
        var victima = snapshot.Get(movimiento.destino);
        if (victima != null && victima.esBlanca)
        {
            puntaje += ValorMaterial(victima.tipoPieza) * PesoCaptura;
            if (victima.tipoPieza == PieceSelector.TipoPieza.Rey)
                puntaje += PesoRey;
        }

        // 2) Control central
        int x = movimiento.destino.x;
        int y = movimiento.destino.y;
        if (x >= 3 && x <= 4) puntaje += PesoCentral;
        if (y >= 4 && y <= 5) puntaje += PesoFilaCentral;

        // 3) Heurística específica de torre
        if (movimiento.pieza.tipoPieza == PieceSelector.TipoPieza.Torre)
            puntaje += EvaluarTorre(simulacion, movimiento.pieza, movimiento.destino);

        return puntaje;
    }

    private static float EvaluarTorre(BoardSnapshot simulacion, PieceSelector torre, Vector2Int destino)
    {
        float puntaje = 0f;
        int x = destino.x;
        int y = destino.y;

        // --- Líneas abiertas / semiabiertas ---
        int peonesPropios = 0;
        int peonesRivales = 0;
        ContarPeonesEnColumna(simulacion, x, out peonesPropios, out peonesRivales);

        if (peonesPropios == 0 && peonesRivales == 0)
            puntaje += BonusLineaAbierta;
        else if (peonesPropios == 0)
            puntaje += BonusLineaSemiabierta;

        // --- Presión sobre piezas blancas en fila/columna ---
        int presion = ContarPresionBlanca(simulacion, destino, out bool presionRey);
        puntaje += presion * PesoPresion;
        if (presionRey) puntaje += PesoPresionRey;

        // --- Coordinación entre torres (misma fila o columna) ---
        foreach (var kv in simulacion.Entradas)
        {
            var otra = kv.Value;
            if (otra == null || otra == torre) continue;
            if (otra.esBlanca || otra.tipoPieza != PieceSelector.TipoPieza.Torre) continue;

            if (kv.Key.x == x || kv.Key.y == y)
                puntaje += PesoCoordinacionTorres;
        }

        // --- Control de filas clave (presión sobre el campo blanco, y <= 3) ---
        if (y <= 3) puntaje += BonusFILAClave;

        return puntaje;
    }

    private static void ContarPeonesEnColumna(BoardSnapshot tablero, int columna, out int propios, out int rivales)
    {
        propios = 0;
        rivales = 0;

        for (int fila = 0; fila < 8; fila++)
        {
            var pieza = tablero.Get(new Vector2Int(columna, fila));
            if (pieza == null || pieza.tipoPieza != PieceSelector.TipoPieza.Peon) continue;

            // Las negras son "propios" en esta heurística.
            if (pieza.esBlanca) rivales++;
            else propios++;
        }
    }

    /// <summary>
    /// Cuenta piezas blancas visibles en las 4 direcciones desde la torre,
    /// deteniéndose en el primer bloqueo (incluido).
    /// </summary>
    private static int ContarPresionBlanca(BoardSnapshot tablero, Vector2Int origen, out bool incluyeRey)
    {
        incluyeRey = false;
        int total = 0;

        Vector2Int[] direcciones =
        {
            new Vector2Int(0, 1), new Vector2Int(0, -1),
            new Vector2Int(1, 0), new Vector2Int(-1, 0)
        };

        foreach (var dir in direcciones)
        {
            Vector2Int actual = origen + dir;
            while (EnTablero(actual))
            {
                var pieza = tablero.Get(actual);
                if (pieza != null)
                {
                    if (pieza.esBlanca)
                    {
                        total++;
                        if (pieza.tipoPieza == PieceSelector.TipoPieza.Rey) incluyeRey = true;
                    }
                    break; // bloqueado por la primera pieza
                }

                actual += dir;
            }
        }

        return total;
    }

    private static bool EnTablero(Vector2Int p)
    {
        return p.x >= 0 && p.x <= 7 && p.y >= 0 && p.y <= 7;
    }

    private static float ValorMaterial(PieceSelector.TipoPieza tipo)
    {
        switch (tipo)
        {
            case PieceSelector.TipoPieza.Peon: return 1f;
            case PieceSelector.TipoPieza.Caballo: return 3f;
            case PieceSelector.TipoPieza.Alfil: return 3f;
            case PieceSelector.TipoPieza.Torre: return 5f;
            case PieceSelector.TipoPieza.Reina: return 9f;
            case PieceSelector.TipoPieza.Rey: return 1000f;
            default: return 0f;
        }
    }
}
