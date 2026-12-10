using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class TorreMovement
{
    public static List<Vector2Int> ObtenerMovimientos(Vector2Int posActual, bool esBlanca)
    {
        List<Vector2Int> movs = new List<Vector2Int>();
        
        // Arriba, Abajo, Derecha, Izquierda
        int[,] dirs = { 
            { 0, 1 }, { 0, -1 }, { 1, 0 }, { -1, 0 } 
        };
        
        ChessRaycaster.CalcularRayo(posActual.x, posActual.y, dirs, esBlanca, movs);
        return movs;
    }
}