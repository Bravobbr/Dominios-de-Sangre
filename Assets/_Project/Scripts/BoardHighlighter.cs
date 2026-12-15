using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardHighlighter : MonoBehaviour
{
    public GameObject marcadorPrefab;
    private List<GameObject> marcadoresActivos = new List<GameObject>();

    // Este método es llamado por el BoardInputManager
    public List<Vector2Int> ObtenerListaMovimientos(PieceSelector pieza)
    {
        // 1. Convertimos la posición de la pieza en el mundo a coordenadas de cuadrícula (Vector2Int)
        Vector2Int posGrid = ChessGridUtility.PosicionAGrid(pieza.transform.position);
        bool esBlanca = pieza.esBlanca;
        
        List<Vector2Int> movimientosValidos = new List<Vector2Int>();

        // 2. Le pasamos el Vector2Int a los scripts de movimiento
        switch (pieza.tipoPieza)
        {
            case PieceSelector.TipoPieza.Peon:
                movimientosValidos = PeonMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
            case PieceSelector.TipoPieza.Torre:
                movimientosValidos = TorreMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
            case PieceSelector.TipoPieza.Alfil:
                movimientosValidos = AlfilMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
            case PieceSelector.TipoPieza.Caballo:
                movimientosValidos = CaballoMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
            case PieceSelector.TipoPieza.Reina:
                movimientosValidos = ReinaMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
            case PieceSelector.TipoPieza.Rey:
                movimientosValidos = ReyMovement.ObtenerMovimientos(posGrid, esBlanca);
                break;
        }

        return movimientosValidos;
    }

    public void DibujarMarcadores(List<Vector2Int> casillasGrid)
    {
        LimpiarMarcadores();
        if (marcadorPrefab == null) return;

        foreach (var grid in casillasGrid)
        {
            // Convertimos la casilla de vuelta al mundo para dibujar el marcador rojo
            Vector2 posMundo = ChessGridUtility.GridAPosicion(grid.x, grid.y);
            
            GameObject m = Instantiate(marcadorPrefab, new Vector3(posMundo.x, posMundo.y, 0f), Quaternion.identity, transform);
            m.transform.localScale = Vector3.one;
            
            SpriteRenderer sr = m.GetComponent<SpriteRenderer>();
            if (sr != null) sr.sortingOrder = 10;
            
            marcadoresActivos.Add(m);
        }
    }

    /// <summary>Todas las piezas activas del tablero (para snapshot de la IA).</summary>
    public static PieceSelector[] ObtenerTodasLasPiezas()
    {
        return Object.FindObjectsOfType<PieceSelector>();
    }

    public static PieceSelector ObtenerPiezaEnGrid(Vector2Int grid)
    {
        PieceSelector[] piezas = ObtenerTodasLasPiezas();
        foreach (var p in piezas)
        {
            if (ChessGridUtility.PosicionAGrid(p.transform.position) == grid)
                return p;
        }
        return null;
    }

    public void LimpiarMarcadores()
    {
        foreach (var m in marcadoresActivos)
        {
            if (m != null) Destroy(m);
        }
        marcadoresActivos.Clear();
    }
}