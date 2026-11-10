using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class PeonMovement
{
    public static List<Vector2Int> ObtenerMovimientos(Vector2Int posActual, bool esBlanca)
    {
        List<Vector2Int> movs = new List<Vector2Int>();
        int dir = esBlanca ? 1 : -1;

        // Avance (Solo si está vacío)
        Vector2Int adelante = new Vector2Int(posActual.x, posActual.y + dir);
        if (EsCasillaValida(adelante) && BoardHighlighter.ObtenerPiezaEnGrid(adelante) == null)
        {
            movs.Add(adelante);

            bool enFilaInicial = (esBlanca && posActual.y == 1) || (!esBlanca && posActual.y == 6);
            if (enFilaInicial)
            {
                Vector2Int dobleAdelante = new Vector2Int(posActual.x, posActual.y + (dir * 2));
                if (BoardHighlighter.ObtenerPiezaEnGrid(dobleAdelante) == null)
                    movs.Add(dobleAdelante);
            }
        }

        // Captura en diagonal (Solo si hay enemigo)
        Vector2Int[] diagonales = {
            new Vector2Int(posActual.x - 1, posActual.y + dir),
            new Vector2Int(posActual.x + 1, posActual.y + dir)
        };

        foreach (var diag in diagonales)
        {
            if (EsCasillaValida(diag))
            {
                var pieza = BoardHighlighter.ObtenerPiezaEnGrid(diag);
                if (pieza != null && pieza.esBlanca != esBlanca) // Si hay enemigo
                {
                    movs.Add(diag); 
                }
            }
        }
        return movs;
    }

    private static bool EsCasillaValida(Vector2Int p) => p.x >= 0 && p.x <= 7 && p.y >= 0 && p.y <= 7;
}