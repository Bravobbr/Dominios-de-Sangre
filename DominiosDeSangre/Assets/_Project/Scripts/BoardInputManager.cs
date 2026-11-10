using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BoardInputManager : MonoBehaviour
{
    private PieceSelector piezaSeleccionada;
    private List<Vector2Int> movimientosValidos = new List<Vector2Int>();
    private BoardHighlighter highlighter;
    
    private bool esTurnoBlancas = true; 
    private bool juegoTerminado = false;
    private bool iaPensando = false;
    private bool isMoving = false; // Evita clics mientras las piezas se mueven

    private void Start()
    {
        highlighter = Object.FindObjectOfType<BoardHighlighter>();
    }

    private void Update()
    {
        if (juegoTerminado || !esTurnoBlancas || iaPensando || isMoving) return;

        if (!Input.GetMouseButtonDown(0)) return;

        float zDistancia = Mathf.Abs(Camera.main.transform.position.z);
        Vector3 mouseMundo = Camera.main.ScreenToWorldPoint(new Vector3(Input.mousePosition.x, Input.mousePosition.y, zDistancia));
        Vector2Int clickGrid = ChessGridUtility.PosicionAGrid(new Vector2(mouseMundo.x, mouseMundo.y));

        if (piezaSeleccionada != null && movimientosValidos.Contains(clickGrid))
        {
            StartCoroutine(MoverPiezaCoroutine(piezaSeleccionada, clickGrid));
            return;
        }

        var piezaClick = BoardHighlighter.ObtenerPiezaEnGrid(clickGrid);
        if (piezaClick != null && piezaClick.esBlanca)
        {
            Seleccionar(piezaClick);
        }
        else
        {
            Deseleccionar();
        }
    }

    private void Seleccionar(PieceSelector pieza)
    {
        if (highlighter == null) return;
        Deseleccionar();
        piezaSeleccionada = pieza;
        pieza.Resaltar(true);
        movimientosValidos = highlighter.ObtenerListaMovimientos(pieza);
        highlighter.DibujarMarcadores(movimientosValidos);
    }

    private void Deseleccionar()
    {
        if (piezaSeleccionada != null) piezaSeleccionada.Resaltar(false);
        piezaSeleccionada = null;
        movimientosValidos.Clear();
        if (highlighter != null) highlighter.LimpiarMarcadores();
    }

    // --- NUEVO: Animación de movimiento suave ---
    private IEnumerator MoverPiezaCoroutine(PieceSelector pieza, Vector2Int destino)
    {
        isMoving = true;
        Deseleccionar();

        // Lógica de captura
        var piezaEnemiga = BoardHighlighter.ObtenerPiezaEnGrid(destino);
        if (piezaEnemiga != null && piezaEnemiga.esBlanca != pieza.esBlanca)
        {
            if (piezaEnemiga.tipoPieza == PieceSelector.TipoPieza.Rey)
            {
                DestruirYTerminar(pieza, piezaEnemiga);
                yield break;
            }
            Destroy(piezaEnemiga.gameObject);
        }

        Vector2 posMundo = ChessGridUtility.GridAPosicion(destino.x, destino.y);
        Vector3 posDestino = new Vector3(posMundo.x, posMundo.y, pieza.transform.position.z);

        // Deslizar la pieza
        while (Vector3.Distance(pieza.transform.position, posDestino) > 0.01f)
        {
            pieza.transform.position = Vector3.MoveTowards(pieza.transform.position, posDestino, 10f * Time.deltaTime);
            yield return null;
        }

        pieza.transform.position = posDestino;

        esTurnoBlancas = !esTurnoBlancas;
        Debug.Log($"Turno de las: {(esTurnoBlancas ? "Blancas" : "Negras")}");
        isMoving = false;

        // Si es el turno de la IA, que piense
        if (!esTurnoBlancas && !juegoTerminado)
        {
            StartCoroutine(TurnoIA());
        }
    }

    private IEnumerator TurnoIA()
    {
        iaPensando = true;
        yield return new WaitForSeconds(1.5f);

        if (juegoTerminado) yield break;

        PieceSelector[] todasLasPiezas = Object.FindObjectsOfType<PieceSelector>();
        
        List<(PieceSelector pieza, Vector2Int destino)> opcionesNormales = new List<(PieceSelector, Vector2Int)>();
        List<(PieceSelector pieza, Vector2Int destino)> opcionesDeCaptura = new List<(PieceSelector, Vector2Int)>();

        foreach (var p in todasLasPiezas)
        {
            if (!p.esBlanca) 
            {
                var movs = highlighter.ObtenerListaMovimientos(p);
                foreach (var mov in movs)
                {
                    opcionesNormales.Add((p, mov));
                    var enemigo = BoardHighlighter.ObtenerPiezaEnGrid(mov);
                    if (enemigo != null && enemigo.esBlanca)
                    {
                        opcionesDeCaptura.Add((p, mov));
                    }
                }
            }
        }

        if (opcionesNormales.Count == 0)
        {
            Debug.Log("La IA no tiene movimientos válidos.");
            juegoTerminado = true;
            iaPensando = false;
            yield break;
        }

        (PieceSelector pieza, Vector2Int destino) eleccion;

        if (opcionesDeCaptura.Count > 0)
        {
            eleccion = opcionesDeCaptura[Random.Range(0, opcionesDeCaptura.Count)];
        }
        else
        {
            eleccion = opcionesNormales[Random.Range(0, opcionesNormales.Count)];
        }

        iaPensando = false;
        StartCoroutine(MoverPiezaCoroutine(eleccion.pieza, eleccion.destino));
    }

    private void DestruirYTerminar(PieceSelector atacante, PieceSelector reyCapturado)
    {
        Vector2 posMundo = reyCapturado.transform.position;
        atacante.transform.position = new Vector3(posMundo.x, posMundo.y, atacante.transform.position.z);
        Destroy(reyCapturado.gameObject);

        juegoTerminado = true;
        Deseleccionar();

        string ganador = atacante.esBlanca ? "BLANCAS" : "NEGRAS";
        
        if (GameOverUI.Instance != null)
        {
            GameOverUI.Instance.MostrarGameOver(ganador);
        }

        Debug.Log($"<color=red><size=18>¡JAQUE MATE! GANAN LAS {ganador}.</size></color>");
    }
}