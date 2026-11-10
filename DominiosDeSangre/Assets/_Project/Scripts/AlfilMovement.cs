using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class AlfilMovement
{
    public static List<Vector2Int> ObtenerMovimientos(Vector2Int posActual, bool esBlanca)
    {
        List<Vector2Int> movs = new List<Vector2Int>();
        
        // Diagonales
        int[,] dirs = { 
            { 1, 1 }, { 1, -1 }, { -1, 1 }, { -1, -1 } 
        };
        
        ChessRaycaster.CalcularRayo(posActual.x, posActual.y, dirs, esBlanca, movs);
        return movs;
    }
}