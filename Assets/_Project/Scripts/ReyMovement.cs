using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ReyMovement
{
    public static List<Vector2Int> ObtenerMovimientos(Vector2Int posActual, bool esBlanca)
    {
        List<Vector2Int> movs = new List<Vector2Int>();
        
        int[] dx = { -1, -1, -1,  0,  0,  1,  1,  1 };
        int[] dy = { -1,  0,  1, -1,  1, -1,  0,  1 };

        for (int i = 0; i < 8; i++)
        {
            Vector2Int destino = new Vector2Int(posActual.x + dx[i], posActual.y + dy[i]);
            
            if (destino.x >= 0 && destino.x <= 7 && destino.y >= 0 && destino.y <= 7)
            {
                var pieza = BoardHighlighter.ObtenerPiezaEnGrid(destino);
                if (pieza == null || pieza.esBlanca != esBlanca)
                {
                    movs.Add(destino);
                }
            }
        }
        return movs;
    }
}