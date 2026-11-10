using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class ChessRaycaster
{
    public static void CalcularRayo(int startX, int startY, int[,] direcciones, bool esBlanca, List<Vector2Int> movimientos)
    {
        int filas = direcciones.GetLength(0);
        for (int i = 0; i < filas; i++)
        {
            int dirX = direcciones[i, 0];
            int dirY = direcciones[i, 1];
            int cx = startX + dirX;
            int cy = startY + dirY;

            while (cx >= 0 && cx <= 7 && cy >= 0 && cy <= 7)
            {
                Vector2Int destino = new Vector2Int(cx, cy);
                var pieza = BoardHighlighter.ObtenerPiezaEnGrid(destino);

                if (pieza != null)
                {
                    // Si es enemiga, la añadimos a la lista para poder capturarla
                    if (pieza.esBlanca != esBlanca)
                    {
                        movimientos.Add(destino);
                    }
                    // Si es aliada, simplemente ignoramos la casilla y rompemos el bucle (no salta)
                    break; 
                }

                movimientos.Add(destino);
                cx += dirX;
                cy += dirY;
            }
        }
    }
}