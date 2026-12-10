using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ChessBoardManager : MonoBehaviour
{
    public static ChessBoardManager Instance;

    public struct CasillaInfo
    {
        public string nombreAlfanumerico;
        public Vector2 posicionMundo;
        public Vector2Int coordenadasGrid;
    }

    // Matriz exacta [x, y] para evitar errores matemáticos
    public CasillaInfo[,] mapaCasillas = new CasillaInfo[8, 8];

    [Header("Configuración del Tablero 2D")]
    public float tamañoCasilla = 1.0f;
    public Vector2 esquinaInferiorIzquierda = new Vector2(-3.5f, -3.5f);

    private void Awake()
    {
        if (Instance == null) { Instance = this; }
        else { Destroy(gameObject); return; }

        GenerarMapaTablero();
    }

    private void GenerarMapaTablero()
    {
        char[] columnas = { 'a', 'b', 'c', 'd', 'e', 'f', 'g', 'h' };

        for (int x = 0; x < 8; x++)
        {
            for (int y = 0; y < 8; y++)
            {
                Vector2 centroMundo = new Vector2(
                    esquinaInferiorIzquierda.x + (x * tamañoCasilla),
                    esquinaInferiorIzquierda.y + (y * tamañoCasilla)
                );

                mapaCasillas[x, y] = new CasillaInfo
                {
                    nombreAlfanumerico = $"{columnas[x]}{y + 1}",
                    posicionMundo = centroMundo,
                    coordenadasGrid = new Vector2Int(x, y)
                };
            }
        }
    }

    public Vector2 ObtenerPosicionMundo(Vector2Int grid)
    {
        if (grid.x < 0 || grid.x > 7 || grid.y < 0 || grid.y > 7) return Vector2.zero;
        return mapaCasillas[grid.x, grid.y].posicionMundo;
    }

    public Vector2Int ObtenerGridDesdeMundo(Vector2 posicionMundo)
    {
        float relX = posicionMundo.x - esquinaInferiorIzquierda.x;
        float relY = posicionMundo.y - esquinaInferiorIzquierda.y;
        int x = Mathf.RoundToInt(relX / tamañoCasilla);
        int y = Mathf.RoundToInt(relY / tamañoCasilla);
        
        return new Vector2Int(Mathf.Clamp(x, 0, 7), Mathf.Clamp(y, 0, 7));
    }
}
