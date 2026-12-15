using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Instantánea de la ocupación del tablero (grid -> pieza). Se construye una
/// vez por turno de la IA para evitar llamadas repetidas a FindObjectsOfType.
/// </summary>
public class BoardSnapshot
{
    private readonly Dictionary<Vector2Int, PieceSelector> mapa = new Dictionary<Vector2Int, PieceSelector>();

    public static BoardSnapshot Capture()
    {
        var snapshot = new BoardSnapshot();
        var piezas = BoardHighlighter.ObtenerTodasLasPiezas();

        foreach (var pieza in piezas)
        {
            if (pieza == null) continue;
            Vector2Int grid = ChessGridUtility.PosicionAGrid(pieza.transform.position);
            snapshot.mapa[grid] = pieza;
        }

        return snapshot;
    }

    public PieceSelector Get(Vector2Int pos)
    {
        return mapa.TryGetValue(pos, out var pieza) ? pieza : null;
    }

    public IEnumerable<KeyValuePair<Vector2Int, PieceSelector>> Entradas => mapa;

    /// <summary>Copia la instantánea aplicando un movimiento (sin tocar el tablero real).</summary>
    public BoardSnapshot ClonarConMovimiento(Vector2Int desde, Vector2Int hasta, PieceSelector piezaQueMueve)
    {
        var copia = new BoardSnapshot();
        foreach (var kv in mapa)
            copia.mapa[kv.Key] = kv.Value;

        copia.mapa.Remove(desde);
        copia.mapa.Remove(hasta); // captura
        copia.mapa[hasta] = piezaQueMueve;
        return copia;
    }
}
