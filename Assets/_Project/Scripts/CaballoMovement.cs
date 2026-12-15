using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class CaballoMovement
{
    public static List<Vector2Int> ObtenerMovimientos(Vector2Int posActual, bool esBlanca)
    {
        List<Vector2Int> movs = new List<Vector2Int>();
        Vector2Int[] saltos = {
            new Vector2Int( 1,  2), new Vector2Int( 2,  1),
            new Vector2Int(-1,  2), new Vector2Int(-2,  1),
            new Vector2Int( 1, -2), new Vector2Int( 2, -1),
            new Vector2Int(-1, -2), new Vector2Int(-2, -1)
        };

        foreach (var salto in saltos)
        {
            Vector2Int destino = posActual + salto;
            if (destino.x >= 0 && destino.x <= 7 && destino.y >= 0 && destino.y <= 7)
            {
                var pieza = BoardHighlighter.ObtenerPiezaEnGrid(destino);
                // Si está vacío (null) O es enemigo (!= esBlanca), se puede mover
                if (pieza == null || pieza.esBlanca != esBlanca)
                {
                    movs.Add(destino);
                }
            }
        }
        return movs;
    }
}